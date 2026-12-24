/* Fixed-work integer square root, used only for scanline endpoints. */
static inline unsigned solar_root(unsigned x){
    unsigned v=0;
    for(unsigned bit=1u<<30;bit;bit>>=2){
        if(x>=v+bit){x-=v+bit;v=(v>>1)+bit;}
        else v>>=1;
    }
    return v;
}
static inline unsigned solar_column(int q,unsigned width){
    if(q<=0)return 0;
    if((unsigned)q>=SOL_X)return width;
    return ((unsigned)q*width+(SOL_X/2-1))/SOL_X;
}
static int solar_bounds(unsigned cx,unsigned y2,unsigned r2,unsigned *l,unsigned *r){
    if(y2>r2)return 0;
    int dx=(int)solar_root(r2-y2);
    *l=solar_column((int)cx-dx,movie.sw);
    *r=solar_column((int)cx+dx+1,movie.sw);
    return *l<*r;
}
static UINT16 solar_x[2560];
typedef struct {
    const UINT8 *colors;
    unsigned x,y,inside,outside;
    UINT64 factor;
    const UINT8 *paint;
    unsigned strength,scale;
} SolarPose;
/* During a radial transition the only changing pixels on a scanline
 * are the two exposed sides of the annulus. Coalesce those in horizontal
 * bands; never present a whole frame as a rectangle-count fallback. */
typedef struct {unsigned l,r,t,b;} SolarBox;
#define SOL_BAND 112u
#define SOL_ROWS ((1600u+SOL_BAND-1)/SOL_BAND)
static SolarBox solar_region[SOL_ROWS][2];
static void solar_add(SolarBox *b,unsigned l,unsigned r,unsigned y){
    if(!b->r){b->l=l;b->r=r;b->t=y;}
    else{
        if(l<b->l)b->l=l;
        if(r>b->r)b->r=r;
    }
    b->b=y+1;
}
static int solar_present(void){
    for(unsigned i=0;i<SOL_ROWS;i++){
        SolarBox *a=&solar_region[i][0],*b=&solar_region[i][1];
        if(a->r && b->r && a->r+34u>=b->l && b->r+34u>=a->l){
            if(b->l<a->l)a->l=b->l;
            if(b->r>a->r)a->r=b->r;
            if(b->t<a->t)a->t=b->t;
            if(b->b>a->b)a->b=b->b;
            b->r=0;
        }
        for(unsigned j=0;j<2;j++){
            SolarBox *box=&solar_region[i][j];
            if(box->r&&!scene_rect(box->l,box->t,box->r-box->l,box->b-box->t))return 0;
        }
    }
    return 1;
}
static void solar_strip(const SolarPose *s,unsigned y,unsigned dy2,unsigned l,unsigned r,unsigned side){
    if(l>=r || r>movie.sw)return;
    unsigned w=movie.sw;
    unsigned at=y*w;
    UINT32 *row=movie.image+at;
    const UINT32 *back=row+w*movie.sh;
    solar_add(&solar_region[y/SOL_BAND][side],l,r,y);
    const UINT8 *tex=NULL;
    if(s->strength){
        int dy=(int)(((2*y+1)*(SOL_Y/2))/movie.sh)-(int)s->y;
        int v=(int)(SOL_TEX/2)+(int)(((long long)dy*s->scale)>>16);
        if((unsigned)v<SOL_TEX)tex=s->paint+SOL_LOOKUP+(unsigned)v*SOL_TEX;
    }
    for(unsigned i=l;i<r;i++){
        int dx=(int)solar_x[i]-(int)s->x;
        unsigned dist=(unsigned)(dx*dx)+dy2;
        if(dist<=s->inside){row[i]=0;continue;}
        if(dist>s->outside){row[i]=back[i];continue;}
        unsigned key=(unsigned)(((dist-s->inside)*s->factor+0x80000000ULL)>>32);
        if(key>=SOL_SAMPLES)key=SOL_SAMPLES-1;
        const UINT8 *col=s->colors+4*key;
        unsigned alpha=col[3];
        row[i]=scmix(back[i],sc24(col),alpha+(alpha>>7));
        if(tex){
            int u=(int)(SOL_TEX/2)+(int)(((long long)dx*s->scale)>>16);
            if((unsigned)u<SOL_TEX){
                unsigned light=tex[(unsigned)u];
                if(light){
                    unsigned a=(light*s->strength+127u)/255u;
                    row[i]=scmix(row[i],sc24(s->paint+4*light),a+(a>>7));
                }
            }
        }
    }
}
static int solar_frame(const SolarPose *s,const SolarPose *old){
    for(unsigned j=0;j<SOL_ROWS;j++){solar_region[j][0].r=0;solar_region[j][1].r=0;}
    for(unsigned y=0;y<movie.sh;y++){
        unsigned py=((2*y+1)*(SOL_Y/2))/movie.sh;
        int dy=(int)py-(int)s->y;
        unsigned l=0,r=0,dy2=(unsigned)(dy*dy);
        if(!solar_bounds(s->x,dy2,s->outside,&l,&r))continue;
        unsigned pl=0,pr=0;
        if(old){
            dy=(int)py-(int)old->y;
            if(!solar_bounds(old->x,(unsigned)(dy*dy),old->inside,&pl,&pr))pl=pr=0;
        }
        /* Previously black interior needs no transfer. All intervals are
         * clipped to the actual viewport even for custom layer positions. */
        if(pl>=pr || pr<=l || pl>=r)solar_strip(s,y,dy2,l,r,0);
        else{
            if(pl>l)solar_strip(s,y,dy2,l,pl,0);
            if(pr<r)solar_strip(s,y,dy2,pr,r,1);
        }
    }
    return solar_present();
}
static int solar_play(unsigned ms){
    const UINT8 *meta=movie.bytes+movie.solar;
    unsigned count=sc16(meta+8),hold=sc16(meta+10);
    unsigned total=(ms-hold)*1000u,w=movie.sw,h=movie.sh;
    if(!count || count>SOL_MAX || !w || !h || w>2560 || h>1600)return 0;
    UINT32 *source=movie.image+w*h;
    const UINT8 *paint=meta+SOL_HEADER+count*SOL_RECORD;
    UINT64 origin=movie.ticks_per_us?scene_clock():0;
    if(total && count>1){
        if(screen.st->BootServices->CopyMem)
            screen.st->BootServices->CopyMem(source,movie.image,(UINTN)w*h*4);
        else for(unsigned j=0;j<w*h;j++)source[j]=movie.image[j];
        for(unsigned x=0;x<w;x++)solar_x[x]=(UINT16)(((2*x+1)*(SOL_X/2))/w);
    }
    SolarPose last={0};
    unsigned prior=0;
    for(unsigned i=1;i<=count;i++){
        unsigned nominal=total*i/count;
        /* Cosmetic poses only. Skip late positions on a slow GOP, always
         * drawing the last black frame. No busy waits or unbounded catch-up. */
        if(origin && i<count){
            UINT64 now=scene_clock();
            if(now>origin && (now-origin)/movie.ticks_per_us>=nominal)continue;
        }
        if(i==count){
            for(unsigned j=0;j<w*h;j++)movie.image[j]=0;
            if(!scene_rect(0,0,w,h))return 0;
        }else{
            const UINT8 *q=meta+SOL_HEADER+(i-1)*SOL_RECORD;
            unsigned a=sc16(q+4),b=sc16(q+6);
            if(a>=b || b>19000)return 0;
            SolarPose pose={q+8,sc16(q),sc16(q+2),a*a,b*b,((UINT64)(SOL_SAMPLES-1)<<32)/(b*b-a*a),
                paint,q[SOL_RECORD-4],((SOL_TEX/2)<<16)/b};
            if(!solar_frame(&pose,prior?&last:NULL))return 0;
            last=pose;
        }
        unsigned wait=nominal-prior;
        if(origin){
            UINT64 now=scene_clock();
            if(now>origin){
                UINT64 spent=(now-origin)/movie.ticks_per_us;
                if(spent>=nominal)wait=0;
                else if(nominal-(unsigned)spent<wait)wait=nominal-(unsigned)spent;
            }
        }
        scene_wait(wait);
        prior=nominal;
    }
    scene_wait(hold*1000u);
    return 1;
}

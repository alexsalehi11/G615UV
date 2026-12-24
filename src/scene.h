/* GUVSCN01: a bounded stream of BGR pixels, never executable content.
 * The entire file is read once before tuning. No theme paths, instructions,
 * font parsers or firmware calls are taken from the stream. Source runs
 * use strictly increasing linear pixel offsets and never cross a scanline.
 * A transition can be displayed only after the relevant CPU event.
 */
#ifndef G615_SCENE_H
#define G615_SCENE_H
#define SCENE_LIMIT (56u*1024u*1024u)
#define SCENE_DISK_LIMIT (32u*1024u*1024u)
#define SCENE_HEAD 64u
#define SCENE_STEPS 30u
/* Studio 5 uses the former reserved byte 23 as the high byte of the
 * picture count. Existing Studio 4 files have a zero there. Keep the same
 * maximum bytes, time and scanline bounds, even for 12 poses per reply. */
#define SCENE_FRAMES (1u+28u*12u+24u)
static UINT32 scene_count(const UINT8 *s){return (UINT32)s[20]+256u*s[23];}
typedef struct {
    UINT8 *bytes;
    UINT32 size, w,h,sw,sh,ox,oy;
    UINT32 *image;
    UINT32 start[SCENE_FRAMES],end[SCENE_FRAMES],delay[SCENE_FRAMES];
    UINT8 stop[SCENE_FRAMES],blend[SCENE_FRAMES];
    unsigned next,frames,ease;
    UINT32 back;
    UINT32 ticks_per_us;
    UINT32 solar;
    UINT64 dirty[25];
} BootScene;
static BootScene movie;
static UINT32 sc16(const UINT8 *p){return (UINT32)p[0]|((UINT32)p[1]<<8);}
static UINT32 sc24(const UINT8 *p){return sc16(p)|((UINT32)p[2]<<16);}
static UINT32 sc32(const UINT8 *p){return sc24(p)|((UINT32)p[3]<<24);}
#include "totality.h"
static int scene_magic(const UINT8 *p){
    static const char tag[]="GUVSCN01";
    for(unsigned i=0;i<8;i++)if(p[i]!=(UINT8)tag[i])return 0;
    return 1;
}
static int scene_header(const UINT8 *s,UINT32 size,const Profile *p){
    if(size<SCENE_HEAD || size>SCENE_LIMIT || !scene_magic(s) || sc32(s+8)!=size)return 0;
    UINT32 w=sc16(s+16),h=sc16(s+18);
    if((w!=1280 && w!=1920 && w!=2560)||h*8!=w*5)return 0;
    if(size<SCENE_HEAD+w*h*3 || scene_count(s)<SCENE_STEPS || scene_count(s)>SCENE_FRAMES)return 0;
    if(s[21]>3 || s[22]>1 || s[27]>1 || s[42]>2 || s[43]>1)return 0;
    if(!p || p->mask!=0x3fff || s[42]!=screen.speed)return 0;
    for(unsigned i=0;i<14;i++)if(p->mv[i]!=(UINT32)s[28+i])return 0;
    return 1;
}
static int scene_index(const UINT8 *s,UINT32 n,const Profile *p){
    if(!scene_header(s,n,p))return 0;
    UINT32 actual_crc=0;
    EFI_BOOT_SERVICES *bs=screen.st->BootServices;
    if(!bs->CalculateCrc32 || EFI_ERROR(bs->CalculateCrc32((VOID*)(s+16),n-16,&actual_crc)) ||
       actual_crc!=sc32(s+12))return 0;
    UINT32 w=sc16(s+16),h=sc16(s+18),count=scene_count(s),limit=w*h;
    UINT32 off=SCENE_HEAD+limit*3,total=0,runs=0;
    unsigned prior=0,in_step=0;
    movie.w=w; movie.h=h; movie.ease=s[21]; movie.back=sc24(s+24);
    movie.frames=count; movie.next=1;
    movie.delay[0]=sc32(s+44);
    if(movie.delay[0]>1400)return 0;
    total=movie.delay[0];
    for(unsigned i=1;i<count;i++){
        if(off>n || n-off<8)return 0;
        unsigned step=s[off],blend=s[off+1],ms=sc16(s+off+2);
        UINT32 len=sc32(s+off+4);
        off+=8;
        if(!step || step>=SCENE_STEPS || step<prior || step>prior+1 || blend<1 || blend>8 ||
           ms>(step==29?5000u:400u) || len>n-off)return 0;
        in_step=step==prior?in_step+1:1;
        if(in_step>(step==29?24u:12u))return 0;
        total+=ms;
        if(total>8000 || (screen.speed==0 && total))return 0;
        prior=step;
        movie.stop[i]=(UINT8)step;movie.blend[i]=(UINT8)blend;movie.delay[i]=ms;
        movie.start[i]=off;
        UINT32 end=off+len,minimum=0;
        movie.end[i]=end;
        while(off<end){
            if(end-off<6 || ++runs>600000)return 0;
            UINT32 pos=sc32(s+off),amt=sc16(s+off+4);
            off+=6;
            if(!amt || amt>w || pos<minimum || pos>=limit || amt>limit-pos ||
               (pos%w)+amt>w || amt*3>end-off)return 0;
            off+=amt*3;
            minimum=pos+amt;
        }
        if(off!=end)return 0;
    }
    if(prior!=29)return 0;
    movie.solar=0;
    if(s[27]){if(!solar_index(s,n,off))return 0;}
    else if(off!=n)return 0;
    if(!s[43] && total!=(screen.speed==1?1650u:screen.speed==2?4000u:0u))return 0;
    return 1;
}
static int scene_read_all(EFI_FILE_PROTOCOL *file,UINT8 *data,UINTN length){
    unsigned calls=0;
    while(length){
        UINTN block=length>1048576?1048576:length;
        UINTN bytes=block;
        if(++calls>1024 || EFI_ERROR(file->Read(file,&bytes,data)) || !bytes || bytes>block)return 0;
        data+=bytes;length-=bytes;
    }
    return 1;
}
static void scene_free(void){
    EFI_BOOT_SERVICES *bs=screen.st->BootServices;
    if(movie.image)bs->FreePool(movie.image);
    if(movie.bytes)bs->FreePool(movie.bytes);
    movie.image=NULL;movie.bytes=NULL;
}
/* Optional disk packing. Each record emits 1-128 literal bytes or copies
 * 4-131 earlier bytes inside the same output. The first 64 bytes stay plain.
 * Neither compressed lengths nor CRC input can address outside a pool. */
static int scene_unpack(UINT8 *dst,UINT32 size,const UINT8 *src,UINT32 bytes){
    UINT32 i=0,o=SCENE_HEAD;
    while(i<bytes && o<size){
        unsigned k=src[i++];
        if(k<128){
            UINT32 n=k+1;
            if(n>bytes-i || n>size-o)return 0;
            for(UINT32 j=0;j<n;j++)dst[o++]=src[i++];
        }else{
            UINT32 n=k-128+4;
            if(bytes-i<2 || n>size-o)return 0;
            UINT32 distance=sc16(src+i);i+=2;
            if(!distance || distance>o-SCENE_HEAD)return 0;
            for(UINT32 j=0;j<n;j++){dst[o]=dst[o-distance];o++;}
        }
    }
    return i==bytes && o==size;
}
static int scene_load(EFI_FILE_PROTOCOL *root,const Profile *p){
    static CHAR16 path[]=L"\\EFI\\G615UV\\uv.skin";
    EFI_FILE_PROTOCOL *f=NULL;
    if(!root || !p || p->mask!=0x3fff || !screen.gop)return 0;
    EFI_BOOT_SERVICES *bs=screen.st->BootServices;
    if(EFI_ERROR(root->Open(root,&f,path,EFI_FILE_MODE_READ,0)) || !f)return 0;
    UINT8 desc[SCENE_HEAD],tail=0;
    VOID *pool=NULL,*packed=NULL;
    UINTN extra=1;
    int ok=0;
    if(!scene_read_all(f,desc,SCENE_HEAD))goto end;
    UINT32 n=sc32(desc+8),encoded=0;
    if(desc[0]=='G'&&desc[1]=='U'&&desc[2]=='V'&&desc[3]=='P'&&
       desc[4]=='K'&&desc[5]=='0'&&desc[6]=='0'&&desc[7]=='1'){
        desc[3]='S';desc[4]='C';desc[5]='N';
        if(desc[6]!='0')goto end;
        UINT8 sz[4];
        if(!scene_read_all(f,sz,4))goto end;
        encoded=sc32(sz);
        if(!encoded || encoded>SCENE_DISK_LIMIT-68 || encoded>n || n>SCENE_LIMIT || n>SCENE_HEAD+encoded*44u)goto end;
    }else if(n>SCENE_DISK_LIMIT)goto end;
    if(!scene_header(desc,n,p))goto end;
    if(EFI_ERROR(bs->AllocatePool(EfiBootServicesData,n,&pool))||!pool)goto end;
    movie.bytes=(UINT8*)pool;movie.size=n;
    for(UINT32 i=0;i<SCENE_HEAD;i++)movie.bytes[i]=desc[i];
    if(encoded){
        if(EFI_ERROR(bs->AllocatePool(EfiBootServicesData,encoded,&packed))||!packed)goto end;
        if(!scene_read_all(f,(UINT8*)packed,encoded))goto end;
        if(!scene_unpack(movie.bytes,n,(UINT8*)packed,encoded))goto end;
    }else if(!scene_read_all(f,movie.bytes+SCENE_HEAD,n-SCENE_HEAD))goto end;
    if(EFI_ERROR(f->Read(f,&extra,&tail)) || extra)goto end;
    ok=scene_index(movie.bytes,n,p);
end:
    f->Close(f);
    if(packed)bs->FreePool(packed);
    if(!ok)scene_free();
    return ok;
}
static void scene_wait(UINT32 us){
    if(!screen.speed || !screen.st->BootServices->Stall)return;
    if(us>5000000)return;
    if(us>2500000){screen.st->BootServices->Stall(2500000);us-=2500000;}
    if(us)screen.st->BootServices->Stall(us);
}
/* Time only the renderer, never CPU work. Estimate ticks from the existing
 * opening pause. A missing, implausible or non-monotonic clock cannot cause
 * a longer wait, a poll loop, skipped state checks or a delayed handoff. */
static UINT64 scene_clock(void){return __builtin_readcyclecounter();}
static void scene_intro(UINT32 us){
    movie.ticks_per_us=0;
    if(us<10000u || !screen.speed || !screen.st->BootServices->Stall){scene_wait(us);return;}
    UINT64 start=scene_clock();
    scene_wait(us);
    UINT64 stop=scene_clock();
    if(stop<=start)return;
    UINT64 freq=(stop-start)/us;
    if(freq>=100u && freq<=10000u)movie.ticks_per_us=(UINT32)freq;
}
static void scene_pace(UINT32 us,UINT64 start){
    if(!us)return;
    if(movie.ticks_per_us && start){
        UINT64 now=scene_clock();
        if(now>start){
            UINT64 spent=(now-start)/movie.ticks_per_us;
            if(spent>=us)return;
            us-=(UINT32)spent;
        }
    }
    scene_wait(us);
}
static int scene_rect(UINT32 x,UINT32 y,UINT32 w,UINT32 h){
    if(!w||!h||x>=movie.sw||y>=movie.sh||w>movie.sw-x||h>movie.sh-y)return 0;
    EFI_GRAPHICS_OUTPUT_PROTOCOL *g=screen.gop;
    return !EFI_ERROR(g->Blt(g,(EFI_GRAPHICS_OUTPUT_BLT_PIXEL*)movie.image,
           EfiBltBufferToVideo,x,y,movie.ox+x,movie.oy+y,w,h,movie.sw*4));
}
static int scene_start(void){
    EFI_GRAPHICS_OUTPUT_PROTOCOL *g=screen.gop;
    UINT32 fullw=g->Mode->Info->HorizontalResolution,fullh=g->Mode->Info->VerticalResolution;
    UINT32 w=fullw>2560?2560:fullw,h=fullh>1600?1600:fullh;
    if(!movie.bytes[22]){
        if(w*5>h*8)w=h*8/5;else h=w*5/8;
    }
    if(!w||!h||w>2560||h>1600)return 0;
    movie.sw=w;movie.sh=h;movie.ox=(fullw-w)/2;movie.oy=(fullh-h)/2;
    VOID *p=NULL;
    if(EFI_ERROR(screen.st->BootServices->AllocatePool(EfiBootServicesData,(UINTN)w*h*(movie.solar?8u:4u),&p))||!p)return 0;
    movie.image=(UINT32*)p;
    const UINT8 *data=movie.bytes+SCENE_HEAD;
    for(UINT32 y=0;y<h;y++){
        UINT32 sy=(y*movie.h)/h;
        const UINT8 *row=data+3*sy*movie.w;
        UINT32 *dest=movie.image+y*w;
        if(w==movie.w){
            for(UINT32 x=0;x<w;x++)dest[x]=sc24(row+3*x);
        }else{
            for(UINT32 x=0;x<w;x++)dest[x]=sc24(row+3*((x*movie.w)/w));
        }
    }
    if((fullw!=w || fullh!=h) && EFI_ERROR(g->Blt(g,(EFI_GRAPHICS_OUTPUT_BLT_PIXEL*)&movie.back,
       EfiBltVideoFill,0,0,0,0,fullw,fullh,0)))return 0;
    if(!scene_rect(0,0,w,h))return 0;
    scene_intro(movie.delay[0]*1000u);
    return 1;
}
/* Delta spans affect only touched tiles. Coalesce them before each GOP call.
 * At most 40 columns, 25 rows. Never use file input as a display pointer. */
static int scene_present(void){
    unsigned calls=0,ny=(movie.sh+63)/64;
    for(unsigned y=0;y<ny;y++){
        while(movie.dirty[y]){
            UINT64 row=movie.dirty[y];
            unsigned l=0;
            while(l<40 && !(row&(1ULL<<l)))l++;
            if(l>=40)return 0;
            unsigned r=l+1;
            while(r<40 && (row&(1ULL<<r)))r++;
            UINT64 mask=(1ULL<<r)-(1ULL<<l);
            unsigned b=y;
            while(b<ny && (movie.dirty[b]&mask)==mask){movie.dirty[b]&=~mask;b++;}
            unsigned right=r*64>movie.sw?movie.sw:r*64;
            unsigned bottom=b*64>movie.sh?movie.sh:b*64;
            if(++calls>32)return scene_rect(0,0,movie.sw,movie.sh);
            if(!scene_rect(l*64,y*64,right-l*64,bottom-y*64))return 0;
        }
    }
    return 1;
}
static UINT32 scmix(UINT32 a,UINT32 b,UINT32 k){
    if(k>=256)return b;
    UINT32 rb=(((a&0xff00ffu)*(256u-k)+(b&0xff00ffu)*k)>>8)&0xff00ffu;
    UINT32 g=(((a&0xff00u)*(256u-k)+(b&0xff00u)*k)>>8)&0xff00u;
    return rb|g;
}
static int scene_delta(unsigned index,unsigned alpha){
    for(unsigned i=0;i<25;i++)movie.dirty[i]=0;
    const UINT8 *s=movie.bytes;
    UINT32 off=movie.start[index],end=movie.end[index];
    UINT32 w=movie.w,h=movie.h,W=movie.sw,H=movie.sh;
    while(off<end){
        /* Bounds, sorted spans and dimensions were checked on the immutable
         * pool copy by scene_index. Mapping is the inverse of floor(x*w/W). */
        UINT32 pos=sc32(s+off),n=sc16(s+off+4);off+=6;
        UINT32 y=pos/w,x=pos-y*w;
        UINT32 a=(x*W+w-1)/w,b=((x+n)*W+w-1)/w;
        UINT32 top=(y*H+h-1)/h,bottom=((y+1)*H+h-1)/h;
        if(b>W||bottom>H||a>b||top>bottom)return 0;
        if(b>a && bottom>top){
            UINT64 bits=(1ULL<<((b+63)/64))-(1ULL<<(a/64));
            for(UINT32 j=top;j<bottom;j++){
                movie.dirty[j/64]|=bits;
                UINT32 *row=movie.image+j*W;
                if(W==w){
                    for(UINT32 i=a;i<b;i++)row[i]=scmix(row[i],sc24(s+off+3*(i-a)),alpha);
                }else{
                    for(UINT32 i=a;i<b;i++)row[i]=scmix(row[i],sc24(s+off+3*((i*w)/W-x)),alpha);
                }
            }
        }
        off+=n*3;
    }
    return scene_present();
}
#include "totality-display.h"
static int scene_step(unsigned step){
    if(!movie.image || !movie.bytes || movie.next>=movie.frames || movie.stop[movie.next]!=step)return 0;
    /* Distribute the 8/8/9 ms raster durations evenly in microseconds.
     * Preserve deliberate holds, custom timing and legacy nonuniform clips. */
    unsigned first=movie.next,last=first,ms_total=0,lo=401,hi=0;
    if(step<=28 && movie.ease==3){
        while(last<movie.frames && movie.stop[last]==step){
            unsigned dt=movie.delay[last++];
            ms_total+=dt;
            if(dt<lo)lo=dt;
            if(dt>hi)hi=dt;
        }
    }
    unsigned slots=last-first;
    int uniform=slots>1 && lo && hi-lo<=1;
    while(movie.next<movie.frames && movie.stop[movie.next]==step){
        unsigned k=movie.next++,ms=movie.delay[k],count=movie.blend[k];
        if(movie.solar && step==29 && movie.next==movie.frames)return solar_play(ms);
        if(!ms || !movie.ease)count=1;
        unsigned prev=0;
        for(unsigned sub=1;sub<=count;sub++){
            /* Progress is linked to real CPU completion. Interpolation is
             * cosmetic, never used to decide a successful request. */
            UINT32 u=(sub*256u)/count,v=u;
            if(movie.ease==1)v=(u*u*(768u-2*u)+32768u)/65536u;
            if(movie.ease==2)v=256u-((256u-u)*(256u-u)+128u)/256u;
            if(v>256)v=256;
            UINT32 part=(sub==count || prev>=256)?256u:
                        v<=prev?0u:((v-prev)*256u+(256u-prev)/2)/(256u-prev);
            prev=v;
            UINT32 frame_us=ms*1000u;
            if(uniform){
                unsigned pos=k-first;
                frame_us=(ms_total*1000u*(pos+1))/slots-(ms_total*1000u*pos)/slots;
            }
            UINT32 slice=(frame_us*sub)/count-(frame_us*(sub-1))/count;
            UINT64 tick=movie.ticks_per_us?scene_clock():0;
            if(!scene_delta(k,part))return 0;
            scene_pace(slice,tick);
        }
    }
    return 1;
}
static void scene_revert(void){
    scene_free();
    if(screen.gop){
        EFI_GRAPHICS_OUTPUT_PROTOCOL *g=screen.gop;
        EFI_GRAPHICS_OUTPUT_BLT_PIXEL c={0x16,0x0e,0x09,0};
        if(EFI_ERROR(g->Blt(g,&c,EfiBltVideoFill,0,0,0,0,
             g->Mode->Info->HorizontalResolution,g->Mode->Info->VerticalResolution,0)))stop_drawing();
    }
}
#endif

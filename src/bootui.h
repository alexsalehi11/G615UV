/* Boot progress is strictly observational. All drawing and pacing happen on
 * the BSP between completed transactions. Current GOP mode only; the console
 * fallback remains usable if graphics can't be allocated or presented. */
#ifndef G615_DISPLAY_H
#define G615_DISPLAY_H
#include <Protocol/GraphicsOutput.h>
#include "atlas.h"
#define INK   0x090e16u
#define LINE  0x243141u
#define WHITE 0xedf4ffu
#define MUTE  0x91a6beu
#define CYAN  0x55dcffu
#define MINT  0x58edc1u
#define GOLD  0xffbf73u
#define WIDE 1000
#define TALL 660
typedef struct {
    EFI_SYSTEM_TABLE *st;
    EFI_GRAPHICS_OUTPUT_PROTOCOL *gop;
    UINT32 *buf;
    INT32 w,h,x,y,q;
    unsigned speed,done,active,failed;
    int log_ok;
    const Profile *profile;
} Screen;
static Screen screen;
static const char *const targetname[14]={
    "P-core 0","P-core 1","P-core 2","P-core 3","P-core 4","P-core 5","P-core 6","P-core 7",
    "E-cluster 0","E-cluster 1","E-cluster 2","E-cluster 3","P-cache","E-cache"
};
static const char *const shortname[14]={"P0","P1","P2","P3","P4","P5","P6","P7","E0","E1","E2","E3","PCACHE","ECACHE"};
static void console_text(const char *msg){
    EFI_SIMPLE_TEXT_OUTPUT_PROTOCOL *con=screen.st->ConOut;
    if(!con||!con->OutputString)return;
    CHAR16 s[122];unsigned n=0;
    while(*msg && n<120)s[n++]=(UINT8)*msg++;
    s[n]=0;
    con->OutputString(con,s);
}
static char *string_add(char *p,const char *s){while(*s)*p++=*s++;*p=0;return p;}
static char *num_add(char *p,UINT32 value){
    char tmp[12];unsigned n=0;
    do{tmp[n++]=(char)('0'+value%10);value/=10;}while(value);
    while(n)*p++=tmp[--n];
    *p=0;return p;
}
static char *fmt_mv(char *dst,UINT32 raw){
    INT32 steps=(INT32)(raw>>21);
    if(steps>=1024)steps-=2048;
    char *p=dst;
    if(steps<0){*p++='-';steps=-steps;}
    UINT32 uv=((UINT32)steps*1000000u+512u)/1024u;
    p=num_add(p,uv/1000);*p++='.';
    *p++=(char)('0'+uv/100%10);*p++=(char)('0'+uv/10%10);*p++=(char)('0'+uv%10);*p=0;
    return p;
}
static char *request_mv(char *dst,unsigned i){
    UINT32 m=screen.profile->mv[i];char *p=dst;
    if(m)*p++='-';
    return num_add(p,m);
}
static int px(int n){return (n*screen.q+128)>>8;}
static void area(int l,int t,int r,int b,UINT32 color){
    if(l<0)l=0;if(t<0)t=0;if(r>screen.w)r=screen.w;if(b>screen.h)b=screen.h;
    if(l>=r||t>=b)return;
    for(int j=t;j<b;j++){
        UINT32 *row=screen.buf+j*screen.w;
        for(int x=l;x<r;x++)row[x]=color;
    }
}
static void box(int x,int y,int w,int h,UINT32 c){
    int l=px(x),t=px(y),r=px(x+w),b=px(y+h);
    area(l,t,r>l?r:l+1,b>t?b:t+1,c);
}
static void disk(int x,int y,int r,UINT32 c){
    for(int dy=-r;dy<=r;dy++){
        int w=0;
        while((w+1)*(w+1)+dy*dy<=r*r)w++;
        area(x-w,y+dy,x+w+1,y+dy+1,c);
    }
}
static void segment(int x1,int y1,int x2,int y2,int thick,UINT32 c){
    int dx=x2-x1,dy=y2-y1;
    int ax=dx<0?-dx:dx,ay=dy<0?-dy:dy,steps=ax>ay?ax:ay;
    if(!steps)steps=1;
    for(int i=0;i<=steps;i++)disk(x1+dx*i/steps,y1+dy*i/steps,thick,c);
}
static void stroke(int x1,int y1,int x2,int y2,int weight,UINT32 c){
    segment(px(x1),px(y1),px(x2),px(y2),px(weight)/2,c);
}
static UINT32 mix_color(UINT32 a,UINT32 b,UINT32 alpha){
    UINT32 rb=(((a&0xff00ff)*(16-alpha)+(b&0xff00ff)*alpha)>>4)&0xff00ff;
    UINT32 g=(((a&0xff00)*(16-alpha)+(b&0xff00)*alpha)>>4)&0xff00;
    return rb|g;
}
/* Atlas dimensions are in 2x logical pixels. Draw at the current scale
 * into a pool buffer, clipped to its exact bounds. */
static const Glyph *letter(const Glyph *set,unsigned char ch){
    return set+((ch>=32 && ch<=126)?ch-32:0);
}
static unsigned opacity(const Glyph *g,unsigned x,unsigned y){
    unsigned at=y*g->w+x;
    return (atlas[g->ptr+(at>>1)]>>((at&1)*4))&15u;
}
static int measure(const Glyph *set,const char *str,int spacing){
    int u=0;
    while(*str){u+=letter(set,(unsigned char)*str++)->advance;if(*str)u+=spacing*2;}
    return (u*screen.q+256)>>9;
}
static void words(int x,int baseline,const Glyph *set,const char *str,UINT32 color,int align,int spacing){
    int left=px(x),base=px(baseline);
    if(align)left-=measure(set,str,spacing)/(align==1?2:1);
    int pen=0;
    for(;*str;str++){
        const Glyph *g=letter(set,(unsigned char)*str);
        int x0=left+(((pen+g->x)*screen.q+256)>>9);
        int y0=base+((g->y*screen.q+256)>>9);
        int ww=(g->w*screen.q+256)>>9,hh=(g->h*screen.q+256)>>9;
        pen+=g->advance+spacing*2;
        if(!ww || !hh)continue;
        for(int y=0;y<hh;y++){
            int dest=y0+y;
            if(dest<0 || dest>=screen.h)continue;
            unsigned sy=(unsigned)((2*y+1)*g->h/(hh*2));
            unsigned lo=(unsigned)((4*y+1)*g->h/(hh*4));
            unsigned hi=(unsigned)((4*y+3)*g->h/(hh*4));
            for(int X=0;X<ww;X++){
                int pos=x0+X;
                if(pos<0 || pos>=screen.w)continue;
                unsigned a;
                if(screen.q==512)a=opacity(g,(unsigned)X,sy);
                else{
                    unsigned xl=(unsigned)((4*X+1)*g->w/(ww*4));
                    unsigned xr=(unsigned)((4*X+3)*g->w/(ww*4));
                    a=(opacity(g,xl,lo)+opacity(g,xr,lo)+opacity(g,xl,hi)+opacity(g,xr,hi)+2)/4;
                }
                if(!a)continue;
                UINT32 *p=screen.buf+dest*screen.w+pos;
                *p=a==15?color:mix_color(*p,color,a+(a>>3));
            }
        }
    }
}
static void stamp(int x,int base,const char *s,UINT32 c){
    words(x,base,small,s,c,0,1);
}
static void stop_drawing(void){
    if(screen.buf){screen.st->BootServices->FreePool(screen.buf);screen.buf=NULL;}
    screen.gop=NULL;
}
static int flush_area(int x,int y,int w,int h){
    if(!screen.gop || !screen.buf)return 0;
    int l=px(x),t=px(y),r=px(x+w),b=px(y+h);
    if(l<0 || t<0 || l>=r || t>=b || r>screen.w || b>screen.h)return 0;
    EFI_STATUS s=screen.gop->Blt(screen.gop,(EFI_GRAPHICS_OUTPUT_BLT_PIXEL*)screen.buf,
       EfiBltBufferToVideo,l,t,screen.x+l,screen.y+t,r-l,b-t,screen.w*4);
    if(EFI_ERROR(s)){stop_drawing();return 0;}
    return 1;
}
static int acquire_display(void){
    EFI_GRAPHICS_OUTPUT_PROTOCOL *g=NULL;
    EFI_GUID guid=EFI_GRAPHICS_OUTPUT_PROTOCOL_GUID;
    EFI_BOOT_SERVICES *bs=screen.st->BootServices;
    if(!screen.st->ConsoleOutHandle ||
       EFI_ERROR(bs->HandleProtocol(screen.st->ConsoleOutHandle,&guid,(VOID**)&g)) || !g){
        g=NULL;
        if(EFI_ERROR(bs->LocateProtocol(&guid,NULL,(VOID**)&g)) || !g)return 0;
    }
    if(!g->Mode || !g->Mode->Info || !g->Blt || g->Mode->SizeOfInfo<sizeof(EFI_GRAPHICS_OUTPUT_MODE_INFORMATION))return 0;
    unsigned w=g->Mode->Info->HorizontalResolution,h=g->Mode->Info->VerticalResolution;
    if(w<720 || h<480 || w>8192 || h>8192)return 0;
    int qx=(int)(w*240u/WIDE),qy=(int)(h*238u/TALL);
    screen.q=qx<qy?qx:qy;
    if(screen.q>512)screen.q=512;
    if(screen.q<160)return 0;
    screen.w=px(WIDE);screen.h=px(TALL);
    screen.x=((int)w-screen.w)/2;screen.y=((int)h-screen.h)/2;
    VOID *mem=NULL;
    if(EFI_ERROR(bs->AllocatePool(EfiBootServicesData,(UINTN)screen.w*screen.h*4,&mem))||!mem)return 0;
    screen.buf=mem;screen.gop=g;
    EFI_GRAPHICS_OUTPUT_BLT_PIXEL under={0x16,0x0e,0x09,0};
    if(EFI_ERROR(g->Blt(g,&under,EfiBltVideoFill,0,0,0,0,w,h,0))){stop_drawing();return 0;}
    return 1;
}
static void pacing(UINTN delay){
    if(screen.speed && screen.st->BootServices->Stall && delay<=3500000)
        screen.st->BootServices->Stall(delay);
}
static unsigned display_speed(const UINT8 *data,UINTN count){
    /* Backwards-compatible comment. Never changes the requested profile. */
    const char *tag[]={"# Display=Instant","# Display=Standard","# Display=Extended"};
    for(UINTN i=0;i<count;i++){
        if(data[i]!='#'||(i && data[i-1]!='\n' && data[i-1]!='\r'))continue;
        for(unsigned k=0;k<3;k++){
            UINTN j=0;while(tag[k][j] && i+j<count && data[i+j]==(UINT8)tag[k][j])j++;
            if(!tag[k][j] && (i+j==count || data[i+j]=='\r'||data[i+j]=='\n'))return k;
        }
    }
    return 1;
}
static void layout(void){
    area(0,0,screen.w,screen.h,INK);
    /* Voltage mark and masthead. */
    stroke(15,22,32,55,7,CYAN);
    stroke(32,55,52,17,7,MINT);
    stroke(7,37,23,37,3,CYAN);
    stroke(41,37,60,37,3,MINT);
    words(78,47,heading,"G615UV",WHITE,0,-1);
    box(205,24,1,25,LINE);
    stamp(226,41,"BOOT PROFILE  /  V4",MUTE);
    words(984,41,small,"G615JPR    /    BIOS 321    /    INTEL CORE i9-14900HX",MUTE,2,0);
    box(12,72,976,1,LINE);
    words(16,113,heading,"Voltage offsets",WHITE,0,-1);
    words(642,109,small,"MILLIVOLTS",MUTE,2,1);
    stamp(24,151,"TARGET",MUTE);
    words(283,151,small,"REQUEST",MUTE,2,1);
    words(459,151,small,"CPU REPLY",MUTE,2,1);
    stamp(516,151,"STATUS",MUTE);
    box(16,163,631,1,LINE);
    box(680,98,1,483,LINE);
}
static int row_top(int i){return 166+i*29+(i>=8?7:0)+(i>=12?7:0);}
static void draw_row(unsigned i,int hilite){
    int y=row_top((int)i);
    const Setting *s=&run.s[i];
    char v[32];
    int matched=(i<screen.done);
    int bad=screen.failed!=0;
    int flagged=bad && screen.active==i && run.stage>=2 && run.stage<=4;
    UINT32 bg=hilite?(bad?0x2b211fu:s->verified?0x102f2cu:0x102939u):INK;
    box(14,y,635,29,bg);
    if(i==8||i==12)box(16,y-4,631,1,LINE);
    UINT32 kind=i<8?CYAN:i<12?0xb5a0ffu:GOLD;
    if(hilite)box(14,y,3,29,bad?GOLD:kind);
    box(27,y+11,6,6,kind);
    words(46,y+20,bodyfont,targetname[i],WHITE,0,0);
    if(screen.profile && screen.profile->mask==0x3fff)request_mv(v,i);else string_add(v,"--");
    words(283,y+20,digits,v,WHITE,2,0);
    if(matched && !bad)fmt_mv(v,s->actual);
    else if(bad && run.restored && s->read && (run.dirty||run.scope_asked))fmt_mv(v,s->before);
    else string_add(v,"--");
    words(459,y+20,digits,v,matched&&!bad?WHITE:MUTE,2,0);
    UINT32 color;const char *label;
    if(bad){
        color=GOLD;
        label=(run.dirty||run.scope_asked)&&!run.restored?"Uncertain":
              flagged?"Stopped":s->asked&&run.restored?"Restored":"Skipped";
    }else if(s->verified){color=MINT;label="Verified";}
    else if(matched){color=CYAN;label=s->asked?"Accepted":"Unchanged";}
    else {color=MUTE;label="Waiting";}
    if(!bad && s->verified){
        stroke(515,y+15,519,y+19,2,color);stroke(519,y+19,526,y+10,2,color);
    }else{
        disk(px(520),px(y+14),px(4),color);
        if(!bad && !matched)disk(px(520),px(y+14),px(3),bg);
    }
    words(538,y+20,bodyfont,label,color,0,0);
}
static void metric(int y,const char *label,unsigned count,unsigned total,UINT32 color){
    char val[32];char *p=num_add(val,count);p=string_add(p," / ");num_add(p,total);
    words(721,y,bodyfont,label,MUTE,0,0);
    words(974,y,digits,val,color,2,0);
}
static void status_panel(unsigned progress){
    box(699,84,299,509,INK);
    const int cx=848,cy=259;
    UINT32 accent=screen.failed?GOLD:progress==28?MINT:CYAN;
    const char *phase=screen.failed?"REVIEW":progress==28?"READY":
                     progress>=14?"VERIFYING":progress?"APPLYING":"PREPARING";
    words(cx,112,small,phase,accent,1,2);
    for(int n=0;n<56;n++){
        int dx=ticks[n][0],dy=ticks[n][1];
        int a=n%7==0?95:101,b=116;
        UINT32 col=(unsigned)n<progress*2?(screen.failed?GOLD:mix_color(CYAN,MINT,(unsigned)n*16/55)):LINE;
        segment(px(cx)+dx*px(a)/1024,px(cy)+dy*px(a)/1024,
                px(cx)+dx*px(b)/1024,px(cy)+dy*px(b)/1024,px(2),col);
    }
    char percent[16];
    if(screen.failed)string_add(percent,"--");else string_add(num_add(percent,progress*100/28),"%");
    words(cx,cy+11,hero,percent,WHITE,1,-2);
    words(cx,cy+40,small,screen.failed?"STOPPED":"PROGRESS",MUTE,1,1);
    if(screen.failed){
        words(cx,422,bodyfont,(run.dirty||run.scope_asked)?(run.restored?"Changes rolled back":"Rollback unconfirmed"):"No changes applied",GOLD,1,0);
    }else{
        words(cx,422,bodyfont,progress==28?"Profile verified":progress>=14?"Checking all threads":progress?"Reading CPU replies":"Checking hardware",WHITE,1,0);
    }
    box(720,449,254,1,LINE);
    metric(485,"Matched",screen.failed?0:screen.done,14,screen.failed?MUTE:CYAN);
    metric(526,"Verified",screen.failed?0:run.verified,14,screen.failed?MUTE:MINT);
    metric(567,"Logical CPUs",screen.failed?0:run.threads,32,screen.failed?MUTE:WHITE);
}
static void bottom(unsigned progress,int final){
    box(7,596,986,64,INK);
    box(13,603,974,4,LINE);
    for(unsigned i=0;i<28;i++){
        int l=13+(int)(974*i/28),r=13+(int)(974*(i+1)/28);
        box(l,603,r-l-2,4,i>=progress?LINE:screen.failed?GOLD:mix_color(CYAN,MINT,i*16/27));
        box(r-2,603,2,4,INK);
    }
    char txt[112];const char *s=NULL;
    if(screen.failed)s=run.failure?run.failure:"Profile skipped";
    else if(final)s=screen.log_ok?"All offsets verified  /  Boot log saved":"All offsets verified  /  Log unavailable";
    else if(!progress)s="Inspecting the CPU and voltage domains";
    else{
        char *p=string_add(txt,shortname[screen.active]);
        p=string_add(p,progress>14?"  /  Verified  ":"  /  Requested  ");
        p=request_mv(p,screen.active);
        p=string_add(p," mV    >    CPU returned  ");
        p=fmt_mv(p,run.s[screen.active].actual);
        string_add(p," mV");
        s=txt;
    }
    words(16,639,small,s,screen.failed?GOLD:WHITE,0,0);
    const char *right=!final?"WINDOWS LOADER READY":(screen.failed && (run.scope_asked||run.dirty) && !run.restored)?"RETURNING TO FIRMWARE":"STARTING WINDOWS";
    words(984,639,small,right,screen.failed?GOLD:MINT,2,1);
}
static void paint_all(int final){
    if(!screen.gop)return;
    layout();
    for(unsigned i=0;i<14;i++)draw_row(i,screen.failed && i==screen.active);
    unsigned p=screen.done+run.verified;
    status_panel(p);
    bottom(p,final);
    flush_area(0,0,WIDE,TALL);
}
#include "scene.h"
static void ui_start(EFI_SYSTEM_TABLE *st,EFI_FILE_PROTOCOL *root,const Profile *p,const UINT8 *data,UINTN count){
    screen.st=st;screen.profile=p;screen.active=14;
    screen.speed=display_speed(data,count);
    if(acquire_display()){
        if(scene_load(root,p)){
            if(scene_start()){display_label="Studio";return;}
            scene_revert();
        }
        if(screen.gop)paint_all(0);
    }
    if(!screen.gop){display_label="Console";console_text("G615UV 4  /  Preparing voltage profile\r\n");}
}
static void ui_target(unsigned i){
    screen.active=i;
}
static void ui_reply(unsigned i,int finalcheck){
    if(!finalcheck)screen.done=i+1;
    unsigned progress=screen.done+run.verified;
    if(movie.image){
        if(i<NVAL && run.s[i].actual==run.s[i].goal &&
           (!finalcheck || run.s[i].verified) && scene_step(progress))return;
        display_label="Fallback";
        scene_revert();
        if(screen.gop)paint_all(0);
    }
    if(screen.gop){
        if(progress>1){
            unsigned previous=i?i-1:13;
            draw_row(previous,0);
            flush_area(14,row_top((int)previous),635,29);
        }
        if(screen.gop){
            draw_row(i,1);
            status_panel(progress);bottom(progress,0);
            if(flush_area(14,row_top((int)i),635,29) && flush_area(699,84,299,509))flush_area(7,596,986,64);
        }
    }
    if(!screen.gop){
        char line[112];char *ptr=num_add(line,progress*100/28);
        ptr=string_add(ptr,"%  ");ptr=string_add(ptr,shortname[i]);ptr=string_add(ptr,"  ");
        ptr=request_mv(ptr,i);ptr=string_add(ptr," mV -> ");
        ptr=fmt_mv(ptr,run.s[i].actual);
        string_add(ptr,finalcheck?" mV  verified\r\n":run.s[i].asked?" mV  accepted\r\n":" mV  unchanged\r\n");
        console_text(line);
    }
    pacing(screen.speed==2?(finalcheck?30000u:70000u):(finalcheck?18000u:32000u));
}
static void ui_end(int saved,const char *state){
    screen.failed=run.failure!=NULL;
    screen.log_ok=saved;
    if(movie.image){
        if(!screen.failed && saved && run.verified==14 && run.threads==32 && scene_step(29)){
            scene_free();stop_drawing();return;
        }
        scene_revert();
    }
    if(screen.gop)paint_all(1);
    if(!screen.gop){
        console_text(state);console_text("\r\n");
        if(run.failure){console_text(run.failure);console_text("\r\n");}
        if(!saved)console_text("Boot log unavailable\r\n");
    }
    pacing(screen.speed==2?2600000u:screen.failed?1900000u:950000u);
    stop_drawing();
}
#endif

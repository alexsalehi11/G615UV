/* The final verified Studio frame may carry a bounded radial dissolve.
 * The optional artwork holds circle positions in 1/16 UI units, BGRA
 * ramps and one fixed-size intensity map. Coordinates and sizes are bounded
 * independently. No file access, CPU settings or boot policy lives here.
 */
#ifndef G615_TOTALITY_H
#define G615_TOTALITY_H
#define SOL_X 20480u
#define SOL_Y 12800u
#define SOL_SAMPLES 128u
#define SOL_RECORD (12u+SOL_SAMPLES*4u)
#define SOL_TEX 768u
#define SOL_LOOKUP 1024u
#define SOL_ART (SOL_LOOKUP+SOL_TEX*SOL_TEX)
#define SOL_MAX 120u
#define SOL_HEADER 16u

static int solar_index(const UINT8 *s,UINT32 n,UINT32 off){
    static const char magic[]="GUVSOL01";
    if(off>n || n-off<SOL_HEADER || !movie.frames)return 0;
    unsigned last=movie.frames-1;
    if(!last || movie.stop[last]!=29 || movie.stop[last-1]!=29 ||
       movie.blend[last]!=1 || movie.start[last]!=movie.end[last] || movie.back)return 0;
    const UINT8 *p=s+off;
    for(unsigned i=0;i<8;i++)if(p[i]!=(UINT8)magic[i])return 0;
    unsigned count=sc16(p+8),hold=sc16(p+10);
    if(count==0 || count>SOL_MAX || hold>movie.delay[last] || sc16(p+12)!=SOL_SAMPLES ||
       sc16(p+14)!=SOL_TEX || n-off!=SOL_HEADER+count*SOL_RECORD+SOL_ART)return 0;
    /* A tiny or zero-duration effect does not need a long pose list. */
    if(count>1 && count*3>movie.delay[last]-hold)return 0;
    unsigned px=0,py=0,prev=0;
    for(unsigned i=0;i<count;i++){
        const UINT8 *q=p+SOL_HEADER+i*SOL_RECORD;
        unsigned cx=sc16(q),cy=sc16(q+2),a=sc16(q+4),b=sc16(q+6);
        if(cx>SOL_X || cy>SOL_Y || a==0 || a>16000 || b<=a || b>19000 || a<prev)return 0;
        if(q[SOL_RECORD-3] || q[SOL_RECORD-2] || q[SOL_RECORD-1])return 0;
        if(i){
            unsigned dx=cx>px?cx-px:px-cx,dy=cy>py?cy-py:py-cy,dr=a-prev+3;
            if(dx*dx+dy*dy>dr*dr)return 0;
        }
        px=cx;py=cy;prev=a;
    }
    unsigned dx=px>SOL_X/2?px:SOL_X-px,dy=py>SOL_Y/2?py:SOL_Y-py;
    if(prev*prev<dx*dx+dy*dy)return 0;
    movie.solar=off;
    return 1;
}
static int solar_play(unsigned ms);
#endif

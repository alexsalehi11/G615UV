/* One fixed-size text record. An unrelated file at this path is never
 * replaced. A missing or read-only log does not hold up the boot. */
#ifndef G615_LOG_H
#define G615_LOG_H
static CHAR16 logpath[]=L"\\EFI\\G615UV\\uv-last.txt";
static const CHAR8 marker[]="G615UV 4 | ";
static const CHAR8 *display_label="Built-in";
static CHAR8 record[2048];
static UINTN used;
static void put(const char *text){
    while(*text && used<sizeof(record)-2)record[used++]=*text++;
}
static void decimal(UINT32 x){
    CHAR8 buf[12]; UINTN n=sizeof(buf);
    buf[--n]=0;
    do{buf[--n]=(CHAR8)('0'+x%10);x/=10;}while(x);
    put(buf+n);
}
static void hx(UINT32 word){
    CHAR8 h[9];
    for(unsigned i=0;i<8;i++)h[i]="0123456789ABCDEF"[(word>>(28-4*i))&15];
    h[8]=0;put(h);
}
static void milli(UINT32 raw){
    INT32 steps=(INT32)(raw>>21);
    if(steps&1024)steps-=2048;
    if(steps<0){put("-");steps=-steps;}
    UINT32 uv=(steps*1000000u+512u)/1024u;
    decimal(uv/1000);put(".");decimal((uv/100)%10);decimal((uv/10)%10);decimal(uv%10);
}
static void detail(Profile *profile){
    put("Boot display ");put(display_label);put("\r\n");
    put("Scope initial/current    ");hx(run.scope0);put(" ");hx(run.scope1);
    put("\r\nCapabilities IA/Ring/L2 ");
    for(unsigned i=0;i<3;i++){hx(run.caps[i]);put(" ");}
    put("\r\nMatched at verify stage ");decimal(run.verified);put("/14, ");
    decimal(run.threads);put("/32 logical CPUs\r\n");
    if(run.failure){
        put("Reason ");put(run.failure);put(" stage ");decimal(run.stage);
        put("\r\nLast CPU APIC ");decimal(run.err.apic);put(" domain ");decimal(run.err.domain);
        put(" cmd ");hx(run.err.cmd);put(" status ");hx(run.err.error);
        put(" data ");hx(run.err.reply);put(" MP ");hx((UINT32)run.mp_status);
        put("\r\n");
    }
    if(!profile || profile->mask!=0x3fff)return;
    put("Target  APIC  config(mV)  before     target     last seen  last mV*   result\r\n");
    for(unsigned i=0;i<NVAL;i++){
        Setting *x=&run.s[i];
        if(i<12){put(i<8?"P":"E");decimal(i<8?i:i-8);put("      ");}
        else put(i==12?"PCACHE  ":"ECACHE  ");
        if(x->read){decimal(cpus[x->cpu].apic);put(cpus[x->cpu].apic<10?"     ":"    ");}
        else put("--    ");
        UINT32 mag=profile->mv[i];
        if(mag)put("-");
        decimal(mag);put(mag>=100?"        ":mag>=10?"         ":mag?"          ":"           ");
        if(x->read){
            hx(x->before);put("   ");hx(x->goal);put("   ");hx(x->actual);put("   ");milli(x->actual);
            put(x->verified?"   match":x->asked?"   requested":"   snapshot");
        }else put("no sample");
        put("\r\n");
    }
    put("* CPU configuration readback before any rollback. Not a physical voltage measurement.\r\n");
}
static int write_log(EFI_FILE_PROTOCOL *root,const char *state,Profile *profile,EFI_STATUS status){
    if(!root)return 0;
    used=0;
    put(marker);put(state);put("\r\nEFI status ");hx((UINT32)(status>>32));hx((UINT32)status);put("\r\n");
    if(profile)detail(profile);
    if(used>=sizeof(record)-2)return 0;
    while(used<sizeof(record)-2)record[used++]=' ';
    record[used++]='\r';record[used++]='\n';
    EFI_FILE_PROTOCOL *f=NULL;
    UINT64 mode=EFI_FILE_MODE_READ|EFI_FILE_MODE_WRITE;
    EFI_STATUS s=root->Open(root,&f,logpath,mode,0);
    if(s==EFI_NOT_FOUND){
        s=root->Open(root,&f,logpath,mode|EFI_FILE_MODE_CREATE,0);
        if(EFI_ERROR(s)||!f)return 0;
    }else{
        if(EFI_ERROR(s)||!f)return 0;
        CHAR8 id[sizeof(marker)-1];UINTN n=sizeof(id);
        s=f->Read(f,&n,id);
        if(EFI_ERROR(s)||n!=sizeof(id))goto bad;
        /* Only migrate a receipt with the old or current project marker. */
        for(unsigned i=0;i<sizeof(id);i++)if(id[i]!=marker[i] && !(i==7 && (id[i]=='2'||id[i]=='3')))goto bad;
        if(EFI_ERROR(f->SetPosition(f,0)))goto bad;
    }
    UINTN n=sizeof(record);
    s=f->Write(f,&n,record);
    if(EFI_ERROR(s) || n!=sizeof(record) || EFI_ERROR(f->Flush(f)))goto bad;
    return !EFI_ERROR(f->Close(f));
bad:
    f->Close(f);
    return 0;
}
#endif

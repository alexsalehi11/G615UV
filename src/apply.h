/* Hardware profile transaction. All snapshot/commit/verify stages are run
 * by the BSP. AP work is dispatched serially by cpu.h.
 */
#ifndef G615_APPLY_H
#define G615_APPLY_H
#include "cpu.h"

typedef struct {
    UINT32 cpu,domain,before,goal,actual;
    unsigned asked,read,verified;
} Setting;
typedef struct {
    Setting s[NVAL];
    UINT32 caps[3],scope0,scope1,global0;
    unsigned stage,scope_asked,verified,threads,dirty,restored;
    const char *failure;
    Job err;
    UINTN mp_status;
} Run;
static Run run;
/* Synchronous progress callbacks run only on the boot processor. */
static void ui_target(unsigned i);
static void ui_reply(unsigned i,int finalcheck);
static UINT32 field(unsigned magnitude){
    /* Nearest 1/1024 V, negate in unsigned arithmetic. */
    UINT32 steps=(magnitude*1024u+500u)/1000u;
    return ((0u-steps)&2047u)<<21;
}
static int scope_read(UINT32 *v){
    return dispatch((unsigned)bsp,IA,SCOPE_READ,0,0,v);
}
static int still_scoped(void){
    return scope_read(&run.scope1) && run.scope1==(run.scope0|SCOPE_BIT);
}
static int vf_read(unsigned cpu,unsigned domain,UINT32 *v){
    return dispatch(cpu,domain,VF_READ,0,0,v);
}
static const char *prepare(const Profile *p){
    static const UINT32 domains[3]={IA,RING,EL2};
    run.stage=1;
    for(unsigned j=0;j<3;j++){
        if(!dispatch((unsigned)bsp,domains[j],CAPS,0,0,&run.caps[j]))return "Capabilities unavailable";
        if(!(run.caps[j]&CAN_OFFSET))return "Offset not supported by domain";
    }
    if(!scope_read(&run.scope0))return "Scope query failed";
    run.scope1=run.scope0;
    if(run.scope0!=4 && run.scope0!=12)return "Unknown VF scope word";
    if(!(run.scope0&SCOPE_BIT)){
        if(!vf_read((unsigned)bsp,IA,&run.global0) || (run.global0&OVERRIDE_BIT))
            return "Global VF read failed or override active";
        run.scope_asked=1;
        if(!dispatch((unsigned)bsp,IA,SCOPE_SET,run.scope0|SCOPE_BIT,run.scope0,&run.scope1) ||
           run.scope1!=(run.scope0|SCOPE_BIT))return "CPU declined per-core mode";
    }
    run.stage=2;
    for(unsigned i=0;i<NVAL;i++){
        ui_target(i);
        Setting *x=&run.s[i];
        x->cpu=i<12 ? by_apic[plan.entries[i].members[0]] : (unsigned)bsp;
        x->domain=i<12? IA : i==12 ? RING : EL2;
        if(!vf_read(x->cpu,x->domain,&x->before))return "Snapshot read failed";
        if(x->before&OVERRIDE_BIT)return "Voltage override active";
        x->read=1;
        x->actual=x->before;
        x->goal=(x->before&~OFFSET_MASK)|field(p->mv[i]);
    }
    return NULL;
}
static const char *commit(void){
    run.stage=3;
    for(unsigned i=0;i<NVAL;i++){
        ui_target(i);
        Setting *x=&run.s[i];
        if(x->goal==x->before){ui_reply(i,0);continue;}
        if(!still_scoped())return "VF scope changed";
        x->asked=1;
        run.dirty=1;
        if(!dispatch(x->cpu,x->domain,VF_WRITE,x->goal,x->before,&x->actual))
            return "Offset write or readback failed";
        if(x->actual!=x->goal)return "Immediate readback mismatch";
        ui_reply(i,0);
    }
    run.stage=4;
    ui_target(NVAL);
    if(!still_scoped())return "Final VF scope mismatch";
    for(unsigned i=0;i<NVAL;i++){
        ui_target(i);
        Setting *x=&run.s[i];
        unsigned count=i<12 ? plan.entries[i].count : 1;
        for(unsigned k=0;k<count;k++){
            unsigned cpu=i<12 ? by_apic[plan.entries[i].members[k]] : x->cpu;
            UINT32 word=0;
            if(!vf_read(cpu,x->domain,&word))return "Final VF read failed";
            x->actual=word;
            if(word!=x->goal)return "Final readback mismatch";
            if(i<12)run.threads++;
        }
        x->verified=1;
        run.verified++;
        ui_reply(i,1);
    }
    run.stage=5;
    return NULL;
}
/* Never write a core offset if scope could be global. Restore only the
 * previously observed offset, leaving unrelated fields untouched. */
static int rollback(void){
    UINT32 v=0;
    int ok=1;
    if(!run.dirty && !run.scope_asked)return 1;
    if(!scope_read(&run.scope1))return 0;
    if(run.dirty){
        if(run.scope1!=(run.scope0|SCOPE_BIT))return 0;
        for(unsigned n=NVAL;n>0;n--){
            Setting *x=&run.s[n-1];
            if(!x->asked)continue;
            if(!still_scoped() || !vf_read(x->cpu,x->domain,&v)){ok=0;continue;}
            if(v==x->before)continue;
            if(((v^x->before)&~OFFSET_MASK) ||
               !dispatch(x->cpu,x->domain,VF_WRITE,x->before,v,&v) || v!=x->before)ok=0;
        }
        for(unsigned i=0;i<NVAL;i++){
            Setting *x=&run.s[i];
            if(!vf_read(x->cpu,x->domain,&v) || v!=x->before)ok=0;
        }
    }
    if(run.scope_asked){
        if(!scope_read(&v))return 0;
        if(v!=run.scope0){
            if(v!=(run.scope0|SCOPE_BIT) ||
               !dispatch((unsigned)bsp,IA,SCOPE_SET,run.scope0,v,&run.scope1) ||
               run.scope1!=run.scope0)return 0;
        }else run.scope1=v;
        if(!vf_read((unsigned)bsp,IA,&v) || v!=run.global0)return 0;
    }else if(!still_scoped())return 0;
    return ok;
}
static void fail_run(const char *failure){
    run.failure=failure;
    run.err=last_job;
    run.mp_status=mp_error;
    run.restored=rollback();
}
static void apply_profile(EFI_SYSTEM_TABLE *st,Profile *p){
    const char *why=topology(st,p);
    if(!why)why=firmware_policy(st);
    if(!why)why=prepare(p);
    if(!why)why=commit();
    if(why)fail_run(why);
}
#endif

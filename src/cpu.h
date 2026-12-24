/* G615JPR.321 / i9-14900HX only. No runtime driver, EFI variable updates,
 * interrupt table changes, lock changes, or firmware modifications.
 * Intel OC mailbox requests are synchronous, on a single processor at a time.
 */
#ifndef G615_CPU_H
#define G615_CPU_H
#include <Pi/PiMultiPhase.h>
#include <Protocol/MpService.h>
#include <Protocol/Smbios.h>
#include "profile-map.h"

static EFI_GUID smbios_guid = EFI_SMBIOS_PROTOCOL_GUID;
static EFI_GUID mp_guid = EFI_MP_SERVICES_PROTOCOL_GUID;
#include "identity.h"

#define OFFSET_MASK 0xffe00000u
#define OVERRIDE_BIT (1u<<20)
#define CAN_OFFSET (1u<<10)
#define SCOPE_BIT 8u
#define NCPU 32u
#define NVAL 14u
#define RING 2u
#define EL2 5u
#define IA 0u
enum { TOPO=0, CAPS=1, VF_READ=0x10, VF_WRITE=0x11, SCOPE_READ=0x14, SCOPE_SET=0x15 };
enum { BAD_CPU=0x100, NO_REPLY, BUSY_BEFORE, BUSY_AFTER, UNSTABLE, LOCKED, BAD_OP, MP_ERROR, DIVERGED };
typedef struct {
    UINT32 apic,cmd,domain,send,reply,error;
    CHAR8 type;
} Job;
static EFI_MP_SERVICES_PROTOCOL *mp;
static UINTN bsp;
static CpuEntry cpus[NCPU];
static unsigned by_apic[96];
static Plan plan;
static UINTN mp_error;
static Job last_job;

static void cpuid(UINT32 leaf,UINT32 r[4]){
    __asm__ volatile("cpuid":"=a"(r[0]),"=b"(r[1]),"=c"(r[2]),"=d"(r[3]):"a"(leaf),"c"(0):"memory");
}
static int identify_cpu(Job *job){
    UINT32 r[4];
    cpuid(0,r);
    if(r[0]<0x1a || r[1]!=0x756e6547 || r[3]!=0x49656e69 || r[2]!=0x6c65746e)return 0;
    cpuid(1,r);
    if(r[0]!=0xb0671 || (r[1]>>24)!=job->apic || !(r[3]&32) || (r[2]>>31))return 0;
    cpuid(0x1a,r);
    job->type=(r[0]>>24)==0x40?'P':(r[0]>>24)==0x20?'E':'?';
    return job->type==(job->apic<64?'P':'E');
}
static UINT64 read_oc(void){
    UINT32 lo,hi;
    __asm__ volatile("rdmsr":"=a"(lo),"=d"(hi):"c"(0x150):"memory");
    return (UINT64)lo|((UINT64)hi<<32);
}
static int cpu_locked(void){
    UINT32 lo,hi;
    __asm__ volatile("rdmsr":"=a"(lo),"=d"(hi):"c"(0x194):"memory");
    return (lo&(1u<<20))!=0;
}
static int wait_ready(UINT64 *value){
    for(UINT32 n=0;n<40000;n++){
        UINT64 v=read_oc();
        if(!(v>>63)){ *value=v;return 1; }
        __asm__ volatile("pause");
    }
    return 0;
}
static UINT32 transfer(UINT32 cmd,UINT32 domain,UINT32 send,UINT32 *reply){
    UINT64 value=0;
    if(domain!=IA && domain!=RING && domain!=EL2)return BAD_OP;
    switch(cmd){
    case SCOPE_SET:
        if(domain!=IA || (send!=4 && send!=12))return BAD_OP;
        break;
    case SCOPE_READ:
        if(domain!=IA)return BAD_OP;
        /* fall through */
    case CAPS: case VF_READ:
        if(send)return BAD_OP;
        break;
    case VF_WRITE:
        if(send&OVERRIDE_BIT)return BAD_OP;
        break;
    default:
        return BAD_OP;
    }
    if(!wait_ready(&value))return BUSY_BEFORE;
    UINT32 hi=0x80000000u|(domain<<8)|cmd;
    __asm__ volatile("wrmsr"::"c"(0x150),"a"(send),"d"(hi):"memory");
    if(!wait_ready(&value))return BUSY_AFTER;
    /* Check the completed response a second time, as the firmware does.
     * Use a small bounded pause on the current processor, never a Boot
     * Services timer on an AP. */
    for(unsigned n=0;n<128;n++)__asm__ volatile("pause");
    if(read_oc()!=value)return UNSTABLE;
    *reply=(UINT32)value;
    return (UINT32)(value>>32)&255u;
}
/* Never call boot services here. Verify the scheduler selected the requested
 * CPU even after topology enumeration. Confirm the current word immediately
 * before a write, avoiding stale read/modify/write operations. */
typedef struct { Job job; UINT32 expect; } Work;
static void EFIAPI on_cpu(VOID *arg){
    Work *w=(Work*)arg;
    Job *j=&w->job;
    if(!identify_cpu(j)){ j->error=BAD_CPU;return; }
    if(j->cmd==TOPO){ j->error=0;return; }
    if(cpu_locked()){ j->error=LOCKED;return; }
    UINT32 current;
    if(j->cmd==VF_WRITE || j->cmd==SCOPE_SET){
        UINT32 query=j->cmd==VF_WRITE?VF_READ:SCOPE_READ;
        j->error=transfer(query,j->domain,0,&current);
        if(j->error)return;
        if(current!=w->expect){ j->reply=current;j->error=DIVERGED;return; }
        if((j->cmd==VF_WRITE && ((current^j->send)&~OFFSET_MASK)) ||
           (j->cmd==SCOPE_SET && (current^j->send)!=SCOPE_BIT)){
            j->error=BAD_OP;return;
        }
        j->error=transfer(j->cmd,j->domain,j->send,&j->reply);
        if(j->error)return;
        j->cmd=query;
        j->send=0;
    }
    j->error=transfer(j->cmd,j->domain,0,&j->reply);
    if(!j->error){
        j->error=transfer(j->cmd,j->domain,0,&current);
        if(!j->error && current!=j->reply)j->error=UNSTABLE;
    }
}
static int dispatch(unsigned cpu,UINT32 domain,UINT32 cmd,UINT32 send,UINT32 expect,UINT32 *answer){
    if(cpu>=NCPU)return 0;
    Work work={{cpus[cpu].apic,cmd,domain,send,0,NO_REPLY,0},expect};
    EFI_STATUS s=EFI_SUCCESS;
    if(cpu==bsp)on_cpu(&work);
    else s=mp->StartupThisAP(mp,on_cpu,cpu,NULL,100000,&work,NULL);
    if(EFI_ERROR(s)){work.job.error=MP_ERROR;mp_error=s;}
    last_job=work.job;
    if(answer)*answer=work.job.reply;
    return work.job.error==0;
}
static const char *topology(EFI_SYSTEM_TABLE *st,Profile *profile){
    EFI_BOOT_SERVICES *bs=st->BootServices;
    if(!identity(bs)||detected_bios!=321)return "Model or BIOS mismatch";
    if(EFI_ERROR(bs->LocateProtocol(&mp_guid,NULL,(VOID**)&mp)) || !mp ||
       !mp->GetNumberOfProcessors || !mp->WhoAmI || !mp->GetProcessorInfo || !mp->StartupThisAP)
        return "No MP protocol";
    UINTN total=0,enabled=0;
    if(EFI_ERROR(mp->GetNumberOfProcessors(mp,&total,&enabled)) || total!=NCPU || enabled!=NCPU ||
       EFI_ERROR(mp->WhoAmI(mp,&bsp)) || bsp>=NCPU)return "Processor count or BSP";
    for(unsigned i=0;i<NCPU;i++){
        EFI_PROCESSOR_INFORMATION info={0};
        if(EFI_ERROR(mp->GetProcessorInfo(mp,i,&info)) || info.ProcessorId>=96 ||
           !(info.StatusFlag&PROCESSOR_ENABLED_BIT) ||
           (!!(info.StatusFlag&PROCESSOR_AS_BSP_BIT))!=(i==bsp))return "MP topology";
        cpus[i].apic=(UINT32)info.ProcessorId;
        if(!dispatch(i,IA,TOPO,0,0,NULL))return "Processor identification";
        cpus[i].type=last_job.type;
        by_apic[cpus[i].apic]=i;
    }
    if(!make_plan(profile,cpus,NCPU,&plan))return "Unexpected core or cluster layout";
    return NULL;
}
static UINT8 setup_data[0x3c1];
static const char *firmware_policy(EFI_SYSTEM_TABLE *st){
    EFI_GUID cpu={0xb08f97ff,0xe6e8,0x4193,{0xa9,0x97,0x5e,0x9e,0x9b,0x0a,0xdb,0x32}};
    UINTN size=sizeof(setup_data);
    if(!st->RuntimeServices || !st->RuntimeServices->GetVariable ||
       EFI_ERROR(st->RuntimeServices->GetVariable(L"CpuSetup",&cpu,NULL,&size,setup_data)) ||
       size!=sizeof(setup_data))return "CpuSetup unavailable";
    if(setup_data[0x10e])return "OC lock configured";
    if(setup_data[0x381])return "Undervolt protection configured";
    if(setup_data[0x1dd] || setup_data[0x232] || setup_data[0x1e9] ||
       setup_data[0x27c] || setup_data[0x2af])
        return "Non-adaptive or VF-point policy";
    return NULL;
}
#endif

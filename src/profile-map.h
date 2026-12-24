#ifndef UV_PROFILE_MAP_H
#define UV_PROFILE_MAP_H
#include "config.h"
/* Logical profile identities only. These are NOT hardware mailbox selectors. */
typedef enum { P_GROUP, E_GROUP, P_CACHE, E_CACHE } TargetType;
typedef struct {unsigned apic; char type;} CpuEntry;
typedef struct {TargetType kind;unsigned index;int mv;unsigned members[4];unsigned count;} Target;
typedef struct {Target entries[14];} Plan;
static int make_plan(const Profile *profile,const CpuEntry *cpu,unsigned n,Plan *out){
 if(!out)return 0;
 *out=(Plan){0};
 if(!profile||profile->mask!=0x3fff||!cpu||n!=32)return 0;
 Plan tmp={0};unsigned char seen[96]={0};
 for(unsigned i=0;i<14;i++){
  if(profile->mv[i]>255)return 0;
  Target *x=&tmp.entries[i];
  x->kind=i<8?P_GROUP:i<12?E_GROUP:i==12?P_CACHE:E_CACHE;
  x->index=i<8?i:i<12?i-8:0;
  x->mv=-(int)profile->mv[i];
 }
 for(unsigned i=0;i<n;i++){
  unsigned a=cpu[i].apic;
  if(a>=96||seen[a])return 0;
  seen[a]=1;
  unsigned g=a/8,r=a%8;
  if(g<8?(cpu[i].type!='P'||r>1):(cpu[i].type!='E'||r%2))return 0;
  Target *x=&tmp.entries[g];
  if(x->count>=(g<8?2u:4u))return 0;
  x->members[g<8?r:r/2]=a;
  x->count++;
 }
 for(unsigned j=0;j<12;j++)if(tmp.entries[j].count!=(j<8?2u:4u))return 0;
 *out=tmp;return 1;
}
#endif

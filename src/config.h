/* ASCII or UTF-8 with optional BOM. Values are magnitudes only.
   Standalone validation; no register or variable access. */
#ifndef UV_CFG_H
#define UV_CFG_H
#define MAX_CFG 4096
typedef struct { unsigned int mv[14]; unsigned int mask; } Profile;
static int ws(unsigned char ch){return ch==' '||ch=='\t';}
static int slot(const unsigned char *s,unsigned n){
 if(n==2 && s[1]>='0' && s[1]<='7'){
  if(s[0]=='P')return s[1]-'0';
  if(s[0]=='E'&&s[1]<='3')return 8+s[1]-'0';
 }
 if(n==6 && (s[0]=='P'||s[0]=='E') && s[1]=='C' && s[2]=='A' && s[3]=='C' && s[4]=='H' && s[5]=='E')return s[0]=='P'?12:13;
 return -1;
}
static int parse_cfg(const unsigned char *s,unsigned n,Profile *out){
 Profile p={0};unsigned pos=0;
 if(!out)return 0;
 *out=p;
 if(!s||n==0||n>MAX_CFG)return 0;
 if(n>=3&&s[0]==239&&s[1]==187&&s[2]==191)pos=3;
 while(pos<n){
  unsigned i=pos;
  while(pos<n&&s[pos]!='\r'&&s[pos]!='\n'){
   if((s[pos]<32&&s[pos]!='\t')||s[pos]>126)return 0;
   ++pos;
  }
  unsigned end=pos;
  if(pos<n)++pos;
  while(i<end&&ws(s[i]))++i;
  if(i==end||s[i]=='#')continue;
  unsigned start=i;
  while(i<end&&!ws(s[i])&&s[i]!='=')++i;
  int k=slot(s+start,i-start);
  if(k<0||(p.mask&(1u<<k)))return 0;
  while(i<end&&ws(s[i]))++i;
  if(i==end||s[i++]!='=')return 0;
  while(i<end&&ws(s[i]))++i;
  unsigned value=0;start=i;
  while(i<end&&s[i]>='0'&&s[i]<='9'){
   value=value*10+(s[i++]-'0');
   if(value>255||i-start>3)return 0;
  }
  if(i==start)return 0;
  while(i<end&&ws(s[i]))++i;
  if(i!=end)return 0;
  p.mask|=1u<<k;p.mv[k]=value;
 }
 if(p.mask!=0x3fff)return 0;
 *out=p;return 1;
}
#endif

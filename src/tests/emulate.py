"""Runs the production PE bytes with a synthetic i9 and firmware. No host
registers, EFI variables, actual partitions or OS loader are used."""
import os, sys, hashlib, struct, random, uuid
from pathlib import Path
here=Path(__file__).resolve().parent
import pefile, unicorn as u
from unicorn.x86_const import *
BINARY=Path(sys.argv[1]) if len(sys.argv)>1 else here.parent.parent/'uv.efi'
data=BINARY.read_bytes()
digest=hashlib.sha256(data).hexdigest()
pe=pefile.PE(data=data)
assert pe.OPTIONAL_HEADER.Subsystem==10 and pe.FILE_HEADER.Machine==0x8664
assert not hasattr(pe,'DIRECTORY_ENTRY_IMPORT')
assert all((s.Characteristics & 0xa0000000)!=0xa0000000 for s in pe.sections)
assert not pe.FILE_HEADER.Characteristics&1
# Synthetic inputs for the emulator only. No recovery archive required.
keys = [f'P{i}' for i in range(8)] + [f'E{i}' for i in range(4)] + ['PCACHE', 'ECACHE']
cfg_expected = list(range(10,24))
cfg = ''.join(f'{k}={v}\r\n' for k,v in zip(keys,cfg_expected)).encode('ascii')
words = [((-((v*1024+500)//1000)) & 2047)<<21 for v in cfg_expected]
assert words==[(round(-v*1.024)&2047)<<21 for v in cfg_expected]
APIC=[x*8+k for x in range(8) for k in range(2)]+list(range(64,96,2))
cfg_path=r'\EFI\G615UV\uv.cfg'
log_path=r'\EFI\G615UV\uv-last.txt'
boot_path=r'\EFI\Microsoft\Boot\bootmgfw.efi'
error=1<<63
def pack(x):return struct.pack('<Q',x)
def wide(s):return (s+'\0').encode('utf-16le')
RA,RB,RC,RD,R8,R9,SP,IP=(UC_X86_REG_RAX,UC_X86_REG_RBX,UC_X86_REG_RCX,UC_X86_REG_RDX,UC_X86_REG_R8,UC_X86_REG_R9,UC_X86_REG_RSP,UC_X86_REG_RIP)
def emulate(case='ok',config=cfg,scope=12,shuffle=0,change=0,desired=None,graphics=None,oldlog=False,breakblt=0,usepassive=False,theme=None,theme_ok=False,deny=0,duration=None,capture=None,blt_us=0,zero_clock=False,observe=None,present_observer=None,usb=None,padded=False):
    import zlib
    if desired is None: desired=words
    base=0x13800000+shuffle*0x10000
    c=u.Uc(u.UC_ARCH_X86,u.UC_MODE_64)
    pe_copy=pefile.PE(data=data)
    if hasattr(pe_copy,'DIRECTORY_ENTRY_BASERELOC'):pe_copy.relocate_image(base)
    size=pe.OPTIONAL_HEADER.SizeOfImage
    c.mem_map(base,size);c.mem_write(base,pe_copy.get_memory_mapped_image())
    c.mem_protect(base,size,u.UC_PROT_READ)
    for s in pe.sections:
        flags=u.UC_PROT_READ|(u.UC_PROT_EXEC if s.Characteristics&0x20000000 else 0)|(u.UC_PROT_WRITE if s.Characteristics&0x80000000 else 0)
        c.mem_protect(base+s.VirtualAddress,(s.Misc_VirtualSize+4095)&~4095,flags)
    c.mem_map(0x10000,0x22000,u.UC_PROT_READ|u.UC_PROT_WRITE)
    c.mem_map(0x40000,0x10000,u.UC_PROT_READ|u.UC_PROT_WRITE)
    c.mem_map(0x60000,0x10000,u.UC_PROT_READ|u.UC_PROT_WRITE)
    c.mem_map(0x80000,4096); c.mem_write(0x80000,b'\xc3'*4096);c.mem_protect(0x80000,4096,5)
    def put(p,x):c.mem_write(p,pack(x))
    def get(p):return struct.unpack('<Q',c.mem_read(p,8))[0]
    def uni(p):return bytes(c.mem_read(p,180)).decode('utf-16le','ignore').split('\0')[0]
    def guid(p):return str(uuid.UUID(bytes_le=bytes(c.mem_read(p,16))))
    st,bs,con,li,fs,root,file,dev,path,rt,mp,smb,log,record,mem,child=[0x10000+i*0x800 for i in range(16)]
    put(st+96,bs);put(st+88,rt);put(st+64,con);put(li+24,dev)
    handlers={}
    def bind(p,f):
        addr=0x80000+len(handlers)*8
        put(p,addr);handlers[addr]=f
    ring=['PCACHE','ECACHE']
    order=APIC.copy()
    if shuffle:random.Random(shuffle).shuffle(order)
    bsp=order.index(0)
    cur=bsp; apstate=None
    if case=='dup':order[-1]=order[-2]
    before=[(0x50+i)|((0x120+i)<<8) for i in range(14)]
    if case=='old':before=[v|0xf3400000 for v in before]
    if case=='already':before=[v|desired[i] for i,v in enumerate(before)]
    if case=='override':before[10]|=0x100000
    expected=[(v&0x1fffff)|desired[i] for i,v in enumerate(before)]
    values=before.copy()
    mode=scope;reply=0;busy=0;fault=False
    writes=[];events=[];msgs=[];logdata=[];requests=[];booted=None;warnings=[]
    ptr=0;logptr=0
    open_files=set()
    logbuf=(b'NOT OUR OWN DATA'*128 if case=='otherlog' else b'')
    if oldlog:logbuf=(b'G615UV 3 | ' if oldlog==3 else b'G615UV 2 | ').ljust(2048,b' ')
    skin=0x21000; readpix=0
    addrs={};serial=[0];studio_draws=[]
    gop=0x20000;gmode=0x20500;infoG=0x20800;pixels=0x200000
    presents=[];stalls=[];memtrack=set();shots=[]
    if graphics:
        gw,gh=graphics
        put(gop+24,gmode);put(gmode+8,infoG);put(gmode+16,36)
        c.mem_write(infoG,struct.pack('<IIII',0,gw,gh,1))
        c.mem_map(pixels,0xb00000,u.UC_PROT_READ|u.UC_PROT_WRITE)
    def present(g,buf,op,sx,rsp):
        assert g==gop and cur==bsp and graphics
        sy,dx,dy,width,height,delta=[get(rsp+i) for i in range(40,88,8)]
        assert 0 <= dx <= gw-width and 0 <= dy <= gh-height and width>0 and height>0
        if op==0:
            assert width==gw and height==gh
        else:
            assert op==2 and buf in memtrack and delta%4==0 and (sx+width)*4<=delta
            assert (sy+height)*delta<=addrs[buf]
            if buf==pixels and width==delta//4 and sx==0 and sy==0:shots.append((width,height,bytes(c.mem_read(pixels,width*height*4))))
            if buf!=pixels:
                assert theme_ok and buf in addrs and (width+sx)*4<=delta
                studio_draws.append((len(writes),width,height))
        if present_observer is not None:
            present_observer(c,buf,op,sx,sy,dx,dy,width,height,delta)
        presents.append((op,width,height))
        if len(presents)==breakblt:return error+7
        return 0
    def delay(us,*_):
        assert cur==bsp and 0<us<=3000000
        if os.environ.get('G615UV_TEST_FRAMES') and graphics and case=='ok' and not breakblt and pixels in memtrack and shots and len(stalls) in (3,9,17,23):
            w,h,_=shots[0]
            (here/('gop-%02d-%dx%d.bgra'%(len(stalls)+1,w,h))).write_bytes(bytes(c.mem_read(pixels,w*h*4)))
        if observe and studio_draws and theme_ok and not breakblt:
            observe(c,max(addrs),us,len(studio_draws))
        stalls.append(us);return 0
    def crc(p,n,d,*_):
        assert n<=56*1024*1024 and p-16 in memtrack and addrs[p-16]==n+16
        c.mem_write(d,struct.pack('<I',zlib.crc32(c.mem_read(p,n))))
        return 0
    bind(gop+16,present);bind(bs+248,delay);bind(bs+344,crc)
    allocation=[0]
    def handle(h,g,p,*_):
        key=guid(g)
        if h==1:
            assert key=='5b1b31a1-9562-11d2-8e3f-00a0c969723b'
            if case=='noli':return error+14
            put(p,li)
        else:
            if h in (101,102):
                if key=='09576e91-6d3f-11d2-8e39-00a0c969723b':put(p,path+256)
                else:
                    assert key=='8cf2f62c-bc9b-4821-808d-ec9ec421a1a0'
                    put(p,path+512)
                return
            assert h==dev
            if key=='964e5b22-6459-11d2-8e39-00a0c969723b':put(p,fs)
            elif key=='09576e91-6d3f-11d2-8e39-00a0c969723b':put(p,path)
            else:raise AssertionError(key)
    def locate(g,r,p,*_):
        key=guid(g)
        if key=='9042a9de-23dc-4a38-96fb-7aded080516a':
            if not graphics:return error+14
            put(p,gop);return 0
        if key=='03583ff6-cb36-4940-947e-b9b39f4afaf7':v=smb
        elif key=='3fdda605-a76e-4f46-ad29-12f4531b3d08':v=mp
        else:raise AssertionError(key)
        if case=='nomp' and v==mp:return error+14
        put(p,v)
    def variable(name,g,attr,n,rsp):
        assert uni(name)=='CpuSetup' and guid(g)=='b08f97ff-e6e8-4193-a997-5e9e9b0adb32' and get(n)==0x3c1
        if case=='nocfgvar':return error+14
        v=bytearray(0x3c1)
        if case=='uvp':v[0x381]=1
        if case=='oclock':v[0x10e]=1
        if case=='point':v[0x232]=1
        c.mem_write(get(rsp+40),bytes(v))
    def smbios(h,handler,t,p,rsp):
        typ=c.mem_read(t,1)[0]
        assert typ in (0,1)
        name=b'G615JPR.321' if not typ else b'ROG Strix G16 G615JPR_G615JPR'
        if padded:name=b' '+name.lower()+b'\t'
        if case=='badbios' and not typ:name=b'G615JPR.320'
        if case=='badmodel' and typ:name=b'Other Model'
        c.mem_write(record,bytes([typ,6,0,0,0,1])+name+b'\0\0');put(p,record)
    def f_open(h,p,name,mode,rsp):
        nonlocal ptr,logptr
        assert h==root and get(rsp+40)==0
        if uni(name)==r'\EFI\G615UV\uv.skin':
            assert mode==1 and not requests
            if theme is None:return error+14
            v=skin
        elif uni(name)==cfg_path:
            assert mode==1
            if case=='nocfg':return error+14
            v=file;ptr=0
        else:
            assert uni(name)==log_path and mode in (3,3|error)
            if case=='nolog':return error+8
            if not logbuf and mode==3:return error+14
            v=log;logptr=0
        assert v not in open_files
        open_files.add(v);put(p,v)
    def read(h,p,b,*_):
        nonlocal ptr,logptr,readpix
        assert h in open_files
        if h==skin:
            n=min(len(theme)-readpix,get(p),360103)
            v=theme[readpix:readpix+n];readpix+=n
        elif h==file:
            if case=='readbad':return error+7
            n=min(len(config)-ptr,get(p),17)
            v=config[ptr:ptr+n];ptr+=n
        else:
            assert h==log
            n=min(len(logbuf)-logptr,get(p));v=logbuf[logptr:logptr+n];logptr+=n
        put(p,n)
        if n:c.mem_write(b,v)
    def seek(h,x,*_):
        nonlocal logptr
        assert h==log and not x;logptr=x
    def write(h,p,b,*_):
        nonlocal logbuf,logptr
        assert h==log and h in open_files and logptr==0 and get(p)==2048 and case!='otherlog'
        logbuf=bytes(c.mem_read(b,get(p)));logptr=len(logbuf)
        assert logbuf.startswith(b'G615UV 4 | ')
        logdata.append(logbuf.decode('ascii').strip())
    def close(h,*_):
        assert h in open_files
        open_files.remove(h)
    def volume(h,p,*_):
        assert h==fs and root not in open_files
        open_files.add(root);put(p,root)
    rawpath=b'\x01\x01\x06\x00\x02\x03'+b'\x04\x01\x2a\x00'+bytes(range(38))
    end=b'\x7f\xff\x04\x00'
    c.mem_write(path,rawpath+end if case!='badpath' else b'\x01\x01\x00\x00')
    if usb:
        c.mem_write(path,b'\x03\x05\x06\x00\x01\x00'+rawpath+end)
        rawpath=b'\x03\x17\x10\x00'+bytes(12)+rawpath
        c.mem_write(path+256,rawpath+end)
        c.mem_write(path+512,struct.pack('<IIB',4096,2,int(usb!='data')))
        def volumes(kind,g,search,count,rsp):
            assert kind==2 and not search and guid(g)=='964e5b22-6459-11d2-8e39-00a0c969723b'
            put(count,{'missing':1,'duplicate':3}.get(usb,2))
            put(get(rsp+40),path+640)
            c.mem_write(path+640,pack(dev)+pack(101)+pack(102))
        bind(bs+312,volumes)
    def alloc(t,n,p,*_):
        if graphics and (n>65536 or pixels in memtrack):
            serial[0]+=1
            assert t==4 and n<=56*1024*1024
            if usepassive or serial[0]==deny:return error+9
            if serial[0]==1:
                assert n<=0xb00000 and pixels not in memtrack
                addr=pixels;allocation[0]=n
            else:
                assert serial[0]<=4
                addr=0x24000000+serial[0]*0x4000000
                c.mem_map(addr,(n+4095)&~4095,u.UC_PROT_READ | u.UC_PROT_WRITE)
            addrs[addr]=n;memtrack.add(addr);put(p,addr);return 0
        assert t==4 and n==len(rawpath)+8+len(wide(boot_path))
        if case=='nomem':return error+9
        put(p,mem)
    def load(policy,h,p,src,rsp):
        assert h==1 and p==mem and not src and not policy and get(rsp+40)==0 and not requests
        expectedpath=rawpath+b'\x04\x04'+struct.pack('<H',4+len(wide(boot_path)))+wide(boot_path)+end
        assert bytes(c.mem_read(p,len(expectedpath)))==expectedpath
        events.append('load')
        if case=='nomgr':return error+14
        put(get(rsp+48),child)
        if case=='rejected':return error+26
    def start(h,n,b,*_):
        nonlocal booted
        assert h==child and not n and not b and not open_files and not apstate
        events.append('start');booted=(values.copy(),mode)
        if case=='returns':return error+1
        c.emu_stop()
    def unload(h,*_):
        assert h==child;events.append('unload')
    def count(h,n,e,*_):
        put(n,32); put(e,31 if case=='short' else 32)
    def info(h,i,p,*_):
        put(p,order[i]);put(p+8,7 if i==bsp else 6)
    def ap(h,f,i,event,rsp):
        nonlocal cur,apstate
        assert h==mp and cur==bsp and i!=bsp and event==0 and 0<get(rsp+40)<=100000 and not apstate
        assert base+4096<=f<base+size and get(rsp+56)==0
        if case=='aptimeout' and i==1:return error+18
        if case=='apcommitfail' and len(writes)==3 and not fault_flags[0]:
            fault_flags[0]=True;return error+18
        apstate=c.context_save()
        cur=i;put(0x6ff08,0x80f00)
        c.reg_write(SP,0x6ff08);c.reg_write(RC,get(rsp+48));c.reg_write(IP,f)
    fault_flags=[False]
    bind(con+8,lambda a,b,*_:msgs.append(uni(b)))
    bind(bs+152,handle);bind(bs+320,locate);bind(bs+352,lambda a,b,n,*_:c.mem_write(a,bytes(c.mem_read(b,n))))
    def free(ptr,*_):
        if ptr in memtrack:
            if ptr!=pixels:
                if capture and ptr==max(addrs) and studio_draws and not breakblt:
                    # Totality keeps an immutable copy in the second half of
                    # this allocation. Only the first surface is scanout.
                    _,canvas_w,canvas_h=studio_draws[0]
                    visible=canvas_w*canvas_h*4
                    assert addrs[ptr] in (visible,2*visible)
                    Path(capture).write_bytes(bytes(c.mem_read(ptr,visible)))
                c.mem_unmap(ptr,(addrs[ptr]+4095)&~4095)
            memtrack.remove(ptr)
        else:assert ptr==mem or (usb and ptr==path+640)
    bind(bs+64,alloc);bind(bs+72,free);bind(bs+200,load);bind(bs+208,start);bind(bs+224,unload)
    bind(fs+8,volume);bind(root+8,f_open);bind(skin+32,read);bind(skin+16,close)
    for h in (root,file,log):bind(h+16,close)
    bind(file+32,read);bind(log+32,read);bind(log+56,seek);bind(log+40,write);bind(log+80,lambda *_:0)
    bind(mp,count);bind(mp+8,info);bind(mp+24,ap);bind(mp+48,lambda h,p,*_:put(p,bsp))
    bind(rt+72,variable);bind(smb+24,smbios)
    def hook(c,addr,size,user):
        nonlocal cur,apstate
        if addr==0x80f00:
            assert apstate and cur!=bsp
            c.context_restore(apstate);apstate=None;cur=bsp
            c.reg_write(RA,0); ret=c.reg_read(SP);c.reg_write(IP,get(ret));c.reg_write(SP,ret+8);return
        assert cur==bsp and addr in handlers
        args=[c.reg_read(r) for r in (RC,RD,R8,R9,SP)]
        val=handlers[addr](*args)
        if not apstate:c.reg_write(RA,val or 0)
    c.hook_add(u.UC_HOOK_CODE,hook,begin=0x80000,end=0x80fff)
    def cpu_hook(c,addr,size,what):
        nonlocal reply,mode,busy,fault
        a=order[cur];i=a//8
        if what=='rdtsc':
            # Only simulated elapsed time. Never read the computer's counter.
            now=0 if zero_clock else 100000+2400*(sum(stalls)+blt_us*len(studio_draws))
            c.reg_write(RA,now&0xffffffff);c.reg_write(RD,now>>32)
        elif what=='cpuid':
            leaf=c.reg_read(RA)&0xffffffff
            if leaf==0:answer=(0x20,0x756e6547,0x6c65746e,0x49656e69)
            elif leaf==1:
                answer=(0xb0671 if case!='othercpu' else 0x906e9,a<<24,0x80000000 if case=='vm' else 0,0xbfebfbff)
            elif leaf==0x1a:answer=((0x40 if a<64 else 0x20)<<24,0,0,0)
            else:raise AssertionError(hex(leaf))
            for r,x in zip((RA,RB,RC,RD),answer):c.reg_write(r,x)
        elif what=='rdmsr':
            msr=c.reg_read(RC)&0xffffffff
            assert msr in (0x150,0x194)
            if msr==0x194: v=0x100000 if case=='flexlock' else 0
            elif case=='stuck':v=error
            elif busy:busy-=1;v=error
            else:v=reply
            c.reg_write(RA,v&0xffffffff);c.reg_write(RD,v>>32)
        else:
            assert what=='wrmsr' and (c.reg_read(RC)&0xffffffff)==0x150
            assert (events==['load'] or (case=='returns' and events==['load','start'])) and not busy
            high=c.reg_read(RD)&0xffffffff; value=c.reg_read(RA)&0xffffffff
            assert high&0xffff0000==0x80000000
            cmd=high&255;domain=(high>>8)&255
            assert cmd in (1,16,17,20,21) and domain in (0,2,5)
            assert cmd in (17,21) or value==0
            requests.append((cmd,domain,a,value))
            if domain:assert cur==bsp
            idx=i if domain==0 else (12 if domain==2 else 13)
            if cmd==1:
                reply=0x755 if not (case=='nocap' and domain==5) else 0x355
                if case=='caperror':reply=0x300000000
            elif cmd==20:
                assert domain==0 and cur==bsp
                reply=mode
            elif cmd==21:
                assert domain==0 and cur==bsp and value==mode^8
                if case=='modefail':reply=3<<32
                elif case=='modesilent':reply=0
                else:mode=value;reply=0
            elif cmd==16:
                reply=values[idx]
                if case=='inconsistent' and len(requests)%2==0:reply^=1<<21
                if case=='sibling' and a==33:reply^=1<<21
            elif cmd==17:
                assert mode==12 and (domain or a%8==0)
                assert (value&0x1fffff)==(before[idx]&0x1fffff)
                assert value in (expected[idx],before[idx]), (idx,hex(value),hex(expected[idx]))
                writes.append((idx,value))
                reply=0
                if case in ('reject','silent','clipped','lateerror','rollbackfail') and idx==change and not fault:
                    fault=True
                    if case in ('reject','rollbackfail'):reply=4<<32
                    if case=='clipped':values[idx]=value^(1<<21)
                    if case=='lateerror':values[idx]=value;reply=4<<32
                elif case=='rollbackfail' and fault and idx==0:reply=4<<32
                else: values[idx]=value
            busy=1 if case=='slow' else 0
            if case=='timeout' and len(requests)==1:busy=40000
        c.reg_write(IP,addr+2)
    # Intercept only known instruction offsets. Do not run host CPU operations.
    count_ops=0
    for s in pe.sections:
        if not s.Characteristics&0x20000000:continue
        for op,what in [(b'\x0f\x31','rdtsc'),(b'\x0f\xa2','cpuid'),(b'\x0f\x32','rdmsr'),(b'\x0f\x30','wrmsr')]:
            off=0
            while (k:=s.get_data().find(op,off))>=0:
                where=base+s.VirtualAddress+k;off=k+2;count_ops+=1
                c.hook_add(u.UC_HOOK_CODE,cpu_hook,what,begin=where,end=where)
    assert count_ops>=5
    put(0x4ff08,0x80ff0);c.reg_write(SP,0x4ff08);c.reg_write(RC,1);c.reg_write(RD,st)
    try:c.emu_start(base+pe.OPTIONAL_HEADER.AddressOfEntryPoint,0x80ff0,count=0 if graphics else 5000000,timeout=120000000 if graphics else 0)
    except Exception:
        print('Failed',case,hex(c.reg_read(IP)),hex(c.reg_read(SP)),events,msgs,requests[-5:]);raise
    assert not open_files and apstate is None
    if not booted:assert c.reg_read(IP)==0x80ff0,(case,hex(c.reg_read(IP)),events,requests[-3:])
    if case in ('ok','already','old','otherlog','nolog','slow','returns'):
        assert booted==(expected,12),(case,msgs,logdata[-1:] if logdata else None,events,writes)
        assert len([r for r in requests if r[0]==17 and r[3]!=before[r[2]//8] and r[1]==0])==(0 if case=='already' else sum(x!=y for x,y in zip(expected[:12],before[:12])))
        assert {a for cmd,d,a,v in requests if cmd==16 and d==0}==set(APIC)
        if case=='returns':
            assert values==before and mode==scope and 'Windows returned' in logdata[-1]
        if case not in ('otherlog','nolog'):
            assert 'Verified 14/14' in logdata[1] and '32/32' in logdata[1] and logdata[1].count('   match')==14
        else:assert not logdata
    elif case in ('noli','nomgr','rejected','badpath','nomem'):
        assert not booted and not requests and not writes
        if case=='rejected':assert events==['load','unload']
        if usb in ('missing','duplicate','data'):assert not events
    elif case=='rollbackfail':
        assert events==['load','unload'] and not booted and 'Rollback unconfirmed' in logdata[-1]
    else:
        assert booted==(before,scope),(case,events,booted,logdata[-1:])
        assert not any('Verified 14/14' in text for text in logdata)
        if case in ('reject','silent','clipped','lateerror','apcommitfail','sibling'):
            assert 'prior settings restored' in logdata[-1],(case,logdata)
        else:assert not writes
        if case in ('oclock','uvp','flexlock','point','badbios','badmodel','short','dup','vm','othercpu','malformed','nocfg','readbad','nomp','aptimeout','nocfgvar'):assert not requests
    assert not memtrack
    if case=='ok':
        expected_delay=0 if b'# Display=Instant' in config else (4000000 if b'# Display=Extended' in config else 1650000)
        if duration!=None:expected_delay=duration
        if not (theme_ok and breakblt):
            render_us=(len(studio_draws)-1)*blt_us if theme_ok and not zero_clock else 0
            assert sum(stalls)+render_us==expected_delay,(sum(stalls),render_us,expected_delay)
        if theme_ok:
            assert studio_draws and (breakblt or 'Boot display Studio' in logdata[-1])
            if not breakblt:assert len(studio_draws)>20
        elif not graphics or usepassive or breakblt or graphics[0]<720 or graphics[1]<480:
            assert any('14/14' in line for line in msgs)
            if not breakblt: assert sum('mV  verified' in line for line in msgs)==14
        else:
            assert len(presents)>100 and len(shots)>=2
    if shots:
        w,h,raw=shots[-1]
        print('GOP',case,graphics,'frame',w,h,'presents',len(presents),'delay',sum(stalls))
        if os.environ.get('G615UV_TEST_FRAMES') and not breakblt:
            (here/('gop-%s-%dx%d.bgra'%(case,w,h))).write_bytes(raw)
    return logdata
if __name__=='__main__':
    print('PE SHA256',digest)
    print(emulate()[1])
    print('first test passed')

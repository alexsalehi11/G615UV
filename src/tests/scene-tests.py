"""G615UV Studio 5.2 graphic playback tests, with only simulated hardware."""
from emulate import *
import re,struct,zlib,tempfile
pp=here.parent.parent
def setup(profile,skin):
    vals={k:int(v) for k,v in re.findall(r'(?m)^(P[0-7]|E[0-3]|PCACHE|ECACHE)=(\d+)',profile.decode('utf-8-sig'))}
    order=['P'+str(i) for i in range(8)]+['E'+str(i) for i in range(4)]+['PCACHE','ECACHE']
    target=[((-((vals[k]*1024+500)//1000))&2047)<<21 for k in order]
    return dict(config=profile,desired=target,theme=skin,oldlog=3)
def plain(blob):
    if blob[:8]==b'GUVSCN01':return blob
    assert blob[:8]==b'GUVPK001' and len(blob)-68==struct.unpack_from('<I',blob,64)[0]
    dest=bytearray(b'GUVSCN01'+blob[8:64])
    end=struct.unpack_from('<I',blob,8)[0]
    assert len(blob)<=32*1024*1024 and end<=56*1024*1024
    i=68
    while i<len(blob):
        k=blob[i];i+=1
        if k<128:dest.extend(blob[i:i+1+k]);i+=1+k
        else:
            d=struct.unpack_from('<H',blob,i)[0];i+=2;n=k-124
            assert 0<d<=len(dest)-64
            data=dest[-d:][:n] if d<n else dest[len(dest)-d:len(dest)-d+n]
            dest.extend((data*((n+len(data)-1)//len(data)))[:n])
        assert len(dest)<=end
    assert i==len(blob) and len(dest)==end and zlib.crc32(dest[16:])==struct.unpack_from('<I',dest,12)[0]
    return bytes(dest)
def test(profile,skin,alt=None,alternate_duration=2150,ref=None):
    settings=setup(profile,skin)
    count=0
    def one(accepted=False,**more):
        nonlocal count
        args={**settings,'graphics':(1024,768),'theme_ok':accepted,**more}
        logs=emulate(**args)
        if not accepted and args.get('case','ok')=='ok':
            assert 'Boot display Studio' not in logs[-1], str(more.keys())
        count+=1
        return logs
    raw=plain(skin)
    w,h=struct.unpack_from('<HH',raw,16)
    print('PE hash',digest,flush=True)
    print('Theme',hashlib.sha256(skin).hexdigest(),'resolution',w,h,'frames',skin[20]+256*skin[23],flush=True)
    with tempfile.TemporaryDirectory() as temp:
        shot=Path(temp)/'final.bgra'
        one(True,graphics=(w,h),scope=4,shuffle=55,capture=shot)
        canvas=bytearray(raw[64:64+3*w*h]);at=64+len(canvas)
        for seq in range(1,raw[20]+256*raw[23]):
            step,blend,ms,size=struct.unpack_from('<BBHI',raw,at);at+=8
            finish=at+size
            while at<finish:
                pos,n=struct.unpack_from('<IH',raw,at);at+=6
                assert pos+n<=w*h and at+3*n<=finish
                canvas[3*pos:3*(pos+n)]=raw[at:at+3*n];at+=3*n
            assert at==finish
        im=shot.read_bytes()
        assert len(im)==w*h*4
        if raw[27]==1:
            # The last row-span picture is the uncovered sun. A bounded
            # expansion then brings every single pixel to zero.
            assert raw[at:at+8]==b'GUVSOL01'
            poses,hold,ramp,field=struct.unpack_from('<HHHH',raw,at+8)
            assert 1<=poses<=120 and hold<=ms and ramp==128 and field==768
            records=at+16
            stride=12+4*ramp
            assert len(raw)==records+poses*stride+1024+field*field
            x,y,inner,outer=struct.unpack_from('<HHHH',raw,records+(poses-1)*stride)
            assert max(x,20480-x)**2+max(y,12800-y)**2<=inner*inner
            assert not any(im) and any(canvas)
            print('PASS totality, final surface is entirely black, expansion poses',poses,flush=True)
        else:
            assert at==len(raw)
            assert all(canvas[j::3]==im[j::4] for j in range(3))
            print('PASS independent theme decode versus EFI framebuffer, exact RGB match',flush=True)
        if ref:
            expected=Path(ref).read_bytes()
            assert len(im)==len(expected)==w*h*4
            diff=[i for i in range(0,len(im),4) if expected[i:i+3]!=im[i:i+3]]
            assert len(diff)<w*h/10000 and all(abs(expected[i+j]-im[i+j])<=10 for i in diff for j in range(3))
            print('PASS second WPF render vs EFI:',len(diff),'antialiasing differences in',w*h,'pixels',flush=True)
    if int.from_bytes(skin[44:48],'little')>=10 and skin[21]==3:
        one(True,graphics=(w,h),blt_us=30)
        one(True,graphics=(w,h),blt_us=30,zero_clock=True)
        print('PASS renderer accounts for measured GOP costs and handles an unavailable clock',flush=True)
    one(True,graphics=(2560,1600))
    one(True,graphics=(1366,768),scope=4)
    one(True,graphics=(800,600))
    one(True,case='already')
    one(True,case='old')
    one(True,case='reject',change=6)
    one(True,case='rollbackfail',change=11)
    one(True,case='sibling')
    one(True,case='nolog')
    one(True,case='badmodel')
    one(True,case='returns')
    one(True,case='uvp')
    one(True,breakblt=10)
    print('PASS positive results, no-op, rollbacks, logging failure and device fallback',flush=True)
    if alt:
        one(True,theme=alt,duration=alternate_duration*1000,graphics=(1920,1080))
        one(True,theme=plain(alt),duration=alternate_duration*1000)
    for k in (2,3,4):one(deny=k)
    one(theme=None);one(theme=b'');one(theme=skin[:63]);one(theme=skin[:-1]);one(theme=skin+b'\0')
    one(theme=skin[:16]+b'\xff\xff'+skin[18:])
    one(theme=skin[:42]+bytes([(skin[42]+1)%3])+skin[43:])
    one(theme=skin[:28]+bytes([skin[28]^1])+skin[29:])
    one(theme=skin[:12]+bytes([skin[12]^1])+skin[13:])
    one(theme=skin[:8]+b'\xff'*4+skin[12:])
    one(theme=skin[:68]+b'\x80\x01\x00'+skin[71:])
    one(theme=skin[:68]+b'\x80\x00\x00'+skin[71:])
    one(theme=skin[:64]+b'\xff'*4+skin[68:])
    print('PASS invalid or missing image, stale binding and pool failures',flush=True)
    if len(raw)>32*1024*1024 and alt is not None:
        raw=plain(alt);w,h=struct.unpack_from('<HH',raw,16)
    if len(raw)<=32*1024*1024:
        if len(raw)==struct.unpack_from('<I',skin,8)[0]:one(True,theme=raw)
        at=64+w*h*3
        if raw[27]==1:
            start=raw.rfind(b'GUVSOL01')
            assert start>at
            for offset,value in [(0,0),(8,0),(8,121),(10,65535),(12,0),(14,1),(16,65535),(18,65535),(20,0),(22,0),(16+529,42)]:
                buf=bytearray(raw)
                struct.pack_into('<H',buf,start+offset,value)
                struct.pack_into('<I',buf,12,zlib.crc32(memoryview(buf)[16:]))
                one(theme=bytes(buf))
            print('PASS rejected malformed or out-of-range totality artwork',flush=True)
        for loc,new in ((23,b'\x02'),(20,b'\x1d'),(21,b'\xff'),(at,b'\x02'),(at+1,b'\x00'),(at+2,b'\xff\xff'),(at+4,b'\xff'*4),(at+8,b'\xff'*4),(at+12,b'\x00\x00'),(at+12,b'\xff\xff'),(44,b'\xff'*4)):
            buf=bytearray(raw)
            buf[loc:loc+len(new)]=new
            struct.pack_into('<I',buf,12,zlib.crc32(memoryview(buf)[16:]))
            one(theme=bytes(buf))
        print('PASS structural rejection even with corrected CRC',flush=True)
    print('PASS',count,'theme playback and guard scenarios')
if __name__=='__main__':
    if len(sys.argv)<4:raise SystemExit('Pass the EFI path, theme and its matching config')
    test(Path(sys.argv[3]).read_bytes(),Path(sys.argv[2]).read_bytes(),Path(sys.argv[4]).read_bytes() if len(sys.argv)>4 else None,ref=Path(sys.argv[5]) if len(sys.argv)>5 else None)

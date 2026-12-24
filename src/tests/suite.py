from emulate import *
passed=0
def run(*a,**kw):
    global passed
    name=a[0] if a else 'ok'
    try:
        result=emulate(*a,**kw)
    except Exception:
        print('Failure',name,{k:v for k,v in kw.items() if k!='config'});raise
    passed+=1
    return result
print('PE',digest,flush=True)
run('ok',padded=True)
run('ok',usb='single')
run('rejected',usb='single')
for layout in ('duplicate','missing','data'):
    run('nomgr',usb=layout)
for scope in 4,12:
    for j in [0,1,3,17,31,50]:
        run('ok',shuffle=j,scope=scope)
    for case in ['already','old','otherlog','nolog','slow','returns','override','nocap','nomp','apcommitfail','sibling','oclock','flexlock','uvp','point','badbios','badmodel','short','dup','vm','othercpu','aptimeout','nocfgvar','nocfg','readbad','caperror','stuck','timeout','noli','nomgr','rejected','badpath','nomem','inconsistent','rollbackfail']:
        run(case,scope=scope,change=4)
    print('platform, scope, rejection, EFI and timeout tests passed',scope,passed,flush=True)
    for case in ['reject','silent','clipped','lateerror']:
        for idx in range(14):run(case,change=idx,scope=scope,shuffle=9)
    print('14 targets x 4 error modes',scope,passed,flush=True)
for case in 'modefail','modesilent':run(case,scope=4)
run('unknown',scope=20)
for blob in [b'',b'#'+b'q'*4096,b'#'+b'z'*4095,cfg+b'P1=20\n',cfg.replace(b'P3=',b'P4='),cfg.replace(b'E3=21',b'E3=-21'),cfg.replace(b'P4=14',b'P4=256'),cfg+b'\x00',b'a'*300+b'=80\n'+cfg,cfg[:-8],cfg.decode().encode('utf-16le')]:
    run('malformed',config=blob)
for blob in [b'\xef\xbb\xbf'+cfg, b'#' + b'x'*(4096-len(cfg)-2)+b'\n'+cfg, cfg.replace(b'\r\n',b'\n')]:
    run('ok',config=blob)
for mag in [0,1,5,20,40,75,90,105,120,125,150,255]:
    payload=''.join(f'{key}={mag}\n' for key in ['P'+str(i) for i in range(8)]+['E'+str(i) for i in range(4)]+['PCACHE','ECACHE']).encode()
    run('old',config=payload,desired=[(round(-mag*1.024)&2047)<<21]*14)
print('PASS',passed,'isolated executions')

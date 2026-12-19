"""Exercise the bundled sing-box Clash /traffic stream; only the named loopback sink is routed."""
import json,os,socket,subprocess,sys,tempfile,threading,time
from websockets.sync.client import connect
from loopback import sock,port,serve,transfer
def main():
    exe,out=sys.argv[1:3]
    with sock() as sink, tempfile.TemporaryDirectory() as tmp:
        sink.bind(('127.0.0.1',0));sink.listen()
        dest=sink.getsockname()[1];p,m=port(),port();assert len({p,m,dest})==3
        conf={"log":{"level":"warn"},"experimental":{"clash_api":{"external_controller":"127.0.0.1:"+str(m)}},"inbounds":[{"type":"socks","listen":"127.0.0.1","listen_port":p}],"outbounds":[{"type":"direct","tag":"local"}],"route":{"rules":[{"ip_cidr":["127.0.0.1/32"],"port":[dest],"action":"route","outbound":"local"},{"action":"reject"}]}}
        path=os.path.join(tmp,'fixture.json')
        with open(path,'w') as f: json.dump(conf,f)
        proc=subprocess.Popen([exe,'run','-c',path],cwd=tmp,stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
        try:
            for _ in range(100):
                try:
                    ws=connect('ws://127.0.0.1:%d/traffic'%m,open_timeout=.5,close_timeout=.5,proxy=None);break
                except Exception:
                    if proc.poll() is not None:raise RuntimeError(proc.stderr.read().decode())
                    time.sleep(.05)
            else:raise RuntimeError("No local traffic stream")
            with ws:
                t=threading.Thread(target=serve,args=(sink,),daemon=True); t.start()
                def oneframe(): return json.loads(ws.recv(timeout=3))
                idle=oneframe()
                transfer(p,dest,1000,17000);series1=[oneframe() for _ in range(2)]
                transfer(p,dest,87000,300);series2=[oneframe() for _ in range(2)]
                assert idle.get('up')==0 and idle.get('down')==0
                a,b=max(series1,key=lambda x:x['down']),max(series2,key=lambda x:x['up'])
                assert a['down']>=17000 and a['down']>5*a['up'] and b['up']>=87008 and b['up']>5*b['down']
                with open(out,'w') as f:json.dump({'idle':idle,'download_run':series1,'upload_run':series2},f,indent=2)
                print('Bundled sing-box /traffic: idle',idle,'dominant download',a,'dominant upload',b)
        finally:proc.terminate();proc.wait(timeout=5)
if __name__=='__main__':main()

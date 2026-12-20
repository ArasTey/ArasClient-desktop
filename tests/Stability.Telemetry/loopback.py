"""Loopback-only, temporary Xray + test server. No configs from real profiles or external traffic."""
import contextlib, json, os, socket, struct, subprocess, sys, tempfile, threading, time, urllib.request
def sock(): return socket.socket(socket.AF_INET,socket.SOCK_STREAM)
def port():
    with sock() as s: s.bind(('127.0.0.1',0)); return s.getsockname()[1]
def exact(s,n):
    buf=bytearray()
    while len(buf)<n:
        part=s.recv(min(65536,n-len(buf)))
        if not part: raise EOFError
        buf.extend(part)
    return bytes(buf)
def serve(s):
    for _ in range(2):
        c,_=s.accept()
        with c:
            c.settimeout(5)
            up,down=struct.unpack('!II',exact(c,8))
            exact(c,up)
            c.sendall(b'R'*down)
def transfer(p,sink,up,down):
    with socket.create_connection(('127.0.0.1',p),timeout=5) as c:
        c.sendall(b'\x05\x01\x00'); assert exact(c,2)==b'\x05\x00'
        c.sendall(b'\x05\x01\x00\x01'+socket.inet_aton('127.0.0.1')+struct.pack('!H',sink))
        ver,ret,_,typ=exact(c,4); assert (ver,ret)==(5,0)
        exact(c, (4 if typ==1 else 16)+2)
        c.sendall(struct.pack('!II',up,down)+b'T'*up); assert exact(c,down)==b'R'*down
def main():
    exe,out=sys.argv[1:3]
    with sock() as sink, tempfile.TemporaryDirectory() as tmp:
        sink.bind(('127.0.0.1',0)); sink.listen()
        dest=sink.getsockname()[1]; p,m=port(),port(); assert len({p,m,dest})==3
        body={"log":{"loglevel":"warning"},"stats":{},"metrics":{"listen":"127.0.0.1:"+str(m)},"policy":{"system":{"statsOutboundUplink":True,"statsOutboundDownlink":True}},"inbounds":[{"listen":"127.0.0.1","port":p,"protocol":"socks","settings":{"udp":False}}],"outbounds":[{"tag":"blocked","protocol":"blackhole"},{"tag":"proxy","protocol":"freedom"}],"routing":{"rules":[{"type":"field","ip":["127.0.0.1/32"],"port":str(dest),"outboundTag":"proxy"}]}}
        path=os.path.join(tmp,'fixture.json')
        with open(path,'w') as f: json.dump(body,f)
        proc=subprocess.Popen([exe,'run','-c',path],stdout=subprocess.DEVNULL,stderr=subprocess.PIPE)
        opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
        def read():
            with opener.open('http://127.0.0.1:%s/debug/vars'%m,timeout=1) as f:
                return {'stats':json.load(f)['stats']}
        try:
            for _ in range(100):
                try: read();break
                except Exception:
                    if proc.poll() is not None: raise RuntimeError(proc.stderr.read().decode())
                    time.sleep(.05)
            t=threading.Thread(target=serve,args=(sink,),daemon=True);t.start()
            transfer(p,dest,10,20); time.sleep(.12)
            start=time.monotonic_ns(); before=read()
            up,down=2097152,524288; transfer(p,dest,up,down);time.sleep(.30)
            after=read();end=time.monotonic_ns()
            with open(out,'w') as f:json.dump({'before':before,'after':after,'elapsed_ns':end-start,'upload':up+8,'download':down},f,indent=2)
        finally:
            proc.terminate(); proc.wait(timeout=5)
if __name__=='__main__': main()

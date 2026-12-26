import sys,subprocess,os,http.client,urllib.parse,io,wave,numpy as np,pathlib,tempfile,zipfile
with tempfile.TemporaryDirectory() as d:
    zipfile.ZipFile('voice.zip').extractall(d)
    sys.path.insert(0,str(pathlib.Path.cwd()))
    import voz
    with wave.open(io.BytesIO(voz.speak("Que horas são?",True))) as f:
        x=np.frombuffer(f.readframes(f.getnframes()),np.int16)
        y=np.interp(np.arange(0,len(x),f.getframerate()/16000),np.arange(len(x)),x).astype(np.int16)
    raw=np.pad(y,(4800,9600)).tobytes()
    p=subprocess.Popen([sys.executable,'-I','-B','-X','utf8','-u','voz.py','browser'],cwd=d,stdout=subprocess.PIPE)
    try:
        u=urllib.parse.urlsplit(p.stdout.readline().decode().strip().split()[1])
        def query(method,raw=None,headers={}):
            c=http.client.HTTPConnection(u.hostname,u.port,timeout=60)
            c.request(method,u.path,raw,headers)
            r=c.getresponse()
            body=r.read()
            c.close()
            return r.status,body
        status,body=query('GET')
        assert status==200 and b'Gravar' in body
        assert query('POST',raw)[0]==403
        assert query('POST',raw,{'Origin':'http://'+u.netloc,'Content-Type':'application/octet-stream','X-Jarvis':'1'})[0]==204
        print(p.communicate(timeout=5)[0].decode())
    finally:
        if p.poll() is None:p.kill()


import ctypes as c, sys, pathlib, io, wave, winsound
def speak(line, test=False):
    root = pathlib.Path(__file__).resolve().parent/'voz'/'espeakng_loader'
    e = c.CDLL(str(root/'espeak-ng.dll'))
    rate=e.espeak_Initialize(2, 0, str(root).encode('utf8'), 0x8000)
    if rate<=0 or e.espeak_SetVoiceByName(b'pt-br')!=0:
        raise RuntimeError('voz indisponível')
    frames=[]
    @c.CFUNCTYPE(c.c_int,c.c_void_p,c.c_int,c.c_void_p)
    def collect(buf,count,events):
        if buf and count>0: frames.append(c.string_at(buf,count*2))
        return 0
    e.espeak_SetSynthCallback(collect)
    e.espeak_SetParameter(1,159,0)
    data=line.encode('utf8')+b'\0'
    if e.espeak_Synth(data,c.c_size_t(len(data)),0,1,0,1,None,None)!=0 or not frames:
        raise RuntimeError('síntese falhou')
    e.espeak_Terminate()
    stream=io.BytesIO()
    with wave.open(stream,'wb') as out:
        out.setparams((1,2,rate,0,'NONE','NONE'))
        out.writeframes(b''.join(frames))
    if test: return stream.getvalue()
    winsound.PlaySound(stream.getvalue(),winsound.SND_MEMORY)
def recognize(raw):
    import numpy as np, torch, whisper
    torch.set_num_threads(4)
    model_file=pathlib.Path.home()/'.cache'/'whisper'/'base.pt'
    model=whisper.load_model(str(model_file),device='cpu')
    audio=np.frombuffer(raw,np.int16).astype(np.float32)/32768
    audio*=min(10,0.85/max(0.001,np.max(np.abs(audio))))
    result=model.transcribe(audio,language='pt',fp16=False,temperature=0,initial_prompt='Oi, Jarvis. Que horas são? Abrir o Discord. Abrir o OBS. Preparar gravação. Tirar um print. Conversar com o ChatGPT.',condition_on_previous_text=False,verbose=None)
    return result['text'].strip()
if __name__=='__main__':
    if sys.argv[1]=='speak':
        speak(sys.stdin.buffer.read().decode('utf8'))
    elif sys.argv[1]=='listen':
        text=recognize(sys.stdin.buffer.read())
        sys.stdout.buffer.write(text.encode('utf8'))
    elif sys.argv[1]=='test':
        import numpy as np
        with wave.open(io.BytesIO(speak('Que horas são?',True))) as f:
            print(f.getparams())
            x=np.frombuffer(f.readframes(f.getnframes()),np.int16)
            y=np.interp(np.arange(0,len(x),f.getframerate()/16000),np.arange(len(x)),x).astype(np.int16)
        print(recognize(np.pad(y,(4800,9600)).tobytes()))

def sound_devices():
    sys.path.insert(0,str(pathlib.Path(__file__).parent/'sd'))
    import sounddevice as sd
    devs=sd.query_devices()
    hosts=sd.query_hostapis()
    group={}
    for api in ('Windows WASAPI','MME','Windows DirectSound'):
        for i,d in enumerate(devs):
            if hosts[d['hostapi']]['name']!=api or not d['max_input_channels']:continue
            name=d['name']
            if name in ['Microsoft Sound Mapper - Input','Primary Sound Capture Driver']:continue
            key=name[:30].casefold()
            group.setdefault(key,[]).append((i,d))
    return sd,group
def record(key,probe=False):
    import threading, numpy as np
    sd,group=sound_devices()
    mic=group.get(key)
    if not mic: print("ERR Conecte o microfone e atualize a lista.");return
    for i,d in mic:
        try:
            rate=int(d['default_samplerate'])
            channels=min(d['max_input_channels'],2)
            stream=sd.InputStream(device=i,channels=channels,dtype='float32',samplerate=rate)
            break
        except sd.PortAudioError: pass
    else:
        print("ERR O Windows não abriu esta entrada. Confira as permissões de microfone ou troque de dispositivo.");return
    if probe: stream.close();print("OK");return
    stop=threading.Event()
    def finish():
        import os
        os.read(sys.stdin.fileno(),1)
        stop.set()
    threading.Thread(target=finish,daemon=True).start()
    chunks=[]
    with stream:
        print('READY',flush=True)
        for j in range(80):
            x,_=stream.read(rate//10)
            chunks.append(x.copy())
            print('VOL',min(100,int(np.abs(x).max()*300)),flush=True)
            if stop.is_set(): break
    print('DONE',flush=True)
    x=np.concatenate(chunks)
    x=x[:,np.argmax(np.std(x,axis=0))]
    x=x-x.mean()
    if len(x)<rate*.3 or np.std(x)<.001:
        print('ERR Som muito baixo. Fale mais perto ou troque a entrada.');return
    y=np.interp(np.arange(0,len(x),rate/16000),np.arange(len(x)),x)
    raw=np.clip(y*32767,-32768,32767).astype(np.int16).tobytes()
    txt=recognize(raw)
    print('TEXT',txt.replace('\n',' ').strip(),flush=True)
if __name__=='__main__':
    if sys.argv[1]=='devices':
        for k,items in sound_devices()[1].items():
            print(k.encode().hex()+'|'+items[0][1]['name'])
    elif sys.argv[1]=='record':
        record(bytes.fromhex(sys.argv[2]).decode())
    elif sys.argv[1]=='probe':
        for k in sound_devices()[1]: record(k,True)


def browser_mic():
    import secrets,time
    from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
    from threading import Event,Lock
    route='/'+secrets.token_urlsafe(24)
    page=pathlib.Path(__file__).with_name('mic.html').read_bytes()
    captured,done,lock=Event(),Event(),Lock()
    class Handler(BaseHTTPRequestHandler):
        def log_message(self,*args):pass
        def setup(self):
            super().setup()
            self.connection.settimeout(8)
        def valid(self):
            return self.headers.get('Host')==host and self.path==route
        def do_GET(self):
            if not self.valid():return self.send_error(404)
            self.send_response(200)
            self.send_header('Content-Type','text/html; charset=utf-8')
            self.send_header('Cache-Control','no-store')
            self.send_header('Referrer-Policy','no-referrer')
            self.send_header('Content-Security-Policy',"default-src 'none'; connect-src 'self'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'")
            self.end_headers()
            self.wfile.write(page)
        def do_POST(self):
            if not self.valid() or self.headers.get('Origin')!='http://'+host or self.headers.get('X-Jarvis')!='1' or self.headers.get('Content-Type')!='application/octet-stream':
                return self.send_error(403)
            try:n=int(self.headers.get('Content-Length',0))
            except ValueError:return self.send_error(400)
            if n<9000 or n>256000 or n%2:return self.send_error(400)
            data=self.rfile.read(n)
            if len(data)!=n:return self.send_error(400)
            with lock:
                if captured.is_set():return self.send_error(409)
                captured.set()
            print('DONE',flush=True)
            try:
                text=recognize(data).replace('\n',' ').strip()
                if not text:raise ValueError()
                print('TEXT',text,flush=True)
                self.send_response(204);self.end_headers()
            except Exception:
                print('ERR Não consegui transcrever. Tente novamente.',flush=True)
                self.send_error(500)
            finally:done.set()
    with ThreadingHTTPServer(('127.0.0.1',0),Handler) as server:
        host='127.0.0.1:'+str(server.server_port)
        print('URL http://'+host+route,flush=True)
        server.timeout=.25
        until=time.monotonic()+150
        while not captured.is_set() and time.monotonic()<until:
            server.handle_request()
        if captured.is_set():done.wait(75)
        else:print('ERR Sessão encerrada. Abra o microfone novamente.',flush=True)
if __name__=='__main__' and sys.argv[1]=='browser':browser_mic()

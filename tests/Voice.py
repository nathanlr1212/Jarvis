"""Generate test-only Brazilian Portuguese speech locally. Requires espeakng-loader."""
from pathlib import Path
import ctypes as c,espeakng_loader as e
import subprocess,struct,sys
lib=e.load_library()
rate=lib.espeak_Initialize(2,0,str(Path(e.get_data_path()).parent).encode(),0)
assert rate>0
pcm=[]
@c.CFUNCTYPE(c.c_int,c.POINTER(c.c_short),c.c_int,c.c_void_p)
def callback(ptr,n,event):
 if ptr:pcm.extend(ptr[:n])
 return 0
lib.espeak_SetSynthCallback(callback)
assert lib.espeak_SetVoiceByName(b'pt-br+f3')==0
lib.espeak_SetParameter(1,166,0)
base=Path(__file__).resolve().parents[1]
out=base/'samples-test.bin'
try:
 with out.open('wb') as writer:
  for phrase in ['parar gravação','Jarvis, parar gravação','Jarvis, gravar tela','tirar print','parar sem enviar','Jarvis, emergência']:
   pcm.clear()
   s=phrase.encode()
   lib.espeak_Synth(s,len(s)+1,0,1,0,1,None,None)
   lib.espeak_Synchronize()
   arr=[0.0]*3200+[pcm[int(i*rate/16000)]/32768 for i in range(int(len(pcm)*16000/rate))]+[0.0]*10500
   writer.write(struct.pack('<i%df'%len(arr),len(arr),*arr))
 subprocess.run([str(base/'JARVIS7.exe'),'--test-voice'],cwd=base,check=True,timeout=70)
 print((base/'voice-test.txt').read_text(encoding='utf8'))
finally:out.unlink(missing_ok=True)

"""Piper pt-BR generated commands. Local fixtures only. Model files separate."""
import numpy as np,onnxruntime as rt,json,ctypes as c,espeakng_loader as el,subprocess,sys,unicodedata
from pathlib import Path
lib=el.load_library()
lib.espeak_Initialize(2,0,str(Path(el.get_data_path()).parent).encode(),0)
assert lib.espeak_SetVoiceByName(b'pt-br')==0
lib.espeak_TextToPhonemes.restype=c.c_char_p
model=Path(sys.argv[1]).resolve()
cfg=json.loads(Path(str(model)+'.json').read_text('utf8'))
ph=cfg['phoneme_id_map'];sr=cfg['audio']['sample_rate']
session=rt.InferenceSession(str(model),providers=['CPUExecutionProvider'])
base=Path(__file__).resolve().parents[1]
fixture=base/'samples-test.bin'
try:
 with fixture.open('wb') as file:
  for phrase in ['Parar gravação.','Jarvis, parar gravação.','Jarvis, gravar tela.','Tirar print.','Parar sem enviar.','Jarvis, emergência.','Não parar gravação.','Chat GPT, capture isso.']:
   line=c.c_char_p(phrase.encode('utf8'));s=''
   while line.value:s+=lib.espeak_TextToPhonemes(c.byref(line),1,2).decode()+' '
   s=unicodedata.normalize('NFD',s.strip())+'.'
   ids=ph['^']+ph['_']
   for ch in s:
    if ch in ph:ids+=ph[ch]+ph['_']
   ids+=ph['$']
   a=session.run(None,{'input':np.array([ids],dtype='int64'),'input_lengths':np.array([len(ids)],dtype='int64'),'scales':np.array([.5,1.10,.333],dtype='float32')})[0].flatten()
   a=np.interp(np.arange(0,len(a),sr/16000),np.arange(len(a)),a)
   a=np.pad(a,(3300,10500)).astype('<f4')
   file.write(len(a).to_bytes(4,'little'));file.write(a.tobytes())
 subprocess.run([str(base/'JARVIS7.exe'),'--test-voice'],cwd=base,check=True,timeout=125)
 print((base/'voice-test.txt').read_text('utf8'))
finally:fixture.unlink(missing_ok=True)

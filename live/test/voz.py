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
import base64
messages=[]
for phrase in ["Jarvis, gravar tela.", "Parar gravação.", "Olá, tudo bem com você?", "Jarvis, o que é isso?", "O dia está ensolarado."]:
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
   messages.append(base64.b64encode((np.clip(a,-1,1)*32767).astype('<i2').tobytes()).decode())
subprocess.run(['node','test/voz.js'],input=json.dumps(messages).encode(),check=True,timeout=90)

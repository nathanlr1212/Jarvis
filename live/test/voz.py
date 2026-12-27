"""Usa o gerador neural de 7.1 sem acessar o microfone. Rode da pasta live."""
from pathlib import Path
import subprocess
import json
import base64

src = Path('../tests/voice_neural.py').read_text('utf8')
pre = src.split("base=Path(")[0]
body = src[src.index("   line=c.c_char_p"):src.index("   file.write")]
exec(pre)
messages=[]
for phrase in ["Jarvis, gravar tela.", "Parar gravação.", "Olá, tudo bem com você?"]:
    exec('\n'.join(l[3:] for l in body.splitlines()))
    messages.append(base64.b64encode((np.clip(a,-1,1)*32767).astype('<i2').tobytes()).decode())
subprocess.run(['node','test/voz.js'],input=json.dumps(messages).encode(),check=True,timeout=90)

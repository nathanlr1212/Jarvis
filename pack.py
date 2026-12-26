from pathlib import Path
from zipfile import ZipFile,ZIP_DEFLATED
with ZipFile('voice.zip','w',ZIP_DEFLATED) as z:
    z.write('voz.py')
    z.write('mic.html')
    for folder in ('sd','voz'):
        for p in Path(folder).rglob('*'):
            if p.is_file() and '__pycache__' not in p.parts and 'bin' not in p.parts:
                z.write(p)


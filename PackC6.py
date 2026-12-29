"""Pack a local C6 build with the source artwork actually referenced by its manifest."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import csv, hashlib, xml.etree.ElementTree as ET
p=Path(__file__).resolve().parent
d=p/'Build/ReadyShift'
sources=[]
for f in d.rglob('*.xml'):
    ET.parse(f)
for phase in ['C1','C2','C3','C4','C5','C6']:
    with (p/f'Planning/{phase}-Assets.csv').open(encoding='utf-8-sig') as h:
        rows=list(csv.DictReader(h))
    tex=d/'Textures/ReadyShift'/phase
    for row in rows:
        file=tex/(row['Name']+'.png')
        assert hashlib.sha256(file.read_bytes()).hexdigest().upper()==row['Hash'],file
        if row['Source']!='SyncC1.ps1':
            source=p/'Art'/row['Source']
            assert source.read_bytes()==file.read_bytes(),source
            sources.append(source)
    assert {v.stem for v in tex.glob('*.png')}=={r['Name'] for r in rows}
files=[f for f in d.rglob('*') if f.is_file()]
extras=[p/n for n in ['C6.md','Planning/C6.md','Planning/C6-Assets.csv','PackC6.py','CheckC6.ps1','SyncC6.ps1','C5.md','Planning/C5.md','Planning/C5-Assets.csv','PackC5.py','CheckC5.ps1','SyncC5.ps1','C4.md','Planning/C4.md','Planning/C4-Assets.csv','PackC4.py','CheckC4.ps1','SyncC4.ps1','C3.md','Planning/C3.md','Planning/C3-Assets.csv','PackC3.py','CheckC3.ps1','SyncC3.ps1','A4B.md','C1.md','A4.md','CheckC1.ps1','CheckLoadouts.ps1','CheckPacks.ps1','test.ps1','SyncC1.ps1','PreviewC1.ps1','build.ps1','About/Preview.png','Planning/C1.md','Planning/C1-Assets.csv','Planning/C1-Preview.png','PackC2.py','C2.md','CheckC2.ps1','SyncC2.ps1','PreviewC2.ps1','Planning/C2.md','Planning/C2-Assets.csv','Planning/C2-Preview.png']]
for name,base,contents in [('Command',d.parent,files),('source',p.parent,files+extras+sources+list((p/'Source').glob('*.cs')))]:
    path=p/f'C6-{name}-local.zip'
    with ZipFile(path,'w',ZIP_DEFLATED) as z:
        for f in sorted(set(contents)):
            z.write(f,f.relative_to(base))
    with ZipFile(path) as z:
        assert z.testzip() is None
        for f in files:
            assert z.read(f.relative_to(base).as_posix())==f.read_bytes()
        print(path.name,len(z.namelist()),'entries verified')

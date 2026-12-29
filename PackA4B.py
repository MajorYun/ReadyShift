"""Pack a local A4B build with the source artwork actually referenced by its manifest."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import csv, hashlib, xml.etree.ElementTree as ET
p=Path(__file__).resolve().parent
d=p/'Build/ReadyShift'
sources=[]
for f in d.rglob('*.xml'):
    ET.parse(f)
with (p/'Planning/C1-Assets.csv').open(encoding='utf-8-sig') as h:
    rows=list(csv.DictReader(h))
for row in rows:
    f=d/'Textures/ReadyShift/C1'/(row['Name']+'.png')
    assert hashlib.sha256(f.read_bytes()).hexdigest().upper()==row['Hash'],f
    if row['Source']!='SyncC1.ps1':
        source=p/'Art'/row['Source']
        assert source.read_bytes()==f.read_bytes(),source
        sources.append(source)
assert {f.stem for f in (d/'Textures/ReadyShift/C1').glob('*.png')}=={r['Name'] for r in rows}
files=[f for f in d.rglob('*') if f.is_file()]
extras=[p/n for n in ['A4B.md','C1.md','A4.md','CheckC1.ps1','CheckLoadouts.ps1','CheckPacks.ps1','test.ps1','SyncC1.ps1','PreviewC1.ps1','build.ps1','About/Preview.png','Planning/C1.md','Planning/C1-Assets.csv','Planning/C1-Preview.png','PackA4B.py']]
for name,base,contents in [('DualWardrobes',d.parent,files),('source',p.parent,files+extras+sources+list((p/'Source').glob('*.cs')))]:
    path=p/f'A4B-{name}-local.zip'
    with ZipFile(path,'w',ZIP_DEFLATED) as z:
        for f in sorted(set(contents)):
            z.write(f,f.relative_to(base))
    with ZipFile(path) as z:
        assert z.testzip() is None
        for f in files:
            assert z.read(f.relative_to(base).as_posix())==f.read_bytes()
        print(path.name,len(z.namelist()),'entries verified')

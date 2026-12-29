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
extras = [p / n for n in (
    'PackC6.py', 'build.ps1', 'test.ps1', 'CheckLoadouts.ps1', 'CheckPacks.ps1',
    'A4.md', 'A4B.md', 'About/Preview.png', 'TestArmory.xml', 'TestLegacy.xml',
    'PreviewC1.ps1', 'PreviewC2.ps1', 'Planning/C1-Preview.png', 'Planning/C2-Preview.png',
)]
for phase in range(1, 7):
    extras.extend(p / pattern.format(phase) for pattern in (
        'C{}.md', 'Planning/C{}.md', 'Planning/C{}-Assets.csv', 'CheckC{}.ps1', 'SyncC{}.ps1',
    ))
output = p / 'Dist'
output.mkdir(exist_ok=True)
for name,base,contents in [('Command',d.parent,files),('source',p.parent,files+extras+sources+list((p/'Source').glob('*.cs')))]:
    path=output/f'C6-{name}-local.zip'
    with ZipFile(path,'w',ZIP_DEFLATED) as z:
        for f in sorted(set(contents)):
            z.write(f,f.relative_to(base))
    with ZipFile(path) as z:
        assert z.testzip() is None
        for f in files:
            assert z.read(f.relative_to(base).as_posix())==f.read_bytes()
        print(path.name,len(z.namelist()),'entries verified')

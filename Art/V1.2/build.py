from pathlib import Path
import base64,json
v=Path('ReadyShift/Art/V1.2')
a=(v.parent/'V1.1/Preview.html').read_text().split('<script>')[1].split('function cabinet')[0]
a=a[:a.index('function move(n)')]+a[a.index('function line(c'):]
source={k:'data:image/png;base64,'+base64.b64encode(((v if k=='Console' else v.parent/'V1.1')/(k+'.png')).read_bytes()).decode() for k in ('Table','Console')}
text=(v/'template.txt').read_text().replace('__BASE__','const sources='+json.dumps(source)+';'+a)
(v/'Station.html').write_text(text,encoding='utf8')
(v/'Still.html').write_text(text.replace('let now=0','let now=4'),encoding='utf8')


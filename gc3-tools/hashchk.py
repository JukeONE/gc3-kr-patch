# 갈시브3 문구 해시(FNV-1a 32, UTF-16LE) 충돌 검사: 텍스트 XML 전체 + 게임 데이터 캐시 문자열
import os,glob,re,html,sys
from collections import defaultdict
def h(s):
    x=0x811c9dc5
    for b in s.encode('utf-16le'): x=((x^b)*0x1000193)&0xffffffff
    return x
M={'base':'data/English/Text','crusade':'DLC/EXP2_Crusade/English/Text','intrigue':'DLC/EXP3_Intrigue/English/Text','retribution':'DLC/EXP4_Retribution/English/Text'}
strs=set()
for sub,dst in M.items():
    for f in os.listdir(f'src_en/{sub}'):
        rel=f'{dst}/{f}'; p=f'out_ko/{rel}' if os.path.exists(f'out_ko/{rel}') else f'src_en/{sub}/{f}'
        t=re.sub(r'<!--.*?-->','',open(p,encoding='utf-8-sig',errors='replace').read(),flags=re.S)
        for m in re.finditer(r'>([^<]+)<',t):
            if m.group(1).strip(): s=html.unescape(m.group(1)); strs.add(s); strs.add(s.strip())
        for m in re.finditer(r'=\s*"([^"]*)"',t): strs.add(html.unescape(m.group(1)))
U='/mnt/user-data/uploads/Galactic.Civilizations.3.III/'
for f in ['data/Core.bin.kjbak','data/GC3.bin','DLC/EXP2_Crusade/Core.bin','DLC/EXP2_Crusade/GC3.bin','data/English/Core.bin,bak']:
    if not os.path.exists(U+f): continue
    d=open(U+f,'rb').read()
    for m in re.finditer(rb'(?:[\x20-\x7e]\x00){2,}',d): strs.add(m.group().decode('utf-16le'))
    for m in re.finditer(rb'[\x20-\x7e]{3,}',d): strs.add(m.group().decode())
byh=defaultdict(list)
for s in strs: byh[h(s)].append(s)
col=[v for v in byh.values() if len(v)>1 and any(re.search('[가-힣]',x) for x in v)]
print(len(strs),'개 문자열, 한글 관련 충돌',len(col),'건')
for v in col: print('  ',[x[:60] for x in v])
sys.exit(1 if col else 0)

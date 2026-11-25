# 번역 DB -> 한글 XML 생성 (원본 구조·줄바꿈·BOM 그대로, <String> 내용만 교체)
import re,os,json,sys
sys.path.insert(0,'/home/claude/gc3'); from tk import O,load_tr
S='/home/claude/gc3/src_en'; OUT='/home/claude/gc3/out_ko'
MAP={'base':'data/English/Text','crusade':'DLC/EXP2_Crusade/English/Text','intrigue':'DLC/EXP3_Intrigue/English/Text','retribution':'DLC/EXP4_Retribution/English/Text'}
tr=load_tr(); en2ko={O[i]['en']:v for i,v in tr.items()}
rx=re.compile(r'(<StringTable>\s*<Label>.*?</Label>\s*<String>)(.*?)(</String>\s*</StringTable>)',re.S)
rxf=re.compile(r'(<Text>)(.*?)(</Text>)',re.S)
SKIPF={'UnitPortraits.xml','UnitNamesText.xml','CityContinentText.xml','StarNamesText.xml','DLC11_StarNamesText.xml','EXP4_StarNamesText.xml','CreditsSequenceText.xml'}
used=set(); nfiles=0; nrep=0
for grp,dst in MAP.items():
    for fn in sorted(os.listdir(f'{S}/{grp}')):
        raw=open(f'{S}/{grp}/{fn}','rb').read(); bom=raw.startswith(b'\xef\xbb\xbf')
        t=(raw[3:] if bom else raw).decode('utf-8')
        crlf='\r\n' in t
        cnt=[0]
        def rep(m):
            s=m.group(2)
            if s in en2ko:
                ko=en2ko[s]
                if crlf: ko=ko.replace('\r\n','\n').replace('\n','\r\n')
                cnt[0]+=1; used.update(ko); return m.group(1)+ko+m.group(3)
            return m.group(0)
        if fn in SKIPF: continue
        t2=rx.sub(rep,t) if '<StringTable>' in t else rxf.sub(rep,t)
        if cnt[0]==0: continue
        os.makedirs(f'{OUT}/{dst}',exist_ok=True)
        open(f'{OUT}/{dst}/{fn}','wb').write((b'\xef\xbb\xbf' if bom else b'')+t2.encode('utf-8'))
        nfiles+=1; nrep+=cnt[0]
hangul=sorted(c for c in used if 0xAC00<=ord(c)<=0xD7A3)
open(f'{OUT}/used_chars.txt','w',encoding='utf-8').write(''.join(sorted(used)))
print('files',nfiles,'replaced',nrep,'distinct hangul',len(hangul))

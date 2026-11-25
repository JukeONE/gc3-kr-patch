import json,re,os,sys,glob,collections
O=json.load(open('/home/claude/gc3/order.json'))
TOK=re.compile(r'\[/?[A-Za-z_]+(?:=[^\]]*)?\]|%[-+0-9.]*l?[a-zA-Z]|\{[A-Za-z_]+(?::\d+)?\}|&[a-z]+;|\r?\n')
def toks(s): 
    t=[x.replace('\r\n','\n') for x in TOK.findall(s)]
    return collections.Counter(t)
def load_tr():
    d={}
    for f in sorted(glob.glob('/home/claude/gc3/tr/*.json')):
        for k,v in json.load(open(f)).items(): d[int(k)]=v
    return d
def export(budget=6000,prio=None):
    d=load_tr(); out=[]; n=0
    for x in O:
        if x['id'] in d: continue
        if prio and x['p']!=prio: continue
        out.append(x); n+=len(x['en'])
        if n>=budget: break
    for x in out: print(json.dumps({'id':x['id'],'en':x['en'].replace('\r\n','\n')},ensure_ascii=False))
ALLOW_DROP_TRAILING={4140,4141}
def check(path):
    t=json.load(open(path)); bad=0
    for k,v in t.items():
        en=O[int(k)]['en']
        a,b=toks(en),toks(v)
        pa=re.findall(r'%[-+0-9.]*(?:l|I64)?[a-zA-Z]',en); pb=re.findall(r'%[-+0-9.]*(?:l|I64)?[a-zA-Z]',v)
        if int(k) in ALLOW_DROP_TRAILING and pa[:len(pb)]==pb: pa=pb
        if pa!=pb: bad+=1; print('ORDER',k,pa,pb,'|',v[:80])
        if int(k) in ALLOW_DROP_TRAILING: a=a-collections.Counter({'%s':1})
        if a!=b:
            bad+=1; print('MISMATCH',k,dict(a-b),dict(b-a),'|',en[:80].replace('\n','\\n'),'=>',v[:80].replace('\n','\\n'))
    print(path,len(t),'entries,',bad,'mismatch')
def stat():
    d=load_tr(); c=collections.Counter(); t=collections.Counter()
    for x in O:
        t[x['p']]+=len(x['en'])
        if x['id'] in d: c[x['p']]+=len(x['en'])
    for p in sorted(t): print('P%d %.1f%% (%d/%d)'%(p,100*c[p]/t[p],c[p],t[p]))
    print('ALL %.1f%%'%(100*sum(c.values())/sum(t.values())))
if __name__=='__main__':
    cmd=sys.argv[1]
    if cmd=='export': export(int(sys.argv[2]) if len(sys.argv)>2 else 6000, int(sys.argv[3]) if len(sys.argv)>3 else None)
    elif cmd=='check':
        for f in sys.argv[2:]: check(f)
    elif cmd=='stat': stat()

import pefile,struct,sys,hashlib
src,dst=sys.argv[1],sys.argv[2]
d=bytearray(open(src,'rb').read())
pe=pefile.PE(data=bytes(d),fast_load=True); base=pe.OPTIONAL_HEADER.ImageBase
def fo(va): return pe.get_offset_from_rva(va-base)
# 1) glyph range table: find by pattern (version independent)
pat=struct.pack('<8I',0,0x1f,0x20,0x7f,0x80,0xff,0x400,0x4ff)
i=d.find(pat); assert i>0 and d.find(pat,i+1)<0, 'range table not unique'
d[i+24:i+32]=struct.pack('<2I',0xAC00,0xD7A3)
print('range table @',hex(i))
# 2) atlas size: 2048 -> 8192 (patterns around known code)
N=0x2000
reps=[(bytes.fromhex('c744246800080000c744246c00080000b900004000'),bytes.fromhex('c744246800200000c744246c00200000b900000004')),
      (bytes.fromhex('41b800004000'),None),
      (bytes.fromhex('c744242800080000c744242000080000'),bytes.fromhex('c744242800200000c744242000200000')),
      (bytes.fromhex('48c7401400080000'),bytes.fromhex('48c7401400200000')),
      (bytes.fromhex('ba00080000'),None)]
# do targeted patches by VA to avoid touching unrelated code
for va,old,new in [(0x140b1cd5d,'c744246800080000','c744246800200000'),(0x140b1cd65,'c744246c00080000','c744246c00200000'),
                   (0x140b1cd6d,'b900004000','b900000004'),(0x140b1cd7c,'41b800004000','41b800000004'),
                   (0x140b1ce00,'c744242800080000','c744242800200000'),(0x140b1ce08,'c744242000080000','c744242000200000'),
                   (0x140b1ceb2,'48c7401400080000','48c7401400200000'),(0x140b1cef7,'ba00080000','ba00200000'),
                   (0x140b1cf16,'c744243000080000','c744243000200000'),(0x140b1cf1e,'c744242800080000','c744242800200000')]:
    o=fo(va); assert d[o:o+len(old)//2]==bytes.fromhex(old),(hex(va),d[o:o+8].hex())
    d[o:o+len(new)//2]=bytes.fromhex(new)
o=fo(0x140b1d5f7); assert d[o:o+4]==bytes.fromhex('41c1e00b'); d[o+3]=0x0d
o=fo(0x1410c3be8); assert d[o:o+4]==struct.pack('<f',1/2048)
d[o:o+4]=struct.pack('<f',1/8192)
open(dst,'wb').write(d); print('ok',hashlib.md5(d).hexdigest())

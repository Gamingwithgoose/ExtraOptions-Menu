import UnityPy, pathlib, struct, lz4.block
root=pathlib.Path(__file__).parent
game=pathlib.Path(r'C:\Program Files (x86)\Steam\steamapps\common\Monsterpatch\Monsterpatch_Data')
for f in ['sharedassets0.assets','sharedassets1.assets']:
 env=UnityPy.load(str(game/f))
 for obj in env.objects:
  if obj.type.name!='Shader': continue
  data=obj.read()
  name=data.m_ParsedForm.m_Name
  if 'SwapTwoColors' not in name: continue
  print(f,name,flush=True)
  print('fields',data.__dict__.keys(),flush=True)
  for k in ['platforms','offsets','compressedLengths','decompressedLengths']:
   print(k,getattr(data,k,None),flush=True)
  blob=bytes(data.compressedBlob)
  for i,(offsets,clens,dlens) in enumerate(zip(data.offsets,data.compressedLengths,data.decompressedLengths)):
   if isinstance(offsets,int): offsets,clens,dlens=[offsets],[clens],[dlens]
   for j,(o,c,d) in enumerate(zip(offsets,clens,dlens)):
    raw=lz4.block.decompress(blob[o:o+c],uncompressed_size=d)
    tag=name.split('/')[-1]+'_'+str(i)+'_'+str(j)
    (root/(tag+'.bin')).write_bytes(raw)
    pos=0
    while True:
     pos=raw.find(b'DXBC',pos)
     if pos<0: break
     size=struct.unpack_from('<I',raw,pos+24)[0]
     if 32<=size<=len(raw)-pos:
      (root/(tag+'_'+str(pos)+'.dxbc')).write_bytes(raw[pos:pos+size])
      print('DXBC',tag,pos,size,flush=True)
     pos+=4

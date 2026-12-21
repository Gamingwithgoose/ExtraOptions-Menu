from pathlib import Path
import re,string,shutil,datetime
r=Path(__file__).resolve().parent.parent
a=r/'GBCShaderBuild'/'Assets'
backup=r.parent/('ExtraOptions-Pre-NativePalette-'+datetime.datetime.now().strftime('%Y%m%d-%H%M%S'))
backup.mkdir()
for n in ['GBCSwapTwoColors.shader','GBCSwapUI.shader','GBCSprite.shader']:
 shutil.copy2(a/n,backup/n)
shutil.copy2(r/'Monsterpatch_ExtraOptions_Patcher/src/goose-gbc',backup/'goose-gbc')
shutil.copy2(r/'release/BepInEx/patchers/Monsterpatch_ExtraOptions_Patcher.dll',backup/'Monsterpatch_ExtraOptions_Patcher.dll')
letters=string.ascii_uppercase[:20]
for name in ['GBCSwapTwoColors.shader','GBCSwapUI.shader']:
 p=a/name
 s=p.read_text(encoding='utf-8-sig')
 world=name=='GBCSwapTwoColors.shader'
 # Match the native shader defaults and strict Euclidean test.
 s=re.sub(r'(_FromColor[A-T] \("[^"]+", Color\) = )\(0,0,0,1\)',r'\g<1>(1,1,1,1)',s)
 s=s.replace('_Tolerance ("Tolerance", Float) = 0','_Tolerance ("Tolerance", Float) = 0.05')
 if world:
  s=s.replace('_LightMaskTex ("Light mask", 2D) = "black"','_LightMaskTex ("Light mask", 2D) = "white"').replace('_MaskWorldSize ("Mask size", Vector) = (1,1,0,0)','_MaskWorldSize ("Mask size", Vector) = (1920,1080,0,0)')
  s=s.replace('Blend One OneMinusSrcAlpha','Blend SrcAlpha OneMinusSrcAlpha')
  s=s.replace('float4 _MainTex_TexelSize, _MaskWorldOrigin, _MaskWorldSize;','float4 _MainTex_TexelSize, _MaskWorldOrigin, _MaskWorldSize;')
  # Native vertex: raw UV and world XY, no sprite vertex tint.
  s=s.replace('o.vertex=s.vertex; o.color=s.color; o.uv=s.texcoord;','o.vertex=UnityObjectToClipPos(v.vertex); o.color=_Color; o.uv=v.texcoord;')
  s=s.replace('mul(unity_ObjectToWorld,UnityFlipSprite(v.vertex,_Flip)).xy','mul(unity_ObjectToWorld,v.vertex).xy')
  start=s.index('   fixed4 c=SampleSpriteTexture(i.uv);')
  end=s.index('   float2 cell=i.uv',start)
  lines=['   fixed4 raw=tex2D(_MainTex,i.uv);','   fixed4 c=raw*_Color;','   float2 maskUV=(i.world-_MaskWorldOrigin.xy)/_MaskWorldSize.xy;','   float mask=tex2D(_LightMaskTex,maskUV).r;','   if(mask<=0.5) {']
  for idx,l in enumerate(letters):
   lines.append('     '+('if' if idx==0 else 'else if')+f' (distance(raw.rgb,_FromColor{l}.rgb)<_Tolerance) c=float4(_ToColor{l}.rgb,raw.a*_ToColor{l}.a);')
  lines.append('   }')
  s=s[:start]+'\n'.join(lines)+'\n'+s[end:]
  s=s.replace('dotMask))*c.a;','dotMask));')
 else:
  # Original UI shader samples raw RGBA and multiplies by vertex/material tint after palette matching.
  s=s.replace('o.uv=TRANSFORM_TEX(v.uv,_MainTex);','o.uv=v.uv;')
  start=s.index('  fixed4 c=tex2D(_MainTex,i.uv)')
  end=s.index('  float2 sourceCell=',start)
  lines=['  fixed4 raw=tex2D(_MainTex,i.uv);','  fixed4 c=raw;']
  for idx,l in enumerate(letters):
   lines.append('  '+('if' if idx==0 else 'else if')+f' (distance(raw.rgb,_FromColor{l}.rgb)<_Tolerance) c=float4(_ToColor{l}.rgb,raw.a*_ToColor{l}.a);')
  lines.append('  c*=i.color;')
  s=s[:start]+'\n'.join(lines)+'\n'+s[end:]
  s=s.replace('_ColorMask ("Color Mask", Float) = 15','_ColorMask ("Color Mask", Float) = 15\n _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)')
  s=s.replace('ZTest [unity_GUIZTestMode]','ZTest Always')
 p.write_text(s,encoding='utf-8')
print('Backup:',backup)

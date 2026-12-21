Shader "Hidden/Goose/GBCSwapUI" {
 Properties {
 [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
 _Color ("Tint", Color) = (1,1,1,1)
 _StencilComp ("Stencil Comparison", Float) = 8
 _Stencil ("Stencil ID", Float) = 0
 _StencilOp ("Stencil Operation", Float) = 0
 _StencilWriteMask ("Stencil Write Mask", Float) = 255
 _StencilReadMask ("Stencil Read Mask", Float) = 255
 _ColorMask ("Color Mask", Float) = 15
 _ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
 [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
 _Tolerance ("Tolerance", Float) = 0.05
 _FromColorA ("From A", Color) = (1,1,1,1)
 _ToColorA ("To A", Color) = (0,0,0,1)
 _FromColorB ("From B", Color) = (1,1,1,1)
 _ToColorB ("To B", Color) = (0,0,0,1)
 _FromColorC ("From C", Color) = (1,1,1,1)
 _ToColorC ("To C", Color) = (0,0,0,1)
 _FromColorD ("From D", Color) = (1,1,1,1)
 _ToColorD ("To D", Color) = (0,0,0,1)
 _FromColorE ("From E", Color) = (1,1,1,1)
 _ToColorE ("To E", Color) = (0,0,0,1)
 _FromColorF ("From F", Color) = (1,1,1,1)
 _ToColorF ("To F", Color) = (0,0,0,1)
 _FromColorG ("From G", Color) = (1,1,1,1)
 _ToColorG ("To G", Color) = (0,0,0,1)
 _FromColorH ("From H", Color) = (1,1,1,1)
 _ToColorH ("To H", Color) = (0,0,0,1)
 _FromColorI ("From I", Color) = (1,1,1,1)
 _ToColorI ("To I", Color) = (0,0,0,1)
 _FromColorJ ("From J", Color) = (1,1,1,1)
 _ToColorJ ("To J", Color) = (0,0,0,1)
 _FromColorK ("From K", Color) = (1,1,1,1)
 _ToColorK ("To K", Color) = (0,0,0,1)
 _FromColorL ("From L", Color) = (1,1,1,1)
 _ToColorL ("To L", Color) = (0,0,0,1)
 _FromColorM ("From M", Color) = (1,1,1,1)
 _ToColorM ("To M", Color) = (0,0,0,1)
 _FromColorN ("From N", Color) = (1,1,1,1)
 _ToColorN ("To N", Color) = (0,0,0,1)
 _FromColorO ("From O", Color) = (1,1,1,1)
 _ToColorO ("To O", Color) = (0,0,0,1)
 _FromColorP ("From P", Color) = (1,1,1,1)
 _ToColorP ("To P", Color) = (0,0,0,1)
 _FromColorQ ("From Q", Color) = (1,1,1,1)
 _ToColorQ ("To Q", Color) = (0,0,0,1)
 _FromColorR ("From R", Color) = (1,1,1,1)
 _ToColorR ("To R", Color) = (0,0,0,1)
 _FromColorS ("From S", Color) = (1,1,1,1)
 _ToColorS ("To S", Color) = (0,0,0,1)
 _FromColorT ("From T", Color) = (1,1,1,1)
 _ToColorT ("To T", Color) = (0,0,0,1)
 }
 SubShader {
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
 Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
 Cull Off Lighting Off ZWrite Off ZTest Always
 Blend SrcAlpha OneMinusSrcAlpha
 ColorMask [_ColorMask]
 Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
 #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
 #include "UnityCG.cginc"
 #include "UnityUI.cginc"
 sampler2D _MainTex;
 float4 _MainTex_ST,_MainTex_TexelSize,_Color,_TextureSampleAdd,_ClipRect;
 float _Tolerance;
 float _GooseGbcPaletteEnabled;
 float4 _FromColorA,_ToColorA;
 float4 _FromColorB,_ToColorB;
 float4 _FromColorC,_ToColorC;
 float4 _FromColorD,_ToColorD;
 float4 _FromColorE,_ToColorE;
 float4 _FromColorF,_ToColorF;
 float4 _FromColorG,_ToColorG;
 float4 _FromColorH,_ToColorH;
 float4 _FromColorI,_ToColorI;
 float4 _FromColorJ,_ToColorJ;
 float4 _FromColorK,_ToColorK;
 float4 _FromColorL,_ToColorL;
 float4 _FromColorM,_ToColorM;
 float4 _FromColorN,_ToColorN;
 float4 _FromColorO,_ToColorO;
 float4 _FromColorP,_ToColorP;
 float4 _FromColorQ,_ToColorQ;
 float4 _FromColorR,_ToColorR;
 float4 _FromColorS,_ToColorS;
 float4 _FromColorT,_ToColorT;
 struct appdata {float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct v2f {float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float4 local:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO};
 v2f vert(appdata v){
  v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
  o.local=v.vertex; o.vertex=UnityObjectToClipPos(v.vertex); o.color=v.color*_Color; o.uv=v.uv; return o;
 }
 float2 Integral(float2 x){return floor(x)*0.82+clamp(frac(x)-0.09,0.0,0.82);}
 float _GooseDMG;
 float3 GoosePalette(float3 rgb) {
   float3 perceptual=rgb;
   #ifndef UNITY_COLORSPACE_GAMMA
   perceptual=LinearToGammaSpace(saturate(rgb));
   #endif
   float l=saturate(dot(perceptual,float3(.299,.587,.114)));
   float t=saturate((l-.04)/.92);
   float3 darkest=float3(.105,.175,.075);
   float3 darkMid=float3(.265,.365,.165);
   float3 lightMid=float3(.495,.585,.285);
   float3 lightest=float3(.686,.765,.427);
   // More separation in dark/mid colors, less compression from the source palette.
   float3 dmg=t<.23?lerp(darkest,darkMid,t/.23):(t<.52?lerp(darkMid,lightMid,(t-.23)/.29):lerp(lightMid,lightest,(t-.52)/.48));
   #ifndef UNITY_COLORSPACE_GAMMA
   dmg=GammaToLinearSpace(dmg);
   #endif
   return lerp(rgb,dmg,saturate(_GooseDMG));
 }
 fixed4 frag(v2f i):SV_Target {
  fixed4 raw=tex2D(_MainTex,i.uv);
  fixed4 c=raw;
  if (distance(raw.rgb,_FromColorA.rgb)<_Tolerance) c=float4(_ToColorA.rgb,raw.a*_ToColorA.a);
  else if (distance(raw.rgb,_FromColorB.rgb)<_Tolerance) c=float4(_ToColorB.rgb,raw.a*_ToColorB.a);
  else if (distance(raw.rgb,_FromColorC.rgb)<_Tolerance) c=float4(_ToColorC.rgb,raw.a*_ToColorC.a);
  else if (distance(raw.rgb,_FromColorD.rgb)<_Tolerance) c=float4(_ToColorD.rgb,raw.a*_ToColorD.a);
  else if (distance(raw.rgb,_FromColorE.rgb)<_Tolerance) c=float4(_ToColorE.rgb,raw.a*_ToColorE.a);
  else if (distance(raw.rgb,_FromColorF.rgb)<_Tolerance) c=float4(_ToColorF.rgb,raw.a*_ToColorF.a);
  else if (distance(raw.rgb,_FromColorG.rgb)<_Tolerance) c=float4(_ToColorG.rgb,raw.a*_ToColorG.a);
  else if (distance(raw.rgb,_FromColorH.rgb)<_Tolerance) c=float4(_ToColorH.rgb,raw.a*_ToColorH.a);
  else if (distance(raw.rgb,_FromColorI.rgb)<_Tolerance) c=float4(_ToColorI.rgb,raw.a*_ToColorI.a);
  else if (distance(raw.rgb,_FromColorJ.rgb)<_Tolerance) c=float4(_ToColorJ.rgb,raw.a*_ToColorJ.a);
  else if (distance(raw.rgb,_FromColorK.rgb)<_Tolerance) c=float4(_ToColorK.rgb,raw.a*_ToColorK.a);
  else if (distance(raw.rgb,_FromColorL.rgb)<_Tolerance) c=float4(_ToColorL.rgb,raw.a*_ToColorL.a);
  else if (distance(raw.rgb,_FromColorM.rgb)<_Tolerance) c=float4(_ToColorM.rgb,raw.a*_ToColorM.a);
  else if (distance(raw.rgb,_FromColorN.rgb)<_Tolerance) c=float4(_ToColorN.rgb,raw.a*_ToColorN.a);
  else if (distance(raw.rgb,_FromColorO.rgb)<_Tolerance) c=float4(_ToColorO.rgb,raw.a*_ToColorO.a);
  else if (distance(raw.rgb,_FromColorP.rgb)<_Tolerance) c=float4(_ToColorP.rgb,raw.a*_ToColorP.a);
  else if (distance(raw.rgb,_FromColorQ.rgb)<_Tolerance) c=float4(_ToColorQ.rgb,raw.a*_ToColorQ.a);
  else if (distance(raw.rgb,_FromColorR.rgb)<_Tolerance) c=float4(_ToColorR.rgb,raw.a*_ToColorR.a);
  else if (distance(raw.rgb,_FromColorS.rgb)<_Tolerance) c=float4(_ToColorS.rgb,raw.a*_ToColorS.a);
  else if (distance(raw.rgb,_FromColorT.rgb)<_Tolerance) c=float4(_ToColorT.rgb,raw.a*_ToColorT.a);
  c*=i.color;
  float2 sourceCell=i.uv*abs(_MainTex_TexelSize.zw);
  // Sliced UI can stretch one source texel over hundreds of display pixels.
  // UI uses the title artwork's approximately 270-line display lattice instead.
  // Do not alter color sampling, sprite geometry, or world shader.
  float pitch=max(floor(_ScreenParams.y/270.0+0.5),2.0);
  float2 cell=i.vertex.xy/pitch;
  float2 span=float2(1.0,1.0)/pitch; cell=frac(cell);
  float2 coverage=saturate((Integral(cell+span*.5)-Integral(cell-span*.5))/span);
  float mask=coverage.x*coverage.y;
  c.rgb=GoosePalette(c.rgb);
  float dmgAmt=saturate(_GooseDMG); float gapBase=lerp(.64,.73,dmgAmt); float3 gapTint=lerp(float3(0,0,0),float3(.010,.012,.008),dmgAmt); c.rgb=saturate(lerp(c.rgb*gapBase+gapTint,c.rgb*lerp(1.0,1.02,dmgAmt),mask));
  #ifdef UNITY_UI_CLIP_RECT
  c.a*=UnityGet2DClipping(i.local.xy,_ClipRect);
  #endif
  #ifdef UNITY_UI_ALPHACLIP
  clip(c.a-.001);
  #endif
  return c;
 }
 ENDCG
 }
 }
 Fallback "UI/Default"
}


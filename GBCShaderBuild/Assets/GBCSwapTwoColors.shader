Shader "Hidden/Goose/GBCSwapTwoColors" {
 Properties {
 [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
 _Color ("Tint", Color) = (1,1,1,1)
 [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
 [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
 [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
 [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
 [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
 _LightMaskTex ("Light mask", 2D) = "white" {}
 _MaskWorldOrigin ("Mask origin", Vector) = (0,0,0,0)
 _MaskWorldSize ("Mask size", Vector) = (1920,1080,0,0)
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
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
 Cull Off Lighting Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex GbcVert
 #pragma fragment GbcFrag
 #pragma target 3.0
 #pragma multi_compile_instancing
 #pragma multi_compile_local _ PIXELSNAP_ON
 #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
 #include "UnitySprites.cginc"
 float4 _MainTex_TexelSize, _MaskWorldOrigin, _MaskWorldSize;
 sampler2D _LightMaskTex;
 float _Tolerance;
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
 struct gv { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
 gv GbcVert(appdata_t v) {
   v2f s=SpriteVert(v);
   gv o; UNITY_INITIALIZE_OUTPUT(gv,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   o.vertex=UnityObjectToClipPos(v.vertex); o.color=_Color; o.uv=v.texcoord;
   o.world=mul(unity_ObjectToWorld,v.vertex).xy;
   return o;
 }
 float2 GbcIntegral(float2 x) {
   return floor(x)*0.82+clamp(frac(x)-0.09,0.0,0.82);
 }
 float GbcCoverage(float2 cell) {
   float2 span=max(fwidth(cell),0.001);
   // Evaluate in local phase to prevent cancellation at large atlas coordinates.
   float2 phase=frac(cell);
   float2 cov=saturate((GbcIntegral(phase+span*0.5)-GbcIntegral(phase-span*0.5))/span);
   float2 pitch=1.0/span;
   // At noninteger or tiny projected texel sizes, reduce uneven contrast, not texture detail.
   float2 fractional=abs(pitch-floor(pitch+0.5));
   float2 stability=1.0-0.55*smoothstep(0.05,0.5,fractional);
   float2 resolved=smoothstep(1.25,2.5,pitch);
   cov=lerp(float2(0.82,0.82),cov,stability*resolved);
   return cov.x*cov.y;
 }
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
 fixed4 GbcFrag(gv i):SV_Target {
   fixed4 raw=tex2D(_MainTex,i.uv);
   fixed4 c=raw*_Color;
   float2 maskUV=(i.world-_MaskWorldOrigin.xy)/_MaskWorldSize.xy;
   float mask=tex2D(_LightMaskTex,maskUV).r;
   if(mask<=0.5) {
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
   }
   float2 cell=i.uv*abs(_MainTex_TexelSize.zw);
   float2 phase=frac(cell);
   float dotMask=GbcCoverage(cell);
   float3 lcd=GoosePalette(c.rgb);
   float dmgAmt=saturate(_GooseDMG); float gapBase=lerp(.64,.73,dmgAmt); float3 gapTint=lerp(float3(0,0,0),float3(.010,.012,.008),dmgAmt); c.rgb=saturate(lerp(lcd*gapBase+gapTint,lcd*lerp(1.0,1.02,dmgAmt),dotMask));
   return c;
 }
 ENDCG
 }
 }
 Fallback "Sprites/Default"
}


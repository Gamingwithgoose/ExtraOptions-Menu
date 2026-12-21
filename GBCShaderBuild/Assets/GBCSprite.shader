Shader "Hidden/Goose/GBCSprite" {
 Properties {
 [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
 _Color ("Tint", Color) = (1,1,1,1)
 [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
 [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
 [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
 [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
 [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
 }
 SubShader {
 Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
 Cull Off Lighting Off ZWrite Off Blend One OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex SpriteVert
 #pragma fragment GbcFrag
 #pragma target 3.0
 #pragma multi_compile_instancing
 #pragma multi_compile_local _ PIXELSNAP_ON
 #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
 #include "UnitySprites.cginc"
 float4 _MainTex_TexelSize;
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
 fixed4 GbcFrag(v2f i):SV_Target {
   fixed4 c=SampleSpriteTexture(i.texcoord)*i.color;
   float2 cell=i.texcoord*abs(_MainTex_TexelSize.zw);
   float2 phase=frac(cell);
   float dotMask=GbcCoverage(cell);
   float3 rgb=GoosePalette(c.rgb);
   float3 lcd=rgb;
   float dmgAmt=saturate(_GooseDMG); float3 gap=lcd*lerp(.64,.73,dmgAmt)+lerp(float3(0,0,0),float3(.010,.012,.008),dmgAmt);
   c.rgb=saturate(lerp(gap,lcd*lerp(1.0,1.02,dmgAmt),dotMask))*c.a;
   return c;
 }
 ENDCG
 }
 }
 Fallback "Sprites/Default"
}


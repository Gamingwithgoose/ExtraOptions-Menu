Shader "Hidden/Goose/GBCDotMatrix" {
 Properties { _MainTex ("Frame", 2D) = "white" {} _NativeHeight ("Native height", Float) = 270 _Gap ("Gap", Range(0,0.3)) = 0.10 }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 _MainTex_TexelSize;
 float _NativeHeight, _Gap;
 fixed4 frag(v2f_img i) : SV_Target {
   float2 outputSize = abs(_MainTex_TexelSize.zw);
   float2 sourceSize = float2(round(_NativeHeight*outputSize.x/outputSize.y),_NativeHeight);
   float2 cell = i.uv*sourceSize;
   float2 phase = frac(cell);
   float2 center = (floor(cell)+0.5)/sourceSize;
   float3 rgb = tex2D(_MainTex,i.uv).rgb;
   // Mild reflective LCD color response; do not tint the entire frame green.
   float3 lcd = rgb;
   float2 d = abs(phase-.5);
   float2 aa = max(fwidth(cell)*.45,.01);
   float2 coverage = 1-smoothstep((.5-_Gap)-aa,(.5-_Gap)+aa,d);
   float dotCoverage = coverage.x*coverage.y;
   float3 gap = lcd*.59;
   float3 dotColor = lcd;
   return float4(saturate(lerp(gap,dotColor,dotCoverage)),1);
 }
 ENDCG
 }
 }
 Fallback Off
}


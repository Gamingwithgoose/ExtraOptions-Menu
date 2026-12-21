//////////////////////////////////////////
//
// NOTE: This is *not* a valid shader file
//
///////////////////////////////////////////
Shader "Custom/SwapTwoColorsUI" {
Properties {
[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" { }
_Color ("Tint", Color) = (1,1,1,1)
_StencilComp ("Stencil Comparison", Float) = 8
_Stencil ("Stencil ID", Float) = 0
_StencilOp ("Stencil Operation", Float) = 0
_StencilWriteMask ("Stencil Write Mask", Float) = 255
_StencilReadMask ("Stencil Read Mask", Float) = 255
_ColorMask ("Color Mask", Float) = 15
_ClipRect ("Clip Rect", Vector) = (-32767,-32767,32767,32767)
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
_Tolerance ("Color Match Tolerance", Range(0, 1)) = 0.05
}
SubShader {
 LOD 100
 Tags { "CanUseSpriteAtlas" = "true" "IGNOREPROJECTOR" = "true" "PreviewType" = "Plane" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
 Pass {
  LOD 100
  Tags { "CanUseSpriteAtlas" = "true" "IGNOREPROJECTOR" = "true" "PreviewType" = "Plane" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha, SrcAlpha OneMinusSrcAlpha
  ColorMask 0 0
  ZTest Off
  ZWrite Off
  Cull Off
  Stencil {
   ReadMask 0
   WriteMask 0
   Comp Disabled
   Pass Keep
   Fail Keep
   ZFail Keep
  }
  GpuProgramID 23485
}
}
}
using UnityEditor;
using UnityEngine;
using System.IO;
public static class BuildGbcBundle {
 public static void Build() {
  var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/GBCSprite.shader");
  if(shader==null || ShaderUtil.ShaderHasError(shader)) throw new System.Exception("GBC shader failed");
  var custom=AssetDatabase.LoadAssetAtPath<Shader>("Assets/GBCSwapTwoColors.shader"); if(custom==null||ShaderUtil.ShaderHasError(custom))throw new System.Exception("Custom shader failed");
  var ui=AssetDatabase.LoadAssetAtPath<Shader>("Assets/GBCSwapUI.shader"); if(ui==null||ShaderUtil.ShaderHasError(ui))throw new System.Exception("UI shader failed");
  string output=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"BundleOutput");
  Directory.CreateDirectory(output);
  var build=new AssetBundleBuild {assetBundleName="goose-gbc",assetNames=new[]{"Assets/GBCSprite.shader","Assets/GBCSwapTwoColors.shader","Assets/GBCSwapUI.shader"}};
  if(BuildPipeline.BuildAssetBundles(output,new[]{build},BuildAssetBundleOptions.ForceRebuildAssetBundle,BuildTarget.StandaloneWindows64)==null) throw new System.Exception("Bundle build failed");
 }
}

using System;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Goose.Monsterpatch.ExtraOptions
{
    public static class RetroModes
    {
        static int mode=-1;
        static object bundle, spriteShader, customShader, uiShader; static bool subscribed, renderError; static int lastScene=int.MinValue, lastFrame=-1, measuredMode=-1; static Func<int> frameCount; static Func<float> frameDelta; static MethodInfo getScene; static PropertyInfo sceneHandle; static readonly double[] timings=new double[4096]; static int samples; static double elapsed; static int warmup; static readonly System.Collections.Generic.Dictionary<object,object> originalShaders=new System.Collections.Generic.Dictionary<object,object>();
        static readonly string[] Labels={"None","DMG Filter","GBC Filter"};
        static Type T(string n)=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(n,false)).FirstOrDefault(t=>t!=null);
        static object Call(Type t,object o,string n,Type[] p,params object[] a)=>t.GetMethod(n,BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance,null,p,null).Invoke(o,a);
        static void Prop(object o,string n,object v)=>o.GetType().GetProperty(n).SetValue(o,v,null);
        static object Get(object o,string n)=>o.GetType().GetProperty(n).GetValue(o,null);
        static FieldInfo Field(object o,string n)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        static Type Pref=>T("UnityEngine.PlayerPrefs");
        static int Read(string key,int def)=>(int)Call(Pref,null,"GetInt",new[]{typeof(string),typeof(int)},key,def);
        static void Write(string key,int val)=>Call(Pref,null,"SetInt",new[]{typeof(string),typeof(int)},key,val);
        static void Init(){if(mode<0)mode=Math.Max(0,Math.Min(2,Read("GooseRetroMode",Read("RetroFilter",0)==1?1:0)));}
        public static void Patch(AssemblyDefinition a)
        {
            var t=a.MainModule.Types.FirstOrDefault(x=>x.Name=="OptionsMenuScript");
            if(t==null)return;
            // Keep native method callable but force legacy effect off on every invocation.
            var legacy=a.MainModule.Types.FirstOrDefault(x=>x.Name=="RetroFilter");
            var apply=legacy?.Methods.FirstOrDefault(x=>x.Name=="Apply"&&x.HasBody&&x.Parameters.Count==1);
            if(apply!=null){
                var il=apply.Body.GetILProcessor();var first=apply.Body.Instructions[0];
                il.InsertBefore(first,Instruction.Create(OpCodes.Ldc_I4_0));
                il.InsertBefore(first,Instruction.Create(OpCodes.Starg,apply.Parameters[0]));
            }
            // Texture-space filters: no camera postprocess injection.
            foreach(var name in new[]{"RetroFilterLeft","RetroFilterRight"})
            {
                var f=t.Methods.FirstOrDefault(x=>x.Name==name&&x.HasBody&&x.Parameters.Count==0);
                if(f==null)continue;
                f.Body.ExceptionHandlers.Clear();f.Body.Instructions.Clear();f.Body.Variables.Clear();
                var il=f.Body.GetILProcessor();
                il.Append(Instruction.Create(OpCodes.Ldarg_0));il.Append(Instruction.Create(name.EndsWith("Left")?OpCodes.Ldc_I4_M1:OpCodes.Ldc_I4_1));
                il.Append(Instruction.Create(OpCodes.Call,t.Module.ImportReference(typeof(RetroModes).GetMethod(nameof(Cycle)))));il.Append(Instruction.Create(OpCodes.Ret));
            }
            foreach(var name in new[]{"RefreshUI","Start"})
            {
                var f=t.Methods.FirstOrDefault(x=>x.Name==name&&x.HasBody&&x.Parameters.Count==0);if(f==null)continue;
                var il=f.Body.GetILProcessor();
                foreach(var ret in f.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret).ToArray()){
                    ret.OpCode=OpCodes.Ldarg_0;
                    var call=Instruction.Create(OpCodes.Call,t.Module.ImportReference(typeof(RetroModes).GetMethod(name=="Start"?nameof(Startup):nameof(Refresh))));
                    il.InsertAfter(ret,call);il.InsertAfter(call,Instruction.Create(OpCodes.Ret));
                }
            }
        }
        public static void Startup(object menu){try{Init();Subscribe();Apply(menu);Refresh(menu);}catch(Exception e){Console.WriteLine("[Retro modes] "+e);}}
        public static void Refresh(object menu){try{Init();var text="Filter: "+Labels[mode];var label=Field(menu,"retroFilterText")?.GetValue(menu);if(label!=null)Prop(label,"text",text);Goose.Monsterpatch.OptionsMenuLayoutPatcher.OptionsMenuLayoutPatcher.RuntimeRefreshRetroLabel(menu,text);}catch(Exception e){Console.WriteLine("[Retro modes] "+e);}}
        public static void Cycle(object menu,int delta){try{if(menu.GetType().GetProperty("JustOpened",BindingFlags.Instance|BindingFlags.NonPublic)?.GetValue(menu,null) is bool opening && opening)return;Init();mode=(mode+delta+3)%3;Call(menu.GetType(),menu,"PlayClickSFX",Type.EmptyTypes);Apply(menu);Write("GooseRetroMode",mode);Write("RetroFilter",0);Call(Pref,null,"Save",Type.EmptyTypes);Call(menu.GetType(),menu,"RefreshUI",Type.EmptyTypes);}catch(Exception e){Console.WriteLine("[Retro modes] "+e);}}
        static void Apply(object menu)
        {
            Field(menu,"retroFilter")?.SetValue(menu,false);
            var native=T("RetroFilter");if(native!=null)Call(native,null,"Apply",new[]{typeof(bool)},false);
            Subscribe();
            renderError=false; RestoreShaders(); RestoreTextColors(); SetPalette(); if(mode!=0)ScanMaterials(); RefreshCanvases(); pendingRefresh=2;
            ResetTiming(); lastScene=SceneHandle();
        }
        static void Subscribe()
        {
            if(subscribed)return;
            var camera=T("UnityEngine.Camera");var evt=camera.GetEvent("onPreCull",BindingFlags.Public|BindingFlags.Static);
            // Unity Camera.onPreCull is a public delegate field in some versions.
            var method=typeof(RetroModes).GetMethod(nameof(BeforeCamera));
            if(evt!=null)evt.AddEventHandler(null,Delegate.CreateDelegate(evt.EventHandlerType,method));
            else {var f=camera.GetField("onPreCull",BindingFlags.Public|BindingFlags.Static);if(f==null)throw new MissingFieldException("Camera.onPreCull");f.SetValue(null,Delegate.Combine((Delegate)f.GetValue(null),Delegate.CreateDelegate(f.FieldType,method)));}
            subscribed=true;
        }
        static int SceneHandle()
        {
            if(getScene==null){var sm=T("UnityEngine.SceneManagement.SceneManager");getScene=sm.GetMethod("GetActiveScene",Type.EmptyTypes);}
            var scene=getScene.Invoke(null,null);
            if(sceneHandle==null)sceneHandle=scene.GetType().GetProperty("handle");
            return (int)sceneHandle.GetValue(scene,null);
        }
        static void ResetTiming(){samples=0;elapsed=0;warmup=60;measuredMode=mode;}
        static void RecordTiming()
        {
            if(frameCount==null){
                var time=T("UnityEngine.Time");
                frameCount=(Func<int>)Delegate.CreateDelegate(typeof(Func<int>),time.GetProperty("frameCount").GetGetMethod());
                frameDelta=(Func<float>)Delegate.CreateDelegate(typeof(Func<float>),time.GetProperty("unscaledDeltaTime").GetGetMethod());
            }
            int frame=frameCount();if(frame==lastFrame)return;lastFrame=frame;
            if(measuredMode!=mode)ResetTiming();
            if(warmup>0){warmup--;return;}
            double ms=frameDelta()*1000.0;
            if(ms<=0)return;
            timings[samples++]=ms;elapsed+=ms;
            if(elapsed<10000&&samples<timings.Length)return;
            Array.Sort(timings,0,samples);
            int over25=0,over50=0;
            for(int j=0;j<samples;j++){if(timings[j]>25)over25++;if(timings[j]>50)over50++;}
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,"[GBC PERF] mode={0} frames={1} fps={2:F1} median={3:F2}ms p95={4:F2}ms p99={5:F2}ms max={6:F2}ms over25ms={7} over50ms={8}",Labels[mode],samples,1000*samples/elapsed,timings[(samples-1)/2],timings[(int)((samples-1)*.95)],timings[(int)((samples-1)*.99)],timings[samples-1],over25,over50));
            samples=0;elapsed=0;
        }
        public static void BeforeCamera(object camera)
        {
            try {
                if(mode<0)return;
                int previous=lastFrame;
                RecordTiming();
                if(lastFrame==previous)return; if(pendingRefresh>0){pendingRefresh--; if(pendingRefresh==0){if(mode!=0)ScanMaterials(); RefreshCanvases();}} if(lastFrame%60!=0)return;
                // Scene changes only; no global renderer scan on a timer.
                int scene=SceneHandle();
                if(scene!=lastScene){
                    lastScene=scene;ResetTiming();
                    if(mode!=0&&!renderError)ScanMaterials(); RefreshCanvases();
                }
            }catch(Exception e){if(!diagError){diagError=true;Console.WriteLine("[GBC PERF] diagnostic: "+e);}}
        }
        static readonly System.Collections.Generic.Dictionary<object,object> originalTextColors=new System.Collections.Generic.Dictionary<object,object>();
        static object MapTextColor(object c)
        {
            var ct=c.GetType();
            float r=(float)ct.GetField("r").GetValue(c), g=(float)ct.GetField("g").GetValue(c), b=(float)ct.GetField("b").GetValue(c), a=(float)ct.GetField("a").GetValue(c);
            float l=Math.Max(0f,Math.Min(1f,r*.299f+g*.587f+b*.114f));
            float t=Math.Max(0f,Math.Min(1f,(l-.04f)/.92f));
            float x,y,z;
            if(t<.23f){float q=t/.23f;x=.105f+.160f*q;y=.175f+.190f*q;z=.075f+.090f*q;}
            else if(t<.52f){float q=(t-.23f)/.29f;x=.265f+.230f*q;y=.365f+.220f*q;z=.165f+.120f*q;}
            else{float q=(t-.52f)/.48f;x=.495f+.191f*q;y=.585f+.180f*q;z=.285f+.142f*q;}
            return Activator.CreateInstance(ct,x,y,z,a);
        }
        static void TintText(object g)
        {
            if(mode!=1||g.GetType().FullName!="TMPro.TextMeshProUGUI"||originalTextColors.ContainsKey(g))return;
            var c=Get(g,"color");if(c==null)return;
            originalTextColors.Add(g,c);
            Prop(g,"color",MapTextColor(c));
        }
        static void RestoreTextColors()
        {
            foreach(var kv in originalTextColors.ToArray()){
                try{if(kv.Key!=null&&!kv.Key.Equals(null))Prop(kv.Key,"color",kv.Value);}
                catch(Exception e){Console.WriteLine("[DMG text] restore: "+e.GetBaseException().Message);}
            }
            originalTextColors.Clear();
        }
        static int pendingRefresh;
        static void SetPalette()
        {
            var shader=T("UnityEngine.Shader");
            Call(shader,null,"SetGlobalFloat",new[]{typeof(string),typeof(float)},"_GooseDMG",mode==1?1f:0f);
            Console.WriteLine("[Retro modes] applied "+Labels[mode]);
        }
        static void RefreshCanvases()
        {
            try {
                var graphic=T("UnityEngine.UI.Graphic");
                var resources=T("UnityEngine.Resources");
                var all=(Array)Call(resources,null,"FindObjectsOfTypeAll",new[]{typeof(Type)},graphic);
                int count=0;
                foreach(var g in all){
                    try{
                        if(g==null||g.Equals(null))continue;
                        var go=Get(g,"gameObject"); if(!(bool)Get(go,"activeInHierarchy"))continue;
                        var scene=Get(go,"scene");
                        if(!(bool)Call(scene.GetType(),scene,"IsValid",Type.EmptyTypes)||!(bool)Get(scene,"isLoaded"))continue;
                        Call(graphic,g,"SetMaterialDirty",Type.EmptyTypes); count++;
                    }catch(Exception e){Console.WriteLine("[Retro refresh] graphic: "+e.GetBaseException().Message);}
                }
                Call(T("UnityEngine.Canvas"),null,"ForceUpdateCanvases",Type.EmptyTypes);
                Console.WriteLine("[Retro refresh] active graphics="+count);
            }catch(Exception e){Console.WriteLine("[Retro refresh] "+e.GetBaseException().Message);}
        }
        static bool diagError;
        static void RestoreShaders()
        {
            foreach(var kv in originalShaders.ToArray()){
                try{if(kv.Key!=null&&!kv.Key.Equals(null)&&(Equals(Get(kv.Key,"shader"),spriteShader)||Equals(Get(kv.Key,"shader"),customShader)||Equals(Get(kv.Key,"shader"),uiShader)))Prop(kv.Key,"shader",kv.Value);}catch(Exception e){Console.WriteLine("[GBC UV] restore: "+e.Message);}
            }
            originalShaders.Clear();

        }
        static void ScanMaterials()
        {
            if(renderError)return;
            try{
                var scanWatch=System.Diagnostics.Stopwatch.StartNew(); var replacement=SpriteShader();
                var custom=CustomShader();
                var resources=T("UnityEngine.Resources");
                var renderer=T("UnityEngine.Renderer");
                var all=(Array)Call(resources,null,"FindObjectsOfTypeAll",new[]{typeof(Type)},renderer);
                foreach(var item in all){
                    if(item==null||item.Equals(null))continue;
                    string kind=item.GetType().FullName;
                    if(kind!="UnityEngine.SpriteRenderer"&&kind!="UnityEngine.Tilemaps.TilemapRenderer")continue;
                    var go=Get(item,"gameObject");
                    var scene=Get(go,"scene");
                    if(scene==null||!(bool)Call(scene.GetType(),scene,"IsValid",Type.EmptyTypes)||!(bool)Get(scene,"isLoaded"))continue;
                    var mats=(Array)Get(item,"sharedMaterials");
                    if(mats==null)continue;
                    foreach(var mat in mats){
                        if(mat==null||mat.Equals(null)||originalShaders.ContainsKey(mat))continue;
                        var shader=Get(mat,"shader");
                        if(shader==null||shader.Equals(null))continue;
                        // Never replace native palette/light-mask/UI shaders with a generic sprite shader.
                        var name=Get(shader,"name") as string ?? "";
                        object chosen=null;
                        if(name=="Sprites/Default")chosen=replacement;
                        else if(name.IndexOf("Swap",StringComparison.OrdinalIgnoreCase)>=0&&name.IndexOf("UI",StringComparison.OrdinalIgnoreCase)<0&&HasProperty(mat,"_LightMaskTex")&&HasProperty(mat,"_FromColorT"))chosen=custom;
                        if(chosen==null)continue;
                        Console.WriteLine("[GBC UV] replacing "+name);
                        originalShaders.Add(mat,shader);
                        Prop(mat,"shader",chosen);
                    }
                }
                InventoryUI();
                Console.WriteLine("[GBC PERF] scan ms="+scanWatch.Elapsed.TotalMilliseconds.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+" renderers="+all.Length);
                if(!scanLogged||lastCount!=originalShaders.Count){scanLogged=true;lastCount=originalShaders.Count;Console.WriteLine("[GBC UV] eligible materials="+lastCount);}
            }catch(Exception e){renderError=true;RestoreShaders();Console.WriteLine("[GBC UV] material fallback: "+e);}
        }
        static void InventoryUI()
        {
            try{
                var graphic=T("UnityEngine.UI.Graphic");
                if(graphic==null)return;
                var resources=T("UnityEngine.Resources");
                var all=(Array)Call(resources,null,"FindObjectsOfTypeAll",new[]{typeof(Type)},graphic);
                var counts=new System.Collections.Generic.Dictionary<string,int>();
                var ui=LoadUIShader(); var changed=0;
                foreach(var g in all){ try {
                    if(g==null||g.Equals(null))continue;
                    var go=Get(g,"gameObject");var scene=Get(go,"scene");
                    if(!(bool)Call(scene.GetType(),scene,"IsValid",Type.EmptyTypes)||!(bool)Get(scene,"isLoaded"))continue;
                    TintText(g);
                    var mat=Get(g,"material");if(mat==null||mat.Equals(null))continue;
                    var sh=Get(mat,"shader");if(sh==null||sh.Equals(null))continue;
                    var key=g.GetType().FullName+" | "+Get(sh,"name");
                    if(!counts.ContainsKey(key))counts[key]=0;
                    counts[key]++;
                    if((g.GetType().FullName=="UnityEngine.UI.Image"||g.GetType().FullName=="UnityEngine.UI.RawImage")&&string.Equals(Get(sh,"name") as string,"Custom/SwapTwoColorsUI",StringComparison.Ordinal)&&!originalShaders.ContainsKey(mat)){
                        originalShaders.Add(mat,sh);
                        Prop(mat,"shader",ui);
                        changed++;
                    }
                }catch(Exception e){Console.WriteLine("[GBC UI] graphic skipped: "+e.GetBaseException().Message);}}
                Console.WriteLine("[DMG text] recolored labels="+originalTextColors.Count);
                Console.WriteLine("[GBC UI] replaced shared palette UI materials="+changed);
                foreach(var kv in counts.OrderBy(x=>x.Key))Console.WriteLine("[GBC UI] "+kv.Key+" count="+kv.Value);
            }catch(Exception e){Console.WriteLine("[GBC UI] inventory: "+e.Message);}
        }
        static bool scanLogged;
        static int lastCount;
        static bool HasProperty(object mat,string name)=>(bool)Call(mat.GetType(),mat,"HasProperty",new[]{typeof(string)},name);
        static object LoadUIShader()
        {
            if(uiShader!=null)return uiShader;
            SpriteShader();
            var ab=T("UnityEngine.AssetBundle");var st=T("UnityEngine.Shader");
            uiShader=Call(ab,bundle,"LoadAsset",new[]{typeof(string),typeof(Type)},"Assets/GBCSwapUI.shader",st);
            if(uiShader==null||!(Get(uiShader,"isSupported") is bool ok)||!ok)throw new InvalidOperationException("GBC UI shader unsupported");
            return uiShader;
        }
        static object CustomShader()
        {
            if(customShader!=null)return customShader;
            SpriteShader();
            var ab=T("UnityEngine.AssetBundle");var st=T("UnityEngine.Shader");
            customShader=Call(ab,bundle,"LoadAsset",new[]{typeof(string),typeof(Type)},"Assets/GBCSwapTwoColors.shader",st);
            if(customShader==null||!(Get(customShader,"isSupported") is bool ok)||!ok)throw new InvalidOperationException("Custom GBC shader unsupported");
            return customShader;
        }
        static object SpriteShader()
        {
            if(spriteShader!=null)return spriteShader;
            byte[] bytes;
            using(var stream=typeof(RetroModes).Assembly.GetManifestResourceStream("Goose.GBC.bundle")){
                if(stream==null)throw new InvalidOperationException("GBC bundle missing");
                using(var ms=new System.IO.MemoryStream()){stream.CopyTo(ms);bytes=ms.ToArray();}
            }
            var ab=T("UnityEngine.AssetBundle");
            bundle=Call(ab,null,"LoadFromMemory",new[]{typeof(byte[]),typeof(uint)},bytes,0u);
            if(bundle==null)throw new InvalidOperationException("GBC bundle load failed");
            var shaderType=T("UnityEngine.Shader");
            spriteShader=Call(ab,bundle,"LoadAsset",new[]{typeof(string),typeof(Type)},"Assets/GBCSprite.shader",shaderType);
            if(spriteShader==null||!(Get(spriteShader,"isSupported") is bool ok)||!ok)throw new InvalidOperationException("GBC sprite shader unsupported");
            Console.WriteLine("[GBC UV] shader loaded");
            return spriteShader;
        }
    }
}
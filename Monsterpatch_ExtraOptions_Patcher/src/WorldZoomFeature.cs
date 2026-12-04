using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Goose.Monsterpatch.SatsRatesPatcher
{
    // Reflection-only: do not load Unity or the game during preloader initialization.
    public static partial class SatsRatesPatcher
    {
        private const string ZoomRow = "worldZoom";
        private const float ExpandedViewMultiplier = 1.5f; // Half of the previous additional zoom; retain the 2x menu label.
        private static int zoom = 1;
        private static object activeGame, camera, canvas;
        private static float normalSize;
        private static bool normalMsaa, applied, zoomErrorLogged;
        private static float lastAspect, lastSize;
        private static object maskSync, maskCamera; private static float maskNormalSize, maskLastAspect; private static bool maskChanged;
        private static readonly Dictionary<object, object> positions = new Dictionary<object, object>();
        private static readonly Dictionary<object, object> sizes = new Dictionary<object, object>();
        private static readonly Dictionary<object, object> scales = new Dictionary<object, object>();
        private static object day, sats, location, mainMenu, team, dialogue, choice, options;
        public static void InitializeZoom()
        {
            try { foreach(var line in File.ReadAllLines(GetConfigPath())) { var parts=line.Split(new[]{'='},2); if(parts.Length==2 && parts[0].Trim()=="WorldZoomMultiplier") zoom=parts[1].Trim()=="2"?2:1; } } catch { }
        }
        public static void PatchZoom(AssemblyDefinition a)
        {
            var m=a.MainModule;
            var opt=m.Types.Single(t=>t.Name=="OptionsMenuScript");
            if(_patchOptionsMenu && Goose.Monsterpatch.OptionsMenuLayoutPatcher.OptionsMenuLayoutPatcher.CategoriesEnabled)
            {
                Post(opt,"RefreshUI",nameof(EnsureZoomRow));
                foreach(var n in new[]{"FilterLeft","FilterRight"}) {
                    var f=opt.Methods.Single(x=>x.Name==n&&x.HasBody);var il=f.Body.GetILProcessor();var first=f.Body.Instructions[0];
                    il.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_0));il.InsertBefore(first,Instruction.Create(OpCodes.Call,ImportRuntimeMethod(m,nameof(HandleZoom))));il.InsertBefore(first,Instruction.Create(OpCodes.Brfalse,first));il.InsertBefore(first,Instruction.Create(OpCodes.Ret));
                }
            }
            Post(m.Types.Single(t=>t.Name=="GameScript"),"Start",nameof(CaptureZoomGame));
            Post(m.Types.Single(t=>t.Name=="CameraFollow"),"LateUpdate",nameof(UpdateZoom));
        }
        private static void Post(TypeDefinition t,string name,string hook)
        {
            var f=t.Methods.Single(x=>x.Name==name&&x.HasBody&&x.Parameters.Count==0);var il=f.Body.GetILProcessor();
            foreach(var ret in f.Body.Instructions.Where(x=>x.OpCode==OpCodes.Ret).ToArray()) { ret.OpCode=OpCodes.Ldarg_0;var call=Instruction.Create(OpCodes.Call,ImportRuntimeMethod(t.Module,hook));il.InsertAfter(ret,call);il.InsertAfter(call,Instruction.Create(OpCodes.Ret)); }
        }
        public static void EnsureZoomRow(object menu)
        {
            try {var filter=GetFilterRow(menu);var root=GetParent(filter);if(root==null)return;var row=TransformFind(root,ZoomRow);if(row==null){var clone=InstantiateUnder(GetGameObject(filter),root);if(clone==null)return;SetUnityName(clone,ZoomRow);row=GetTransform(clone);SetActive(GetGameObject(row),false);}SetRowText(row,"World Zoom: "+zoom+"x");} catch(Exception e){Console.WriteLine("[Extra Options Zoom] Row: "+e.Message);}
        }
        public static bool HandleZoom(object menu)
        {
            if(!IsTransformUnderNamedAncestor(GetTransform(GetCurrentSelectedGameObject()),ZoomRow))return false;
            zoom=zoom==1?2:1;
            try {var path=GetConfigPath();var lines=File.ReadAllLines(path).ToList();int i=lines.FindIndex(l=>l.TrimStart().StartsWith("WorldZoomMultiplier",StringComparison.Ordinal));if(i>=0)lines[i]="WorldZoomMultiplier = "+zoom;else{lines.Add("");lines.Add("[World Zoom]");lines.Add("WorldZoomMultiplier = "+zoom);}File.WriteAllLines(path,lines); }catch(Exception e){Console.WriteLine("[Extra Options Zoom] Config: "+e.Message);}
            EnsureZoomRow(menu);return true;
        }
        private static bool Alive(object o){return o!=null&&!o.Equals(null);}
        private static object RectOf(object o){var t=GetTransform(o);return Alive(t)&&t.GetType().Name=="RectTransform"?t:null;}
        private static float V(object o,string key)=>GetVectorComponent(o,key);
        private static object Vec(object original,float x,float y,float z=0)=>MakeVector(original.GetType(),x,y,z);
        private static void Remember(object t){if(Alive(t)&&!positions.ContainsKey(t)){positions[t]=GetProp(t,"anchoredPosition");sizes[t]=GetProp(t,"sizeDelta");scales[t]=GetProp(t,"localScale");}}
        private static void Restore()
        {
            if(!applied)return;
            RestoreLightMask();
            if(Alive(camera)){SetProp(camera,"orthographicSize",normalSize);SetProp(camera,"allowMSAA",normalMsaa);}
            foreach(var kv in positions)if(Alive(kv.Key)){SetProp(kv.Key,"anchoredPosition",kv.Value);SetProp(kv.Key,"sizeDelta",sizes[kv.Key]);SetProp(kv.Key,"localScale",scales[kv.Key]);}
            positions.Clear();sizes.Clear();scales.Clear();applied=false;lastSize=0;
        }
        public static void CaptureZoomGame(object game){try{Restore();activeGame=game;camera=null;canvas=null;maskSync=null;maskCamera=null;maskChanged=false;}catch(Exception e){Console.WriteLine("[Extra Options Zoom] Reset: "+e.Message);}}
        private static object FindCanvas(object g){object t=GetTransform(GetField(g,"menuTop"));while(Alive(t)){var c=GetComponentByTypeName(t,"UnityEngine.Canvas");if(Alive(c)&&GetProp(c,"renderMode")?.ToString()=="WorldSpace")return t;t=GetParent(t);}return null;}
        private static void Offset(object t,float dx,float dy,float factor,bool resize=false){if(!Alive(t))return;Remember(t);var p=positions[t];var scale=scales[t];if(p==null||scale==null)return;SetProp(t,"anchoredPosition",Vec(p,V(p,"x")*factor+dx,V(p,"y")*factor+dy));SetProp(t,"localScale",Vec(scale,V(scale,"x")*factor,V(scale,"y")*factor,V(scale,"z")));}
        private static void BindUi(object g){var top=GetTransform(GetField(g,"menuTop"));day=RectOf(TransformFind(top,"menuDaytime"));sats=RectOf(TransformFind(top,"menuSats"));location=RectOf(GetField(g,"menuLocation"));mainMenu=RectOf(GetField(g,"menuMain"));team=RectOf(GetField(g,"panelTeamPreview"));var d=GetTransform(GetField(g,"dialogueManager"));dialogue=RectOf(TransformFind(d,"menuDialogue"));choice=RectOf(TransformFind(d,"menuChoice"));options=RectOf(GetField(g,"menuOptions"));}
        // The light mask is rendered by a separate orthographic camera. Keep its coverage
        // proportional to the original projection; refresh the native shader mapping even
        // when the camera position is unchanged (zoom toggles and stationary players).
        private static void RefreshLightMask()
        {
            if(!Alive(maskSync)||!Alive(maskCamera))return;
            var p=GetProp(GetTransform(maskCamera),"position");
            var field=maskSync.GetType().GetField("lastCamPos",BindingFlags.Instance|BindingFlags.NonPublic);
            if(field!=null&&p!=null)field.SetValue(maskSync,Vec(p,float.NaN,float.NaN,float.NaN));
            InvokeNoArg(maskSync,"Update");
        }
        private static void SyncLightMask()
        {
            if(!Alive(maskSync)||!Alive(maskCamera))
            {
                var t=FindType("LightMaskMaterialSync");var u=FindType("UnityEngine.Object");if(t==null||u==null)return;
                var find=u.GetMethod("FindObjectOfType",new[]{typeof(Type)});if(find==null)return;
                maskSync=find.Invoke(null,new object[]{t});if(!Alive(maskSync))return;
                maskCamera=GetField(maskSync,"lightMaskCamera");if(!Alive(maskCamera))return;
                maskNormalSize=(float)GetProp(maskCamera,"orthographicSize");maskChanged=false;
            }
            float wanted=maskNormalSize*ExpandedViewMultiplier;
            float aspect=(float)GetProp(maskCamera,"aspect");
            if(!maskChanged||Math.Abs((float)GetProp(maskCamera,"orthographicSize")-wanted)>0.0001f||aspect!=maskLastAspect)
            {
                SetProp(maskCamera,"orthographicSize",wanted);maskChanged=true;maskLastAspect=aspect;
            }
            // CameraFollow runs after Update. Refresh once the camera's final position is known.
            RefreshLightMask();
        }
        private static void RestoreLightMask()
        {
            if(!maskChanged)return;
            if(Alive(maskCamera)){SetProp(maskCamera,"orthographicSize",maskNormalSize);RefreshLightMask();}
            maskChanged=false;
        }
        public static void UpdateZoom(object follow)
        {
            try {
                if(!Alive(activeGame)){Restore();return;}
                if(!Alive(GetField(activeGame,"playerObj"))||!(GetProp(GetGameObject(activeGame),"activeInHierarchy") is bool active)||!active){Restore();return;}
                var cam=GetComponentByTypeName(follow,"UnityEngine.Camera");if(!Alive(cam)||!(GetProp(cam,"orthographic") is bool ortho)||!ortho){Restore();return;}
                var state=GetField(FindType("MenuScript"),"gameState")?.ToString();
                var target=GetField(follow,"target");var pos=Alive(target)?GetProp(target,"position"):null;
                bool indoor=GetProp(activeGame,"PlayerIndoors") is bool inside&&inside;
                var camPos=GetProp(GetTransform(cam),"position");
                bool battle=state=="Battle"||(pos!=null&&V(pos,"y")< -40f)||(camPos!=null&&V(camPos,"y")< -40f);
                // A destroyed capture target must not reset world zoom.
                if(zoom!=2||indoor||battle){Restore();return;}
                if(!Equals(camera,cam)){Restore();camera=cam;canvas=null;}
                if(!applied){canvas=FindCanvas(activeGame);if(!Alive(canvas))return;normalSize=(float)GetProp(cam,"orthographicSize");if(normalSize<=0)return;normalMsaa=(bool)GetProp(cam,"allowMSAA");BindUi(activeGame);applied=true;}
                float size=normalSize*ExpandedViewMultiplier,aspect=(float)GetProp(cam,"aspect");
                if(Math.Abs((float)GetProp(cam,"orthographicSize")-size)>0.0001f)SetProp(cam,"orthographicSize",size);
                if((bool)GetProp(cam,"allowMSAA"))SetProp(cam,"allowMSAA",false);
                // The world-space canvas shares the camera projection. Scale its root to retain every native UI panel, margin and text size, including dynamically created menus.
                // The canvas itself is restored exactly on every transition back to vanilla.
                if(lastSize!=size||lastAspect!=aspect){Remember(canvas);var sc=scales[canvas];SetProp(canvas,"localScale",Vec(sc,V(sc,"x")*ExpandedViewMultiplier,V(sc,"y")*ExpandedViewMultiplier,V(sc,"z")));lastSize=size;lastAspect=aspect;}
                SyncLightMask();
            }catch(Exception e){try{Restore();}catch{}if(!zoomErrorLogged){zoomErrorLogged=true;Console.WriteLine("[Extra Options Zoom] Disabled after error: "+e); }zoom=1;}
        }
    }
}

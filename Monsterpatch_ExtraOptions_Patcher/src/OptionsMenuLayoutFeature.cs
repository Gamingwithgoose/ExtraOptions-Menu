using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace Goose.Monsterpatch.OptionsMenuLayoutPatcher
{
    public static class OptionsMenuLayoutPatcher
    {
        private const string PatcherName="Monsterpatch Extra Options - Layout";
        private const string PatcherVersion="v0.3.3";
        private const string ConfigFileName="goose.monsterpatch.extraoptions.cfg";
        private static bool _enabled=true; public static bool CategoriesEnabled=>_enabled;
        private static bool _initialized;


        // TargetDLLs is owned by Monsterpatch_ExtraOptions_Patcher.
        public static void InitializeFeature(){LoadConfig(); Log($"{PatcherName} {PatcherVersion} loaded. Enabled={_enabled}.");}
        public static void PatchFeature(AssemblyDefinition assembly){ if(assembly==null){Log("Assembly was null.");return;} int result=PatchOptionsRefreshUI(assembly); Log($"OptionsMenuScript.RefreshUI layout patch result={result} insertion(s). Category selector and grouped rows installed."); }
        public static void FinishFeature(){}
        private static readonly string[] CategoryLabels={"Audio/Video","Gameplay","Custom"};
        private sealed class PageState
        {
            public int Page=-1;
            public object Panel, Confirm, Back;
            public List<object>[] Rows;
            public List<object> Choices=new List<object>();
            public int AppliedPage=int.MinValue; public float CursorX=-3, CursorY=0; public DateTime LayoutStamp; public bool LayoutLoaded; public bool GeometryDone; public Dictionary<string,float[]> Layout;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object,PageState> Pages=new System.Runtime.CompilerServices.ConditionalWeakTable<object,PageState>();
        private static int PatchOptionsRefreshUI(AssemblyDefinition assembly)
        {
            var module=assembly.MainModule;
            var options=module.Types.Single(t=>t.Name=="OptionsMenuScript");
            var refresh=options.Methods.Single(m=>m.Name=="RefreshUI"&&m.HasBody);
            var il=refresh.Body.GetILProcessor();
            var runtime=ImportRuntimeMethod(module,nameof(RuntimeReflowOptionsMenu));
            foreach(var ret in refresh.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray()){
                ret.OpCode=OpCodes.Ldarg_0;
                var call=Instruction.Create(OpCodes.Call,runtime);
                il.InsertAfter(ret,call);il.InsertAfter(call,Instruction.Create(OpCodes.Ret));
            }
            Prefix(options,"Confirm",nameof(RuntimeResetPage),module);
            Guard(options,"Cancel",nameof(RuntimeReturnToList),module);
            foreach(string name in new[]{"MenuScript","GameScript"}){ var owner=module.Types.Single(t=>t.Name==name); Guard(owner,"Cancel",nameof(RuntimeOwnerCancel),module); Prefix(owner,"Options",nameof(RuntimeOwnerOpen),module); }
            var hover=options.Methods.Single(m=>m.Name=="HoverButton"&&m.HasBody&&m.Parameters.Count==1);
            var hil=hover.Body.GetILProcessor();
            foreach(var ret in hover.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray()){
                ret.OpCode=OpCodes.Ldarg_0;
                var arg=Instruction.Create(OpCodes.Ldarg_1);hil.InsertAfter(ret,arg);
                var call=Instruction.Create(OpCodes.Call,ImportRuntimeMethod(module,nameof(RuntimeAlignCursor)));
                hil.InsertAfter(arg,call);hil.InsertAfter(call,Instruction.Create(OpCodes.Ret));
            } return 8;
        }
        private static void Prefix(TypeDefinition type,string name,string hook,ModuleDefinition module){
            var method=type.Methods.Single(m=>m.Name==name&&m.HasBody&&m.Parameters.Count==0);
            var il=method.Body.GetILProcessor();var first=method.Body.Instructions[0];
            il.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first,Instruction.Create(OpCodes.Call,ImportRuntimeMethod(module,hook)));
        }
        public static void RuntimeOwnerOpen(object owner){
            try{
                var panel=GetField(owner,"menuOptions");
                if(GetProp(panel,"activeSelf") is bool active&&active)return;
                RuntimeResetPage(GetField(owner,"optionsMenuScript"));
            }catch(Exception ex){Log("Reset on open failed: "+ex);}
        }
        public static void RuntimeResetPage(object menu){
            if(menu==null||!Pages.TryGetValue(menu,out var state))return;
            state.Page=-1;state.AppliedPage=int.MinValue;
        }
        private static float RectDimension(object row,string dimension){
            return GetVectorComponent(GetProp(row,"rect"),dimension);
        }
        private static Dictionary<string,float[]> LoadLayout(){
            var result=new Dictionary<string,float[]>(StringComparer.OrdinalIgnoreCase){
                {"Audio/Video",new[]{174f,76f,180f,24f,0f,0f}},
                {"Gameplay",new[]{174f,110f,180f,24f,0f,0f}},
                {"Custom",new[]{174f,144f,180f,24f,0f,0f}},
                {"Back",new[]{270f,244f,96f,30f,0f,0f}},
                {"Confirm",new[]{390f,244f,96f,30f,0f,0f}},
                {"Cursor",new[]{-3f,0f}}
            };
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"BepInEx","config","goose.extraoptions.layout.ini");
            if(!File.Exists(path))return result;
            foreach(var line in File.ReadAllLines(path)){
                var pair=line.Split(new[]{'='},2);
                if(pair.Length!=2||!result.ContainsKey(pair[0].Trim()))continue;
                var parts=pair[1].Split(',');
                var values=new float[parts.Length];
                if(parts.Length!=result[pair[0].Trim()].Length)continue;
                bool ok=true;for(int i=0;i<parts.Length;i++)if(!float.TryParse(parts[i],NumberStyles.Float,CultureInfo.InvariantCulture,out values[i])||float.IsNaN(values[i])||float.IsInfinity(values[i])){ok=false;break;}
                if(ok)result[pair[0].Trim()]=values;
            }
            return result;
        }
        private static void SetRectSize(object t,float w,float h){
            if(t==null)return;
            var size=GetProp(t,"sizeDelta");if(size==null)return;
            var a=GetProp(t,"anchorMin");
            var mid=MakeVector(a.GetType(),.5f,.5f,0);
            SetProp(t,"anchorMin",mid);SetProp(t,"anchorMax",mid);SetProp(t,"pivot",mid);
            SetProp(t,"sizeDelta",MakeVector(size.GetType(),w,h,0));
        }
        private static void SetScale(object t,float x,float y){
            var v=GetProp(t,"localScale");if(v!=null)SetProp(t,"localScale",MakeVector(v.GetType(),x,y,1));
        }
        private static float ReferenceScale(object panel){
            // The visible vanilla UI is 320 x 180 logical units (60-unit
            // Confirm spans about 19% of the screen), not the oversized backdrop.
            return 2f/3f;
        }
        private static void ApplyOne(PageState state,object row,string key){
            if(row==null)return;
            var v=state.Layout[key];var panel=state.Panel;
            float scale=ReferenceScale(panel);
            float w=Math.Max(24,v[2])*scale,h=Math.Max(12,v[3])*scale;
            // Center the category list within the left settings column.
            // Editor center (174,110) corresponds to native panelLeft center (-40,0).
            float x=(v[0]-174f)*scale-40f;
            float y=(110f-v[1])*scale;
            if(key=="Back"||key=="Confirm"){x=(v[0]-240f)*scale;y=(135f-v[1])*scale;}
            var pos=GetProp(row,"localPosition");
            var world=InvokeMethod(panel,"TransformPoint",MakeVector(pos.GetType(),x,y,0));
            SetScale(row,1,1);SetRectSize(row,w,h);
            if(world!=null)SetProp(row,"position",world);
            foreach(var label in GetComponentsInChildrenByTypeName(row,"TMPro.TMP_Text",true)){
                var t=GetTransform(label);if(Same(t,row))continue;
                SetRectSize(t,Math.Max(8,w-4),Math.Max(h,15.04f));
                SetXY(t,v[4]*scale,-.5f-v[5]*scale);
                SetProp(label,"enableAutoSizing",false);
            }
            Log("Layout "+key+" rect="+RectDimension(row,"width")+"x"+RectDimension(row,"height")+" local="+x+","+y+" parent="+GetUnityName(GetParent(row)));
        }
        private static void ApplyCategoryGeometry(PageState state){
            var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"BepInEx","config","goose.extraoptions.layout.ini");
            var stamp=File.Exists(path)?File.GetLastWriteTimeUtc(path):DateTime.MinValue;
            if(!state.LayoutLoaded||state.LayoutStamp!=stamp){
                state.Layout=LoadLayout();state.LayoutStamp=stamp;state.LayoutLoaded=true;state.GeometryDone=false;
                state.CursorX=state.Layout["Cursor"][0];state.CursorY=state.Layout["Cursor"][1];
            }
            // Do not size hidden/zero-size panel at scene initialization.
            if(state.GeometryDone||!(GetProp(GetGameObject(state.Panel),"activeInHierarchy") is bool active)||!active||RectDimension(state.Panel,"width")<=0||RectDimension(state.Panel,"height")<=0)return;
            for(int i=0;i<state.Choices.Count;i++)ApplyOne(state,state.Choices[i],CategoryLabels[i]);
            if(File.Exists(path)){ApplyOne(state,GetTransform(state.Back),"Back");ApplyOne(state,GetTransform(state.Confirm),"Confirm");} state.GeometryDone=true;
        }
        public static void RuntimeAlignCursor(object menu,object selected){
            try{

                if(menu==null||selected==null||!Pages.TryGetValue(menu,out var state)||state.Page>=0)return;
                var row=state.Choices.FirstOrDefault(r=>Under(selected,r));
                if(row==null)return;
                var arrow=GetField(GetField(menu,"menuScript"),"versionArrowObj");
                if(arrow==null||!Under(arrow,row))arrow=GetField(GetField(menu,"gameScript"),"arrowRightObj");
                if(arrow==null||!Under(arrow,row))return;
                var t=GetTransform(arrow);var pos=GetProp(t,"localPosition");
                if(pos==null||!Same(GetParent(t),row))return;
                var rect=GetProp(row,"rect");
                float left=GetVectorComponent(rect,"xMin");
                SetProp(t,"localPosition",MakeVector(pos.GetType(),left+state.CursorX*ReferenceScale(state.Panel),-state.CursorY*ReferenceScale(state.Panel),GetVectorComponent(pos,"z")));
            }catch{}
        }
        private static void Guard(TypeDefinition type,string name,string hook,ModuleDefinition module){
            var method=type.Methods.Single(m=>m.Name==name&&m.HasBody&&m.Parameters.Count==0);
            var proc=method.Body.GetILProcessor();var first=method.Body.Instructions[0];
            proc.InsertBefore(first,Instruction.Create(OpCodes.Ldarg_0));
            proc.InsertBefore(first,Instruction.Create(OpCodes.Call,ImportRuntimeMethod(module,hook)));
            proc.InsertBefore(first,Instruction.Create(OpCodes.Brfalse,first));
            proc.InsertBefore(first,Instruction.Create(OpCodes.Ret));
        }
        private static MethodReference ImportRuntimeMethod(ModuleDefinition module,string name)=>module.ImportReference(typeof(OptionsMenuLayoutPatcher).GetMethod(name,BindingFlags.Static|BindingFlags.Public));
        private static object CurrentEventSystem()=>GetProp(FindType("UnityEngine.EventSystems.EventSystem"),"current");
        private static bool Under(object child,object parent){
            for(var t=GetTransform(child);t!=null;t=GetParent(t))if(ReferenceEquals(t,parent)||t.Equals(parent))return true;
            return false;
        }
        private static object CloneRow(object row,object parent){
            var t=FindType("UnityEngine.Object");
            var method=t.GetMethods(BindingFlags.Public|BindingFlags.Static).First(m=>m.Name=="Instantiate"&&!m.IsGenericMethod&&m.GetParameters().Length==3&&m.GetParameters()[1].ParameterType.Name=="Transform"&&m.GetParameters()[2].ParameterType==typeof(bool));
            return GetTransform(method.Invoke(null,new[]{GetGameObject(row),parent,(object)false}));
        }
        private static object GetRowFromTextField(object menu,string field){var t=GetTransform(GetField(menu,field));return t==null?null:GetParent(t);}
        private static object[] Buttons(object row)=>GetComponentsInChildrenByTypeName(row,"UnityEngine.UI.Selectable",true).Where(b=>!(GetProp(b,"interactable") is bool v)||v).OrderBy(b=>GetVectorComponent(GetProp(GetTransform(b),"localPosition"),"x")).ToArray();
        private static void SetLink(object button,string field,object target){
            var nav=GetProp(button,"navigation");if(nav==null)return;
            var mode=nav.GetType().GetProperty("mode");SetProp(nav,"mode",Enum.Parse(mode.PropertyType,"Explicit"));
            SetProp(nav,field,target);SetProp(button,"navigation",nav);
        }
        private static bool Same(object a,object b)=>ReferenceEquals(a,b)||(a!=null&&a.Equals(b));
        private static void Connect(object[] upper,object[] lower){
            if(upper.Length==0||lower.Length==0)return;
            for(int j=0;j<upper.Length;j++)SetLink(upper[j],"selectOnDown",lower[Math.Min(j,lower.Length-1)]);
            for(int j=0;j<lower.Length;j++)SetLink(lower[j],"selectOnUp",upper[Math.Min(j,upper.Length-1)]);
        }
        private static object FindConfirm(object panel){
            foreach(var b in GetComponentsInChildrenByTypeName(panel,"UnityEngine.UI.Button",true)){
                var click=GetProp(b,"onClick");
                var count=InvokeNoArg(click,"GetPersistentEventCount");
                if(count is int n)for(int i=0;i<n;i++)if((string)InvokeMethod(click,"GetPersistentMethodName",i)=="Confirm")return b;
            }
            return GetComponentsInChildrenByTypeName(panel,"UnityEngine.UI.Button",true).FirstOrDefault(b=>GetComponentsInChildrenByTypeName(b,"TMPro.TMP_Text",true).Any(t=>string.Equals(GetProp(t,"text") as string,"Confirm",StringComparison.OrdinalIgnoreCase)));
        }
        private static void BindClick(object button,Action action){
            var prop=button.GetType().GetProperty("onClick");
            var click=Activator.CreateInstance(prop.PropertyType);
            var add=click.GetType().GetMethods().Single(m=>m.Name=="AddListener"&&m.GetParameters().Length==1);
            var callback=Delegate.CreateDelegate(add.GetParameters()[0].ParameterType,action.Target,action.Method);
            add.Invoke(click,new object[]{callback});prop.SetValue(button,click,null);
        }
        private static void SetXY(object row,float x,float y){
            var p=GetProp(row,"anchoredPosition");
            if(p!=null)SetProp(row,"anchoredPosition",MakeVector(p.GetType(),x,y,0));
        }
        private static PageState Init(object menu){
            var filter=GetFilterRow(menu);var root=GetParent(filter);
            if(root==null)return null;
            var audio=new[]{"musicText","sfxText","fullscreenText","resolutionText","vSyncText","filterText","dimText"}.Select(f=>GetRowFromTextField(menu,f)).ToList();
            var gameplay=new[]{"battleCamMoveText","pauseInBackgroundText","runModeText"}.Select(f=>GetRowFromTextField(menu,f)).ToList();
            if(audio.Any(x=>x==null)||gameplay.Any(x=>x==null)){Log("Category initialization skipped: native row missing.");return null;}
            var custom=new[]{"shinyOdds","expRate","satsRate","worldZoom"}.Select(n=>TransformFind(root,n)).Where(x=>x!=null).ToList();
            var owner=GetField(menu,"menuScript")??GetField(menu,"gameScript");
            // Unity objects may compare equal to null despite a managed wrapper.
            if(owner==null||GetField(owner,"menuOptions")==null)owner=GetField(menu,"gameScript");
            var panel=GetTransform(GetField(owner,"menuOptions"))??GetTransform(menu);
            var confirm=FindConfirm(panel);
            if(confirm==null){Log("Category initialization skipped: Confirm button not found.");return null;}
            var state=new PageState{Panel=panel,Confirm=confirm,Rows=new[]{audio,gameplay,custom}};
            try{
                for(int i=0;i<(custom.Count==0?2:3);i++){
                    int page=i;
                    var row=CloneRow(GetTransform(confirm),panel);
                    SetUnityName(row,"extraOptionsPage"+i);
                    SetActive(GetGameObject(row),false);
                    state.Choices.Add(row);
                    var button=GetComponentByTypeName(row,"UnityEngine.UI.Button");
                    if(button==null)throw new InvalidOperationException("Cloned Confirm has no Button");
                    var label=GetComponentsInChildrenByTypeName(row,"TMPro.TMP_Text",true).FirstOrDefault();
                    if(label==null)throw new InvalidOperationException("Cloned Confirm has no label");
                    SetProp(label,"text",CategoryLabels[i]);
                    BindClick(button,()=>OpenPage(menu,state,page));
                }
                var ct=GetTransform(confirm);
                var back=CloneRow(ct,GetParent(ct));
                state.Back=GetComponentByTypeName(back,"UnityEngine.UI.Button");
                SetUnityName(back,"extraOptionsBack");
                SetActive(GetGameObject(back),false);
                var backLabel=GetComponentsInChildrenByTypeName(back,"TMPro.TMP_Text",true).FirstOrDefault();
                if(state.Back==null||backLabel==null)throw new InvalidOperationException("Back button clone incomplete");
                SetProp(backLabel,"text","Back");
                BindClick(state.Back,()=>RuntimeReturnToList(menu));
                var cp=GetProp(ct,"anchoredPosition");
                SetXY(back,GetVectorComponent(cp,"x")-RectDimension(ct,"width")-8f,GetVectorComponent(cp,"y"));
                return state;
            }catch{
                foreach(var row in state.Choices)SetActive(GetGameObject(row),false); if(state.Back!=null)SetActive(GetGameObject(state.Back),false);
                throw;
            }
        }
        private static void Select(object obj){
            if(obj!=null)InvokeMethod(CurrentEventSystem(),"SetSelectedGameObject",obj);
        }
        private static void OpenPage(object menu,PageState state,int page){
            try{InvokeNoArg(menu,"PlayClickSFX");state.Page=page;RuntimeReflowOptionsMenu(menu);Select(GetField(menu,"firstButtonObj"));}
            catch(Exception ex){Log("Opening category failed: "+ex);}
        }
        public static bool RuntimeOwnerCancel(object owner){
            var panel=GetField(owner,"menuOptions");
            if(!(GetProp(panel,"activeSelf") is bool active)||!active)return false;
            return RuntimeReturnToList(GetField(owner,"optionsMenuScript"));
        }
        public static bool RuntimeReturnToList(object menu){
            if(menu==null||!Pages.TryGetValue(menu,out var state)||state.Page<0)return false;
            int previous=state.Page;
            state.Page=-1;
            InvokeNoArg(menu,"PlayClickSFX");
            RuntimeReflowOptionsMenu(menu);
            Select(GetGameObject(Buttons(state.Choices[previous]).FirstOrDefault()));
            return true;
        }
        public static void RuntimeReflowOptionsMenu(object menu){
            try{
                if(!_enabled||menu==null)return;
                if(!Pages.TryGetValue(menu,out var state)){
                    state=Init(menu);if(state==null)return;Pages.Add(menu,state);
                }
                ApplyCategoryGeometry(state); if(state.AppliedPage==state.Page)return;
                var rows=state.Page<0?state.Choices:state.Rows[state.Page];
                foreach(var r in state.Rows.SelectMany(x=>x).Concat(state.Choices))SetActive(GetGameObject(r),rows.Any(x=>Same(x,r)));

                var chain=rows.Select(Buttons).Where(b=>b.Length>0).ToList();
                if(chain.Count==0)return;
                SetActive(GetGameObject(state.Back),state.Page>=0); var confirm=state.Page>=0?new[]{state.Back,state.Confirm}:new[]{state.Confirm};
                for(int i=0;i+1<chain.Count;i++)Connect(chain[i],chain[i+1]);
                Connect(chain.Last(),confirm);
                Connect(confirm,chain.First());
                foreach(var group in chain){
                    for(int i=0;i<group.Length;i++){
                        SetLink(group[i],"selectOnLeft",i>0?group[i-1]:group[i]);
                        SetLink(group[i],"selectOnRight",i+1<group.Length?group[i+1]:group[i]);
                    }
                }
                SetLink(state.Confirm,"selectOnLeft",state.Page>=0?state.Back:chain.Last().Last()); if(state.Page>=0){SetLink(state.Back,"selectOnRight",state.Confirm);SetLink(state.Back,"selectOnLeft",chain.Last().First());}
                SetLink(state.Confirm,"selectOnRight",chain.First().First());
                SetField(menu,"firstButtonObj",GetGameObject(chain.First().First())); state.AppliedPage=state.Page;
            }catch(Exception ex){Log("Category layout failed: "+ex);}
        }        // IMPORTANT: preloader-safe reflection helpers.
        // This patcher intentionally does not reference UnityEngine or Assembly-CSharp at compile time.
        // Referencing those assemblies directly from a preloader patcher can load them too early and prevent patching.
        private static object GetField(object obj, string name)
        {
            if (obj == null) return null;
            Type type = obj as Type ?? obj.GetType();
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return field == null ? null : field.GetValue(obj is Type ? null : obj);
        }

        private static bool SetField(object obj, string name, object value)
        {
            if (obj == null) return false;
            Type type = obj as Type ?? obj.GetType();
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null) return false;
            field.SetValue(obj is Type ? null : obj, value);
            return true;
        }

        private static object GetProp(object obj, string name)
        {
            if (obj == null) return null;
            Type type = obj as Type ?? obj.GetType();
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return prop == null ? null : prop.GetValue(obj is Type ? null : obj, null);
        }

        private static bool SetProp(object obj, string name, object value)
        {
            if (obj == null) return false;
            Type type = obj as Type ?? obj.GetType();
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop == null) return false;
            prop.SetValue(obj is Type ? null : obj, value, null);
            return true;
        }

        private static object InvokeNoArg(object target, string methodName)
        {
            if (target == null) return null;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            return method == null ? null : method.Invoke(target, null);
        }

        private static object InvokeMethod(object target, string methodName, params object[] args)
        {
            if (target == null) return null;
            Type type = target as Type ?? target.GetType();
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (MethodInfo method in type.GetMethods(flags))
            {
                if (method.Name != methodName) continue;
                ParameterInfo[] p = method.GetParameters();
                if (p.Length != (args == null ? 0 : args.Length)) continue;
                try { return method.Invoke(target is Type ? null : target, args); }
                catch { }
            }
            return null;
        }

        private static object GetTransform(object value)
        {
            if (value == null) return null;
            if (value.GetType().Name == "Transform" || value.GetType().Name == "RectTransform") return value;
            object transform = GetProp(value, "transform");
            return transform;
        }

        private static object GetGameObject(object value)
        {
            if (value == null) return null;
            if (value.GetType().Name == "GameObject") return value;
            object go = GetProp(value, "gameObject");
            return go;
        }

        private static string GetUnityName(object value)
        {
            object name = GetProp(value, "name");
            return name as string ?? string.Empty;
        }

        private static void SetUnityName(object value, string name)
        {
            SetProp(value, "name", name);
        }

        private static object TransformFind(object transform, string childName)
        {
            return InvokeMethod(transform, "Find", childName);
        }

        private static object GetParent(object transform)
        {
            return GetProp(transform, "parent");
        }



        private static void SetActive(object gameObject, bool active)
        {
            if(gameObject!=null&&GetProp(gameObject,"activeSelf") is bool old&&old!=active)InvokeMethod(gameObject,"SetActive",active);
        }




        private static readonly Dictionary<string,Type> TypeCache=new Dictionary<string,Type>();
        private static Type FindType(string name){
            if(TypeCache.TryGetValue(name,out var found))return found;
            foreach(var asm in AppDomain.CurrentDomain.GetAssemblies()){
                var t=asm.GetType(name,false);
                if(t!=null){TypeCache[name]=t;return t;}
            }
            return null;
        }
        private static object GetComponentByTypeName(object obj, string typeName)
        {
            if (obj == null) return null;
            Type type = FindType(typeName);
            if (type == null) return null;
            object go = GetGameObject(obj);
            if (go != null)
            {
                object comp = InvokeMethod(go, "GetComponent", type);
                if (comp != null) return comp;
            }
            return InvokeMethod(obj, "GetComponent", type);
        }

        private static object[] GetComponentsInChildrenByTypeName(object obj, string typeName, bool includeInactive)
        {
            if (obj == null) return new object[0];
            Type type = FindType(typeName);
            if (type == null) return new object[0];
            object result = InvokeMethod(obj, "GetComponentsInChildren", type, includeInactive);
            if (result is Array arr)
            {
                object[] output = new object[arr.Length];
                for (int i = 0; i < arr.Length; i++) output[i] = arr.GetValue(i);
                return output;
            }
            object go = GetGameObject(obj);
            if (go != null && !ReferenceEquals(go, obj))
                return GetComponentsInChildrenByTypeName(go, typeName, includeInactive);
            return new object[0];
        }





        private static object GetFilterRow(object menu)
        {
            object filterText = GetField(menu, "filterText");
            object filterTextTransform = GetTransform(filterText);
            return filterTextTransform != null ? GetParent(filterTextTransform) : null;
        }


        private static float GetVectorComponent(object vector, string name)
        {
            if (vector == null) return 0f;
            object value = GetProp(vector, name);
            if (value is float f) return f;
            FieldInfo field = vector.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null && field.GetValue(vector) is float ff) return ff;
            return 0f;
        }

        private static object MakeVector(Type type, float x, float y, float z)
        {
            if (type == null) return null;
            ConstructorInfo c2 = type.GetConstructor(new[] { typeof(float), typeof(float) });
            if (c2 != null) return c2.Invoke(new object[] { x, y });
            ConstructorInfo c3 = type.GetConstructor(new[] { typeof(float), typeof(float), typeof(float) });
            if (c3 != null) return c3.Invoke(new object[] { x, y, z });
            return null;
        }




        private static void LoadConfig(){
            if(_initialized)return;_initialized=true;
            try{
                string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"BepInEx","config",ConfigFileName);
                if(!File.Exists(path))return;
                foreach(var raw in File.ReadAllLines(path)){
                    var pair=raw.Split(new[]{'='},2);
                    if(pair.Length==2&&pair[0].Trim().Equals("Enabled",StringComparison.OrdinalIgnoreCase)&&bool.TryParse(pair[1].Trim(),out var value))_enabled=value;
                }
            }catch(Exception ex){Log("Config load failed: "+ex.Message);}
        }
        private static void Log(string msg)=>Console.WriteLine("[Monsterpatch Options Menu Layout Patcher] "+msg);
    }
}












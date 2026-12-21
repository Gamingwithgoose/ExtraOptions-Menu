using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Goose.Monsterpatch.ExtraOptions;

namespace Goose.Monsterpatch.OptionsMenuLayoutPatcher
{
    public static class OptionsMenuLayoutPatcher
    {
        // Existing feature rows must leave visibility and navigation to the native tab system.
        public static bool CategoriesEnabled => true;
        private static bool menuEnabled = true;
        private const string CustomTab = "gooseCustomTab";
        private const string RetroRow = "gooseRetroFilter";
        private static readonly string[] CustomRows = { "shinyOdds", "expRate", "satsRate", "worldZoom", RetroRow };
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, TabState> States =
            new System.Runtime.CompilerServices.ConditionalWeakTable<object, TabState>();
        private sealed class TabState { public bool Ready; public string[] RowNames; }

        public static void InitializeFeature()
        {
            try
            {
                var path = ExtraOptionsConfig.ConfigPath;
                if (File.Exists(path))
                    foreach (var line in File.ReadAllLines(path))
                    {
                        var p = line.Split(new[] {'='}, 2);
                        if (p.Length == 2 && p[0].Trim().Equals("PatchOptionsMenu", StringComparison.OrdinalIgnoreCase)
                            && bool.TryParse(p[1].Trim(), out var enabled)) menuEnabled = enabled;
                    }
            }
            catch (Exception ex) { Log("Config: " + ex.Message); }
        }
        public static void FinishFeature() { }

        public static void PatchFeature(AssemblyDefinition assembly)
        {
            if (!menuEnabled || assembly == null) return;
            var m = assembly.MainModule;
            var options = m.Types.FirstOrDefault(t => t.Name == "OptionsMenuScript");
            var setup = options?.Methods.FirstOrDefault(x => x.Name == "SetUpTabs" && x.HasBody && x.Parameters.Count == 0);
            var field = options?.Fields.FirstOrDefault(x => x.Name == "TabRows" && x.FieldType.FullName == "System.String[][]");
            if (setup == null || field == null) { Log("Native tabs unavailable; skipping integration."); return; }
            var loads = setup.Body.Instructions.Where(i => i.OpCode == OpCodes.Ldsfld &&
                i.Operand is FieldReference f && f.FullName == field.FullName).ToArray();
            if (loads.Length == 0) { Log("Native TabRows lookup unavailable."); return; }

            // Do not rewrite the game's tab logic or its static readonly array. Supply
            // the extended per-menu row list only to the original SetUpTabs lookups.
            var il = setup.Body.GetILProcessor();
            var first = setup.Body.Instructions[0];
            il.InsertBefore(first, Instruction.Create(OpCodes.Ldarg_0));
            il.InsertBefore(first, Instruction.Create(OpCodes.Call, Import(m, nameof(PrepareNativeTabs))));
            foreach (var load in loads)
            {
                var self = Instruction.Create(OpCodes.Ldarg_0);
                il.InsertAfter(load, self);
                il.InsertAfter(self, Instruction.Create(OpCodes.Call, Import(m, nameof(GetNativeRows))));
            }
            // Insertion can extend branch distances beyond short-branch limits.
            foreach (var ins in setup.Body.Instructions)
            {
                if (ins.OpCode == OpCodes.Br_S) ins.OpCode = OpCodes.Br;
                else if (ins.OpCode == OpCodes.Brfalse_S) ins.OpCode = OpCodes.Brfalse;
                else if (ins.OpCode == OpCodes.Brtrue_S) ins.OpCode = OpCodes.Brtrue;
                else if (ins.OpCode == OpCodes.Beq_S) ins.OpCode = OpCodes.Beq;
                else if (ins.OpCode == OpCodes.Bne_Un_S) ins.OpCode = OpCodes.Bne_Un;
                else if (ins.OpCode == OpCodes.Bge_S) ins.OpCode = OpCodes.Bge;
                else if (ins.OpCode == OpCodes.Bge_Un_S) ins.OpCode = OpCodes.Bge_Un;
                else if (ins.OpCode == OpCodes.Bgt_S) ins.OpCode = OpCodes.Bgt;
                else if (ins.OpCode == OpCodes.Bgt_Un_S) ins.OpCode = OpCodes.Bgt_Un;
                else if (ins.OpCode == OpCodes.Ble_S) ins.OpCode = OpCodes.Ble;
                else if (ins.OpCode == OpCodes.Ble_Un_S) ins.OpCode = OpCodes.Ble_Un;
                else if (ins.OpCode == OpCodes.Blt_S) ins.OpCode = OpCodes.Blt;
                else if (ins.OpCode == OpCodes.Blt_Un_S) ins.OpCode = OpCodes.Blt_Un;
                else if (ins.OpCode == OpCodes.Leave_S) ins.OpCode = OpCodes.Leave;
            }
            // If setup fails, later feature refreshes must not leave unmanaged clones
            // visible over a stock tab. Successful setup leaves all visibility native.
            var refresh = options.Methods.FirstOrDefault(x => x.Name == "RefreshUI" && x.HasBody);
            if (refresh != null)
            {
                var rIL = refresh.Body.GetILProcessor();
                foreach (var ret in refresh.Body.Instructions.Where(i => i.OpCode == OpCodes.Ret).ToArray())
                {
                    ret.OpCode = OpCodes.Ldarg_0;
                    var call = Instruction.Create(OpCodes.Call, Import(m, nameof(HideUnmanagedRows)));
                    rIL.InsertAfter(ret, call);
                    rIL.InsertAfter(call, Instruction.Create(OpCodes.Ret));
                }
            }
            Log("Installed native Custom tab prefix and " + loads.Length + " TabRows lookups.");
        }
        private static MethodReference Import(ModuleDefinition m, string name) =>
            m.ImportReference(typeof(OptionsMenuLayoutPatcher).GetMethod(name, BindingFlags.Public | BindingFlags.Static));

        public static string[][] GetNativeRows(string[][] original, object menu)
        {
            if (menu != null && original != null && original.Length == 3 &&
                States.TryGetValue(menu, out var state) && state.Ready)
                return original.Concat(new[] { state.RowNames }).ToArray();
            return original;
        }

        public static void PrepareNativeTabs(object menu)
        {
            if (!menuEnabled || menu == null || GetField(menu, "tabsSetUp") is bool already && already) return;
            var state = States.GetValue(menu, _ => new TabState());
            if (state.Ready) return;
            object clone = null;
            object root = null;
            try
            {
                var top = TransformFind(GetTransform(menu), "top");
                var template = GetFilterRow(menu);
                root = GetParent(template);
                if (!Alive(top) || !Alive(root)) throw new InvalidOperationException("Missing native top or Pixel Filter row.");
                var tabs = Children(top).Where(t => GetProp(GetGameObject(t), "activeSelf") is bool b && b
                    && Alive(GetComponentByTypeName(t, "UnityEngine.UI.Image"))
                    && !Alive(GetComponentByTypeName(t, "TMPro.TMP_Text"))).ToList();
                if (tabs.Count != 3) throw new InvalidOperationException("Expected three stock tabs, found " + tabs.Count);

                // Create rows BEFORE native SetUpTabs scans the hierarchy; OnEnable
                // precedes Start/RefreshUI when an options panel is first activated.
                Goose.Monsterpatch.ShinyOddsPatcher.ShinyOddsPatcher.RuntimeEnsureShinyRow(menu);
                Goose.Monsterpatch.ExpRatesPatcher.ExpRatesPatcher.RuntimeEnsureExpRateRow(menu);
                Goose.Monsterpatch.SatsRatesPatcher.SatsRatesPatcher.RuntimeEnsureExpRateRow(menu);
                Goose.Monsterpatch.SatsRatesPatcher.SatsRatesPatcher.EnsureZoomRow(menu);
                EnsureRetroRow(menu, template, root);
                state.RowNames = CustomRows.Where(n => Alive(TransformFind(root, n))).ToArray();
                foreach (var rowName in state.RowNames) SetActive(GetGameObject(TransformFind(root, rowName)), false);
                if (state.RowNames.Length != CustomRows.Length)
                    throw new InvalidOperationException("Custom rows missing: " + string.Join(", ", CustomRows.Except(state.RowNames)));

                // Force the main-menu layout group to compute the original locations;
                // the in-game panel instead has explicit positions in its prefab.
                InvokeMethod(FindType("UnityEngine.UI.LayoutRebuilder"), "ForceRebuildLayoutImmediate", top);
                tabs = tabs.OrderBy(t => GetVectorComponent(GetProp(t, "localPosition"), "x")).ToList();
                var positions = tabs.Select(t => GetProp(t, "localPosition")).ToArray();
                var widths = tabs.Select(t => GetVectorComponent(GetProp(t, "rect"), "width")).ToArray();
                var heights = tabs.Select(t => GetVectorComponent(GetProp(t, "rect"), "height")).ToArray();
                var topWidth = GetVectorComponent(GetProp(top, "rect"), "width");
                float center = (GetVectorComponent(positions[0], "x") + GetVectorComponent(positions[2], "x")) / 2f;
                float y = GetVectorComponent(positions[0], "y");
                float span = GetVectorComponent(positions[2], "x") - GetVectorComponent(positions[0], "x")
                    + (widths[0] + widths[2]) / 2f;
                if (span < 40 || widths.Any(w => w <= 0)) { span = topWidth > 40 ? topWidth * .85f : 246f; center = 0; y = 0; }
                float width = (span - 6f) / 4f;
                float height = heights[0] > 0 ? heights[0] : 20f;

                clone = Clone(tabs[2], top);
                if (!Alive(clone)) throw new InvalidOperationException("Could not clone native tab.");
                SetUnityName(clone, CustomTab);
                var label = GetComponentsInChildrenByTypeName(clone, "TMPro.TMP_Text", true).FirstOrDefault();
                if (!Alive(label)) throw new InvalidOperationException("Native tab label was not found.");
                SetProp(label, "text", "Custom");
                SetActive(GetGameObject(clone), true);
                tabs.Add(clone);

                // Use the same four-slot geometry for both prefabs, maintaining the
                // measured stock span and height. Native Setup sorts by actual x.
                var layout = GetComponentByTypeName(top, "UnityEngine.UI.LayoutGroup");
                if (Alive(layout)) SetProp(layout, "enabled", false);
                for (int i = 0; i < tabs.Count; i++)
                {
                    var t = tabs[i];
                    float x = center + (i - 1.5f) * (width + 2f);
                    SetRect(t, width, height, x, y);
                    foreach (var txt in GetComponentsInChildrenByTypeName(t, "TMPro.TMP_Text", true))
                    {
                        var rt = GetTransform(txt);
                        if (!Alive(rt)) continue;
                        var size = GetProp(rt, "sizeDelta");
                        var pos = GetProp(rt, "anchoredPosition");
                        if (size != null && pos != null)
                        {
                            var anch = GetProp(rt, "anchorMin");
                            var anchMax = GetProp(rt, "anchorMax");
                            if (Math.Abs(GetVectorComponent(anch, "x") - GetVectorComponent(anchMax, "x")) < .01f)
                                SetProp(rt, "sizeDelta", MakeVector(size.GetType(), width - 4f, GetVectorComponent(size, "y"), 0));
                        }
                        SetProp(txt, "enableAutoSizing", true);
                        var oldFont = GetProp(txt, "fontSize");
                        if (oldFont is float fs && fs > 0)
                        {
                            SetProp(txt, "fontSizeMin", fs * .65f);
                            SetProp(txt, "fontSizeMax", fs);
                        }
                    }
                }
                state.Ready = true;
                Log("Custom native tab prepared: " + string.Join(", ", state.RowNames) + "; width=" + width);
            }
            catch (Exception ex)
            {
                state.Ready = false;
                if (Alive(clone)) SetActive(GetGameObject(clone), false);
                if (Alive(root)) foreach (var name in CustomRows) SetActive(GetGameObject(TransformFind(root, name)), false);
                Log("Native tab preparation failed (stock tab fallback): " + ex);
            }
        }

        public static void HideUnmanagedRows(object menu)
        {
            try
            {
                if (menu == null || States.TryGetValue(menu, out var state) && state.Ready) return;
                var root = GetParent(GetFilterRow(menu));
                foreach (var name in CustomRows) SetActive(GetGameObject(TransformFind(root, name)), false);
            }
            catch (Exception ex) { Log("Hide unmanaged rows: " + ex.Message); }
        }

        private static void EnsureRetroRow(object menu, object template, object root)
        {
            var row = TransformFind(root, RetroRow);
            if (!Alive(row))
            {
                row = Clone(template, root);
                if (!Alive(row)) throw new InvalidOperationException("Could not clone Retro Filter row.");
                SetUnityName(row, RetroRow);
                var buttons = GetComponentsInChildrenByTypeName(row, "UnityEngine.UI.Button", true)
                    .OrderBy(b => GetVectorComponent(GetProp(GetTransform(b), "position"), "x")).ToArray();
                if (buttons.Length != 2) throw new InvalidOperationException("Retro Filter row expected two arrow buttons.");
                BindClick(buttons[0], () => RetroModes.Cycle(menu, -1));
                BindClick(buttons[1], () => RetroModes.Cycle(menu, 1));
                SetActive(GetGameObject(row), false);
            }
            RetroModes.Refresh(menu);
        }

        public static void RuntimeRefreshRetroLabel(object menu, string text)
        {
            var root = GetParent(GetFilterRow(menu));
            var row = TransformFind(root, RetroRow);
            if (!Alive(row)) return;
            var label = GetComponentByTypeName(TransformFind(row, "txtFilter"), "TMPro.TMP_Text");
            if (!Alive(label)) label = GetComponentsInChildrenByTypeName(row, "TMPro.TMP_Text", true).FirstOrDefault();
            if (Alive(label)) SetProp(label, "text", text);
        }

        private static bool Alive(object value) => value != null && !value.Equals(null);
        private static IEnumerable<object> Children(object transform)
        {
            var count = GetProp(transform, "childCount");
            if (!(count is int n)) yield break;
            for (int i = 0; i < n; i++) yield return InvokeMethod(transform, "GetChild", i);
        }
        private static object Clone(object template, object parent)
        {
            var t = FindType("UnityEngine.Object");
            var method = t.GetMethods(BindingFlags.Public | BindingFlags.Static).First(m => m.Name == "Instantiate" &&
                !m.IsGenericMethod && m.GetParameters().Length == 3 && m.GetParameters()[1].ParameterType.Name == "Transform" &&
                m.GetParameters()[2].ParameterType == typeof(bool));
            return GetTransform(method.Invoke(null, new[] { GetGameObject(template), parent, (object)false }));
        }
        private static void BindClick(object button, Action action)
        {
            var prop = button.GetType().GetProperty("onClick");
            var click = Activator.CreateInstance(prop.PropertyType);
            var add = click.GetType().GetMethods().Single(m => m.Name == "AddListener" && m.GetParameters().Length == 1);
            var callback = Delegate.CreateDelegate(add.GetParameters()[0].ParameterType, action.Target, action.Method);
            add.Invoke(click, new object[] { callback });
            prop.SetValue(button, click, null);
        }
        private static void SetRect(object t, float w, float h, float x, float y)
        {
            var anchor = GetProp(t, "anchorMin");
            var size = GetProp(t, "sizeDelta");
            var pos = GetProp(t, "anchoredPosition");
            var mid = MakeVector(anchor.GetType(), .5f, .5f, 0);
            SetProp(t, "anchorMin", mid); SetProp(t, "anchorMax", mid); SetProp(t, "pivot", mid);
            SetProp(t, "sizeDelta", MakeVector(size.GetType(), w, h, 0));
            SetProp(t, "anchoredPosition", MakeVector(pos.GetType(), x, y, 0));
        }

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




        private static void Log(string msg) => Console.WriteLine("[Monsterpatch Native Custom Tab] " + msg);
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public sealed class DungeonProbeWindow : EditorWindow
{
    const string GroupName = "Dungeon Light Probes";
    const string GeneratedName = "NavMesh Probes (Generated)";
    [SerializeField] float spacing = 2.5f, nearSpacing = 1f, radius = 3f, clearance = .25f;
    [SerializeField] Vector3 heights = new Vector3(.3f, 1.2f, 2.5f);
    [SerializeField] int mask = 1 | (1 << 3);
    List<Vector3> preview;
    int previewScene;
    string status;

    [MenuItem("Tools/Lighting/Dungeon Probes")]
    static void Open() => GetWindow<DungeonProbeWindow>("Dungeon Probes");

    void OnEnable() => SceneView.duringSceneGui += DrawPreview;
    void OnDisable()
    {
        SceneView.duringSceneGui -= DrawPreview;
        ResetPreview();
    }

    void ResetPreview()
    {
        boxes.Clear();
        preview = null;
        status = null;
        SceneView.RepaintAll();
    }

    void DrawPreview(SceneView view)
    {
        if (previewScene != SceneManager.GetActiveScene().handle || Event.current.type != EventType.Repaint) return;
        using (new Handles.DrawingScope(Color.yellow))
            foreach (var b in boxes)
            {
                Handles.DrawWireCube(b.bounds.center, b.bounds.size);
                Handles.DrawWireDisc(b.position, view.camera.transform.forward, .25f);
            }
        if (preview == null) return;
        using (new Handles.DrawingScope(Color.cyan))
            foreach (var p in preview)
                Handles.DrawWireDisc(p, view.camera.transform.forward, .075f);
    }

    void OnGUI()
    {
        int next = GUILayout.Toolbar(tab, new[] {"Light Probes", "Reflection Probes"});
        if (next != tab) { tab = next; ResetPreview(); }
        if (tab == 1) { ReflectionGUI(); return; }
        EditorGUILayout.HelpBox("Bake NavMesh first. Cyan circles show light probes. Save and bake lighting after generation.", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        spacing = EditorGUILayout.Slider("Base Spacing (m)", spacing, .5f, 6);
        nearSpacing = EditorGUILayout.Slider("Torch Spacing (m)", nearSpacing, .5f, spacing);
        radius = EditorGUILayout.Slider("Torch Radius (m)", radius, 0, 8);
        heights = EditorGUILayout.Vector3Field("Heights (m), low to high", heights);
        clearance = EditorGUILayout.Slider("Clearance (m)", clearance, .05f, .5f);
        mask = EditorGUILayout.MaskField("Obstacle Layers", mask, Enumerable.Range(0, 32).Select(i =>
            string.IsNullOrEmpty(LayerMask.LayerToName(i)) ? "Layer " + i : LayerMask.LayerToName(i)).ToArray());
        if (EditorGUI.EndChangeCheck()) ResetPreview();
        using (new EditorGUI.DisabledScope(!Ready()))
        {
            if (GUILayout.Button("Preview Light Probes")) Run(false);
            if (GUILayout.Button("Generate / Update Light Probes")) Run(true);
            if (GUILayout.Button("Clear Generated Light Probes")) Clear();
        }
        if (!Ready()) EditorGUILayout.HelpBox("Exit Play and Prefab modes and open only one scene.", MessageType.Warning);
        if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
    }

    static bool Ready() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        SceneManager.sceneCount == 1 && PrefabStageUtility.GetCurrentPrefabStage() == null;

    static GameObject Root(string name) => SceneManager.GetActiveScene().GetRootGameObjects()
        .SingleOrDefault(o => o.name == name);


    static void Clear()
    {
        if (!Ready()) return;
        var root = Root(GroupName);
        var child = root ? root.transform.Find(GeneratedName) : null;
        if (!child || !child.GetComponent<LightProbeGroup>()) return;
        if (child.childCount != 0 || child.GetComponents<Component>().Length != 2)
        {
            Debug.LogWarning("Extra objects detected. Nothing was removed.");
            return;
        }
        if (!EditorUtility.DisplayDialog("Clear Light Probes", "Remove generated light probes? Ctrl+Z to undo.", "Clear", "Cancel")) return;
        Undo.DestroyObjectImmediate(child.gameObject);
        foreach (var window in Resources.FindObjectsOfTypeAll<DungeonProbeWindow>()) window.ResetPreview();
    }

    void Run(bool apply)
    {
        ResetPreview();
        if (!(heights.x > clearance && heights.y > heights.x && heights.z > heights.y) || mask == 0)
        {
            status = "Select obstacle layers and use Clearance < X < Y < Z.";
            return;
        }
        var scene = SceneManager.GetActiveScene();
        var nav = NavMesh.CalculateTriangulation();
        if (nav.indices.Length == 0) { status = "No NavMesh. Bake it first."; return; }
        var torches = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Light>())
            .Where(l => l.enabled && l.type == LightType.Point && l.GetComponentsInParent<Transform>()
                .Any(t => t.name.IndexOf("torch", StringComparison.OrdinalIgnoreCase) >= 0))
            .Select(l => l.transform.position).ToArray();
        Physics.SyncTransforms();
        var points = new List<Vector3>();
        var grid = new Dictionary<Vector3Int, List<Vector3>>();
        float cell = spacing * .7f;
        int steps = 0;
        bool NearTorch(Vector3 p) => radius > 0 && torches.Any(t => (t-p).sqrMagnitude <= radius*radius);
        void Sample(Vector3 p, bool dense)
        {
            if (++steps > 500000) throw new InvalidOperationException("Too many samples. Increase spacing.");
            if (dense && !NearTorch(p + Vector3.up * heights.y)) return;
            var key = Vector3Int.FloorToInt(p/cell);
            float min = dense ? nearSpacing * .7f : cell;
            for (int x=-1;x<=1;x++)
            for (int z=-1;z<=1;z++)
            for (int y=-1;y<=1;y++)
                if (grid.TryGetValue(key + new Vector3Int(x,y,z), out var list))
                    foreach (var q in list)
                        if (Mathf.Abs(q.y-p.y)<.45f && (q-p).sqrMagnitude < min*min) return;
            var start = p + Vector3.up * clearance;
            if (Physics.CheckSphere(start, clearance*.8f, mask, QueryTriggerInteraction.Ignore)) return;
            int before = points.Count;
            for (int i=0;i<3;i++)
            {
                var pos = p + Vector3.up * heights[i];
                if (Physics.SphereCast(start, clearance*.8f, Vector3.up, out _, heights[i]-clearance,
                    mask, QueryTriggerInteraction.Ignore)) break;
                if (!Physics.CheckSphere(pos, clearance, mask, QueryTriggerInteraction.Ignore)) points.Add(pos);
            }
            if (before == points.Count) return;
            if (!grid.TryGetValue(key,out var bucket)) grid[key]=bucket=new List<Vector3>();
            bucket.Add(p);
        }

        // Rasterize triangles in XZ. Each surface supplies its own Y, including overlapping floors.
        for (int pass=0;pass<3;pass++)
        for (int i=0;i<nav.indices.Length;i+=3)
        {
            Vector3 a=nav.vertices[nav.indices[i]], b=nav.vertices[nav.indices[i+1]], c=nav.vertices[nav.indices[i+2]];
            Vector3 u=b-a, v=c-a;
            float det=u.x*v.z-u.z*v.x;
            if (Mathf.Abs(det)<.00001f) continue;
            // Fill narrow strips that may fall between regular grid lines.
            if (pass==1) { Sample((a+b+c)/3f,false); continue; }
            bool dense=pass==2;
            if (dense && (radius<=0 || torches.Length==0 || nearSpacing>=spacing)) continue;
            float step=dense ? nearSpacing : spacing;
            Vector3 low=Vector3.Min(a,Vector3.Min(b,c)), high=Vector3.Max(a,Vector3.Max(b,c));
            for (int ix=Mathf.CeilToInt(low.x/step);ix<=Mathf.FloorToInt(high.x/step);ix++)
            for (int iz=Mathf.CeilToInt(low.z/step);iz<=Mathf.FloorToInt(high.z/step);iz++)
            {
                float x=ix*step-a.x, z=iz*step-a.z;
                float s=(x*v.z-z*v.x)/det, t=(u.x*z-u.z*x)/det;
                if (s>=-.00001f && t>=-.00001f && s+t<=1.00001f) Sample(a+s*u+t*v,dense);
            }
        }
        if (points.Count<4) { status="Too few points. Existing probes preserved."; return; }
        status=$"Found {torches.Length} torches. {(apply ? "Generated" : "Previewing")} {points.Count} light probes.";
        if (!apply) { preview=points; previewScene=scene.handle; SceneView.RepaintAll(); return; }
        Write(points);
    }

    static void Write(List<Vector3> points)
    {
        var root=Root(GroupName);
        var child=root ? root.transform.Find(GeneratedName) : null;
        if (child && !child.GetComponent<LightProbeGroup>()) throw new InvalidOperationException("Missing LightProbeGroup on generated object.");
        Undo.IncrementCurrentGroup();
        int id=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Generate Dungeon Light Probes");
        if (!root)
        {
            root=new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(root,"Create probe parent");
        }
        var original=root.GetComponent<LightProbeGroup>();
        if (original && !child)
        {
            var old=original.probePositions;
            if (old.Length==8 && old.Distinct().Count()==8 && old.All(p=>Mathf.Abs(p.x)==1 && Mathf.Abs(p.y)==1 && Mathf.Abs(p.z)==1)
                && EditorUtility.DisplayDialog("Default Probes","Disable the eight default probes and keep their positions?","Disable","Keep Enabled"))
            {
                Undo.RecordObject(original,"Disable default probes");
                original.enabled=false;
            }
        }
        if (!child)
        {
            child=new GameObject(GeneratedName).transform;
            Undo.RegisterCreatedObjectUndo(child.gameObject,"Create generated probes");
            Undo.SetTransformParent(child,root.transform,"Parent probes");
            Undo.AddComponent<LightProbeGroup>(child.gameObject);
        }
        var group=child.GetComponent<LightProbeGroup>();
        Undo.RegisterCompleteObjectUndo(group,"Update probes");
        group.probePositions=points.Select(p=>child.InverseTransformPoint(p)).ToArray();
        EditorUtility.SetDirty(group);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Undo.CollapseUndoOperations(id);
        Selection.activeGameObject=child.gameObject;
    }
    const string ReflectionName = "Reflection Probes (Generated)";
    [SerializeField] int tab, limit = 64, resolution = 128;
    [SerializeField] float interval = 10, captureHeight = 1.5f, intensity = .8f;
    readonly List<(Vector3 position, Bounds bounds)> boxes = new List<(Vector3, Bounds)>();

    void ReflectionGUI()
    {
        EditorGUILayout.HelpBox("Uses generated light probes and the active NavMesh. Yellow boxes show estimated coverage. Check walls and floors before baking.", MessageType.Info);
        EditorGUI.BeginChangeCheck();
        interval = EditorGUILayout.Slider("Spacing (m)", interval, 4, 20);
        captureHeight = EditorGUILayout.Slider("Capture Height (m)", captureHeight, .6f, 3);
        limit = EditorGUILayout.IntSlider("Probe Limit", limit, 1, 200);
        resolution = EditorGUILayout.IntPopup("Resolution", resolution, new[] {"64","128","256"}, new[] {64,128,256});
        intensity = EditorGUILayout.Slider("Intensity", intensity, 0, 2);
        mask = EditorGUILayout.MaskField("Obstacle Layers", mask, Enumerable.Range(0,32).Select(i =>
            string.IsNullOrEmpty(LayerMask.LayerToName(i)) ? "Layer " + i : LayerMask.LayerToName(i)).ToArray());
        if (EditorGUI.EndChangeCheck()) ResetPreview();
        using (new EditorGUI.DisabledScope(!Ready()))
        {
            if (GUILayout.Button("Preview Reflection Probes")) PlanReflections();
            if (GUILayout.Button("Generate / Update Reflection Probes") && PlanReflections()) ApplyReflections(false);
            if (GUILayout.Button("Clear Generated Reflection Probes")) ApplyReflections(true);
        }
        if (!Ready()) EditorGUILayout.HelpBox("Open one scene outside Play and Prefab modes.",MessageType.Warning);
        if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status,MessageType.Info);
    }

    float Reach(Vector3 p, Vector3 dir, float distance)
    {
        return Physics.Raycast(p,dir,out var hit,distance,mask,QueryTriggerInteraction.Ignore) ? hit.distance : distance;
    }

    bool PlanReflections()
    {
        ResetPreview();
        var root = Root(GroupName);
        var source = root ? root.transform.Find(GeneratedName) : null;
        var group = source ? source.GetComponent<LightProbeGroup>() : null;
        if (!group || mask == 0) { status="Generate light probes first and select obstacle layers."; return false; }
        Physics.SyncTransforms();
        previewScene = SceneManager.GetActiveScene().handle;
        var candidates = new List<(Vector3 position, Bounds bounds)>();
        float reach = interval * .72f;
        foreach (var local in group.probePositions)
        {
            var sample = source.TransformPoint(local) - Vector3.up * heights.y;
            if (!NavMesh.SamplePosition(sample,out var floor,.35f,NavMesh.AllAreas)) continue;
            var p = floor.position + Vector3.up * captureHeight;
            if (Physics.CheckSphere(p,.45f,mask,QueryTriggerInteraction.Ignore)) continue;
            float left=Reach(p,Vector3.left,reach), right=Reach(p,Vector3.right,reach);
            float back=Reach(p,Vector3.back,reach), front=Reach(p,Vector3.forward,reach);
            float up=Reach(p,Vector3.up,4);
            var min=p-new Vector3(left,captureHeight,back);
            var max=p+new Vector3(right,up,front);
            candidates.Add((p,new Bounds((min+max)*.5f,max-min)));
        }
        // Prefer central positions. Keep separate floors and rooms divided by walls.
        var selected = boxes;
        foreach (var item in candidates.OrderByDescending(c =>
            Mathf.Min(c.bounds.size.x,c.bounds.size.z) - Vector3.Distance(c.position,c.bounds.center)))
        {
            if (selected.Any(q => Mathf.Abs(q.position.y-item.position.y)<2 &&
                (q.position-item.position).sqrMagnitude<interval*interval &&
                !Physics.Linecast(q.position,item.position,mask,QueryTriggerInteraction.Ignore))) continue;
            selected.Add(item);
            if (selected.Count>=limit) break;
        }
        status=boxes.Count==0 ? "No valid positions. Check the NavMesh and light probe heights." :
            $"{boxes.Count} baked reflection probes." + (boxes.Count==limit ? " Limit reached. Check coverage." : "");
        SceneView.RepaintAll();
        return boxes.Count>0;
    }

    void ApplyReflections(bool clear)
    {
        var root=Root(GroupName);
        var holder=root ? root.transform.Find(ReflectionName) : null;
        if (!holder && clear) { ResetPreview(); return; }
        var existing=holder ? holder.Cast<Transform>().ToArray() : Array.Empty<Transform>();
        if (existing.Any(t => !t.name.StartsWith("Dungeon Reflection ") || !t.GetComponent<ReflectionProbe>() ||
            t.childCount!=0 || t.GetComponents<Component>().Length!=2))
        {
            status="Unexpected objects in generated group. Nothing changed.";
            return;
        }
        if (holder && !EditorUtility.DisplayDialog("Dungeon Probes",
            clear ? "Remove all generated reflection probes?" : "Replace generated probe settings and positions? Bake again after updating.",
            clear ? "Clear" : "Update","Cancel")) return;
        Undo.IncrementCurrentGroup();
        int id=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Edit Dungeon Reflection Probes");
        if (!holder)
        {
            holder=new GameObject(ReflectionName).transform;
            Undo.RegisterCreatedObjectUndo(holder.gameObject,"Create reflection group");
            Undo.SetTransformParent(holder,root.transform,"Parent reflection group");
        }
        int count=clear ? 0 : boxes.Count;
        for (int i=0;i<count;i++)
        {
            ReflectionProbe probe;
            if (i<existing.Length) probe=existing[i].GetComponent<ReflectionProbe>();
            else
            {
                var go=new GameObject($"Dungeon Reflection {i+1:000}");
                Undo.RegisterCreatedObjectUndo(go,"Create reflection probe");
                Undo.SetTransformParent(go.transform,holder,"Parent reflection probe");
                probe=Undo.AddComponent<ReflectionProbe>(go);
            }
            Undo.RecordObject(probe.transform,"Place probe");
            Undo.RecordObject(probe,"Set reflection parameters");
            var item=boxes[i];
            probe.transform.SetPositionAndRotation(item.position,Quaternion.identity);
            probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Baked;
            probe.resolution=resolution;
            probe.hdr=true;
            probe.boxProjection=true;
            probe.intensity=intensity;
            probe.shadowDistance=20;
            probe.center=item.bounds.center-item.position;
            probe.size=item.bounds.size;
            probe.blendDistance=Mathf.Min(1,item.bounds.extents.x,item.bounds.extents.y,item.bounds.extents.z);
            EditorUtility.SetDirty(probe);
        }
        for (int i=count;i<existing.Length;i++) Undo.DestroyObjectImmediate(existing[i].gameObject);
        if (clear && holder.GetComponents<Component>().Length==1) Undo.DestroyObjectImmediate(holder.gameObject);
        Undo.CollapseUndoOperations(id);
        EditorSceneManager.MarkSceneDirty(root.scene);
        ResetPreview();
        status=clear ? "Generated reflection probes cleared." : $"Generated {count} probes. Save the scene and bake reflection probes.";
        if (!clear) Selection.activeGameObject=holder.gameObject;
    }
}

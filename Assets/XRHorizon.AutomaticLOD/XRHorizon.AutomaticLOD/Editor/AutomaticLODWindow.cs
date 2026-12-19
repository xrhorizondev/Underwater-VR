using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace XRHorizon.AutomaticLOD.Editor
{
    public sealed class AutomaticLODWindow : EditorWindow
    {
        [SerializeField] LODConfiguration settings = new LODConfiguration();
        List<Candidate> scan;
        List<Candidate> eligible, excluded;
        long total, vertices;
        int uniqueMeshes;
        GenerationReport report;
        Vector2 scroll;
        bool skipped;
        int page;
        const int PageSize = 12;
        string error;
        Candidate selected;
        int previewLevel = 2;
        Mesh preview;
        UnityEditor.Editor inspector;

        [MenuItem("Tools/XR Horizon/Automatic LOD Generator")]
        public static void Open()
        {
            var window = GetWindow<AutomaticLODWindow>("Automatic LOD");
            window.minSize = new Vector2(445, 500);
        }

        void OnEnable()
        {
            Undo.undoRedoPerformed += Invalidate;
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.playModeStateChanged += OnMode;
        }

        void OnDisable()
        {
            Undo.undoRedoPerformed -= Invalidate;
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.playModeStateChanged -= OnMode;
            ClearPreview();
        }

        void OnMode(PlayModeStateChange mode) => Invalidate();

        void Invalidate()
        {
            ClearPreview();
            selected = null;
            scan = null;
            eligible = excluded = null;
            page = 0;
            Repaint();
        }

        void ClearPreview()
        {
            if (inspector) DestroyImmediate(inspector);
            if (preview) DestroyImmediate(preview);
            preview = null;
            inspector = null;
        }

        void OnGUI()
        {
            EditorGUILayout.Space(8);
            GUILayout.Label("XR HORIZON    /    AUTOMATIC LOD", EditorStyles.boldLabel);
            GUILayout.Label("Active scene    " + SceneManager.GetActiveScene().name, EditorStyles.largeLabel);
            if (!SceneScanner.Available)
            {
                EditorGUILayout.HelpBox("Open a scene in Edit mode and close Prefab Mode to begin.", MessageType.Info);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            DrawSettings();
            if (EditorGUI.EndChangeCheck()) { Invalidate(); error = null; }
            string invalid = settings.Validate();
            if (invalid != null) EditorGUILayout.HelpBox(invalid, MessageType.Warning);

            using (new EditorGUI.DisabledScope(invalid != null))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Scan active scene", GUILayout.Height(30)))
                        Run(() => UpdateScan(SceneScanner.Scan(settings)));
                    using (new EditorGUI.DisabledScope(eligible == null || eligible.Count == 0))
                        if (GUILayout.Button(settings.buildGroups ? "Generate LODs" : "Export meshes", GUILayout.Height(30)))
                            Run(Generate);
                }
            }
            if (error != null) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (report != null) DrawReport();
            if (scan != null) DrawScan();
            EditorGUILayout.EndScrollView();
        }

        void DrawSettings()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Level", EditorStyles.boldLabel, GUILayout.Width(88));
                GUILayout.Label("Triangle target (%)", EditorStyles.boldLabel, GUILayout.Width(145));
                GUILayout.Label("Screen height (0–1)", EditorStyles.boldLabel);
                if (GUILayout.Button("Reset", GUILayout.Width(52)))
                {
                    settings = new LODConfiguration();
                    GUI.changed = true;
                }
            }
            for (int i = 0; i < LODConfiguration.Count; i++)
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(i == 4 ? "LOD4 → Cull" : "LOD" + i, GUILayout.Width(88));
                    using (new EditorGUI.DisabledScope(i == 0))
                        settings.quality[i] = EditorGUILayout.IntField(settings.quality[i], GUILayout.Width(145));
                    settings.heights[i] = EditorGUILayout.FloatField(settings.heights[i]);
                }
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope())
                {
                    settings.preserveSeams = Toggle("Preserve UV seams", settings.preserveSeams);
                    settings.preserveBorders = Toggle("Preserve border edges", settings.preserveBorders);
                    settings.preserveMaterials = Toggle("Preserve materials", settings.preserveMaterials);
                    settings.generateLightmapUVs = Toggle("Generate lightmap UVs", settings.generateLightmapUVs);
                    settings.includeInactive = Toggle("Include inactive objects", settings.includeInactive);
                }
                using (new EditorGUILayout.VerticalScope())
                {
                    settings.buildGroups = Toggle("Add LOD Groups", settings.buildGroups);
                    settings.skipExisting = Toggle("Skip existing LOD Groups", settings.skipExisting);
                    settings.staticFlagsOnly = Toggle("Require Static flags", settings.staticFlagsOnly);
                    settings.saveAssets = Toggle("Save separate assets", settings.saveAssets);
                }
            }
            settings.minimumTriangles = EditorGUILayout.IntField("Minimum triangles", settings.minimumTriangles);
            if (settings.saveAssets) settings.output = EditorGUILayout.TextField("Output folder", settings.output);
            if (!settings.skipExisting)
                EditorGUILayout.HelpBox("Only matching XR Horizon groups can be refreshed. Custom groups stay untouched.", MessageType.Info);
            if (!settings.preserveMaterials)
                EditorGUILayout.HelpBox("Reduced levels will use only the first material.", MessageType.Warning);
        }

        static bool Toggle(string label, bool value) => EditorGUILayout.ToggleLeft(label, value);

        void UpdateScan(List<Candidate> items)
        {
            Invalidate();
            scan = items;
            eligible = scan.Where(x => x.Eligible).ToList();
            excluded = scan.Where(x => !x.Eligible).ToList();
            total = eligible.Sum(x => x.triangles);
            vertices = eligible.Sum(x => (long)x.vertices);
            uniqueMeshes = eligible.Select(x => x.mesh).Distinct().Count();
        }

        void Generate()
        {
            var fresh = SceneScanner.Scan(settings);
            var eligible = fresh.Where(x => x.Eligible).ToList();
            if (!scan.Where(x => x.Eligible).Select(x => (x.renderer, x.mesh, x.triangles, x.replace))
                .SequenceEqual(eligible.Select(x => (x.renderer, x.mesh, x.triangles, x.replace))))
            {
                UpdateScan(fresh);
                error = "The scene changed. Review the updated scan and generate again.";
                return;
            }
            int assets = eligible.Select(x => x.mesh).Distinct().Count() * 4;
            string summary = settings.buildGroups ? $"Build or refresh {eligible.Count} LOD Groups. Undo restores scene changes." :
                "Export meshes only. The scene will stay unchanged.";
            summary += settings.saveAssets ? $"\n\nCreate {assets} new mesh assets in {settings.output}. Saved assets remain after Undo." :
                "\n\nMeshes will be stored in the scene. Save the scene to keep them.";
            if (!EditorUtility.DisplayDialog("Automatic LOD", summary, "Generate", "Cancel")) return;
            Invalidate();
            report = LODGenerator.Generate(settings);
        }

        void DrawReport()
        {
            EditorGUILayout.Space();
            GUILayout.Label(report.cancelled ? "Last run • Cancelled" : "Last run", EditorStyles.boldLabel);
            GUILayout.Label($"{report.completed} processed    {report.sets} unique meshes    {report.assets} assets    {report.failed} failed");
            GUILayout.Label("Actual triangles by level    " + string.Join("  ›  ", report.triangles.Select(n => n.ToString("N0"))),
                EditorStyles.wordWrappedLabel);
            if (report.fallbacks != 0 || report.unchanged != 0)
                EditorGUILayout.HelpBox($"{report.fallbacks} levels used the previous mesh to avoid geometry loss. " +
                    $"{report.unchanged} source meshes had no net reduction.", MessageType.Warning);
            if (report.firstError != null) EditorGUILayout.HelpBox(report.firstError + "  See Console.", MessageType.Error);
        }

        void DrawScan()
        {
            EditorGUILayout.Space();
            GUILayout.Label($"Scene preview    /    {eligible.Count} eligible    {scan.Count - eligible.Count} skipped", EditorStyles.boldLabel);
            GUILayout.Label($"Triangles {total:N0}    Vertices {vertices:N0}    Unique meshes {uniqueMeshes}");
            GUILayout.Label("Target triangles    " + string.Join("  ›  ", settings.quality.Select(q => (total * q / 100d).ToString("N0"))),
                EditorStyles.wordWrappedLabel);
            bool next = Toggle("Show skipped renderers", skipped);
            if (next != skipped) { skipped = next; page = 0; }
            var rows = skipped ? excluded : eligible;
            int last = Math.Max(0, (rows.Count - 1) / PageSize);
            page = Mathf.Clamp(page, 0, last);
            if (last > 0)
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Previous")) page = Math.Max(0, page - 1);
                    GUILayout.Label($"{page + 1} / {last + 1}");
                    if (GUILayout.Button("Next")) page = Math.Min(last, page + 1);
                }
            foreach (var item in rows.Skip(page * PageSize).Take(PageSize))
            {
                if (!item.renderer) continue;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(item.renderer.name, EditorStyles.linkLabel, GUILayout.Width(135)))
                        EditorGUIUtility.PingObject(item.renderer.gameObject);
                    GUILayout.Label(item.reason ?? $"{item.triangles:N0} tri   {item.vertices:N0} v   {item.submeshes} sub   {item.materials} mat");
                    if (item.Eligible && GUILayout.Button("Preview", GUILayout.Width(65)))
                        Run(() => { selected = item; BuildPreview(); });
                }
            }
            if (selected == null || !selected.renderer) return;
            GUILayout.Label(selected.renderer.name, EditorStyles.boldLabel);
            int choice = GUILayout.Toolbar(previewLevel, new[] { "LOD0", "LOD1", "LOD2", "LOD3", "LOD4" });
            if (choice != previewLevel) Run(() => { previewLevel = choice; BuildPreview(); });
            if (!preview || !inspector) return;
            GUILayout.Label($"{MeshAnalyzer.Triangles(preview):N0} triangles    {preview.vertexCount:N0} vertices");
            Rect rect = GUILayoutUtility.GetRect(100, 210, GUILayout.ExpandWidth(true));
            inspector.OnInteractivePreviewGUI(rect, EditorStyles.helpBox);
        }

        void BuildPreview()
        {
            ClearPreview();
            preview = Instantiate(selected.mesh);
            for (int i = 1; i <= previewLevel; i++)
            {
                var next = MeshSimplificationService.Reduce(selected.mesh, settings, i, preview, out _);
                DestroyImmediate(preview);
                preview = next;
            }
            preview.hideFlags = HideFlags.HideAndDontSave;
            inspector = UnityEditor.Editor.CreateEditor(preview);
        }

        void Run(Action action)
        {
            error = null;
            try { action(); }
            catch (ExitGUIException) { throw; }
            catch (Exception ex) { error = ex.Message; Debug.LogException(ex); }
        }
    }
}

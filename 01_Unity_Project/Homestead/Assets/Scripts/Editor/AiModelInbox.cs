using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// The avatar's model inbox (avatar capability #27, Mike 2026-12-11; design: project doc
// claude/avatar-homestead-model-import-design.md). The desktop avatar prepares a model in Blender and, once Mike
// approves the picture, copies the job folder to Homestead Game/Art/AI_Models/_inbox/<id>/ (outside Assets).
// While the Editor is open and idle (never in Play Mode, compiling or importing) this checks the inbox every few
// seconds and hands each new job to AiArtImporter.ImportJob, which writes result.json for the avatar to read.
// Editor only: nothing in the game calls it.
[InitializeOnLoad]
public static class AiModelInbox
{
    const double IntervalSeconds = 5.0;
    static double next;

    public static string AiModels => Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models"));
    public static string Inbox => Path.Combine(AiModels, "_inbox");

    static AiModelInbox()
    {
        EditorApplication.update += Tick;
        EditorApplication.delayCall += () =>
        {
            try { if (!File.Exists(Path.Combine(AiModels, "_sizes.json"))) WriteSizes(); }
            catch (Exception e) { Debug.LogWarning("[AiModelInbox] sizes: " + e.Message); }
        };
    }

    internal static bool ShouldRun(bool isPlaying, bool isCompiling, bool isUpdating) => !isPlaying && !isCompiling && !isUpdating;

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next)
            return;
        next = EditorApplication.timeSinceStartup + IntervalSeconds;
        if (!ShouldRun(EditorApplication.isPlayingOrWillChangePlaymode, EditorApplication.isCompiling, EditorApplication.isUpdating))
            return;
        // never while Mike has a prefab open for editing: his save could undo the import, or the import his edits (#10)
        if (UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null)
            return;
        try { ProcessInbox(); }
        catch (Exception e) { Debug.LogError("[AiModelInbox] " + e); }
    }

    // Imports every ready job in the inbox that has no result yet. Returns how many were handled.
    public static int ProcessInbox()
    {
        if (!Directory.Exists(Inbox))
            return 0;
        int n = 0;
        foreach (string job in Directory.GetDirectories(Inbox))
        {
            string id = Path.GetFileName(job);
            // ".<id>.tmp" is still being copied in by the avatar (final review #1); "_undo" is handled below;
            // processing.json without a result means an earlier try stopped partway: never retry it blindly (#16)
            if (id.StartsWith(".") || id.StartsWith("_") || !File.Exists(Path.Combine(job, "manifest.json"))
                || File.Exists(Path.Combine(job, "result.json")) || File.Exists(Path.Combine(job, "processing.json")))
                continue;
            File.WriteAllText(Path.Combine(job, "processing.json"), "{\"started\": \"" + DateTime.Now.ToString("s") + "\"}");
            // a redo (skipping the backup) is decided by ImportJob from the manifest, and only for her own art
            string json = AiArtImporter.ImportJob(job, false);
            Debug.Log("[AiModelInbox] " + id + ": " + json);
            n++;
        }
        // undo requests from the avatar: _inbox/_undo/<id>.json -> <id>.result.json
        string undo = Path.Combine(Inbox, "_undo");
        if (Directory.Exists(undo))
            foreach (string req in Directory.GetFiles(undo, "*.json"))
            {
                if (req.EndsWith(".result.json"))
                    continue;
                string id = Path.GetFileNameWithoutExtension(req);
                string json = AiArtImporter.UndoJob(id);
                File.WriteAllText(Path.Combine(undo, id + ".result.json"), json);
                File.Delete(req);
                Debug.Log("[AiModelInbox] undo " + id + ": " + json);
                n++;
            }
        if (n > 0)
            WriteSizes();
        return n;
    }

    // _sizes.json: {id: [w, h, d]} from the meshes of every prefab in Resources/Art, for the avatar's size guess.
    public static void WriteSizes()
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var sb = new StringBuilder("{\n");
        bool first = true;
        foreach (string path in Directory.GetFiles("Assets/Resources/Art", "*.prefab"))
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\', '/'));
            if (go == null)
                continue;
            bool any = false;
            var b = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name.StartsWith("Solid_"))
                    continue;
                var mb = mf.sharedMesh.bounds;
                var m = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, ((i & 4) >> 1) - 1));
                    var c = m.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(c, Vector3.zero); any = true; }
                    else b.Encapsulate(c);
                }
            }
            if (!any)
                continue;
            var s = b.size;
            sb.Append(first ? "" : ",\n").Append(" \"").Append(Path.GetFileNameWithoutExtension(path)).Append("\": [")
              .Append(s.x.ToString("0.###", inv)).Append(", ").Append(s.y.ToString("0.###", inv)).Append(", ")
              .Append(s.z.ToString("0.###", inv)).Append("]");
            first = false;
        }
        sb.Append("\n}\n");
        Directory.CreateDirectory(AiModels);
        File.WriteAllText(Path.Combine(AiModels, "_sizes.json"), sb.ToString());
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Scene = UnityEngine.SceneManagement.Scene;
using SceneManager = UnityEngine.SceneManagement.SceneManager;

// The avatar's import path (avatar capability #27, Mike 2026-12-11), beside Claude's Import(id) which is unchanged.
// ImportJob takes one job folder prepared by AvatarApp\blender\prepare_for_unity.py and Mike-approved:
//   * new files go into their own folder, Resources/Art/AI/<id>/<timestamp>/, so nothing old is ever overwritten
//     and a backup prefab always keeps working;
//   * an existing <id>.prefab is first copied to <id>_previous.prefab (an older _previous is moved out to
//     Art/AI_Models/_backups) unless this is a re-do of the AI version just put in (skipBackup);
//   * Solid_ parts are kept invisible: the old prefab's own Solid_ parts win over the auto ones from Blender;
//   * checks run before the save and after it; a failure after the save puts the slot back as it was.
// It writes result.json into the job folder and returns the same text.
public static partial class AiArtImporter
{
    [Serializable] public class JobCheck { public string name; public bool ok; public string detail; }
    [Serializable] public class JobResult
    {
        public bool pass; public string id = ""; public List<JobCheck> checks = new List<JobCheck>();
        public string backup = ""; public List<string> files = new List<string>(); public string error = "";
        public bool redo; public string previous = "";
    }
    [Serializable] class JobManifest { public string id; public int tris; public float[] size; public string size_warning; public string[] textures; public string[] solid_parts; public bool ready; public bool redo; }

    static readonly string[] SupportedPrefixes = { "structure_", "item_", "prop_", "world_" };
    static readonly string[] UnsupportedPrefixes = { "world_tree_", "tool_", "hands_", "animal_", "livestock_", "crop_", "effect_", "trap_", "wood_" };

    public static bool SupportedId(string id) =>
        !string.IsNullOrEmpty(id) && SupportedPrefixes.Any(id.StartsWith) && !UnsupportedPrefixes.Any(id.StartsWith) && !id.EndsWith("_previous");

    public static int BudgetFor(string id) => id.StartsWith("structure_") ? 60000 : id.StartsWith("item_") ? 3000 : 15000;

    static string BackupsDir => Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models/_backups"));

    static void Check(JobResult r, string name, bool ok, string detail) => r.checks.Add(new JobCheck { name = name, ok = ok, detail = detail });

    static bool IsSolid(Transform t, Transform root)
    {
        for (; t != null && t != root; t = t.parent)
            if (t.name.StartsWith(ArtSwap.SolidPrefix))
                return true;
        return false;
    }

    static string Finish(JobResult r, string jobDir, bool pass)
    {
        r.pass = pass && r.checks.All(c => c.ok) && string.IsNullOrEmpty(r.error);
        string json = JsonUtility.ToJson(r, true);
        File.WriteAllText(Path.Combine(jobDir, "result.json"), json);
        return json;
    }

    static void MoveOutOfAssets(string assetPath, string id, string stamp)
    {
        string dst = Path.Combine(BackupsDir, id + "_" + stamp);
        Directory.CreateDirectory(dst);
        File.Copy(assetPath, Path.Combine(dst, Path.GetFileName(assetPath)), true);
        if (File.Exists(assetPath + ".meta"))
            File.Copy(assetPath + ".meta", Path.Combine(dst, Path.GetFileName(assetPath) + ".meta"), true);
        AssetDatabase.DeleteAsset(assetPath);
    }

    // A folder of this job's own new files, moved out of Resources so nothing unused goes into builds (review #12).
    static void MoveFolderOutOfAssets(string folder, string id, string stamp, string suffix = "_failed")
    {
        folder = folder.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(folder))
            return;
        string dst = Path.Combine(BackupsDir, id + "_" + stamp + suffix);
        Directory.CreateDirectory(dst);
        foreach (string f in Directory.GetFiles(folder))
            File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
        AssetDatabase.DeleteAsset(folder);
    }

    // True when the slot's current prefab is the avatar's own work (its model lives in Resources/Art/AI/<id>/).
    public static bool IsAvatarArt(string id) =>
        FbxOfPrefab(ArtDir + id + ".prefab").Contains("/AI/" + id + "/");

    public static string ImportJob(string jobDir, bool skipBackup)
    {
        var res = new JobResult();
        int errors = 0, metaErrors = 0;
        Application.LogCallback onLog = (msg, st, type) =>
        {
            if (type != LogType.Error && type != LogType.Exception)
                return;
            errors++;
            if (IsMetaWriteError(msg))
                metaErrors++;
        };
        // The project sits in OneDrive, which holds a folder it is syncing for a moment, so Unity can fail to write a new file's .meta
        // ("Cannot open file '....meta' for write"). A step that hit that is waited on and run again; only a failure that lasts counts (2027-01-01).
        bool WithMetaRetry(Action step)
        {
            for (int attempt = 0; attempt < MetaRetries; attempt++)
            {
                int metaBefore = metaErrors;
                step();
                int hit = metaErrors - metaBefore;
                if (hit == 0)
                    return true;
                if (attempt + 1 < MetaRetries)
                {
                    errors -= hit;            // any other error this try logged still counts; the meta ones are tried again
                    metaErrors = metaBefore;
                    System.Threading.Thread.Sleep(MetaRetryWaitMs);
                }
            }
            return false;
        }
        Application.logMessageReceived += onLog;
        string id = "", prefabPath = "", previous = "", stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        bool saved = false, hadOld = false, backedUp = false;
        string dir = "", beforeCopy = "";
        try
        {
            var man = JsonUtility.FromJson<JobManifest>(File.ReadAllText(Path.Combine(jobDir, "manifest.json")));
            id = res.id = man.id ?? "";
            prefabPath = ArtDir + id + ".prefab";
            previous = ArtDir + id + "_previous.prefab";

            bool sup = SupportedId(id);
            Check(res, "supported_id", sup, sup ? id : id + " is not a kind of art this can import yet (tools, animals, crops, trees and effects aren't supported)");
            if (!sup)
                return Finish(res, jobDir, false);
            string fbxName = id + "_model.fbx";
            var missing = new List<string>();
            foreach (string n in new[] { fbxName, id + "_basecolor.png" }.Concat(man.textures ?? new string[0]))
                if (!File.Exists(Path.Combine(jobDir, n)) && !missing.Contains(n))
                    missing.Add(n);
            bool present = missing.Count == 0;
            Check(res, "files_present", present, present ? "ok" : "missing from the prepared job: " + string.Join(", ", missing));
            if (!present)
                return Finish(res, jobDir, false);

            hadOld = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            bool redo = (skipBackup || man.redo) && hadOld && IsAvatarArt(id);
            res.redo = redo;
            if (redo && AssetDatabase.LoadAssetAtPath<GameObject>(previous) != null)
                res.previous = previous;
            if (hadOld)   // exactly what is in the slot now, so a failure puts back exactly that
            {
                string keep = Path.Combine(BackupsDir, id + "_" + stamp + "_before");
                Directory.CreateDirectory(keep);
                File.Copy(prefabPath, Path.Combine(keep, id + ".prefab"), true);
                beforeCopy = Path.Combine(keep, id + ".prefab");
            }

            // 1. the new files, in their own folder
            dir = ArtDir + "AI/" + id + "/" + stamp + "/";
            Directory.CreateDirectory(dir);
            foreach (string f in Directory.GetFiles(jobDir))
            {
                string n = Path.GetFileName(f);
                if (n == fbxName || (n.StartsWith(id + "_") && n.EndsWith(".png")))
                {
                    File.Copy(f, dir + n);
                    res.files.Add(dir + n);
                }
            }
            WithMetaRetry(AssetDatabase.Refresh);
            Texture2D bc = null, nm = null, mk = null;
            WithMetaRetry(() => bc = JobTexture(dir + id + "_basecolor.png", t => { t.sRGBTexture = true; }));
            WithMetaRetry(() => nm = JobTexture(dir + id + "_normal.png", t => { t.textureType = TextureImporterType.NormalMap; }));
            WithMetaRetry(() => mk = JobTexture(dir + id + "_mask.png", t => { t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; }));
            WithMetaRetry(() =>
            {
                var mi = (ModelImporter)AssetImporter.GetAtPath(dir + fbxName);
                mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = false; mi.importLights = false;
                mi.materialImportMode = ModelImporterMaterialImportMode.None;
                mi.SaveAndReimport();
            });

            // 2. one HDRP/Lit material, from the axe's as Import() does
            var mat = new Material(AssetDatabase.LoadAssetAtPath<Material>(ArtDir + "tool_axe_wood.mat"));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseColorMap", bc);
            mat.SetTexture("_NormalMap", nm);
            mat.SetTexture("_MaskMap", mk);
            mat.SetFloat("_NormalScale", 1f);
            mat.SetFloat("_MetallicRemapMin", 0f); mat.SetFloat("_MetallicRemapMax", 1f);
            mat.SetFloat("_SmoothnessRemapMin", 0f); mat.SetFloat("_SmoothnessRemapMax", 1f);
            mat.SetFloat("_AORemapMin", 0f); mat.SetFloat("_AORemapMax", 1f);
            ResetKeywords(mat);
            AssetDatabase.CreateAsset(mat, dir + id + "_ai.mat");
            AssetDatabase.SaveAssetIfDirty(mat);
            res.files.Add(dir + id + "_ai.mat");

            // 3. the prefab, built in a preview scene so Mike's open scene is never touched
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(dir + fbxName);
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(id);
                SceneManager.MoveGameObjectToScene(root, scene);
                var inst = (GameObject)UnityEngine.Object.Instantiate(fbx);
                SceneManager.MoveGameObjectToScene(inst, scene);
                var kids = new List<Transform>();
                foreach (Transform t in inst.transform)
                    kids.Add(t);
                if (kids.Count == 0) { inst.name = "Body"; kids.Add(inst.transform); inst = null; }
                foreach (Transform t in kids)
                    t.SetParent(root.transform, false);
                if (inst != null)
                    UnityEngine.Object.DestroyImmediate(inst);

                if (old != null)
                {
                    var oldInst = (GameObject)UnityEngine.Object.Instantiate(old);
                    SceneManager.MoveGameObjectToScene(oldInst, scene);
                    oldInst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    oldInst.transform.localScale = Vector3.one;
                    var oldSolids = oldInst.GetComponentsInChildren<Transform>(true)
                        .Where(t => t != oldInst.transform && t.name.StartsWith(ArtSwap.SolidPrefix) && !IsSolid(t.parent, oldInst.transform)).ToList();
                    if (oldSolids.Count > 0)
                    {
                        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t != root.transform && t.name.StartsWith(ArtSwap.SolidPrefix)).ToList())
                            if (t != null) UnityEngine.Object.DestroyImmediate(t.gameObject);
                        foreach (var s in oldSolids)
                            s.SetParent(root.transform, true);
                    }
                    // anchors (Anchor_Smoke, Anchor_Mouth ...) keep their places: same slot, same size
                    foreach (var a in oldInst.GetComponentsInChildren<Transform>(true)
                                 .Where(t => t.name.StartsWith("Anchor_") && !IsSolid(t, oldInst.transform)).ToList())
                        if (root.GetComponentsInChildren<Transform>(true).All(t => t.name != a.name))
                            a.SetParent(root.transform, true);
                    UnityEngine.Object.DestroyImmediate(oldInst);
                }

                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (IsSolid(r.transform, root.transform)) r.enabled = false;
                    else r.sharedMaterial = mat;
                }
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(c);

                // 4. checks before the save
                int tris = 0;
                bool anyBounds = false;
                var bounds = new Bounds();
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || IsSolid(mf.transform, root.transform))
                        continue;
                    for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                        tris += (int)mf.sharedMesh.GetIndexCount(s) / 3;
                    var rr = mf.GetComponent<Renderer>();
                    if (rr != null) { if (!anyBounds) { bounds = rr.bounds; anyBounds = true; } else bounds.Encapsulate(rr.bounds); }
                }
                int budget = BudgetFor(id);
                Check(res, "tris_within_budget", tris > 0 && tris <= budget * 1.05f, tris + " triangles (budget " + budget + ")");
                var spec = ArtSwap.SpecFor(id);
                if (spec != null && spec.expectedSize != Vector3.zero && anyBounds)
                {
                    var e = spec.expectedSize; var g = bounds.size;
                    bool ok = Mathf.Abs(g.x - e.x) <= 0.25f * e.x && Mathf.Abs(g.y - e.y) <= 0.25f * e.y && Mathf.Abs(g.z - e.z) <= 0.25f * e.z;
                    Check(res, "size_within_25pct", ok, $"size {g.x:0.00} x {g.y:0.00} x {g.z:0.00} m, expected about {e.x:0.00} x {e.y:0.00} x {e.z:0.00} m");
                }
                else
                    Check(res, "size_within_25pct", true, "no expected size");
                if (!res.checks.All(c => c.ok))
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                    scene = default;
                    MoveFolderOutOfAssets(dir, id, stamp);
                    return Finish(res, jobDir, false);
                }

                // 5. backup, then save over the slot (SaveAsPrefabAsset keeps the GUID of an existing prefab)
                if (hadOld && !redo)
                {
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(previous) != null)
                        MoveOutOfAssets(previous, id + "_previous", stamp);
                    AssetDatabase.CopyAsset(prefabPath, previous);
                    res.backup = previous;
                    backedUp = true;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                saved = true;
            }
            finally
            {
                if (scene.IsValid())
                    EditorSceneManager.ClosePreviewScene(scene);
            }

            // 6. checks after the save
            ArtSwap.ResetCache();
            bool loads = Resources.Load<GameObject>("Art/" + id) != null;
            Check(res, "prefab_loads", loads, loads ? "ok" : "Resources.Load could not find Art/" + id);
            Check(res, "no_console_errors", errors == 0, errors == 0 ? "ok" : errors + " error(s) in the console during the import");
            if (!res.checks.All(c => c.ok))
            {
                Restore(id, prefabPath, beforeCopy, hadOld, stamp);
                MoveFolderOutOfAssets(dir, id, stamp);
            }
            return Finish(res, jobDir, true);
        }
        catch (Exception e)
        {
            res.error = e.Message;
            if (saved)
                Restore(id, prefabPath, beforeCopy, hadOld, stamp);
            if (dir != "")
                MoveFolderOutOfAssets(dir, id, stamp);
            return Finish(res, jobDir, false);
        }
        finally
        {
            Application.logMessageReceived -= onLog;
        }
    }

    // Undo of the avatar's last import of id (asked for by Mike through the avatar, or run by Claude):
    // the <id>_previous backup goes back over the slot; a slot that was empty before is moved out to
    // Art/AI_Models/_backups. The AI files under Resources/Art/AI/<id>/ stay (unused) for inspection.
    // Returns {"pass", "id", "detail"} as JSON.
    public static string UndoJob(string id)
    {
        string prefabPath = ArtDir + id + ".prefab", previous = ArtDir + id + "_previous.prefab";
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        string detail, herFolder = ""; bool ok = true;
        if (!SupportedId(id))
        { ok = false; detail = id + " is not a slot the avatar can change"; }
        else if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null || !IsAvatarArt(id))
        { ok = false; detail = "the art in this slot now isn't the avatar's (someone changed it since), so nothing was touched"; }
        else if (AssetDatabase.LoadAssetAtPath<GameObject>(previous) != null)
        {
            herFolder = Path.GetDirectoryName(FbxOfPrefab(prefabPath)).Replace('\\', '/');
            string keep = Path.Combine(BackupsDir, id + "_undone_" + stamp);
            Directory.CreateDirectory(keep);
            File.Copy(prefabPath, Path.Combine(keep, id + ".prefab"), true);   // her version, kept outside Assets
            File.Copy(previous, prefabPath, true);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);
            detail = "put the old art back from " + previous + " (her version is kept in Art/AI_Models/_backups)";
        }
        else
        {
            herFolder = Path.GetDirectoryName(FbxOfPrefab(prefabPath)).Replace('\\', '/');
            MoveOutOfAssets(prefabPath, id + "_undone", stamp);
            detail = "the slot had no art before, so the avatar's model was moved out to Art/AI_Models/_backups";
        }
        if (herFolder != "")   // her model's files are unused now: out of Resources, kept in _backups
            MoveFolderOutOfAssets(herFolder, id, stamp, "_undonefiles");
        ArtSwap.ResetCache();
        return "{\n    \"pass\": " + (ok ? "true" : "false") + ",\n    \"id\": \"" + id + "\",\n    \"detail\": \"" + detail.Replace("\"", "'") + "\"\n}";
    }

    static string FbxOfPrefab(string prefabPath) =>
        AssetDatabase.GetDependencies(prefabPath, true).FirstOrDefault(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) ?? "";

    // Puts the slot back exactly as it was before a failed import: the file copy taken just before, written over
    // the prefab (its .meta, so its GUID, stays); a slot that was empty has the new prefab moved out.
    static void Restore(string id, string prefabPath, string beforeCopy, bool hadOld, string stamp)
    {
        if (hadOld && File.Exists(beforeCopy))
        {
            File.Copy(beforeCopy, prefabPath, true);
            AssetDatabase.ImportAsset(prefabPath, ImportAssetOptions.ForceUpdate);
        }
        else if (!hadOld && AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            MoveOutOfAssets(prefabPath, id + "_failed", stamp);
        ArtSwap.ResetCache();
    }

    const int MetaRetries = 8, MetaRetryWaitMs = 250;

    // Unity's two messages when it can't write a .meta file (OneDrive holding the folder).
    public static bool IsMetaWriteError(string message) =>
        message != null && ((message.Contains(".meta'") && message.Contains("for write")) || message.StartsWith("Failed to write meta file"));

    static Texture2D JobTexture(string path, Action<TextureImporter> set)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null)
            return null;
        set(ti);
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}

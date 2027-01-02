using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// EditMode tests for the avatar's model inbox (avatar capability #27, Mike 2026-12-11): AiArtImporter.ImportJob and
// AiModelInbox are Editor scripts in Assembly-CSharp-Editor, reached by reflection as HandsTests reaches the game.
// Fixtures are real outputs of AvatarApp\blender\prepare_for_unity.py kept OUTSIDE Assets in
// Art/AI_Models/_testfixtures (prop_aitest: a plain prop; structure_aitest: a shed with Solid_ roof and walls).
// Everything the tests make is under ids *_aitest* and is deleted in TearDown.
public class AiModelInboxTests
{
    const string ArtDir = "Assets/Resources/Art/";
    static string Fixtures => Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models/_testfixtures"));
    // Outside OneDrive (2026-12-29): under Art/ OneDrive marked the job folders read-only and TearDown could not delete them, failing all 18 tests.
    static string Scratch => Path.Combine(Path.GetTempPath(), "HomesteadAiTestScratch");

    [Serializable] class Check { public string name; public bool ok; public string detail; }
    [Serializable] class Result { public bool pass; public string id; public Check[] checks; public string backup; public string[] files; public string error; }

    static Type Find(string name) =>
        AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch (Exception) { return new Type[0]; } })
                 .First(t => t.Name == name);

    static Result Import(string fixtureId, bool skipBackup)
    {
        string job = Path.Combine(Scratch, fixtureId + "_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(job);
        foreach (string f in Directory.GetFiles(Path.Combine(Fixtures, fixtureId)))
            File.Copy(f, Path.Combine(job, Path.GetFileName(f)));
        var m = Find("AiArtImporter").GetMethod("ImportJob", BindingFlags.Public | BindingFlags.Static);
        string json = (string)m.Invoke(null, new object[] { job, skipBackup });
        Assert.IsTrue(File.Exists(Path.Combine(job, "result.json")), "result.json not written");
        return JsonUtility.FromJson<Result>(json);
    }

    static string FbxOf(string prefabPath) =>
        AssetDatabase.GetDependencies(prefabPath, true).FirstOrDefault(p => p.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase));

    static Check CheckNamed(Result r, string name) => r.checks.First(c => c.name == name);

    // OneDrive marks the folders it syncs read-only, and Directory.Delete refuses those (2026-12-29): clear the flags first.
    static void ForceDelete(string dir)
    {
        foreach (string p in Directory.GetFileSystemEntries(dir, "*", SearchOption.AllDirectories))
            File.SetAttributes(p, FileAttributes.Normal);
        File.SetAttributes(dir, FileAttributes.Directory);
        Directory.Delete(dir, true);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (string id in new[] { "prop_aitest", "structure_aitest", "tool_aitest", "item_aitest" })
        {
            foreach (string p in new[] { ArtDir + id + ".prefab", ArtDir + id + "_previous.prefab", ArtDir + "AI/" + id })
                AssetDatabase.DeleteAsset(p);
            string outside = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models/" + id));
            if (Directory.Exists(outside)) ForceDelete(outside);
        }
        if (Directory.Exists(Scratch)) ForceDelete(Scratch);
        string backups = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models/_backups"));
        if (Directory.Exists(backups))
            foreach (string d in Directory.GetDirectories(backups, "*_aitest*")) ForceDelete(d);
        if (AssetDatabase.IsValidFolder(ArtDir + "AI") && !Directory.EnumerateFileSystemEntries(ArtDir + "AI").Any())
            AssetDatabase.DeleteAsset(ArtDir + "AI");
        Find("ArtSwap").GetMethod("ResetCache").Invoke(null, null);
    }

    // 2027-01-01: OneDrive holding a folder makes Unity fail to write a new .meta; the import waits and tries that step again instead of failing.
    [Test]
    public void MetaWriteErrorsAreRecognised()
    {
        var m = Find("AiArtImporter").GetMethod("IsMetaWriteError", BindingFlags.Public | BindingFlags.Static);
        bool Is(string s) => (bool)m.Invoke(null, new object[] { s });
        Assert.IsTrue(Is("Cannot open file 'Assets/Resources/Art/AI/prop_aitest/20270101_142255_999/prop_aitest_normal.png.meta' for write."));
        Assert.IsTrue(Is("Failed to write meta file 'Assets/Resources/Art/AI/prop_aitest/x/prop_aitest_normal.png.meta'"));
        Assert.IsFalse(Is("Cannot open file 'Assets/Resources/Art/prop_aitest.prefab' for write."));
        Assert.IsFalse(Is("NullReferenceException: Object reference not set"));
        Assert.IsFalse(Is(null));
    }

    [Test]
    public void ImportJob_NewId_CreatesPrefab()
    {
        Result r = Import("prop_aitest", false);
        Assert.IsTrue(r.pass, "failed: " + r.error + " " + string.Join("; ", r.checks.Select(c => c.name + "=" + c.ok + " " + c.detail)));
        Assert.IsNotNull(Resources.Load<GameObject>("Art/prop_aitest"));
        StringAssert.StartsWith(ArtDir + "AI/prop_aitest/", FbxOf(ArtDir + "prop_aitest.prefab"));
        Assert.IsTrue(CheckNamed(r, "prefab_loads").ok);
        Assert.IsTrue(CheckNamed(r, "no_console_errors").ok);
    }

    [Test]
    public void ImportJob_Existing_MakesPrevious()
    {
        Assert.IsTrue(Import("prop_aitest", false).pass);
        string first = FbxOf(ArtDir + "prop_aitest.prefab");
        Result second = Import("prop_aitest", false);
        Assert.IsTrue(second.pass);
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest_previous.prefab"));
        Assert.AreEqual(first, FbxOf(ArtDir + "prop_aitest_previous.prefab"), "the backup must keep using the old model");
        Assert.AreNotEqual(first, FbxOf(ArtDir + "prop_aitest.prefab"));
    }

    [Test]
    public void ImportJob_Redo_KeepsOriginalPrevious()
    {
        Assert.IsTrue(Import("prop_aitest", false).pass);
        string original = FbxOf(ArtDir + "prop_aitest.prefab");
        Assert.IsTrue(Import("prop_aitest", false).pass);   // replace: backup = original
        Assert.IsTrue(Import("prop_aitest", true).pass);    // a turn re-do: no new backup
        Assert.AreEqual(original, FbxOf(ArtDir + "prop_aitest_previous.prefab"));
    }

    [Test]
    public void ImportJob_Unsupported_Fails()
    {
        // a fixture copied under an unsupported id
        string src = Path.Combine(Fixtures, "prop_aitest"), dst = Path.Combine(Fixtures, "tool_aitest");
        Directory.CreateDirectory(dst);
        try
        {
            foreach (string f in Directory.GetFiles(src))
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f).Replace("prop_aitest", "tool_aitest")), true);
            string mp = Path.Combine(dst, "manifest.json");
            File.WriteAllText(mp, File.ReadAllText(mp).Replace("prop_aitest", "tool_aitest"));
            Result r = Import("tool_aitest", false);
            Assert.IsFalse(r.pass);
            Assert.IsFalse(CheckNamed(r, "supported_id").ok);
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "tool_aitest.prefab"));
        }
        finally { ForceDelete(dst); }
    }

    [Test]
    public void Inbox_WaitsDuringPlayMode()
    {
        var m = Find("AiModelInbox").GetMethod("ShouldRun", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
        Assert.IsFalse((bool)m.Invoke(null, new object[] { true, false, false }));
        Assert.IsFalse((bool)m.Invoke(null, new object[] { false, true, false }));
        Assert.IsFalse((bool)m.Invoke(null, new object[] { false, false, true }));
        Assert.IsTrue((bool)m.Invoke(null, new object[] { false, false, false }));
    }

    [Test]
    public void ImportJob_SolidParts_InvisibleCollidable()
    {
        Result r = Import("structure_aitest", false);
        Assert.IsTrue(r.pass, r.error + " " + string.Join("; ", r.checks.Select(c => c.name + "=" + c.ok + " " + c.detail)));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "structure_aitest.prefab");
        var roof = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Solid_Roof");
        Assert.IsNotNull(roof, "no Solid_Roof");
        Assert.IsFalse(roof.GetComponent<MeshRenderer>().enabled, "solid parts must be invisible");
        Assert.AreEqual(4, prefab.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Solid_")));
        Assert.AreEqual(0, prefab.GetComponentsInChildren<Collider>(true).Length, "the prefab carries no colliders; ArtSwap adds them");
        // what ArtSwap does with it in the game: a box fitted to the Solid_ mesh
        var inst = (GameObject)UnityEngine.Object.Instantiate(prefab);
        try
        {
            var r2 = inst.GetComponentsInChildren<Transform>(true).First(t => t.name == "Solid_Roof");
            Find("ArtSwap").GetMethod("AddSolidCollider", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { r2.gameObject });
            var box = r2.GetComponent<BoxCollider>();
            Assert.Greater(box.size.x, 1f);
            Assert.Greater(box.size.z, 1f);
        }
        finally { UnityEngine.Object.DestroyImmediate(inst); }
    }

    // A job made from a fixture, optionally under another id and with its manifest changed.
    static Result ImportAs(string fixtureId, string newId, Func<string, string> manifestEdit, bool skipBackup = false)
    {
        string job = Path.Combine(Scratch, newId + "_" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(job);
        foreach (string f in Directory.GetFiles(Path.Combine(Fixtures, fixtureId)))
            File.Copy(f, Path.Combine(job, Path.GetFileName(f).Replace(fixtureId, newId)));
        string mp = Path.Combine(job, "manifest.json");
        string man = File.ReadAllText(mp).Replace(fixtureId, newId);
        File.WriteAllText(mp, manifestEdit != null ? manifestEdit(man) : man);
        var m = Find("AiArtImporter").GetMethod("ImportJob", BindingFlags.Public | BindingFlags.Static);
        return JsonUtility.FromJson<Result>((string)m.Invoke(null, new object[] { job, skipBackup }));
    }

    static void HandMadePrefab(string id, string childName)
    {
        var root = new GameObject(id);
        new GameObject(childName).transform.SetParent(root.transform, false);
        PrefabUtility.SaveAsPrefabAsset(root, ArtDir + id + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    static bool HasChild(string prefabPath, string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponentsInChildren<Transform>(true).Any(t => t.name == name);

    [Test]   // final review #2
    public void UndoJob_CurrentArtNotAvatars_Refuses()
    {
        HandMadePrefab("prop_aitest", "HandA");
        Assert.IsTrue(Import("prop_aitest", false).pass);          // backup = HandA
        HandMadePrefab("prop_aitest", "HandB");                    // later, someone else replaces the slot
        StringAssert.Contains("\"pass\": false", Undo("prop_aitest"));
        Assert.IsTrue(HasChild(ArtDir + "prop_aitest.prefab", "HandB"), "undo must not touch art that isn't hers");
    }

    [Test]   // final review #3
    public void ImportJob_RedoFlag_IgnoredWhenCurrentArtIsNotHers()
    {
        HandMadePrefab("prop_aitest", "HandA");
        Assert.IsTrue(Import("prop_aitest", false).pass);          // _previous = HandA
        HandMadePrefab("prop_aitest", "HandB");                    // someone else's art now
        var r = ImportAs("prop_aitest", "prop_aitest", m => m.Replace("\"ready\": true", "\"ready\": true, \"redo\": true"));
        Assert.IsTrue(r.pass, r.error);
        Assert.IsTrue(HasChild(ArtDir + "prop_aitest_previous.prefab", "HandB"), "HandB must be backed up, not lost");
    }

    [Test]   // final review #3 (the good case: a real redo keeps the art from before her)
    public void ImportJob_RedoFlag_SkipsBackupAfterHerOwnImport()
    {
        HandMadePrefab("prop_aitest", "HandA");
        Assert.IsTrue(Import("prop_aitest", false).pass);
        var r = ImportAs("prop_aitest", "prop_aitest", m => m.Replace("\"ready\": true", "\"ready\": true, \"redo\": true"));
        Assert.IsTrue(r.pass, r.error);
        Assert.IsTrue(HasChild(ArtDir + "prop_aitest_previous.prefab", "HandA"));
    }

    [Test]   // final review #12
    public void ImportJob_FailsBeforeSave_LeavesNothingInResources()
    {
        var r = ImportAs("prop_aitest", "item_aitest", null);      // 15,000 triangles: over an item's 3,000
        Assert.IsFalse(r.pass);
        Assert.IsFalse(CheckNamed(r, "tris_within_budget").ok);
        Assert.IsFalse(Directory.Exists(ArtDir + "AI/item_aitest") && Directory.GetFiles(ArtDir + "AI/item_aitest", "*", SearchOption.AllDirectories).Any(f => !f.EndsWith(".meta")),
                       "a failed job must not leave files in Resources (they would go into builds)");
    }

    [Test]   // final review #1
    public void ImportJob_MissingListedTexture_Fails()
    {
        var r = ImportAs("prop_aitest", "prop_aitest", m => m.Replace("\"prop_aitest_normal.png\"", "\"prop_aitest_normal.png\", \"prop_aitest_missing.png\""));
        Assert.IsFalse(r.pass);
        Assert.IsFalse(CheckNamed(r, "files_present").ok);
    }

    [Test]   // final review #1 / #16
    public void Inbox_SkipsTempAndInProgressJobs()
    {
        string inbox = (string)Find("AiModelInbox").GetProperty("Inbox").GetValue(null);
        string tmp = Path.Combine(inbox, ".prop_aitest.tmp"), busy = Path.Combine(inbox, "prop_aitest");
        try
        {
            foreach (string d in new[] { tmp, busy })
            {
                Directory.CreateDirectory(d);
                foreach (string f in Directory.GetFiles(Path.Combine(Fixtures, "prop_aitest")))
                    File.Copy(f, Path.Combine(d, Path.GetFileName(f)), true);
            }
            File.WriteAllText(Path.Combine(busy, "processing.json"), "{}");
            int n = (int)Find("AiModelInbox").GetMethod("ProcessInbox").Invoke(null, null);
            Assert.AreEqual(0, n);
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest.prefab"));
        }
        finally
        {
            foreach (string d in new[] { tmp, busy })
                if (Directory.Exists(d))
                {
                    // OneDrive folders can be read-only; clear that before deleting the test's own folders
                    foreach (string f in Directory.GetFileSystemEntries(d, "*", SearchOption.AllDirectories).Append(d))
                        File.SetAttributes(f, File.GetAttributes(f) & ~FileAttributes.ReadOnly);
                    ForceDelete(d);
                }
        }
    }

    [Test]   // final review #11
    public void UndoJob_KeepsTheSlotsGuid()
    {
        HandMadePrefab("prop_aitest", "HandA");
        string guid = AssetDatabase.AssetPathToGUID(ArtDir + "prop_aitest.prefab");
        Assert.IsTrue(Import("prop_aitest", false).pass);
        StringAssert.Contains("\"pass\": true", Undo("prop_aitest"));
        Assert.AreEqual(guid, AssetDatabase.AssetPathToGUID(ArtDir + "prop_aitest.prefab"));
        Assert.IsTrue(HasChild(ArtDir + "prop_aitest.prefab", "HandA"));
    }

    static string Undo(string id) =>
        (string)Find("AiArtImporter").GetMethod("UndoJob", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { id });

    [Test]
    public void UndoJob_PutsOldArtBack()
    {
        Assert.IsTrue(Import("prop_aitest", false).pass);
        string original = FbxOf(ArtDir + "prop_aitest.prefab");
        Assert.IsTrue(Import("prop_aitest", false).pass);
        StringAssert.Contains("\"pass\": true", Undo("prop_aitest"));
        Assert.AreEqual(original, FbxOf(ArtDir + "prop_aitest.prefab"), "undo must bring back the art from before");
    }

    [Test]
    public void UndoJob_EmptySlot_MovesAvatarArtOut()
    {
        Assert.IsTrue(Import("prop_aitest", false).pass);
        StringAssert.Contains("\"pass\": true", Undo("prop_aitest"));
        Assert.IsNull(AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest.prefab"));
        string backups = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../Art/AI_Models/_backups"));
        Assert.IsTrue(Directory.GetDirectories(backups, "prop_aitest_undone_*").Length > 0, "the model is kept outside Assets, not deleted");
        Assert.IsFalse(Directory.Exists(ArtDir + "AI/prop_aitest") && Directory.GetFiles(ArtDir + "AI/prop_aitest", "*", SearchOption.AllDirectories).Any(f => !f.EndsWith(".meta")),
                       "the undone model's files must leave Resources (they would go into builds)");
    }

    [Test]
    public void UndoJob_NotAvatarArt_Refuses()
    {
        // a slot whose art the avatar didn't make and that has no backup: nothing is touched
        var root = new GameObject("prop_aitest");
        PrefabUtility.SaveAsPrefabAsset(root, ArtDir + "prop_aitest.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        StringAssert.Contains("\"pass\": false", Undo("prop_aitest"));
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest.prefab"));
    }

    [Test]
    public void ImportJob_CarriesOldAnchors()
    {
        var root = new GameObject("prop_aitest");
        var a = new GameObject("Anchor_Smoke");
        a.transform.SetParent(root.transform, false);
        a.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        PrefabUtility.SaveAsPrefabAsset(root, ArtDir + "prop_aitest.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        Assert.IsTrue(Import("prop_aitest", false).pass);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest.prefab");
        var kept = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Anchor_Smoke");
        Assert.IsNotNull(kept, "the anchor was not carried over");
        Assert.That(Vector3.Distance(kept.position, new Vector3(0f, 1.1f, 0f)), Is.LessThan(0.001f));
    }

    [Test]
    public void ImportJob_CarriesOldSolids()
    {
        // an existing prefab whose author placed a Solid_ part: the new AI model keeps it, in the same place, invisible
        var root = new GameObject("prop_aitest");
        var solid = GameObject.CreatePrimitive(PrimitiveType.Cube);
        solid.name = "Solid_Custom";
        solid.transform.SetParent(root.transform, false);
        solid.transform.localPosition = new Vector3(1f, 2f, 3f);
        UnityEngine.Object.DestroyImmediate(solid.GetComponent<Collider>());
        PrefabUtility.SaveAsPrefabAsset(root, ArtDir + "prop_aitest.prefab");
        UnityEngine.Object.DestroyImmediate(root);

        Result r = Import("prop_aitest", false);
        Assert.IsTrue(r.pass, r.error);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtDir + "prop_aitest.prefab");
        var kept = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Solid_Custom");
        Assert.IsNotNull(kept, "old Solid_ part was not carried over");
        Assert.That(Vector3.Distance(kept.position, new Vector3(1f, 2f, 3f)), Is.LessThan(0.001f));
        Assert.IsFalse(kept.GetComponent<MeshRenderer>().enabled);
    }
}

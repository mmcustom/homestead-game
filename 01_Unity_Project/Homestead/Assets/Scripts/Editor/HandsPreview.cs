using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// New hands H1 (2026-11-30): renders the first-person hands holding a tool to a PNG in Temp/McpShots, without Play mode, for checking art before a playtest.
// Builds a real PlayerHands in a preview scene (the same Build and Apply the game uses), puts a ground plane and a sun under it, renders the hands straight from a
// camera that sees every layer (the game draws them through ViewmodelPass instead), and destroys everything it made before it returns.
public static class HandsPreview
{
    public static string Render(string toolId, string fileName, bool emptyUp = false, bool phone = false, System.Action<PlayerHands> tweak = null)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var made = new List<GameObject>();
        GameObject Make(string name)
        {
            var go = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            made.Add(go);
            return go;
        }
        RenderTexture rt = null;
        try
        {
            GameObject sunObject = Make("Preview Sun");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 30000f; // lux, a bright overcast-to-sunny day; the volume below fixes the exposure so frames compare
            sunObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            sunObject.transform.rotation = Quaternion.Euler(40f, 150f, 0f);

            GameObject volumeObject = Make("Preview Volume");
            var volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var exposure = profile.Add<UnityEngine.Rendering.HighDefinition.Exposure>(true);
            exposure.mode.Override(UnityEngine.Rendering.HighDefinition.ExposureMode.Fixed);
            exposure.fixedExposure.Override(13.5f);
            volume.sharedProfile = profile;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(ground, scene);
            made.Add(ground);
            ground.transform.position = new Vector3(0f, -1.7f, 0f);
            ground.transform.localScale = Vector3.one * 5f;

            GameObject camObject = Make("Preview Camera");
            var cam = camObject.AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            var hd = camObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            hd.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.45f, 0.5f, 0.55f);

            GameObject holder = Make("Preview Player");
            var hands = holder.AddComponent<PlayerHands>();
            hands.Build(cam);
            cam.cullingMask = -1;
            if (emptyUp)
            {
                typeof(PlayerHands).GetField("upR", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hands, 1f);
                typeof(PlayerHands).GetField("upL", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hands, 1f);
            }
            if (phone)
            {
                // The phone up (PhoneView): its art at PhoneAt on the rig, and the hands' phone hold.
                GameObject art = Resources.Load<GameObject>("Art/" + PhoneView.ArtId);
                if (art != null)
                {
                    GameObject p = Object.Instantiate(art, hands.Rig.transform, false);
                    p.transform.localPosition = new Vector3(HandPoseRules.PhoneAt.x, HandPoseRules.PhoneAt.y, HandPoseRules.PhoneAt.z);
                    p.transform.localScale = Vector3.one * HandPoseRules.PhoneScale;
                }
                typeof(PlayerHands).GetField("phoning", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hands, true);
            }
            hands.Apply(string.IsNullOrEmpty(toolId) ? null : toolId, 1f, 0f, 0f, HandMotion.Idle);
            if (tweak != null)
                tweak(hands); // to try a pose before it goes into the rules
            hands.Rig.SetActive(true);

            rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            for (int i = 0; i < 4; i++)
                cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/McpShots"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, fileName + ".png");
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            return path;
        }
        finally
        {
            for (int i = made.Count - 1; i >= 0; i--)
                if (made[i] != null)
                    Object.DestroyImmediate(made[i]);
            if (rt != null)
                rt.Release();
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}

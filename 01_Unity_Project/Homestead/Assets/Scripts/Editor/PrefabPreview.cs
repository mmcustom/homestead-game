using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Slice L3 (2026-12-01): renders art prefabs (Resources/Art) to a PNG in Temp/McpShots without Play mode, for checking animals and structures before a playtest.
// Each prefab is set down at its spot, optionally posed at a time into a clip of its Animator's state; a ground plane, a sun and a fixed exposure (as HandsPreview)
// light them, and everything made is destroyed before it returns.
public static class PrefabPreview
{
    public struct Item
    {
        public string artId;       // under Resources/Art
        public Vector3 position;
        public float yaw;
        public float scale;
        public string state;       // an Animator state to pose (null: as it stands)
        public float time;         // normalised time into the state's clip
    }

    public static string Render(IList<Item> items, Vector3 cameraAt, Vector3 lookAt, string fileName, float fov = 35f) => Render(items, cameraAt, lookAt, fileName, fov, null);

    // ... with extra things built under a root in the scene first (a structure's code-drawn view, say).
    public static string Render(IList<Item> items, Vector3 cameraAt, Vector3 lookAt, string fileName, float fov, System.Action<Transform> build)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var made = new List<GameObject>();
        GameObject Add(GameObject go)
        {
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
            made.Add(go);
            return go;
        }
        RenderTexture rt = null;
        try
        {
            var sunObject = Add(new GameObject("Preview Sun"));
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 30000f;
            sun.shadows = LightShadows.Soft;
            sunObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            Vector3 view = lookAt - cameraAt;
            float viewYaw = Mathf.Atan2(view.x, view.z) * Mathf.Rad2Deg;
            sunObject.transform.rotation = Quaternion.Euler(50f, viewYaw + 30f, 0f); // over the camera's shoulder
            var fillObject = Add(new GameObject("Preview Fill"));
            var fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 8000f; // the sky's light, from the other side, so shade is not black
            fillObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            fillObject.transform.rotation = Quaternion.Euler(25f, viewYaw - 120f, 0f);

            var volumeObject = Add(new GameObject("Preview Volume"));
            var volume = volumeObject.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            var exposure = profile.Add<UnityEngine.Rendering.HighDefinition.Exposure>(true);
            exposure.mode.Override(UnityEngine.Rendering.HighDefinition.ExposureMode.Fixed);
            exposure.fixedExposure.Override(13.5f);
            volume.sharedProfile = profile;

            GameObject ground = Add(GameObject.CreatePrimitive(PrimitiveType.Plane));
            ground.transform.localScale = Vector3.one * 3f;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.32f, 0.36f, 0.22f));
            ground.GetComponent<MeshRenderer>().SetPropertyBlock(block);

            if (build != null)
                build(Add(new GameObject("Preview Build")).transform);
            foreach (Item item in items)
            {
                GameObject prefab = item.artId.StartsWith("Assets/") ? AssetDatabase.LoadAssetAtPath<GameObject>(item.artId) : Resources.Load<GameObject>("Art/" + item.artId); // a full asset path previews a pack's prefab in place
                if (prefab == null)
                    continue;
                GameObject go = Add(Object.Instantiate(prefab));
                go.transform.position = item.position;
                go.transform.rotation = Quaternion.Euler(0f, item.yaw, 0f);
                if (item.scale > 0f)
                    go.transform.localScale *= item.scale;
                if (!string.IsNullOrEmpty(item.state))
                    Pose(go, item.state, item.time);
            }

            var camObject = Add(new GameObject("Preview Camera"));
            var cam = camObject.AddComponent<Camera>();
            cam.scene = scene;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            var hd = camObject.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
            hd.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = new Color(0.55f, 0.62f, 0.7f);
            camObject.transform.position = cameraAt;
            camObject.transform.LookAt(lookAt);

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

    // Samples the clip of an Animator state (on the first Animator under go) at a normalised time.
    static void Pose(GameObject go, string state, float time)
    {
        Animator animator = go.GetComponentInChildren<Animator>(true);
        var controller = animator != null ? animator.runtimeAnimatorController as UnityEditor.Animations.AnimatorController : null;
        if (controller == null)
            return;
        foreach (var child in controller.layers[0].stateMachine.states)
        {
            if (child.state.name != state)
                continue;
            var clip = child.state.motion as AnimationClip;
            if (clip != null)
                clip.SampleAnimation(animator.gameObject, clip.length * Mathf.Repeat(time, 1f));
            return;
        }
    }
}

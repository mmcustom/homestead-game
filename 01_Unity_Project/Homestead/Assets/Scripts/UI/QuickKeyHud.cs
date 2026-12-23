using UnityEngine;
using UnityEngine.UI;

// The quick keys on the HUD (Mike, 2026-12-22): ten squares along the bottom centre of the screen, shown only while the game is live.
// Made once at scene load on its own overlay canvas (1920x1080 scaler like the game's other code-built screens), below every screen.
public class QuickKeyHud : MonoBehaviour
{
    public const float Square = 72f, FromBottom = 24f;
    const int SortOrder = 20;

    static QuickKeyHud instance;
    GameObject root;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (instance != null)
            return;
        var go = new GameObject("Quick Key HUD");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<QuickKeyHud>();
    }

    void Start()
    {
        root = new GameObject("Root", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortOrder;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        QuickKeyStrip strip = QuickKeyStrip.Create((RectTransform)root.transform, Square, false);
        var rt = (RectTransform)strip.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, FromBottom);
        root.SetActive(false);
    }

    void Update()
    {
        if (root == null)
            return;
        bool show = GameManager.Instance != null && GameManager.Instance.State == GameState.Playing && InventoryManager.Instance != null;
        if (root.activeSelf != show)
            root.SetActive(show);
    }
}

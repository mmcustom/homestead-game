using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The ten quick keys as squares (Mike, 2026-12-22): the item's icon, its key number (1-9, 0) in the corner and how many are carried.
// The equipped tool is outlined, a key whose item isn't carried is dimmed and an empty key is faint (HotkeyRules.Look).
// Used twice: on the HUD (QuickKeyHud, dark and read-only) and along the bottom of the Inventory screen (parchment, editable: drop an item
// from the grid on a square to set that key, drag a set square onto another to move it, or off the strip to clear it).
public class QuickKeyStrip : MonoBehaviour
{
    public const float Gap = 8f;
    static readonly Color Gold = new Color(0.86f, 0.64f, 0.2f, 1f);

    // The item being dragged onto the strip, from the inventory grid (GridItemDrag) or another square.
    public static string Dragging;

    class Square
    {
        public Image outline, frame, icon;
        public Text key, count;
    }

    readonly Square[] squares = new Square[InventoryManager.HotkeySlots];
    bool editable;
    InventoryManager watched;

    public int SlotUnderPointer { get; internal set; } = -1;
    public bool Editable => editable;

    public static QuickKeyStrip Create(RectTransform parent, float square, bool editable)
    {
        RectTransform root = UiKit.Rect("Quick Keys", parent);
        root.sizeDelta = new Vector2(InventoryManager.HotkeySlots * square + (InventoryManager.HotkeySlots - 1) * Gap, square);
        var strip = root.gameObject.AddComponent<QuickKeyStrip>();
        strip.editable = editable;
        Color frameColor = editable ? UiKit.RaisedColor : new Color(0.08f, 0.06f, 0.04f, 0.55f);
        Color ink = editable ? UiKit.Ink : UiKit.Cream;
        for (int i = 0; i < InventoryManager.HotkeySlots; i++)
        {
            var s = new Square();
            s.outline = UiKit.Image(root, "Key " + InventoryManager.HotkeyLabel(i), new Color(0f, 0f, 0f, 0f));
            RectTransform rt = s.outline.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(square, square);
            rt.anchoredPosition = new Vector2(i * (square + Gap), 0f);
            s.frame = UiKit.Image(rt, "Frame", frameColor);
            s.frame.rectTransform.Fill(3f, 3f, 3f, 3f);
            s.icon = UiKit.Image(s.frame.rectTransform, "Icon", Color.white);
            s.icon.preserveAspect = true;
            s.icon.raycastTarget = false;
            s.icon.rectTransform.Fill(6f, 6f, 6f, 6f);
            s.key = UiKit.Text(s.frame.rectTransform, "Number", InventoryManager.HotkeyLabel(i), 18, ink, TextAnchor.UpperLeft);
            s.key.raycastTarget = false;
            s.key.rectTransform.Fill(5f, 0f, 0f, 2f);
            s.count = UiKit.Text(s.frame.rectTransform, "Count", "", 26, ink, TextAnchor.LowerRight);
            s.count.fontStyle = FontStyle.Bold;
            s.count.raycastTarget = false;
            s.count.rectTransform.Fill(0f, 2f, 6f, 0f);
            var handle = s.outline.gameObject.AddComponent<QuickKeySquare>();
            handle.strip = strip;
            handle.slot = i;
            strip.squares[i] = s;
        }
        return strip;
    }

    void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    void OnDisable() => Unsubscribe();
    void OnDestroy() => Unsubscribe();

    void Subscribe()
    {
        if (watched != null || InventoryManager.Instance == null)
            return;
        watched = InventoryManager.Instance;
        watched.HotkeysChanged += Refresh;
        watched.EquippedToolChanged += OnEquipped;
        watched.Player.Changed += Refresh;
    }

    void Unsubscribe()
    {
        if (watched == null)
            return;
        watched.HotkeysChanged -= Refresh;
        watched.EquippedToolChanged -= OnEquipped;
        watched.Player.Changed -= Refresh;
        watched = null;
    }

    void OnEquipped(ItemDefinition tool) => Refresh();

    public void Refresh()
    {
        if (watched == null)
            Subscribe();
        InventoryManager inventory = InventoryManager.Instance;
        for (int i = 0; i < squares.Length; i++)
        {
            Square s = squares[i];
            if (s == null)
                continue;
            string id = inventory != null ? inventory.HotkeyItemId(i) : null;
            int carried = id != null ? inventory.Player.Count(id) : 0;
            bool equipped = id != null && inventory.EquippedTool != null && inventory.EquippedTool.Id == id;
            KeyLook look = HotkeyRules.Look(id != null, carried > 0, equipped);
            Sprite icon = id != null ? ItemIcons.For(id) : null;
            s.icon.sprite = icon;
            s.icon.enabled = icon != null;
            s.icon.color = new Color(1f, 1f, 1f, look == KeyLook.Dim ? 0.35f : 1f);
            s.outline.color = look == KeyLook.Equipped ? Gold : new Color(0f, 0f, 0f, 0f);
            Color frame = s.frame.color;
            frame.a = look == KeyLook.Empty ? (editable ? 0.55f : 0.3f) : (editable ? 1f : 0.55f);
            s.frame.color = frame;
            s.count.text = HotkeyRules.CountText(carried);
            Color keyColor = s.key.color;
            keyColor.a = look == KeyLook.Empty ? 0.55f : 1f;
            s.key.color = keyColor;
        }
    }

    // The item on a slot (for a drag that starts on a square).
    internal string ItemOn(int slot) => InventoryManager.Instance != null ? InventoryManager.Instance.HotkeyItemId(slot) : null;
}

// One square: pointer tracking (so a number key pressed over the inventory works), and, on the editable strip, dropping and dragging.
public class QuickKeySquare : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IDropHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    internal QuickKeyStrip strip;
    internal int slot;

    public void OnPointerEnter(PointerEventData e) => strip.SlotUnderPointer = slot;

    public void OnPointerExit(PointerEventData e)
    {
        if (strip.SlotUnderPointer == slot)
            strip.SlotUnderPointer = -1;
    }

    public void OnDrop(PointerEventData e)
    {
        if (!strip.Editable || string.IsNullOrEmpty(QuickKeyStrip.Dragging) || InventoryManager.Instance == null)
            return;
        string id = QuickKeyStrip.Dragging;
        if (!InventoryManager.CanHotkey(id))
        {
            ToolStatus.Flash("Only tools, food and water go on a quick key.", 2f);
            return;
        }
        InventoryManager.Instance.SetHotkey(slot, id); // moves it off any other key
        QuickKeyStrip.Dragging = null;
    }

    public void OnBeginDrag(PointerEventData e)
    {
        if (!strip.Editable)
            return;
        QuickKeyStrip.Dragging = strip.ItemOn(slot);
        if (QuickKeyStrip.Dragging != null)
            DragGhost.Show(ItemIcons.For(QuickKeyStrip.Dragging), e.position);
    }

    public void OnDrag(PointerEventData e)
    {
        if (QuickKeyStrip.Dragging != null)
            DragGhost.Move(e.position);
    }

    // Dragged off the strip: the key is cleared. Dropped on a square, that square's OnDrop has already moved it.
    public void OnEndDrag(PointerEventData e)
    {
        DragGhost.Hide();
        if (!strip.Editable || QuickKeyStrip.Dragging == null)
            return;
        GameObject over = e.pointerCurrentRaycast.gameObject;
        bool onStrip = over != null && over.GetComponentInParent<QuickKeySquare>() != null;
        if (!onStrip && InventoryManager.Instance != null && InventoryManager.Instance.HotkeyItemId(slot) == QuickKeyStrip.Dragging)
            InventoryManager.Instance.SetHotkey(slot, null);
        QuickKeyStrip.Dragging = null;
    }
}

// The icon that follows the pointer while dragging onto the quick keys. One for the whole game, on its own top canvas.
public static class DragGhost
{
    static Image image;

    public static void Show(Sprite sprite, Vector2 at)
    {
        if (image == null)
        {
            var go = new GameObject("Drag Ghost", typeof(RectTransform));
            Object.DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var img = new GameObject("Icon", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(go.transform, false);
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.rectTransform.sizeDelta = new Vector2(80f, 80f);
            image = img;
        }
        image.sprite = sprite;
        image.enabled = sprite != null;
        image.color = new Color(1f, 1f, 1f, 0.8f);
        Move(at);
    }

    public static void Move(Vector2 at)
    {
        if (image != null)
            image.rectTransform.position = at;
    }

    public static void Hide()
    {
        if (image != null)
            image.enabled = false;
    }
}

using UnityEngine;
using UnityEngine.EventSystems;

// A square of the Inventory grid that can go on a quick key (a tool, food or water): dragging it hands its item id to the strip
// (QuickKeyStrip.Dragging) and draws its icon under the pointer (DragGhost). A square of the strip that it is dropped on sets that key
// (QuickKeySquare.OnDrop, which runs before this OnEndDrag).
public class GridItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public string itemId;

    public void OnBeginDrag(PointerEventData e)
    {
        QuickKeyStrip.Dragging = itemId;
        DragGhost.Show(ItemIcons.For(itemId), e.position);
    }

    public void OnDrag(PointerEventData e) => DragGhost.Move(e.position);

    public void OnEndDrag(PointerEventData e)
    {
        DragGhost.Hide();
        QuickKeyStrip.Dragging = null;
    }
}

// A square's clicks: one selects it, two quick ones do its main use. Counted here by item id and time, not by Unity's click count,
// so a refresh that rebuilds the square between the two clicks does not lose the double-click.
public class GridSquare : MonoBehaviour, IPointerClickHandler
{
    public const float DoubleClickSeconds = 0.35f;

    public string itemId;
    public System.Action onClick;
    public System.Action onDoubleClick;

    static string lastId;
    static float lastTime;

    public void OnPointerClick(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || e.dragging)
            return;
        float now = Time.unscaledTime;
        if (lastId == itemId && now - lastTime <= DoubleClickSeconds)
        {
            lastId = null;
            onDoubleClick?.Invoke();
            return;
        }
        lastId = itemId;
        lastTime = now;
        onClick?.Invoke();
    }
}

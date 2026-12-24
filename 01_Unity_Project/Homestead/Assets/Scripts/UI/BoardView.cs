using UnityEngine;
using UnityEngine.UI;

// The Trading Post's Board (docs/superpowers/specs/2026-12-23-request-board-design.md; Mike, 2026-12-23): the neighbours' requests on the left, each
// with Fill (from the pack, then the stores on the property), and Land for Sale on the right (empty until the land project lists lots).
// It covers the store's two columns while shown; the screen's Board button switches between them.
public class BoardView
{
    RectTransform root, requests, land;
    Text note;

    public bool Shown => root != null && root.gameObject.activeSelf;

    public static BoardView Build(RectTransform area)
    {
        var view = new BoardView();
        Image cover = UiKit.Image(area, "Board", UiKit.PanelColor);
        cover.raycastTarget = true;
        view.root = cover.rectTransform;
        view.root.Fill();
        view.root.offsetMax = new Vector2(0f, -78f); // below the money and the market lines

        RectTransform left = UiKit.Rect("Requests", view.root).Region(0f, 0f, 0.62f, 1f);
        Text heading = UiKit.Heading(left, "Heading", "Requests", 26, TextAnchor.MiddleLeft);
        Top(heading.rectTransform, 0f, 36f, 0f, 1f);
        view.note = UiKit.Text(left, "Note", "", 18, UiKit.InkMuted, TextAnchor.MiddleRight);
        Top(view.note.rectTransform, 0f, 36f, 0.3f, 1f);
        view.requests = UiKit.ScrollList(left, "List");
        ((RectTransform)view.requests.parent).Fill(0f, 0f, 0f, 42f);

        RectTransform right = UiKit.Rect("Land", view.root).Region(0.65f, 0f, 1f, 1f);
        Text landHeading = UiKit.Heading(right, "Heading", "Land for Sale", 26, TextAnchor.MiddleLeft);
        Top(landHeading.rectTransform, 0f, 36f, 0f, 1f);
        view.land = UiKit.ScrollList(right, "List");
        ((RectTransform)view.land.parent).Fill(0f, 0f, 0f, 42f);

        view.root.gameObject.SetActive(false);
        return view;
    }

    public void Show()
    {
        root.gameObject.SetActive(true);
        root.SetAsLastSibling();
        note.text = "";
        Refresh();
    }

    public void Hide()
    {
        if (root != null)
            root.gameObject.SetActive(false);
    }

    public void Refresh()
    {
        if (!Shown)
            return;
        UiKit.Clear(requests);
        UiKit.Clear(land);
        UiKit.Height(UiKit.Text(land, "Empty", "Nothing listed yet. Check back as you grow.", 20, UiKit.InkMuted), 60f);

        RequestBoardManager board = RequestBoardManager.Instance;
        int today = TimeManager.Instance != null ? TimeManager.Instance.TotalDays : 0;
        if (board == null || board.Open.Count == 0)
        {
            UiKit.Height(UiKit.Text(requests, "Empty", "No requests posted right now. New ones go up in the mornings.", 20, UiKit.InkMuted), 60f);
            return;
        }

        foreach (BoardRequest r in board.Open)
        {
            int id = r.id;
            int have = board.Have(r.itemId);
            Image card = UiKit.Card(requests, "Request " + id, UiKit.RaisedColor);
            UiKit.Height(card, 96f);
            Text line = UiKit.Text(card.rectTransform, "Text", RequestRules.Line(r, today, Name), 20, UiKit.Ink, TextAnchor.MiddleLeft);
            line.rectTransform.Region(0f, 0f, 0.74f, 1f);
            line.rectTransform.offsetMin = new Vector2(12f, 0f);
            line.horizontalOverflow = HorizontalWrapMode.Wrap;

            bool enough = have >= r.count;
            Button fill = UiKit.Button(card.rectTransform, "Fill", enough ? "Fill" : $"You have {have} of {r.count}", enough ? 22 : 18, () =>
            {
                bool ok = RequestBoardManager.Instance.Fill(id, out string message);
                note.color = ok ? UiKit.InkAccent : UiKit.InkWarning;
                note.text = message;
                if (AudioManager.Instance != null)
                    AudioManager.Instance.Play(ok ? SoundCue.UiClick : SoundCue.UiBack);
                Refresh();
            });
            ((RectTransform)fill.transform).Region(0.76f, 0.15f, 0.98f, 0.85f);
            fill.interactable = enough;
        }
    }

    static string Name(string itemId) => ItemDatabase.Get(itemId)?.DisplayName ?? itemId;

    static void Top(RectTransform rt, float top, float height, float xMin, float xMax)
    {
        rt.anchorMin = new Vector2(xMin, 1f);
        rt.anchorMax = new Vector2(xMax, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(0f, -top - height);
        rt.offsetMax = new Vector2(0f, -top);
    }
}

using UnityEngine;
using UnityEngine.UI;

// Shows ToolStatus on the HUD: a small crosshair while an aimed tool is equipped, the tool's status line and
// progress bar under the centre of the screen, and brief messages (a catch, a miss) above them.
//
// Weapons get a real sight picture instead of the dot (Hunting_System.md's Aiming section):
//   Spread reticle — four ticks around a centre dot, spaced to the shot's actual spread cone on screen, so a partial
//   bow draw or a shot on the move visibly opens up and a full draw closes to a point.
//   Scope — the rifle aiming down sights: a round sight picture with a black surround and a duplex crosshair.
// Both take their colour from what the shot line is on — cream on nothing, amber on an animal's body, green through
// its heart and lungs (the clean-kill zone) — with the range and, past the weapon's effective range, a warning.
public class ToolHud : MonoBehaviour
{
    // The compass strip runs from 20 to 64 px below the top of the 1080-tall HUD, with its pointer just under it; the statement line goes below both.
    const float StatementTop = 76f;

    [SerializeField] Graphic crosshair;
    [SerializeField] Text statusLabel;
    [SerializeField] RectTransform bar;
    [SerializeField] RectTransform barFill;
    [SerializeField] CanvasGroup flashGroup;
    [SerializeField] Text flashLabel;

    [Header("Weapon sights")]
    [SerializeField] Color idleColor = new Color(0.93f, 0.89f, 0.78f, 0.9f);
    [SerializeField] Color bodyColor = new Color(0.95f, 0.66f, 0.25f, 1f);
    [SerializeField] Color vitalsColor = new Color(0.45f, 0.88f, 0.4f, 1f);
    [Tooltip("Smallest gap between the spread reticle's ticks and the centre (canvas pixels).")]
    [SerializeField, Min(0f)] float minSpreadRadius = 7f;

    // Hands M0d: the equipped tool's name and hint, shown for about 2.5 s after a tool is picked up (EquipNameFade) instead of all the time. Same place, font and colour as the status line, but size 28 (the
    // status line is 22), so it is easier to read. Its text is what the idle line always said. Not a visual: no swap point.
    const int EquipFontSize = 28;
    readonly EquipNameFade equipFade = new EquipNameFade();
    Text equipLabel;

    RectTransform spreadRoot, scopeRoot, bannerRoot;
    Text bannerLabel;
    Text statementLabel; // "statement ready" until the player opens it (LedgerManager.Unread)
    readonly Image[] ticks = new Image[4];
    Image spreadDot, scopeDot;
    Image[] scopeLines;
    Text readout;

    void Awake() => BuildSights();

    void LateUpdate()
    {
        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
        ReticleKind reticle = playing ? ToolStatus.Reticle : ReticleKind.None;

        // The centre dot shows whenever the world is live, so the player can see what E and the tools will act on
        // (interaction picks what is under the centre of the screen). Weapon sights replace it.
        crosshair.enabled = playing && reticle == ReticleKind.None;

        string line = playing ? ToolStatus.Line : null;
        UpdateEquipName(playing, line);
        if (ToolStatus.LineIsIdle)
            line = null; // an idle line only shows through the fade-in label, never here
        statusLabel.enabled = !string.IsNullOrEmpty(line);
        if (statusLabel.enabled)
        {
            statusLabel.text = line;
            statusLabel.verticalOverflow = ToolStatus.MultiLine ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
        }

        float progress = playing ? ToolStatus.Progress : -1f;
        bar.gameObject.SetActive(progress >= 0f);
        if (progress >= 0f)
            barFill.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

        string flash = ToolStatus.FlashMessage;
        flashGroup.alpha = Mathf.MoveTowards(flashGroup.alpha, string.IsNullOrEmpty(flash) ? 0f : 1f, Time.unscaledDeltaTime * 4f);
        if (!string.IsNullOrEmpty(flash))
            flashLabel.text = flash;

        ToolStatus.TickBanner(playing, Time.unscaledDeltaTime);
        string banner = playing ? ToolStatus.BannerMessage : null;
        bannerRoot.gameObject.SetActive(!string.IsNullOrEmpty(banner));
        if (!string.IsNullOrEmpty(banner))
            bannerLabel.text = banner;

        statementLabel.enabled = playing && LedgerManager.Instance != null && LedgerManager.Instance.Unread;

        UpdateSights(reticle);
    }

    // The fade-in tool name: only while the world is live (so a menu does not use up its time), and only when nothing else owns the place.
    void UpdateEquipName(bool playing, string line)
    {
        if (equipLabel == null)
            BuildEquipLabel();
        ItemDefinition tool = playing && InventoryManager.Instance != null ? InventoryManager.Instance.EquippedTool : null;
        if (playing)
            equipFade.Tick(Time.unscaledDeltaTime, tool != null ? tool.Id : null, ToolStatus.Count);
        string shown = playing ? equipFade.Pick(line, ToolStatus.LineIsIdle, tool != null ? tool.DisplayName : null) : null;
        equipLabel.enabled = shown != null;
        if (shown == null)
            return;
        equipLabel.text = shown;
        Color color = statusLabel.color;
        color.a = equipFade.Alpha;
        equipLabel.color = color;
    }

    void BuildEquipLabel()
    {
        equipLabel = UiKit.Text(statusLabel.transform.parent, "Equipped Name", "", EquipFontSize, statusLabel.color, TextAnchor.MiddleCenter);
        RectTransform rect = equipLabel.rectTransform, status = statusLabel.rectTransform;
        rect.anchorMin = status.anchorMin;
        rect.anchorMax = status.anchorMax;
        rect.pivot = status.pivot;
        rect.anchoredPosition = status.anchoredPosition;
        rect.sizeDelta = new Vector2(Mathf.Max(1500f, status.sizeDelta.x), 44f);
        equipLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        equipLabel.font = statusLabel.font;
        equipLabel.fontStyle = statusLabel.fontStyle;
        equipLabel.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        equipLabel.enabled = false;
    }

    void UpdateSights(ReticleKind reticle)
    {
        spreadRoot.gameObject.SetActive(reticle == ReticleKind.Spread);
        scopeRoot.gameObject.SetActive(reticle == ReticleKind.Scope);
        readout.enabled = reticle != ReticleKind.None && ToolStatus.Target != AimTarget.None;
        if (reticle == ReticleKind.None)
            return;

        AimTarget target = ToolStatus.Target;
        Color color = target == AimTarget.Vitals ? vitalsColor : target == AimTarget.Body ? bodyColor : idleColor;

        if (reticle == ReticleKind.Spread)
        {
            float radius = Mathf.Max(minSpreadRadius, DegreesToCanvas(ToolStatus.SpreadDegrees));
            Vector2[] directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int i = 0; i < ticks.Length; i++)
            {
                ticks[i].rectTransform.anchoredPosition = directions[i] * (radius + 5f);
                ticks[i].color = color;
            }
            spreadDot.color = color;
            readout.rectTransform.anchoredPosition = new Vector2(0f, -(radius + 26f)); // just below the lower tick
        }
        else
        {
            scopeDot.color = color;
            readout.rectTransform.anchoredPosition = new Vector2(0f, -60f);
            foreach (Image lineImage in scopeLines)
                lineImage.color = new Color(0.05f, 0.05f, 0.05f, 0.95f);
        }

        if (readout.enabled)
        {
            string placement = target == AimTarget.Vitals ? "heart / lungs" : "body — wounding shot";
            readout.text = ToolStatus.InEffectiveRange
                ? $"{ToolStatus.AimDistance:0} m · {placement}"
                : $"{ToolStatus.AimDistance:0} m · {placement} · beyond effective range";
            readout.color = color;
        }
    }

    // How many canvas pixels an angle from the screen centre covers, at the camera's current field of view.
    float DegreesToCanvas(float degrees)
    {
        Camera cam = Camera.main;
        var canvas = (RectTransform)transform;
        float halfHeight = canvas.rect.height * 0.5f;
        float halfFov = (cam != null ? cam.fieldOfView : 60f) * 0.5f * Mathf.Deg2Rad;
        return Mathf.Tan(degrees * Mathf.Deg2Rad) / Mathf.Tan(halfFov) * halfHeight;
    }

    // --- Building the sights ---

    void BuildSights()
    {
        var root = (RectTransform)transform;

        // Spread reticle: centre dot and four ticks.
        spreadRoot = UiKit.Rect("Spread Reticle", root);
        spreadRoot.anchorMin = spreadRoot.anchorMax = new Vector2(0.5f, 0.5f);
        spreadDot = Block(spreadRoot, "Dot", new Vector2(4f, 4f));
        for (int i = 0; i < ticks.Length; i++)
            ticks[i] = Block(spreadRoot, "Tick", i < 2 ? new Vector2(2f, 9f) : new Vector2(9f, 2f));
        AddOutline(spreadRoot);

        // Scope: a round sight picture, black beyond it, with a duplex crosshair.
        scopeRoot = UiKit.Rect("Scope", root);
        scopeRoot.Fill();
        scopeRoot.SetAsFirstSibling(); // under the status line and messages
        var mask = UiKit.Image(scopeRoot, "Sight Picture", Color.black);
        mask.sprite = Sprite.Create(ScopeMaskTexture(), new Rect(0, 0, 512, 512), new Vector2(0.5f, 0.5f));
        mask.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        mask.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        mask.rectTransform.sizeDelta = new Vector2(1080f, 0f);
        mask.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
        // Black beyond the circle's left and right edges, out past any screen width.
        foreach (float side in new[] { 0f, 1f })
        {
            var fill = UiKit.Image(mask.rectTransform, "Surround", Color.black);
            fill.rectTransform.anchorMin = new Vector2(side, 0f);
            fill.rectTransform.anchorMax = new Vector2(side, 1f);
            fill.rectTransform.pivot = new Vector2(1f - side, 0.5f);
            fill.rectTransform.sizeDelta = new Vector2(3000f, 0f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
        }

        // Thin wires across the middle, heavy posts toward the edge (a duplex reticle), and a centre dot for colour.
        var lines = new System.Collections.Generic.List<Image>();
        var centre = UiKit.Rect("Crosshair", scopeRoot);
        centre.anchorMin = centre.anchorMax = new Vector2(0.5f, 0.5f);
        lines.Add(Block(centre, "Wire H", new Vector2(360f, 1.5f)));
        lines.Add(Block(centre, "Wire V", new Vector2(1.5f, 360f)));
        foreach (Vector2 dir in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right })
        {
            Image post = Block(centre, "Post", dir.x == 0f ? new Vector2(5f, 320f) : new Vector2(320f, 5f));
            post.rectTransform.anchoredPosition = dir * (180f + 160f);
            lines.Add(post);
        }
        scopeLines = lines.ToArray();
        scopeDot = Block(centre, "Dot", new Vector2(5f, 5f));

        // Range and placement readout under the reticle.
        readout = UiKit.Text(root, "Aim Readout", "", 18, idleColor, TextAnchor.UpperCenter);
        readout.rectTransform.anchorMin = readout.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        readout.rectTransform.sizeDelta = new Vector2(600f, 26f);
        readout.rectTransform.anchoredPosition = new Vector2(0f, -40f);
        readout.horizontalOverflow = HorizontalWrapMode.Overflow;
        readout.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);

        spreadRoot.gameObject.SetActive(false);
        scopeRoot.gameObject.SetActive(false);
        readout.enabled = false;

        // The large notice banner (ToolStatus.Banner): the same red-rimmed parchment slip as the Inventory screen's refusals.
        Image border = UiKit.NoticeSlip(root, "Notice Banner", out RectTransform panel);
        bannerRoot = border.rectTransform;
        bannerRoot.anchorMin = bannerRoot.anchorMax = new Vector2(0.5f, 1f);
        bannerRoot.pivot = new Vector2(0.5f, 1f);
        bannerRoot.anchoredPosition = new Vector2(0f, -(StatementTop + 6f)); // under the compass strip, which it used to cover
        bannerRoot.sizeDelta = new Vector2(1300f, 130f);
        bannerLabel = UiKit.Text(panel, "Text", "", 36, UiKit.NoticeRed, TextAnchor.MiddleCenter, FontStyle.Bold);
        bannerLabel.rectTransform.Fill(22f, 8f, 22f, 8f);
        bannerRoot.gameObject.SetActive(false);

        // A line at the top until the player has opened the new account statement, just under the compass strip
        // (it used to sit on top of the strip's letters).
        statementLabel = UiKit.Text(root, "Statement Ready", "Account statement ready: press L", 22, new Color(0.96f, 0.72f, 0.30f, 1f), TextAnchor.UpperCenter);
        statementLabel.rectTransform.anchorMin = statementLabel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        statementLabel.rectTransform.pivot = new Vector2(0.5f, 1f);
        statementLabel.rectTransform.sizeDelta = new Vector2(600f, 32f);
        statementLabel.rectTransform.anchoredPosition = new Vector2(0f, -StatementTop);
        statementLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
        statementLabel.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        statementLabel.enabled = false;
    }

    static Image Block(RectTransform parent, string name, Vector2 size)
    {
        Image image = UiKit.Image(parent, name, Color.white);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        image.rectTransform.sizeDelta = size;
        return image;
    }

    // A dark edge so the reticle reads against bright sky and dark woods alike.
    static void AddOutline(RectTransform root)
    {
        foreach (Image image in root.GetComponentsInChildren<Image>())
            image.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.7f);
    }

    // Opaque outside a circle, clear inside, with a slightly soft edge.
    static Texture2D ScopeMaskTexture()
    {
        const int size = 512;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                byte alpha = (byte)(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.94f, 0.99f, r)) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}

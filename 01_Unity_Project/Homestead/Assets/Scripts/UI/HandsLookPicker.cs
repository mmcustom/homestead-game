using System;
using UnityEngine;
using UnityEngine.UI;

// New hands H2a (Mike, 2026-11-30): the "Your arms" row, Male or Female and Light, Medium or Dark skin (HandsLookRules). Used on the New Game screen
// (MainMenuController) and in the pause menu's Arms panel (PauseMenuController). Built in code in the game's UI look.
public class HandsLookPicker
{
    readonly Button[] arms = new Button[2];
    readonly Button[] tones = new Button[HandsLookRules.Tones];
    readonly Action<HandsLook> changed;
    HandsLook look;

    public HandsLook Look => look;

    HandsLookPicker(HandsLook start, Action<HandsLook> changed)
    {
        look = HandsLookRules.Clamp(start);
        this.changed = changed;
    }

    // Builds the row in parent with its top-left at (x, y), in the panel's pixels: a label, the two arms and the three skin tones (820 px wide, 56 tall).
    public static HandsLookPicker Build(RectTransform parent, float x, float y, HandsLook start, Action<HandsLook> changed)
    {
        var picker = new HandsLookPicker(start, changed);
        Text label = UiKit.Text(parent, "Arms Label", "Your arms", 22, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(label.rectTransform, x, y, 140f, 56f);
        string[] names = { "Male", "Female" };
        for (int i = 0; i < names.Length; i++)
        {
            var kind = (ArmsKind)i;
            picker.arms[i] = UiKit.Button(parent, names[i] + " Arms", names[i], 22, () => picker.Pick(kind, picker.look.tone));
            Place((RectTransform)picker.arms[i].transform, x + 150f + i * 130f, y, 120f, 56f);
        }
        for (int i = 0; i < HandsLookRules.Tones; i++)
        {
            int tone = i + 1;
            picker.tones[i] = UiKit.Button(parent, HandsLookRules.ToneNames[i] + " Skin", HandsLookRules.ToneNames[i], 22, () => picker.Pick(picker.look.arms, tone));
            Place((RectTransform)picker.tones[i].transform, x + 430f + i * 130f, y, 120f, 56f);
        }
        picker.Refresh();
        return picker;
    }

    public void Show(HandsLook shown)
    {
        look = HandsLookRules.Clamp(shown);
        Refresh();
    }

    void Pick(ArmsKind kind, int tone)
    {
        look = HandsLookRules.Clamp(new HandsLook { arms = kind, tone = tone });
        Refresh();
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(SoundCue.UiClick);
        changed?.Invoke(look);
    }

    void Refresh()
    {
        for (int i = 0; i < arms.Length; i++)
            UiKit.SetSelected(arms[i], (int)look.arms == i);
        for (int i = 0; i < tones.Length; i++)
            UiKit.SetSelected(tones[i], look.tone == i + 1);
    }

    // By the top-left corner within the panel, in panel pixels (as the menus place theirs).
    static void Place(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -y);
    }
}

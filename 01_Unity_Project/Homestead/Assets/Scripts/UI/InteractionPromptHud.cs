using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Shows the context-sensitive prompt for whatever the player is looking at (First_Person_Controller.md), e.g.
// "[E] Drink" or "[E] Pick up Stone", just below the centre of the screen. An object's second action
// (ISecondaryInteractable) shows as a second line, e.g. "[R]  Put Out Fire".
public class InteractionPromptHud : MonoBehaviour
{
    [SerializeField] CanvasGroup prompt;
    [SerializeField] Text label;

    PlayerController player;
    InputAction interactAction, interactAltAction;
    float nextPlayerSearch;

    void Update()
    {
        if (player == null && Time.unscaledTime >= nextPlayerSearch)
        {
            nextPlayerSearch = Time.unscaledTime + 1f;
            player = FindAnyObjectByType<PlayerController>();
            interactAction ??= InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Interact") : null;
            interactAltAction ??= InputSystem.actions != null ? InputSystem.actions.FindAction("Player/InteractAlt") : null;
        }

        bool playing = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
        IInteractable focus = player != null && playing ? player.Focus : null;
        string text = focus != null ? focus.InteractionPrompt : null;
        string header = focus is IPromptHeader withHeader ? withHeader.PromptHeader : null;

        if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(header))
        {
            prompt.alpha = 0f;
            return;
        }

        // The status first, with no key (IPromptHeader), then one line per key that does something.
        string shown = string.IsNullOrEmpty(header) ? "" : header;
        if (!string.IsNullOrEmpty(text))
            shown += (shown.Length > 0 ? "\n" : "") + WithKey(interactAction, text);
        string second = focus is ISecondaryInteractable secondary ? secondary.SecondaryPrompt : null;
        if (!string.IsNullOrEmpty(second))
            shown += "\n" + WithKey(interactAltAction, second);
        label.text = shown;
        prompt.alpha = 1f;

        // Size the backing panel to the prompt, since item names vary a lot in length.
        var panel = (RectTransform)prompt.transform;
        panel.sizeDelta = new Vector2(label.preferredWidth + 48f, label.preferredHeight + 16f);
    }

    // E and R act on a press (PlayerController: WasPressedThisFrame). The actions carry a Hold interaction, which Unity's display string
    // turned into "Hold E"; it is left out, and the prompt says Press (Mike, playtest 2026-12-23).
    static string WithKey(InputAction action, string text)
    {
        string key = action != null ? action.GetBindingDisplayString(InputBinding.MaskByGroup("Keyboard&Mouse"), InputBinding.DisplayStringOptions.DontIncludeInteractions) : "";
        return string.IsNullOrEmpty(key) ? text : $"[Press {key}]  {text}";
    }
}

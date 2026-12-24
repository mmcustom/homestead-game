using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The MainMenu scene's buttons. All game flow goes through GameManager; this only wires the UI to it.
// New Game asks for a difficulty first (Difficulty_System.md): Homesteader, Settler or Pioneer, each described. The starting weapon is
// fixed by the tier (StartingWeapons), not chosen. The choice is locked in for the save. That panel is built
// in code, in the game's UI look. Then the land purchase (LandPurchasePanel) and the slot pick.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] Button continueButton;
    [SerializeField] Button newGameButton;
    [SerializeField] Button quitButton;

    [Header("New game confirmation (no longer used: the slot panel's New Game mode asks before overwriting a slot)")]
    [Tooltip("Formerly shown when starting a new game would overwrite the one save.")]
    [SerializeField] GameObject confirmPanel;
    [SerializeField] Button confirmYesButton;
    [SerializeField] Button confirmNoButton;

    [SerializeField] Text versionLabel;

    Button loadGameButton; // built in code beside Continue
    GameObject difficultyPanel;
    readonly Button[] tierButtons = new Button[3];
    Button startButton, backButton;
    Text blurbLabel, noteLabel;
    InputField nameField; // the homesteader's name (2026-12-23)
    readonly Button[] sexButtons = new Button[2]; // Male, Female: the arms; skin tone is changed in the pause menu's Arms panel
    ArmsKind chosenArms = ArmsKind.Male;
    Difficulty chosenTier = Difficulty.Settler;
    LandChoice? chosenLand; // the parcel and savings split from the land purchase step (LandPurchasePanel)

    void Awake()
    {
        // Pressing Play with MainMenu open skips Bootstrap, so no managers exist. Boot properly instead;
        // Bootstrap loads MainMenu again once the managers are up.
        if (GameManager.Instance == null)
        {
            SceneManager.LoadScene(GameManager.BootstrapScene);
            return;
        }

        BuildLoadGameButton();
        continueButton.onClick.AddListener(OnContinue);
        loadGameButton.onClick.AddListener(OnLoadGame);
        newGameButton.onClick.AddListener(OnNewGame);
        quitButton.onClick.AddListener(OnQuit);
        confirmYesButton.onClick.AddListener(ShowDifficulty);
        confirmNoButton.onClick.AddListener(CloseConfirm);

        // Audio_System.md: click for choices, back for cancelling out.
        foreach (Button button in new[] { continueButton, loadGameButton, newGameButton, quitButton, confirmYesButton })
            button.onClick.AddListener(() => PlaySound(SoundCue.UiClick));
        confirmNoButton.onClick.AddListener(() => PlaySound(SoundCue.UiBack));
    }

    static void PlaySound(SoundCue cue)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.Play(cue);
    }

    void OnEnable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Start()
    {
        if (GameManager.Instance == null)
            return;

        if (versionLabel != null)
            versionLabel.text = "Alpha " + Application.version;

        confirmPanel.SetActive(false);
        BuildDifficultyPanel();
        SetInteractable(continueButton, GameManager.Instance.HasSaveGame);
        SetInteractable(loadGameButton, GameManager.Instance.HasAnySlot);
        Select(continueButton.interactable ? continueButton : newGameButton);

        // The loss screen's Restart found no record of how the lost game began: say so and go straight to the New Game screens.
        string note = GameManager.Instance.MainMenuNote;
        if (!string.IsNullOrEmpty(note))
        {
            GameManager.Instance.MainMenuNote = null;
            noteLabel.text = note;
            ShowDifficulty();
        }
    }

    // A second button under Continue, cloned from it so it matches the scene's look and sits in its layout group.
    void BuildLoadGameButton()
    {
        loadGameButton = Instantiate(continueButton, continueButton.transform.parent);
        loadGameButton.name = "Load Game";
        loadGameButton.onClick.RemoveAllListeners();
        loadGameButton.GetComponentInChildren<Text>().text = "Load Game";
        loadGameButton.transform.SetSiblingIndex(continueButton.transform.GetSiblingIndex() + 1);

        // Room for the extra button in the column's fixed-size rect.
        var column = (RectTransform)continueButton.transform.parent;
        var layout = column.GetComponent<VerticalLayoutGroup>();
        float step = ((RectTransform)loadGameButton.transform).sizeDelta.y + (layout != null ? layout.spacing : 0f);
        column.sizeDelta += new Vector2(0f, step);
    }

    // Continue loads the newest save across every slot, the Autosave included.
    void OnContinue() => GameManager.Instance.ContinueGame();

    // Any slot, picked in the slot panel. Backing out returns to the main menu.
    void OnLoadGame()
    {
        SetMainButtonsInteractable(false);
        SlotPanel.Open(newGameButton.transform, SlotPanel.Mode.Browse, inGame: false, onPick: null,
                       onClosed: () =>
                       {
                           SetMainButtonsInteractable(true);
                           Select(loadGameButton);
                       });
    }

    // Save_System.md: New Game picks its slot up front (StartNewGame, after the difficulty step), so it never touches
    // another slot and there is no overwrite surprise at the first save.
    void OnNewGame() => ShowDifficulty();

    // --- Choosing a difficulty ---

    void ShowDifficulty()
    {
        confirmPanel.SetActive(false);
        SetMainButtonsInteractable(false);
        difficultyPanel.SetActive(true);
        ChooseTier(chosenTier);
        Select(startButton);
    }

    void HideDifficulty()
    {
        noteLabel.text = "";
        difficultyPanel.SetActive(false);
        SetMainButtonsInteractable(true);
        Select(newGameButton);
    }

    void ChooseTier(Difficulty tier)
    {
        chosenTier = tier;
        for (int i = 0; i < tierButtons.Length; i++)
            UiKit.SetSelected(tierButtons[i], i == (int)tier);
        blurbLabel.text = DifficultyManager.Blurb(tier);
    }

    void ChooseArms(ArmsKind arms)
    {
        chosenArms = arms;
        for (int i = 0; i < sexButtons.Length; i++)
            UiKit.SetSelected(sexButtons[i], i == (int)arms);
    }

    // After the difficulty step: buy the land (parcel, savings split, loan summary), then pick the slot this game will use, then start.
    // Backing out of the slot pick returns to the loan summary; backing out of the land purchase returns to the difficulty panel.
    void StartNewGame()
    {
        HandsLookManager.PendingNewGame = HomesteaderRules.NewGameLook(chosenArms);
        HomesteaderManager.PendingNewGame = HomesteaderRules.Clean(nameField != null ? nameField.text : null);
        difficultyPanel.SetActive(false);
        confirmPanel.SetActive(false);
        chosenLand = null;
        ShowLand(null);
    }

    void ShowLand(LandChoice? resume)
    {
        LandPurchasePanel.Open(newGameButton.transform, chosenTier, resume,
                               onConfirmed: land =>
                               {
                                   chosenLand = land;
                                   PickSlot();
                               },
                               onBack: () =>
                               {
                                   difficultyPanel.SetActive(true);
                                   Select(startButton);
                               });
    }

    void PickSlot()
    {
        SlotPanel.Open(newGameButton.transform, SlotPanel.Mode.NewGame, inGame: false,
                       onPick: slotId => GameManager.Instance.StartNewGame(chosenTier, slotId, chosenLand),
                       onClosed: () => ShowLand(chosenLand));
    }

    void BuildDifficultyPanel()
    {
        Canvas canvas = newGameButton.GetComponentInParent<Canvas>();
        var root = (RectTransform)canvas.transform;

        Image shade = UiKit.Image(root, "Difficulty", new Color(0f, 0f, 0f, 0.6f));
        shade.rectTransform.Fill();
        shade.raycastTarget = true;
        difficultyPanel = shade.gameObject;
        // Its own canvas, sorted above the menu's, so it always draws on top.
        var overlay = difficultyPanel.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 100;
        difficultyPanel.AddComponent<GraphicRaycaster>();

        // Opaque: the menu's big title would otherwise show faintly through the usual panel colour.
        Color solid = UiKit.PanelColor;
        solid.a = 1f;
        Image panel = UiKit.Image(shade.rectTransform, "Panel", solid);
        RectTransform p = panel.rectTransform;
        p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f);
        p.sizeDelta = new Vector2(1100f, 600f);

        Text title = UiKit.Heading(p, "Title", "Choose how you start", 34, TextAnchor.MiddleLeft);
        Place(title.rectTransform, 32f, 24f, 700f, 50f);
        Text lockNote = UiKit.Text(p, "Lock", "Locked in for this save", 18, UiKit.InkMuted, TextAnchor.MiddleRight);
        Place(lockNote.rectTransform, 700f, 24f, 368f, 50f);

        string[] names = { "Homesteader", "Settler", "Pioneer" };
        string[] subtitles = { "Easiest", "Normal", "Hardest" };
        for (int i = 0; i < names.Length; i++)
        {
            var tier = (Difficulty)i;
            Button tierButton = UiKit.Button(p, names[i], $"{names[i]}\n<size=18><color=#6B5538>{subtitles[i]}</color></size>", 26,
                                             () => { ChooseTier(tier); PlaySound(SoundCue.UiClick); });
            Place((RectTransform)tierButton.transform, 32f, 100f + i * 104f, 300f, 92f);
            tierButtons[i] = tierButton;
        }

        blurbLabel = UiKit.Text(p, "Blurb", "", 22, UiKit.Ink, TextAnchor.UpperLeft);
        Place(blurbLabel.rectTransform, 364f, 104f, 700f, 230f);

        // Who you are (2026-12-23): the homesteader's name and Male or Female. The arms follow Male or Female, on Medium skin; the pause menu's
        // Arms panel changes the skin later. Replaces the "Your arms" row (new hands H2a).
        Text nameLabel = UiKit.Text(p, "Name Label", "Name", 24, UiKit.Ink, TextAnchor.MiddleLeft);
        Place(nameLabel.rectTransform, 32f, 420f, 100f, 56f);
        nameField = UiKit.Input(p, "Name", HomesteaderRules.DefaultName, 24, false);
        nameField.characterLimit = HomesteaderRules.MaxLength;
        Place((RectTransform)nameField.transform, 140f, 420f, 380f, 56f);
        string[] sexes = { "Male", "Female" };
        for (int i = 0; i < sexes.Length; i++)
        {
            var arms = (ArmsKind)i;
            sexButtons[i] = UiKit.Button(p, sexes[i], sexes[i], 24, () => { ChooseArms(arms); PlaySound(SoundCue.UiClick); });
            Place((RectTransform)sexButtons[i].transform, 560f + i * 140f, 420f, 130f, 56f);
        }
        ChooseArms(chosenArms);

        noteLabel = UiKit.Text(p, "Note", "", 22, UiKit.InkAccent, TextAnchor.MiddleLeft);
        Place(noteLabel.rectTransform, 32f, 350f, 1036f, 56f);

        backButton = UiKit.Button(p, "Back", "Back", 24, () => { HideDifficulty(); PlaySound(SoundCue.UiBack); });
        Place((RectTransform)backButton.transform, 32f, 520f, 200f, 56f);
        startButton = UiKit.Button(p, "Start", "Start", 26, () => { PlaySound(SoundCue.UiClick); StartNewGame(); });
        Place((RectTransform)startButton.transform, 868f, 520f, 200f, 56f);

        difficultyPanel.SetActive(false);
    }

    // Places a child by its top-left corner within the panel, in panel pixels.
    static void Place(RectTransform rt, float x, float y, float width, float height)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(x, -y);
    }

    void CloseConfirm()
    {
        confirmPanel.SetActive(false);
        SetMainButtonsInteractable(true);
        Select(newGameButton);
    }

    void OnQuit() => GameManager.Instance.QuitGame();

    void SetMainButtonsInteractable(bool value)
    {
        SetInteractable(continueButton, value && GameManager.Instance.HasSaveGame);
        SetInteractable(loadGameButton, value && GameManager.Instance.HasAnySlot);
        SetInteractable(newGameButton, value);
        SetInteractable(quitButton, value);
    }

    // The button's color tint only covers its background, so dim the label too.
    static void SetInteractable(Button button, bool value)
    {
        button.interactable = value;

        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            Color color = label.color;
            color.a = value ? 1f : 0.35f;
            label.color = color;
        }
    }

    // Gives keyboard/gamepad navigation a starting point.
    static void Select(Selectable selectable)
    {
        if (EventSystem.current != null && selectable != null)
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
    }
}

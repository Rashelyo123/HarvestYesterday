using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

public class MainMenu : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string gameSceneName = "Game";
    [SerializeField, Min(0.1f)] private float fadeDuration = 0.8f;

    [Header("Artwork (opsional, boleh dikosongkan)")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite buttonSprite;
    [SerializeField] private Font customFont;

    [Header("Audio (opsional, boleh dikosongkan)")]
    [SerializeField] private AudioClip bgm;
    [SerializeField] private AudioClip sfxClick;

    private static readonly Color Gold = new Color(0.95f, 0.77f, 0.42f);
    private static readonly Color PanelDark = new Color(0.04f, 0.06f, 0.07f, 0.95f);
    private static readonly Color ButtonBase = new Color(0.17f, 0.27f, 0.25f, 0.98f);

    private Font uiFont;
    private AudioSource sfxSource;
    private Text titleText;
    private Image fadeOverlay;
    private GameObject howToPanel;
    private GameObject buttonColumn;
    private bool loading;

    private const string HowToMessage =
        "• Klik petak untuk menanam, tunggu matang, lalu klik lagi untuk panen.\n\n" +
        "• Pasir waktu terus berkurang. Saat habis, pagi kembali dan ladang ikut kosong.\n\n" +
        "• Tanaman yang terlambat dipanen akan layu.\n\n" +
        "• Perhatikan ladangmu setelah pagi kembali. Mungkin ada yang tidak ikut terhapus...";

    // ------------------------------------------------------------------
    // Lifecycle
    // ------------------------------------------------------------------

    private void Start()
    {
        Time.timeScale = 1f;
        uiFont = customFont != null ? customFont : LoadBuiltinFont();

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        if (bgm != null)
        {
            var music = gameObject.AddComponent<AudioSource>();
            music.clip = bgm;
            music.loop = true;
            music.volume = 0.6f;
            music.Play();
        }

        EnsureEventSystem();
        BuildInterface();
        StartCoroutine(FadeRoutine(1f, 0f)); // fade-in saat menu muncul
    }

    private void Update()
    {
        // Judul berdenyut pelan
        if (titleText != null)
        {
            var pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 1.5f);
            titleText.color = new Color(Gold.r * pulse, Gold.g * pulse, Gold.b * pulse, 1f);
        }

        // ESC menutup panel cara bermain
        if (howToPanel != null && howToPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            ToggleHowTo(false);
    }

    private static Font LoadBuiltinFont()
    {
        try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch (ArgumentException) { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
    }

    private static void EnsureEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        var existing = FindFirstObjectByType<EventSystem>();
#else
        var existing = FindObjectOfType<EventSystem>();
#endif
        if (existing != null)
            return;

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        eventSystem.AddComponent<InputSystemUIInputModule>();
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif
    }

    // ------------------------------------------------------------------
    // UI construction
    // ------------------------------------------------------------------

    private void BuildInterface()
    {
        var canvasObject = new GameObject("MainMenu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvas.transform;

        // Background
        var background = CreatePanel(root, "Background", new Vector2(0.5f, 0.5f), Vector2.one,
            backgroundSprite != null ? Color.white : new Color(0.08f, 0.12f, 0.12f, 1f), backgroundSprite);
        if (backgroundSprite != null)
        {
            background.preserveAspect = false;
            var fitter = background.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = backgroundSprite.rect.width / backgroundSprite.rect.height;
        }

        // Lapisan gelap tipis supaya teks mudah dibaca
        var dim = CreatePanel(root, "Dim", new Vector2(0.5f, 0.5f), Vector2.one, new Color(0f, 0f, 0f, 0.45f), null);
        dim.raycastTarget = false;

        // Judul
        titleText = CreateText(root, "Title", "HARVEST OF YESTERDAY", 56, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.76f), new Vector2(0.9f, 0.16f), Gold);
        CreateText(root, "Subtitle", "Hari ini terasa sama...", 20, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.65f), new Vector2(0.6f, 0.06f), new Color(0.85f, 0.91f, 0.88f));

        // Kolom tombol
        buttonColumn = new GameObject("Buttons", typeof(RectTransform));
        buttonColumn.transform.SetParent(root, false);
        SetRect((RectTransform)buttonColumn.transform, new Vector2(0.5f, 0.35f), new Vector2(0.3f, 0.4f));

        CreateButton(buttonColumn.transform, "PlayButton", "MULAI", new Vector2(0.5f, 0.83f), new Vector2(1f, 0.26f), StartGame);
        CreateButton(buttonColumn.transform, "HowToButton", "CARA BERMAIN", new Vector2(0.5f, 0.50f), new Vector2(1f, 0.26f), () => ToggleHowTo(true));
        CreateButton(buttonColumn.transform, "QuitButton", "KELUAR", new Vector2(0.5f, 0.17f), new Vector2(1f, 0.26f), QuitGame);

        CreateText(root, "Footer", "v0.1 prototype", 14, TextAnchor.MiddleRight,
            new Vector2(0.9f, 0.04f), new Vector2(0.2f, 0.05f), new Color(1f, 1f, 1f, 0.5f));

        BuildHowToPanel(root);

        // Overlay fade (paling atas)
        fadeOverlay = CreatePanel(root, "Fade", new Vector2(0.5f, 0.5f), Vector2.one, Color.black, null);
        fadeOverlay.raycastTarget = false;
    }

    private void BuildHowToPanel(Transform root)
    {
        var overlay = CreatePanel(root, "HowToPanel", new Vector2(0.5f, 0.5f), Vector2.one, new Color(0f, 0f, 0f, 0.7f), null);
        howToPanel = overlay.gameObject;

        var card = CreatePanel(overlay.transform, "HowToCard", new Vector2(0.5f, 0.5f), new Vector2(0.55f, 0.72f), PanelDark, null);
        CreateText(card.transform, "HowToTitle", "CARA BERMAIN", 28, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.9f), new Vector2(0.86f, 0.12f), Gold);
        CreateText(card.transform, "HowToBody", HowToMessage, 18, TextAnchor.UpperLeft,
            new Vector2(0.5f, 0.5f), new Vector2(0.86f, 0.58f), Color.white);
        CreateButton(card.transform, "CloseButton", "TUTUP", new Vector2(0.5f, 0.1f), new Vector2(0.4f, 0.12f), () => ToggleHowTo(false));

        howToPanel.SetActive(false);
    }

    // ------------------------------------------------------------------
    // Actions
    // ------------------------------------------------------------------

    private void ToggleHowTo(bool show)
    {
        howToPanel.SetActive(show);
        buttonColumn.SetActive(!show);
    }

    private void StartGame()
    {
        if (loading)
            return;
        loading = true;
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        yield return FadeRoutine(0f, 1f);
        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator FadeRoutine(float from, float to)
    {
        var t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            var a = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration));
            fadeOverlay.color = new Color(0f, 0f, 0f, a);
            yield return null;
        }
        fadeOverlay.color = new Color(0f, 0f, 0f, to);
    }

    private static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void PlaySfx()
    {
        if (sfxClick != null && sfxSource != null)
            sfxSource.PlayOneShot(sfxClick);
    }

    // ------------------------------------------------------------------
    // UI factory helpers
    // ------------------------------------------------------------------

    private static void SetRect(RectTransform rect, Vector2 center, Vector2 size)
    {
        rect.anchorMin = center - size * 0.5f;
        rect.anchorMax = center + size * 0.5f;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private Image CreatePanel(Transform parent, string name, Vector2 center, Vector2 size, Color color, Sprite sprite)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        SetRect(image.rectTransform, center, size);
        image.color = color;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
        }
        return image;
    }

    private Text CreateText(Transform parent, string name, string value, int size, TextAnchor alignment, Vector2 center, Vector2 dimensions, Color color)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        SetRect(text.rectTransform, center, dimensions);
        text.text = value;
        text.font = uiFont;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 center, Vector2 size, Action action)
    {
        var image = CreatePanel(parent, name, center, size,
            buttonSprite != null ? Color.white : ButtonBase, buttonSprite);
        if (buttonSprite != null)
            image.type = Image.Type.Sliced;

        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        button.onClick.AddListener(PlaySfx);
        button.onClick.AddListener(() => action());

        CreateText(image.transform, "Label", label, 24, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.one, Color.white);
        return button;
    }
}
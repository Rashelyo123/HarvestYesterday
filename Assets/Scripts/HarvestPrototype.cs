using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem.UI;
#endif

public class HarvestPrototype : MonoBehaviour
{
    [Serializable]
    private class CropDefinition
    {
        public string displayName = "Tanaman";
        public Sprite seedSprite;
        public Sprite growingSprite;
        public Sprite readySprite;
        public Color growingColor = new Color(0.55f, 0.9f, 0.55f);
        public Color readyColor = new Color(1f, 0.83f, 0.4f);
        [Min(0.1f)] public float plantingDuration = 2f;
        [Min(0.1f)] public float growingDuration = 5f;
        [Min(1f)] public float witherDuration = 8f; // detik setelah matang sebelum layu
    }

    [Serializable]
    private class PlotUI
    {
        public Button button;
        public Text label;
        public Image icon;
        public Slider progressBar;
    }

    private class Quest
    {
        public readonly string title;
        public readonly string hint;
        public readonly Func<bool> condition;
        public bool done;

        public Quest(string title, string hint, Func<bool> condition)
        {
            this.title = title;
            this.hint = hint;
            this.condition = condition;
        }
    }

    [Header("UI References (drag dari Hierarchy)")]
    [SerializeField] private Text statusText;
    [SerializeField] private Text objectiveText;
    [SerializeField] private Text dialogueText;
    [SerializeField] private Text seedText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text loopText;
    [SerializeField] private Text rewindText;
    [SerializeField] private Text questToast;
    [SerializeField] private Text completionMessage;
    [SerializeField] private Image seedIcon;
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private Image tintOverlay;
    [SerializeField] private Slider timeSlider;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private Button seedButton;
    [SerializeField] private Button resetButton;
    [SerializeField] private Button observeButton;
    [SerializeField] private Button dialogueButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private PlotUI[] plotUIs = new PlotUI[PlotCount];

    [Header("Tanaman (index 0 = WORTEL, index 1 = LABU)")]
    [SerializeField] private CropDefinition[] cropDefinitions =
    {
        new CropDefinition { displayName = "WORTEL", growingDuration = 5f,  witherDuration = 8f },
        new CropDefinition { displayName = "LABU",   growingDuration = 90f, witherDuration = 20f }
    };

    [Header("Gameplay")]
    [SerializeField, Range(0, 5)] private int memoryPlotIndex = 4;
    [SerializeField, Min(1f)] private float urgentTimeThreshold = 10f;
    [SerializeField, Min(0f)] private float minResetDelay = 10f;
    [SerializeField, Min(0.3f)] private float rewindDuration = 1.2f;

    [Header("Pasir Waktu")]
    [SerializeField, Min(0.1f)] private float cycleDuration = 60f;
    [SerializeField] private Sprite timeSliderFillSprite; // dipakai untuk cek: kalau kosong, fill diwarnai script

    [Header("Audio (opsional, boleh dikosongkan)")]
    [SerializeField] private AudioClip sfxClick;
    [SerializeField] private AudioClip sfxPlant;
    [SerializeField] private AudioClip sfxHarvest;
    [SerializeField] private AudioClip sfxReset;
    [SerializeField] private AudioClip sfxTick;
    [SerializeField] private AudioClip sfxQuest; // kosong = pakai sfxHarvest

    private static readonly Color Gold = new Color(0.95f, 0.77f, 0.42f);
    private static readonly Color Danger = new Color(0.9f, 0.25f, 0.2f);
    private static readonly Color GrowGreen = new Color(0.55f, 0.9f, 0.55f);
    private static readonly Color PlotBase = Color.white;
    private static readonly Color CrackGlow = new Color(0.55f, 0.25f, 0.85f);
    private static readonly Color WitherTint = new Color(0.45f, 0.3f, 0.25f, 1f);

    private const int PlotCount = 6;
    private const int CarrotCrop = 0; // index WORTEL di cropDefinitions
    private const int LabuCrop = 1;   // index LABU di cropDefinitions
    private const int VisibleQuests = 3;

    private readonly PlotState[] plots = new PlotState[PlotCount];
    private readonly int[] plotCropIndices = new int[PlotCount];
    private readonly float[] plotProgress = new float[PlotCount];
    private readonly float[] plotReadyTimer = new float[PlotCount];
    private readonly Coroutine[] plotFx = new Coroutine[PlotCount];
    private readonly List<Quest> quests = new List<Quest>();

    // diisi otomatis dari plotUIs di BindUI(), jadi kode lain tidak perlu diubah
    private readonly Button[] plotButtons = new Button[PlotCount];
    private readonly Text[] plotLabels = new Text[PlotCount];
    private readonly Image[] plotIcons = new Image[PlotCount];
    private readonly Image[] plotBackgrounds = new Image[PlotCount];
    private readonly Slider[] plotProgressBars = new Slider[PlotCount];

    private Font uiFont;
    private Image timeFillImage;
    private AudioSource audioSource;
    private Coroutine dialogueRoutine;
    private Coroutine questToastRoutine;
    private float timeRemaining;
    private float totalPlayTime;
    private int lastShownSecond = -1;
    private int loopCount;
    private int harvestCount;
    private int carrotsHarvested;
    private int harvestsThisCycle;
    private int selectedSeed;
    private bool labuPlantedInMemory;
    private bool labuHarvested;
    private bool anomalyObserved;
    private bool urgentWarned;
    private bool rewinding;
    private bool finished;
    private bool dirty;

    private enum PlotState
    {
        Empty,
        Planting,
        Growing,
        Ready
    }

    // ------------------------------------------------------------------
    // Lifecycle
    // ------------------------------------------------------------------

    private void Start()
    {
        EnsureCropDefinitions();
        EnsureEventSystem();

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        uiFont = LoadBuiltinFont(); // masih dipakai FloatingText
        timeRemaining = cycleDuration;

        BindUI();
        BuildQuests();
        ShowDialogue(ContextHint());
        UpdateInterface();
        UpdateTimerUI();
        UpdatePlotVisuals();
    }

    private void Update()
    {
        if (finished || rewinding)
            return;

        totalPlayTime += Time.deltaTime;
        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            ResetCycle();
            return;
        }

        UpdateCropProgress();
        UpdateTimerUI();
        UpdatePlotVisuals();

        if (!urgentWarned && timeRemaining <= urgentTimeThreshold)
        {
            urgentWarned = true;
            var memoryHasLabu = plots[memoryPlotIndex] != PlotState.Empty && plotCropIndices[memoryPlotIndex] == LabuCrop;
            ShowDialogue(memoryHasLabu
                ? "Mira: Pasir waktu hampir habis. Labu di petak itu akan terbawa ke pagi berikutnya."
                : "Mira: Pasir waktu hampir habis! Sebentar lagi semuanya kembali ke pagi.");
        }

        if (dirty)
            UpdateInterface();
    }

    private static Font LoadBuiltinFont()
    {
        try
        {
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch (ArgumentException)
        {
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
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
        DontDestroyOnLoad(eventSystem);
    }

    // ------------------------------------------------------------------
    // UI binding (UI dibuat di editor, script hanya menyambungkan)
    // ------------------------------------------------------------------

    private void BindUI()
    {
        // Petak
        for (var i = 0; i < PlotCount; i++)
        {
            var ui = plotUIs[i];
            var plotIndex = i;

            plotButtons[i] = ui.button;
            plotLabels[i] = ui.label;
            plotIcons[i] = ui.icon;
            plotProgressBars[i] = ui.progressBar;
            plotBackgrounds[i] = ui.button.GetComponent<Image>();
            plotBackgrounds[i].color = PlotBase;

            if (ui.icon != null) ui.icon.raycastTarget = false;
            if (ui.label != null) ui.label.raycastTarget = false;

            BindButton(ui.button, () => InteractWithPlot(plotIndex), false);
        }

        // Tombol lain
        BindButton(seedButton, () =>
        {
            selectedSeed = (selectedSeed + 1) % cropDefinitions.Length;
            UpdateInterface();
        });
        BindButton(resetButton, ResetCycle);
        BindButton(observeButton, ObserveAnomaly);
        BindButton(dialogueButton, () => ShowDialogue(ContextHint()));
        BindButton(retryButton, RestartGame);
        BindButton(exitButton, ExitGame);

        // Overlay jangan menghalangi klik
        tintOverlay.raycastTarget = false;
        fadeOverlay.raycastTarget = false;
        rewindText.raycastTarget = false;
        questToast.raycastTarget = false;

        // Slider waktu hanya tampilan
        timeSlider.interactable = false;
        timeFillImage = timeSlider.fillRect != null ? timeSlider.fillRect.GetComponent<Image>() : null;

        // Kondisi awal
        tintOverlay.color = Color.clear;
        fadeOverlay.color = Color.clear;
        rewindText.color = Color.clear;
        questToast.color = Color.clear;
        completionPanel.SetActive(false);
    }

    private void BindButton(Button button, Action action, bool clickSound = true)
    {
        if (button == null)
            return;

        if (clickSound)
            button.onClick.AddListener(() => PlaySfx(sfxClick));
        button.onClick.AddListener(() => action());
    }

    // ------------------------------------------------------------------
    // Quest
    // ------------------------------------------------------------------

    private void BuildQuests()
    {
        quests.Clear();

        quests.Add(new Quest("Panen 1 tanaman",
            "Hari ini terasa sama... Klik petak untuk menanam, tunggu matang, lalu panen.",
            () => harvestCount >= 1));

        quests.Add(new Quest("Isi 3 petak sekaligus",
            "Menanam itu gratis. Isi minimal 3 petak dalam waktu yang sama.",
            () => FilledPlotCount() >= 3));

        quests.Add(new Quest("Ulangi siklus 1x",
            "Tunggu pasir waktu habis, atau tekan ULANGI SIKLUS. Lalu lihat apa yang tersisa di ladang.",
            () => loopCount >= 1));

        quests.Add(new Quest("Amati anomali",
            "Ada satu petak yang tidak ikut kembali ke pagi. Tekan AMATI ANOMALI.",
            () => anomalyObserved));

        quests.Add(new Quest("Tanam LABU di petak ingatan",
            "Pilih benih LABU dan tanam di petak yang berpendar. Hanya di sana ia bertahan saat pagi kembali.",
            () => labuPlantedInMemory));

        quests.Add(new Quest("Panen 1 LABU",
            "Labu itu masih tumbuh. Biarkan ia melewati pagi berikutnya, lalu petik saat matang.",
            () => labuHarvested));

        quests.Add(new Quest("Panen 5 WORTEL",
            "Wortel tumbuh cepat. Ganti benih ke WORTEL dan panen sebelum layu.",
            () => carrotsHarvested >= 5));

        quests.Add(new Quest("Panen 3 tanaman dalam 1 siklus",
            "Tanam beberapa wortel sekaligus, lalu panen semuanya sebelum pasir waktu habis.",
            () => harvestsThisCycle >= 3));

        quests.Add(new Quest("Lewati 3 siklus",
            "Biarkan waktu berjalan. Pagi akan kembali lagi dan lagi.",
            () => loopCount >= 3));
    }

    private int FilledPlotCount()
    {
        var count = 0;
        for (var i = 0; i < PlotCount; i++)
            if (plots[i] != PlotState.Empty)
                count++;
        return count;
    }

    private int DoneQuestCount()
    {
        var count = 0;
        for (var i = 0; i < quests.Count; i++)
            if (quests[i].done)
                count++;
        return count;
    }

    private Quest ActiveQuest()
    {
        for (var i = 0; i < quests.Count; i++)
            if (!quests[i].done)
                return quests[i];
        return null;
    }

    // Cek semua quest. Quest yang sudah selesai tidak bisa batal (latched).
    private void CheckQuests()
    {
        if (finished)
            return;

        string completedNames = null;
        for (var i = 0; i < quests.Count; i++)
        {
            var quest = quests[i];
            if (quest.done || !quest.condition())
                continue;

            quest.done = true;
            completedNames = completedNames == null ? quest.title : completedNames + "  •  " + quest.title;
        }

        if (completedNames != null)
        {
            PlaySfx(sfxQuest != null ? sfxQuest : sfxHarvest);
            if (questToastRoutine != null)
                StopCoroutine(questToastRoutine);
            questToastRoutine = StartCoroutine(QuestToast("TUGAS SELESAI: " + completedNames));
        }

        if (DoneQuestCount() >= quests.Count)
        {
            finished = true;
            completionMessage.text = "Desa mengingat namamu.\nLOOP " + loopCount +
                                     "   •   WAKTU " + FormatTime(totalPlayTime) +
                                     "\nTUGAS " + DoneQuestCount() + "/" + quests.Count;
            completionPanel.SetActive(true);
        }
    }

    private IEnumerator QuestToast(string message)
    {
        questToast.text = message;
        const float duration = 2.4f;
        var t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            var a = Mathf.Clamp01(Mathf.Min(t / 0.2f, (duration - t) / 0.6f));
            questToast.color = new Color(Gold.r, Gold.g, Gold.b, a);
            yield return null;
        }
        questToast.color = Color.clear;
        questToastRoutine = null;
    }

    // ------------------------------------------------------------------
    // Game flow
    // ------------------------------------------------------------------

    private void RestartGame()
    {
        StopAllCoroutines();
        dialogueRoutine = null;
        questToastRoutine = null;

        finished = false;
        rewinding = false;
        loopCount = 0;
        harvestCount = 0;
        carrotsHarvested = 0;
        harvestsThisCycle = 0;
        selectedSeed = 0;
        labuPlantedInMemory = false;
        labuHarvested = false;
        anomalyObserved = false;
        urgentWarned = false;
        totalPlayTime = 0f;
        timeRemaining = cycleDuration;
        lastShownSecond = -1;

        for (var q = 0; q < quests.Count; q++)
            quests[q].done = false;

        for (var i = 0; i < PlotCount; i++)
        {
            ClearPlot(i);
            plotFx[i] = null;
            var t = plotButtons[i].transform;
            t.localScale = Vector3.one;
            t.localRotation = Quaternion.identity;
            // buang teks melayang yang tersisa
            for (var c = t.childCount - 1; c >= 0; c--)
                if (t.GetChild(c).name == "Floating")
                    Destroy(t.GetChild(c).gameObject);
        }

        completionPanel.SetActive(false);
        fadeOverlay.color = Color.clear;
        rewindText.color = Color.clear;
        questToast.color = Color.clear;
        ShowDialogue(ContextHint());
        UpdateInterface();
        UpdateTimerUI();
    }

    private static void ExitGame()
    {
        Application.Quit();
    }

    private void ClearPlot(int i)
    {
        plots[i] = PlotState.Empty;
        plotCropIndices[i] = 0;
        plotProgress[i] = 0f;
        plotReadyTimer[i] = 0f;
    }

    private void InteractWithPlot(int index)
    {
        if (finished || rewinding || index < 0 || index >= PlotCount)
            return;

        switch (plots[index])
        {
            case PlotState.Empty:
                plotCropIndices[index] = selectedSeed;
                plotProgress[index] = 0f;
                plotReadyTimer[index] = 0f;
                plots[index] = PlotState.Planting;
                PlaySfx(sfxPlant);
                PlayPlotFx(index, Punch(plotButtons[index].transform));

                if (selectedSeed == LabuCrop && index == memoryPlotIndex)
                    labuPlantedInMemory = true;

                if (selectedSeed == LabuCrop && anomalyObserved)
                {
                    ShowDialogue(index == memoryPlotIndex
                        ? "Mira: Bagus. Di petak ini Labu akan bertahan saat pagi kembali."
                        : "Mira: Labu di petak biasa akan lenyap saat pagi kembali. Petak yang berpendar itu berbeda.");
                }
                break;

            case PlotState.Planting:
            case PlotState.Growing:
                PlayPlotFx(index, Shake(plotButtons[index].transform));
                break;

            case PlotState.Ready:
                var wasLabu = plotCropIndices[index] == LabuCrop;
                var wasCarrot = plotCropIndices[index] == CarrotCrop;
                ClearPlot(index);
                harvestCount++;
                harvestsThisCycle++;
                if (wasCarrot)
                    carrotsHarvested++;
                PlaySfx(sfxHarvest);
                PlayPlotFx(index, Punch(plotButtons[index].transform, 0.25f));
                StartCoroutine(FloatingText(plotButtons[index].transform, "+1", Gold));
                if (wasLabu)
                {
                    labuHarvested = true;
                    ShowDialogue("Mira: Labu itu tumbuh melewati dua pagi. Kau mulai mengerti.");
                }
                break;
        }

        UpdateInterface(); // sekaligus mengecek quest
    }

    private void ObserveAnomaly()
    {
        if (finished || rewinding || loopCount < 1 || anomalyObserved)
            return;

        anomalyObserved = true;
        ShowDialogue("Mira: Petak itu tidak ikut kembali ke pagi. Apa pun yang tumbuh di sana akan terbawa.");
        PlayPlotFx(memoryPlotIndex, Punch(plotButtons[memoryPlotIndex].transform, 0.3f, 0.4f));

        UpdateInterface();
    }

    private void ResetCycle()
    {
        if (finished || rewinding)
            return;

        StartCoroutine(RewindRoutine());
    }

    // Efek rewind: layar memudar kebiruan, timer terisi mundur, teks "PAGI KEMBALI".
    // State di-reset tepat di tengah efek saat layar paling gelap.
    private IEnumerator RewindRoutine()
    {
        rewinding = true;
        PlaySfx(sfxReset);
        UpdateInterface();

        var startTime = timeRemaining;
        var applied = false;
        var t = 0f;
        while (t < rewindDuration)
        {
            t += Time.deltaTime;
            var k = Mathf.Clamp01(t / rewindDuration);
            var eased = 1f - (1f - k) * (1f - k);
            timeRemaining = Mathf.Lerp(startTime, cycleDuration, eased);

            var a = Mathf.Sin(k * Mathf.PI);
            fadeOverlay.color = new Color(0.45f, 0.52f, 0.7f, a * 0.8f);
            rewindText.color = new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.5f));

            if (!applied && k >= 0.5f)
            {
                applied = true;
                ApplyCycleReset();
            }

            UpdateTimerUI();
            UpdatePlotVisuals();
            yield return null;
        }

        fadeOverlay.color = Color.clear;
        rewindText.color = Color.clear;
        timeRemaining = cycleDuration;
        rewinding = false;

        ShowDialogue(AfterResetLine());
        UpdateInterface();
        UpdateTimerUI();
    }

    private void ApplyCycleReset()
    {
        loopCount++;
        harvestsThisCycle = 0;
        lastShownSecond = -1;
        urgentWarned = false;

        // Semua petak kembali kosong, KECUALI petak ingatan.
        for (var i = 0; i < PlotCount; i++)
        {
            if (i == memoryPlotIndex)
                continue;
            ClearPlot(i);
        }
        dirty = true;
    }

    private static string FormatTime(float seconds)
    {
        var total = Mathf.FloorToInt(seconds);
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    // ------------------------------------------------------------------
    // Dialog kontekstual
    // ------------------------------------------------------------------

    private string AfterResetLine()
    {
        var memoryUsed = plots[memoryPlotIndex] != PlotState.Empty;
        var morning = "Mira: Pagi ke-" + (loopCount + 1) + ". ";
        return memoryUsed
            ? morning + "Semuanya kembali kosong... kecuali satu petak. Kau lihat?"
            : morning + "Semuanya kembali kosong. Hampir semuanya.";
    }

    // Petunjuk mengikuti quest aktif
    private string ContextHint()
    {
        var quest = ActiveQuest();
        if (quest == null)
            return "Mira: Siklus ini hampir terpecah.";
        return "Mira: " + quest.hint;
    }

    private void ShowDialogue(string line)
    {
        if (dialogueText == null)
            return;
        if (dialogueRoutine != null)
            StopCoroutine(dialogueRoutine);
        dialogueRoutine = StartCoroutine(Typewriter(line));
    }

    private IEnumerator Typewriter(string line)
    {
        var delay = new WaitForSeconds(0.02f);
        for (var i = 1; i <= line.Length; i++)
        {
            dialogueText.text = line.Substring(0, i);
            yield return delay;
        }
        dialogueRoutine = null;
    }

    // ------------------------------------------------------------------
    // Interface refresh
    // ------------------------------------------------------------------

    private void UpdateInterface()
    {
        dirty = false;
        if (statusText == null)
            return;

        CheckQuests();

        statusText.text = finished
            ? "SIKLUS TERPECAH  —  desa mengingat namamu."
            : loopCount == 0 ? "Pagi pertama. Atur lahanmu, jangan mencari jawaban dengan terburu-buru."
            : anomalyObserved ? "Siklus " + loopCount + " aktif. Petak ingatan berdenyut."
            : "Siklus " + loopCount + " aktif. Ada yang tidak beres di ladang.";

        // Tampilkan hanya beberapa quest aktif supaya panel tidak penuh
        var objective = "TUGAS  " + DoneQuestCount() + "/" + quests.Count;
        var shown = 0;
        for (var i = 0; i < quests.Count && shown < VisibleQuests; i++)
        {
            if (quests[i].done)
                continue;
            objective += "\n[ ] " + quests[i].title;
            shown++;
        }
        if (shown == 0)
            objective += "\nSemua tugas selesai!";
        objectiveText.text = objective;

        loopText.text = "LOOP " + loopCount + "   •   PANEN " + harvestCount;

        var selectedCrop = cropDefinitions[selectedSeed];
        seedText.text = "BENIH: " + selectedCrop.displayName;
        SetImage(seedIcon, selectedCrop.seedSprite, Color.white);

        observeButton.interactable = loopCount > 0 && !anomalyObserved && !finished && !rewinding;

        for (var i = 0; i < PlotCount; i++)
        {
            var label = plotLabels[i];
            if (label == null)
                continue;
            label.text = PlotLabel(i);
            label.color = PlotColor(i);
            SetImage(plotIcons[i], PlotSprite(i), Color.white);
        }
    }

    private void UpdateTimerUI()
    {
        var seconds = Mathf.CeilToInt(timeRemaining);
        timeSlider.value = Mathf.Clamp01(timeRemaining / cycleDuration);

        if (seconds != lastShownSecond)
        {
            lastShownSecond = seconds;
            timerText.text = "WAKTU  " + seconds + " dtk";
            if (!rewinding && seconds <= urgentTimeThreshold)
                PlaySfx(sfxTick);
        }

        var urgent = !rewinding && timeRemaining <= urgentTimeThreshold;
        var pulse = urgent ? 0.5f + 0.5f * Mathf.Sin(Time.time * 8f) : 0f;
        var color = Color.Lerp(Gold, Danger, pulse);
        timerText.color = color;
        if (timeFillImage != null && timeSliderFillSprite == null)
            timeFillImage.color = color;

        // Tombol reset manual baru aktif setelah siklus berjalan beberapa detik
        var canReset = !finished && !rewinding && (cycleDuration - timeRemaining) >= minResetDelay;
        if (resetButton.interactable != canReset)
            resetButton.interactable = canReset;

        if (tintOverlay != null)
            tintOverlay.color = TimeTint(Mathf.Clamp01(timeRemaining / cycleDuration));
    }

    // p = 1 pagi, p = 0 siklus habis
    private static Color TimeTint(float p)
    {
        var morning = new Color(1f, 0.95f, 0.8f, 0.06f);
        var noon = new Color(1f, 1f, 1f, 0f);
        var dusk = new Color(1f, 0.55f, 0.2f, 0.18f);
        var night = new Color(0.25f, 0.1f, 0.4f, 0.38f);

        if (p > 0.8f) return Color.Lerp(noon, morning, (p - 0.8f) / 0.2f);
        if (p > 0.45f) return Color.Lerp(dusk, noon, (p - 0.45f) / 0.35f);
        return Color.Lerp(night, dusk, p / 0.45f);
    }

    private void UpdatePlotVisuals()
    {
        for (var i = 0; i < PlotCount; i++)
        {
            var icon = plotIcons[i];
            if (icon != null)
            {
                var ready = plots[i] == PlotState.Ready;
                var scale = ready ? 1f + 0.06f * Mathf.Sin(Time.time * 4f) : 1f;
                icon.rectTransform.localScale = Vector3.one * scale;

                // Tanaman matang memudar jika terlambat dipanen
                if (ready)
                {
                    var witherK = Mathf.Clamp01(plotReadyTimer[i] / cropDefinitions[plotCropIndices[i]].witherDuration);
                    icon.color = Color.Lerp(Color.white, WitherTint, witherK);
                }
                else
                {
                    icon.color = Color.white;
                }
            }

            // Petak ingatan hanya berpendar SETELAH diamati
            if (i == memoryPlotIndex && anomalyObserved)
            {
                var glow = (0.5f + 0.5f * Mathf.Sin(Time.time * 3f)) * 0.8f;
                plotBackgrounds[i].color = Color.Lerp(PlotBase, CrackGlow, glow);
            }
            else
            {
                plotBackgrounds[i].color = PlotBase;
            }

            UpdateProgressBar(i);
        }
    }

    private void UpdateCropProgress()
    {
        for (var i = 0; i < PlotCount; i++)
        {
            if (plots[i] == PlotState.Empty)
                continue;

            var crop = cropDefinitions[plotCropIndices[i]];

            if (plots[i] == PlotState.Planting)
            {
                plotProgress[i] += Time.deltaTime / crop.plantingDuration;
                if (plotProgress[i] >= 1f)
                {
                    plotProgress[i] = 0f;
                    plots[i] = PlotState.Growing;
                    dirty = true;
                }
            }
            else if (plots[i] == PlotState.Growing)
            {
                plotProgress[i] += Time.deltaTime / crop.growingDuration;
                if (plotProgress[i] >= 1f)
                {
                    plotProgress[i] = 1f;
                    plotReadyTimer[i] = 0f;
                    plots[i] = PlotState.Ready;
                    dirty = true;
                }
            }
            else if (plots[i] == PlotState.Ready)
            {
                plotReadyTimer[i] += Time.deltaTime;
                if (plotReadyTimer[i] >= crop.witherDuration)
                    Wither(i, crop);
            }
        }
    }

    private void Wither(int index, CropDefinition crop)
    {
        ClearPlot(index);
        dirty = true;
        StartCoroutine(FloatingText(plotButtons[index].transform, "LAYU", Danger));
        ShowDialogue("Mira: " + crop.displayName + " layu karena terlambat dipanen.");
    }

    private string PlotLabel(int index)
    {
        if (plots[index] == PlotState.Empty)
            return index == memoryPlotIndex && anomalyObserved ? "TANAM\n(INGATAN)" : "TANAM";

        var cropName = cropDefinitions[plotCropIndices[index]].displayName;
        if (plots[index] == PlotState.Planting)
            return cropName + "\nMENANAM";
        if (plots[index] == PlotState.Growing)
            return cropName + "\nTUMBUH";
        return "PANEN\n" + cropName;
    }

    private Color PlotColor(int index)
    {
        if (plots[index] == PlotState.Empty)
            return Color.white;

        var crop = cropDefinitions[plotCropIndices[index]];
        return plots[index] == PlotState.Planting || plots[index] == PlotState.Growing
            ? crop.growingColor
            : crop.readyColor;
    }

    private Sprite PlotSprite(int index)
    {
        if (plots[index] == PlotState.Empty)
            return null;

        var crop = cropDefinitions[plotCropIndices[index]];
        return plots[index] == PlotState.Planting || plots[index] == PlotState.Growing
            ? crop.growingSprite
            : crop.readySprite;
    }

    private void UpdateProgressBar(int index)
    {
        var progressBar = plotProgressBars[index];
        if (progressBar == null)
            return;

        var active = plots[index] == PlotState.Planting || plots[index] == PlotState.Growing;
        if (progressBar.gameObject.activeSelf != active)
            progressBar.gameObject.SetActive(active);
        if (!active)
            return;

        progressBar.value = plotProgress[index];
        var fill = progressBar.fillRect == null ? null : progressBar.fillRect.GetComponent<Image>();
        if (fill != null)
            fill.color = plots[index] == PlotState.Planting ? Gold : GrowGreen;
    }

    private void EnsureCropDefinitions()
    {
        if (cropDefinitions == null || cropDefinitions.Length <= LabuCrop)
        {
            cropDefinitions = new[]
            {
                new CropDefinition { displayName = "WORTEL", growingDuration = 5f,  witherDuration = 8f },
                new CropDefinition { displayName = "LABU",   growingDuration = 90f, witherDuration = 20f }
            };
        }

        if (cropDefinitions[LabuCrop].growingDuration <= cycleDuration)
            Debug.LogWarning("Growing Duration LABU (" + cropDefinitions[LabuCrop].growingDuration +
                             " dtk) tidak lebih lama dari Cycle Duration (" + cycleDuration +
                             " dtk). Teka-teki petak ingatan tidak akan terasa. Atur di Inspector.");
    }

    // ------------------------------------------------------------------
    // Juice & audio
    // ------------------------------------------------------------------

    private void PlaySfx(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip);
    }

    // Hentikan efek lama di petak yang sama dulu, supaya skala/rotasi tidak nyangkut
    private void PlayPlotFx(int index, IEnumerator routine)
    {
        var target = plotButtons[index].transform;
        if (plotFx[index] != null)
            StopCoroutine(plotFx[index]);
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.identity;
        plotFx[index] = StartCoroutine(routine);
    }

    private IEnumerator Punch(Transform target, float strength = 0.18f, float duration = 0.25f)
    {
        var t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            target.localScale = Vector3.one * (1f + strength * Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI));
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private IEnumerator Shake(Transform target, float angle = 6f, float duration = 0.25f)
    {
        var t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            var fade = 1f - Mathf.Clamp01(t / duration);
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 60f) * angle * fade);
            yield return null;
        }
        target.localRotation = Quaternion.identity;
    }

    private IEnumerator FloatingText(Transform parent, string message, Color color)
    {
        var text = CreateText(parent, "Floating", message, 22, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.75f), new Vector2(1f, 0.3f), color);
        const float duration = 0.9f;
        var t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            text.rectTransform.anchoredPosition += Vector2.up * 60f * Time.deltaTime;
            var c = text.color;
            c.a = 1f - t / duration;
            text.color = c;
            yield return null;
        }
        Destroy(text.gameObject);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static void SetImage(Image image, Sprite sprite, Color color)
    {
        if (image == null)
            return;

        image.sprite = sprite;
        image.color = color;
        image.enabled = sprite != null;
    }

    private static void SetRect(RectTransform rect, Vector2 center, Vector2 size)
    {
        rect.anchorMin = center - size * 0.5f;
        rect.anchorMax = center + size * 0.5f;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Masih dipakai untuk teks melayang ("+1", "LAYU")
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
}
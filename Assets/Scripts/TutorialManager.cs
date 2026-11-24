using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] TMP_Text instructionText;   // texto no topo da tela
    [SerializeField] CanvasGroup panel;          // CanvasGroup do texto (usado no fade)
    [SerializeField] float fadeDuration = 0.35f;

    [Header("Cena")]
    [SerializeField] TutorialGuide guide;
    [SerializeField] Transform phone;            // o celular
    [SerializeField] GameObject tutorialItem;    // item de teste (começa desativado)

    [Header("Teclas (ajuste pras teclas reais do seu jogo)")]
    [SerializeField] Key interactKey = Key.E;
    [SerializeField] Key sonarKey = Key.Q;
    [SerializeField] Key inventoryKey = Key.I;

    [Header("Teclado visual (W A S D) - canto superior esquerdo")]
    [SerializeField] float keyCapSize = 70f;     // tamanho de cada tecla
    [SerializeField] float keyCapGap = 8f;       // espaço entre as teclas
    [SerializeField] float keyPressDepth = 6f;   // quanto a tecla afunda ao apertar
    [SerializeField] Vector2 keyboardMargin = new Vector2(40f, 40f); // distância do canto
    [SerializeField] Color keyIdleColor = new Color32(70, 70, 75, 255);   // ainda não apertada
    [SerializeField] Color keyDoneColor = new Color32(76, 175, 80, 255);  // já apertada
    [SerializeField] Color keyBaseColor = new Color32(25, 25, 28, 255);   // lateral da tecla
    [SerializeField] Color keyLabelColor = Color.white;
    [SerializeField] Color keyGlowColor = new Color32(110, 230, 120, 255); // brilho do sucesso

    [Header("Passos do tutorial")]
    [SerializeField] bool includeSonarSteps = false; // celular + sonar (desligado por enquanto)
    [SerializeField] bool includeItemStep = false;   // coletar item (desligado por enquanto)
    [SerializeField] bool includeInventoryStep = false; // abrir inventário (desligado por enquanto)
    [SerializeField] bool ignoreSavedProgress = true;   // marcado: o tutorial roda toda vez (bom pra testar)

    [Header("Lista de objetivos - canto superior direito")]
    [SerializeField] Vector2 objectivesMargin = new Vector2(40f, 40f);
    [SerializeField] string labelMove = "Mover-se";
    [SerializeField] string labelSonar = "Ativar o sonar";
    [SerializeField] string labelItem = "Coletar um item";
    [SerializeField] string labelInventory = "Abrir o inventário";

    [Header("Cartão de conclusão (aparece ao completar a lista)")]
    [SerializeField] string completionTitle = "TUTORIAL CONCLUÍDO";
    [SerializeField] string completionSubtitle = "Você já sabe o básico. Boa exploração.";
    [SerializeField] float completionMargin = 90f;       // distância do topo da tela
    [SerializeField] float completionHoldSeconds = 3.2f; // tempo na tela

    [Header("Som (opcional: deixe vazio pra ficar sem som)")]
    [SerializeField] AudioClip keyPressedClip;        // a cada tecla nova (W, A, S, D)
    [SerializeField] AudioClip allKeysClip;           // quando completa as 4 teclas
    [SerializeField] AudioClip objectiveCompleteClip; // quando um objetivo ganha o check
    [SerializeField] AudioClip tutorialCompleteClip;  // quando o cartão final aparece
    [SerializeField, Range(0f, 1f)] float volume = 0.8f;

    // ---------- Estado interno ----------

    const string GreenText = "#4CAF50";

    // Cores da lista de objetivos
    static readonly Color LabelCurrent = Color.white;
    static readonly Color LabelPending = new Color(1f, 1f, 1f, 0.45f);
    static readonly Color LabelDone    = new Color(1f, 1f, 1f, 0.35f);
    static readonly Color BoxPending   = new Color(1f, 1f, 1f, 0.15f);
    static readonly Color BoxCurrent   = new Color(1f, 1f, 1f, 0.40f);

    enum ObjState { Pending, Current, Done }
    enum ObjectiveId { Move, Sonar, Item, Inventory }

    class ObjectiveRow
    {
        public ObjectiveId id;
        public Image box;
        public Image check;
        public RectTransform checkRt;
        public TMP_Text label;
        public ObjState state;
    }

    AudioSource audioSource;
    bool sonarUnlocked, sonarUsed, itemCollected, inventoryOpened;

    // teclado
    RectTransform keyboardRoot;
    CanvasGroup keyboardGroup;
    bool syncKeyboardWithPanel = true;
    readonly Dictionary<Key, Image> keyFaces = new Dictionary<Key, Image>();
    readonly Dictionary<Key, Image> keyGlows = new Dictionary<Key, Image>();
    readonly Dictionary<Key, RectTransform> keyRoots = new Dictionary<Key, RectTransform>();
    readonly Dictionary<Key, CanvasGroup> keyGroups = new Dictionary<Key, CanvasGroup>();
    readonly Dictionary<Key, Vector2> keyCenters = new Dictionary<Key, Vector2>();
    readonly Dictionary<Key, int> keyColumns = new Dictionary<Key, int>();

    // objetivos
    RectTransform objectivesRoot;
    CanvasGroup objectivesGroup;
    readonly List<ObjectiveRow> objectiveRows = new List<ObjectiveRow>();

    // cartão de conclusão
    RectTransform completionRoot, completionBadge, completionRipple, completionAccent;
    CanvasGroup completionGroup;
    Image completionRippleImg;
    Vector2 completionRest;

    // ---------- Setup ----------

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // som 2D
    }

    void OnEnable()
    {
        TutorialEvents.SonarUnlocked   += OnSonarUnlocked;
        TutorialEvents.SonarUsed       += OnSonarUsed;
        TutorialEvents.ItemCollected   += OnItemCollected;
        TutorialEvents.InventoryOpened += OnInventoryOpened;
    }

    void OnDisable()
    {
        TutorialEvents.SonarUnlocked   -= OnSonarUnlocked;
        TutorialEvents.SonarUsed       -= OnSonarUsed;
        TutorialEvents.ItemCollected   -= OnItemCollected;
        TutorialEvents.InventoryOpened -= OnInventoryOpened;
    }

    void OnSonarUnlocked()   => sonarUnlocked = true;
    void OnSonarUsed()       => sonarUsed = true;
    void OnItemCollected()   => itemCollected = true;
    void OnInventoryOpened() => inventoryOpened = true;

    // Botão direito no título do componente no Inspector > "Resetar tutorial"
    [ContextMenu("Resetar tutorial")]
    void ResetTutorial() => PlayerPrefs.DeleteKey("TutorialDone");

    // Botão direito no título do componente (com o jogo rodando) > mostra o cartão final
    [ContextMenu("Testar cartão de conclusão (só em Play)")]
    void TestCompletionCard()
    {
        if (Application.isPlaying && instructionText != null)
            StartCoroutine(TestCompletionRoutine());
    }

    IEnumerator TestCompletionRoutine()
    {
        BuildObjectives();
        yield return FadeGroup(objectivesGroup, 1f);
        for (int i = 0; i < objectiveRows.Count; i++)
            StartCoroutine(CompleteObjective(objectiveRows[i].id));
        yield return new WaitForSecondsRealtime(0.8f);
        yield return ShowCompletionCard();
    }

    // Mantém o teclado com a mesma transparência do texto (fade junto)
    void LateUpdate()
    {
        if (syncKeyboardWithPanel && keyboardGroup != null && panel != null)
            keyboardGroup.alpha = panel.alpha;
    }

    // ---------- Fluxo ----------

    void Start()
    {
        if (instructionText == null || panel == null)
        {
            Debug.LogError("TutorialManager: arraste o Text (TMP) para 'Instruction Text' e 'Panel' no Inspector.", this);
            return;
        }

        panel.alpha = 0f;

        if (!ignoreSavedProgress && PlayerPrefs.GetInt("TutorialDone", 0) == 1) return;

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return StepWASD();
        if (includeSonarSteps)
        {
            yield return StepGoToPhone();
            yield return StepSonar();
        }
        if (includeItemStep) yield return StepItem();
        if (includeInventoryStep) yield return StepInventory();

        // lista completa: deixa ver o último check, some o texto e mostra o cartão final
        yield return new WaitForSecondsRealtime(0.7f);
        yield return Fade(0f);
        yield return ShowCompletionCard();

        if (!ignoreSavedProgress) PlayerPrefs.SetInt("TutorialDone", 1);
    }

    // ---------- Passos ----------

    IEnumerator StepWASD()
    {
        var keys = new[] { Key.W, Key.A, Key.S, Key.D };
        var cascadeOrder = new[] { Key.A, Key.W, Key.S, Key.D }; // esquerda -> direita
        var pressed = new HashSet<Key>();

        BuildObjectives();
        BuildKeyboard(keys);
        keyboardRoot.gameObject.SetActive(true);
        RefreshWASD(keys, pressed);

        // texto, teclado e lista de objetivos aparecem juntos
        StartCoroutine(FadeGroup(objectivesGroup, 1f));
        yield return Fade(1f);

        while (pressed.Count < keys.Length)
        {
            foreach (var k in keys)
            {
                if (!pressed.Contains(k) && IsPressed(k))
                {
                    pressed.Add(k);
                    Play(keyPressedClip);
                }
            }

            RefreshWASD(keys, pressed);
            yield return null;
        }

        // sucesso: pulso sincronizado + brilho da esquerda pra direita
        Play(allKeysClip);
        yield return PlaySuccessEffect(keys, pressed);

        // objetivo 1 ganha o check enquanto as teclas saem em cascata
        StartCoroutine(CompleteObjective(ObjectiveId.Move));
        yield return ExitKeysCascade(cascadeOrder, keys, pressed);
    }

    IEnumerator StepGoToPhone()
    {
        yield return Say("Siga a seta até o celular");
        if (guide != null && phone != null) guide.SetTarget(phone);

        yield return new WaitUntil(() => sonarUnlocked);

        if (guide != null) guide.Clear();
        yield return ShowDone("Sonar desbloqueado!", 1.5f);
    }

    IEnumerator StepSonar()
    {
        yield return Say("Clique com o <b>botão esquerdo</b> do mouse para usar o sonar");
        yield return new WaitUntil(() => sonarUsed);

        StartCoroutine(CompleteObjective(ObjectiveId.Sonar));
        yield return ShowDone("Ele revela o que está ao redor", 1.5f);
    }

    IEnumerator StepItem()
    {
        if (tutorialItem != null)
        {
            tutorialItem.SetActive(true);
            if (guide != null) guide.SetTarget(tutorialItem.transform);
        }

        yield return Say($"Chegue perto do item e aperte <b>{interactKey}</b> para coletar");
        yield return new WaitUntil(() => itemCollected);

        if (guide != null) guide.Clear();
        StartCoroutine(CompleteObjective(ObjectiveId.Item));
        yield return ShowDone("Item coletado!", 1.2f);
    }

    IEnumerator StepInventory()
    {
        yield return Say($"Aperte <b>{inventoryKey}</b> para abrir o inventário");
        yield return new WaitUntil(() => inventoryOpened);

        StartCoroutine(CompleteObjective(ObjectiveId.Inventory));
    }

    // ---------- Teclado: estado das teclas ----------

    void RefreshWASD(Key[] keys, HashSet<Key> pressed)
    {
        instructionText.text =
            $"Mova-se    <color=#FFFFFFAA>{pressed.Count}/{keys.Length}</color>";

        foreach (var k in keys)
        {
            Image face = keyFaces[k];
            // verde depois de apertada; a tecla "afunda" enquanto está sendo segurada
            face.color = pressed.Contains(k) ? keyDoneColor : keyIdleColor;
            face.rectTransform.anchoredPosition =
                IsPressed(k) ? new Vector2(0f, -keyPressDepth) : Vector2.zero;
        }
    }

    // ---------- Teclado: efeito de sucesso ----------

    // Pulso de escala (todas juntas) + brilho verde que passa da esquerda pra direita
    IEnumerator PlaySuccessEffect(Key[] keys, HashSet<Key> pressed)
    {
        const float pulseDuration = 0.45f;   // duração do pulso de escala
        const float sweepDelay = 0.10f;      // atraso entre colunas do brilho
        const float glowDuration = 0.50f;    // duração do brilho em cada tecla
        const float maxScale = 1.08f;
        const float maxGlowAlpha = 0.85f;

        float total = glowDuration + sweepDelay * 2f; // 3 colunas: A | W,S | D
        float t = 0f;

        while (t < total)
        {
            t += Time.unscaledDeltaTime;

            float p = Mathf.Clamp01(t / pulseDuration);
            float bump = Mathf.SmoothStep(0f, 1f, Mathf.Sin(p * Mathf.PI)); // 0 -> 1 -> 0, suave
            float scale = 1f + (maxScale - 1f) * bump;

            foreach (var k in keys)
            {
                keyRoots[k].localScale = new Vector3(scale, scale, 1f);

                float local = (t - keyColumns[k] * sweepDelay) / glowDuration;
                float a = (local <= 0f || local >= 1f) ? 0f : Mathf.Sin(local * Mathf.PI);
                SetAlpha(keyGlows[k], a * maxGlowAlpha);
            }

            RefreshWASD(keys, pressed);
            yield return null;
        }

        foreach (var k in keys)
        {
            keyRoots[k].localScale = Vector3.one;
            SetAlpha(keyGlows[k], 0f);
        }
    }

    // As teclas saem uma depois da outra, deslizando pra esquerda, enquanto o texto some
    IEnumerator ExitKeysCascade(Key[] order, Key[] keys, HashSet<Key> pressed)
    {
        const float stagger = 0.06f;   // atraso entre uma tecla e a próxima
        const float duration = 0.35f;  // duração da saída de cada tecla
        const float slide = 36f;       // quanto desliza pra esquerda

        float total = duration + stagger * (order.Length - 1);
        float t = 0f;

        // durante a cascata o teclado não segue o fade do texto
        syncKeyboardWithPanel = false;
        if (keyboardGroup != null) keyboardGroup.alpha = 1f;
        float panelStart = panel.alpha;

        while (t < total)
        {
            t += Time.unscaledDeltaTime;

            for (int i = 0; i < order.Length; i++)
            {
                Key k = order[i];
                float p = Mathf.Clamp01((t - i * stagger) / duration);
                float e = Mathf.SmoothStep(0f, 1f, p);
                keyGroups[k].alpha = 1f - e;
                keyRoots[k].anchoredPosition = keyCenters[k] + Vector2.left * (slide * e);
            }

            float fade = fadeDuration > 0f ? Mathf.Clamp01(t / fadeDuration) : 1f;
            panel.alpha = Mathf.Lerp(panelStart, 0f, fade);

            RefreshWASD(keys, pressed);
            yield return null;
        }

        panel.alpha = 0f;
        keyboardRoot.gameObject.SetActive(false);
        syncKeyboardWithPanel = true;
    }

    // ---------- Teclado: construção ----------

    // Cria as teclas no canto superior esquerdo da tela
    void BuildKeyboard(Key[] keys)
    {
        if (keyboardRoot != null) return;

        float s = keyCapSize;
        float step = keyCapSize + keyCapGap;
        Vector2 topLeft = new Vector2(0f, 1f);

        keyboardRoot = NewRect("KeyCaps", CanvasTransform());
        Place(keyboardRoot,
              topLeft, topLeft,                                // canto superior esquerdo da tela
              new Vector2(keyboardMargin.x, -keyboardMargin.y),
              new Vector2(3f * s + 2f * keyCapGap, 2f * s + keyCapGap + keyPressDepth));

        keyboardGroup = keyboardRoot.gameObject.AddComponent<CanvasGroup>();
        keyboardGroup.interactable = false;
        keyboardGroup.blocksRaycasts = false;
        keyboardGroup.alpha = panel.alpha;

        // layout de teclado real: W em cima, A S D embaixo
        var positions = new Dictionary<Key, Vector2>
        {
            { Key.W, new Vector2(step, 0f) },
            { Key.A, new Vector2(0f, -step) },
            { Key.S, new Vector2(step, -step) },
            { Key.D, new Vector2(2f * step, -step) },
        };

        // brilhos primeiro (ficam atrás de todas as teclas)
        foreach (var k in keys)
        {
            Vector2 center = positions[k] + new Vector2(s * 0.5f, -s * 0.5f);
            keyCenters[k] = center;
            keyColumns[k] = Mathf.RoundToInt(positions[k].x / step);

            Color glowColor = keyGlowColor;
            glowColor.a = 0f;
            Image glow = NewImage("Glow_" + k, keyboardRoot, glowColor, 1f);
            glow.sprite = GlowSprite;
            glow.type = Image.Type.Simple;
            Place(glow.rectTransform, topLeft, new Vector2(0.5f, 0.5f),
                  center + new Vector2(0f, -keyPressDepth * 0.5f),
                  new Vector2(s * 2f, s * 2f));
            keyGlows[k] = glow;
        }

        foreach (var k in keys)
            BuildKeyCap(k);
    }

    void BuildKeyCap(Key key)
    {
        float s = keyCapSize;
        Vector2 topLeft = new Vector2(0f, 1f);

        // raiz com pivô no centro (o pulso de escala cresce a partir do meio da tecla)
        var root = NewRect("Key_" + key, keyboardRoot);
        Place(root, topLeft, new Vector2(0.5f, 0.5f), keyCenters[key], new Vector2(s, s));

        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        // lateral/base da tecla (aparece como uma borda escura embaixo)
        Image keyBase = NewImage("Base", root, keyBaseColor, 1f);
        Place(keyBase.rectTransform, topLeft, topLeft, new Vector2(0f, -keyPressDepth), new Vector2(s, s));

        // face da tecla (é ela que afunda e muda de cor)
        Image face = NewImage("Face", root, keyIdleColor, 1f);
        Place(face.rectTransform, topLeft, topLeft, Vector2.zero, new Vector2(s, s));

        // letra
        var label = NewLabel("Label", face.rectTransform, key.ToString(), s * 0.5f,
                             keyLabelColor, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(label.rectTransform);

        keyFaces[key] = face;
        keyRoots[key] = root;
        keyGroups[key] = group;
    }

    // ---------- Lista de objetivos ----------

    void BuildObjectives()
    {
        if (objectivesRoot != null) return;

        // monta a lista conforme os passos ativos
        var ids = new List<ObjectiveId> { ObjectiveId.Move };
        if (includeSonarSteps) ids.Add(ObjectiveId.Sonar);
        if (includeItemStep) ids.Add(ObjectiveId.Item);
        if (includeInventoryStep) ids.Add(ObjectiveId.Inventory);

        const float width = 300f, pad = 18f, headerH = 22f, headerGap = 10f;
        const float rowH = 32f, rowGap = 6f, boxSize = 24f;

        int n = ids.Count;
        float height = pad + headerH + headerGap + n * rowH + (n - 1) * rowGap + pad;
        Vector2 topLeft = new Vector2(0f, 1f);
        Vector2 topRight = new Vector2(1f, 1f);

        objectivesRoot = NewRect("Objectives", CanvasTransform());
        Place(objectivesRoot, topRight, topRight,
              new Vector2(-objectivesMargin.x, -objectivesMargin.y),
              new Vector2(width, height));

        objectivesGroup = objectivesRoot.gameObject.AddComponent<CanvasGroup>();
        objectivesGroup.interactable = false;
        objectivesGroup.blocksRaycasts = false;
        objectivesGroup.alpha = 0f;

        // fundo translúcido
        Image bg = NewImage("Background", objectivesRoot, new Color(0f, 0f, 0f, 0.5f), 2f);
        Stretch(bg.rectTransform);

        // título
        var header = NewLabel("Header", objectivesRoot, "OBJETIVOS", 15f,
                              new Color(1f, 1f, 1f, 0.6f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        header.characterSpacing = 6f;
        Place(header.rectTransform, topLeft, topLeft,
              new Vector2(pad, -pad), new Vector2(width - 2f * pad, headerH));

        // linhas
        for (int i = 0; i < n; i++)
        {
            float y = -(pad + headerH + headerGap + i * (rowH + rowGap));

            var rowRt = NewRect("Objective_" + i, objectivesRoot);
            Place(rowRt, topLeft, topLeft, new Vector2(pad, y), new Vector2(width - 2f * pad, rowH));

            Image box = NewImage("Box", rowRt, BoxPending, 3f);
            Place(box.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                  Vector2.zero, new Vector2(boxSize, boxSize));

            Image check = NewImage("Check", box.rectTransform, Color.white, 1f);
            check.sprite = CheckSprite;
            check.type = Image.Type.Simple;
            check.preserveAspect = true;
            Stretch(check.rectTransform, 3f);

            var label = NewLabel("Label", rowRt, LabelFor(ids[i]), 21f,
                                 LabelPending, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(boxSize + 12f, 0f);
            label.rectTransform.offsetMax = Vector2.zero;

            var row = new ObjectiveRow
            {
                id = ids[i],
                box = box,
                check = check,
                checkRt = check.rectTransform,
                label = label,
                state = i == 0 ? ObjState.Current : ObjState.Pending
            };
            ApplyObjectiveStyle(row);
            objectiveRows.Add(row);
        }
    }

    string LabelFor(ObjectiveId id)
    {
        switch (id)
        {
            case ObjectiveId.Move:   return labelMove;
            case ObjectiveId.Sonar:  return labelSonar;
            case ObjectiveId.Item:   return labelItem;
            default:                 return labelInventory;
        }
    }

    void ApplyObjectiveStyle(ObjectiveRow r)
    {
        switch (r.state)
        {
            case ObjState.Done:
                r.box.color = keyDoneColor;
                r.label.color = LabelDone;
                r.check.gameObject.SetActive(true);
                r.checkRt.localScale = Vector3.one;
                break;
            case ObjState.Current:
                r.box.color = BoxCurrent;
                r.label.color = LabelCurrent;
                r.check.gameObject.SetActive(false);
                break;
            default:
                r.box.color = BoxPending;
                r.label.color = LabelPending;
                r.check.gameObject.SetActive(false);
                break;
        }
    }

    // Marca o objetivo como feito: caixa fica verde, o check "pula" e o texto escurece
    IEnumerator CompleteObjective(ObjectiveId id)
    {
        int index = objectiveRows.FindIndex(r => r.id == id);
        if (index < 0) yield break; // objetivo não está na lista (passo desligado)

        var row = objectiveRows[index];
        if (row.state == ObjState.Done) yield break;
        row.state = ObjState.Done;

        Play(objectiveCompleteClip);

        // o próximo objetivo vira o atual
        if (index + 1 < objectiveRows.Count && objectiveRows[index + 1].state == ObjState.Pending)
        {
            objectiveRows[index + 1].state = ObjState.Current;
            ApplyObjectiveStyle(objectiveRows[index + 1]);
        }

        Color boxFrom = row.box.color;
        Color labelFrom = row.label.color;
        row.check.gameObject.SetActive(true);
        row.checkRt.localScale = Vector3.zero;

        const float duration = 0.35f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            float e = Mathf.SmoothStep(0f, 1f, p);

            row.box.color = Color.Lerp(boxFrom, keyDoneColor, e);
            row.label.color = Color.Lerp(labelFrom, LabelDone, e);

            // pop do check: 0 -> 1.2 -> 1
            float pop = p < 0.6f
                ? Mathf.Lerp(0f, 1.2f, Mathf.SmoothStep(0f, 1f, p / 0.6f))
                : Mathf.Lerp(1.2f, 1f, Mathf.SmoothStep(0f, 1f, (p - 0.6f) / 0.4f));
            row.checkRt.localScale = new Vector3(pop, pop, 1f);

            yield return null;
        }

        ApplyObjectiveStyle(row);
    }

    // ---------- Cartão de conclusão ----------

    // Cartão que aparece quando a lista de objetivos termina
    IEnumerator ShowCompletionCard()
    {
        BuildCompletionCard();
        completionRoot.gameObject.SetActive(true);
        completionGroup.alpha = 0f;
        Play(tutorialCompleteClip);

        const float intro = 0.45f, outro = 0.4f;
        const float slideIn = 28f, slideOut = 18f;
        float hold = Mathf.Max(0.5f, completionHoldSeconds);
        float total = intro + hold + outro;
        float t = 0f;
        bool listHidden = false;

        while (t < total)
        {
            t += Time.unscaledDeltaTime;

            // entrada (aparece e desce) e saída (some e sobe)
            float inP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / intro));
            float outP = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - intro - hold) / outro));
            completionGroup.alpha = inP * (1f - outP);
            completionRoot.anchoredPosition = completionRest +
                new Vector2(0f, slideIn * (1f - inP) + slideOut * outP);

            // selo com check: "pula" ao entrar
            float bp = Mathf.Clamp01((t - 0.15f) / 0.4f);
            float pop = bp < 0.6f
                ? Mathf.Lerp(0f, 1.15f, Mathf.SmoothStep(0f, 1f, bp / 0.6f))
                : Mathf.Lerp(1.15f, 1f, Mathf.SmoothStep(0f, 1f, (bp - 0.6f) / 0.4f));
            completionBadge.localScale = new Vector3(pop, pop, 1f);

            // anel que se expande e some
            float rp = Mathf.Clamp01((t - 0.2f) / 0.7f);
            completionRipple.localScale = Vector3.one * Mathf.Lerp(1f, 1.9f, rp);
            SetAlpha(completionRippleImg, t < 0.2f ? 0f : (1f - rp) * 0.45f);

            // linha de destaque cresce da esquerda pra direita
            float lp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.1f) / 0.6f));
            completionAccent.localScale = new Vector3(lp, 1f, 1f);

            // a lista de objetivos some junto com a saída do cartão
            if (!listHidden && t >= intro + hold)
            {
                listHidden = true;
                StartCoroutine(FadeGroup(objectivesGroup, 0f));
            }

            yield return null;
        }

        completionRoot.gameObject.SetActive(false);
        if (objectivesRoot != null) objectivesRoot.gameObject.SetActive(false);
    }

    void BuildCompletionCard()
    {
        if (completionRoot != null) return;

        const float width = 580f, height = 104f, pad = 22f, badgeSize = 56f;
        Vector2 topCenter = new Vector2(0.5f, 1f);
        Vector2 topLeft = new Vector2(0f, 1f);
        Vector2 midLeft = new Vector2(0f, 0.5f);
        Vector2 center = new Vector2(0.5f, 0.5f);

        completionRest = new Vector2(0f, -completionMargin);
        completionRoot = NewRect("TutorialComplete", CanvasTransform());
        Place(completionRoot, topCenter, topCenter, completionRest, new Vector2(width, height));

        completionGroup = completionRoot.gameObject.AddComponent<CanvasGroup>();
        completionGroup.interactable = false;
        completionGroup.blocksRaycasts = false;
        completionGroup.alpha = 0f;

        // borda fina + fundo escuro
        Image border = NewImage("Border", completionRoot, new Color(1f, 1f, 1f, 0.14f), 2f);
        Stretch(border.rectTransform);
        Image bg = NewImage("Background", completionRoot, new Color(0.055f, 0.058f, 0.065f, 0.92f), 2f);
        Stretch(bg.rectTransform, 1.5f);

        // anel que se expande atrás do selo
        Vector2 badgePos = new Vector2(pad + badgeSize * 0.5f, 0f);
        Color rippleColor = keyDoneColor;
        rippleColor.a = 0f;
        Image ripple = NewImage("Ripple", completionRoot, rippleColor, 1f);
        ripple.sprite = CircleSprite;
        ripple.type = Image.Type.Simple;
        Place(ripple.rectTransform, midLeft, center, badgePos, new Vector2(badgeSize, badgeSize));

        // selo verde com check
        Image badge = NewImage("Badge", completionRoot, keyDoneColor, 1f);
        badge.sprite = CircleSprite;
        badge.type = Image.Type.Simple;
        Place(badge.rectTransform, midLeft, center, badgePos, new Vector2(badgeSize, badgeSize));

        Image check = NewImage("Check", badge.rectTransform, Color.white, 1f);
        check.sprite = CheckSprite;
        check.type = Image.Type.Simple;
        check.preserveAspect = true;
        Stretch(check.rectTransform, 13f);

        // textos
        float textX = pad + badgeSize + 20f;
        float textW = width - textX - pad;

        var title = NewLabel("Title", completionRoot, completionTitle, 15f,
                             keyDoneColor, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        title.characterSpacing = 6f;
        Place(title.rectTransform, topLeft, topLeft, new Vector2(textX, -24f), new Vector2(textW, 22f));

        var subtitle = NewLabel("Subtitle", completionRoot, completionSubtitle, 24f,
                                new Color(1f, 1f, 1f, 0.92f), TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        Place(subtitle.rectTransform, topLeft, topLeft, new Vector2(textX, -50f), new Vector2(textW, 32f));

        // linha de destaque embaixo (cresce da esquerda pra direita)
        Image accent = NewImage("Accent", completionRoot, keyDoneColor, 8f);
        Place(accent.rectTransform, Vector2.zero, Vector2.zero,
              new Vector2(pad, 0f), new Vector2(width - 2f * pad, 3f));
        accent.rectTransform.localScale = new Vector3(0f, 1f, 1f);

        completionBadge = badge.rectTransform;
        completionRipple = ripple.rectTransform;
        completionRippleImg = ripple;
        completionAccent = accent.rectTransform;
    }

    // ---------- Helpers de UI ----------

    Transform CanvasTransform()
    {
        if (instructionText.canvas != null) return instructionText.canvas.rootCanvas.transform;
        return instructionText.rectTransform;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Image NewImage(string name, Transform parent, Color color, float ppuMultiplier)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = RoundedSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = ppuMultiplier; // maior = cantos menos arredondados
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI NewLabel(string name, Transform parent, string text, float size,
                                    Color color, TextAlignmentOptions align, FontStyles style)
    {
        var rt = NewRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.fontStyle = style;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static void SetAlpha(Image img, float alpha)
    {
        Color c = img.color;
        c.a = alpha;
        img.color = c;
    }

    // ---------- Sprites gerados por código (sem precisar de imagens no projeto) ----------

    static Sprite roundedSprite, circleSprite, glowSprite, checkSprite;

    static Sprite RoundedSprite
    {
        get
        {
            if (roundedSprite == null) roundedSprite = BuildRoundedSprite(64, 16);
            return roundedSprite;
        }
    }

    static Sprite CircleSprite
    {
        get
        {
            if (circleSprite == null) circleSprite = BuildRoundedSprite(64, 32); // raio máximo = círculo
            return circleSprite;
        }
    }

    static Sprite GlowSprite
    {
        get
        {
            if (glowSprite == null) glowSprite = BuildGlowSprite(128, 64, 16, 32f);
            return glowSprite;
        }
    }

    static Sprite CheckSprite
    {
        get
        {
            if (checkSprite == null) checkSprite = BuildCheckSprite(64);
            return checkSprite;
        }
    }

    static Texture2D NewTexture(int size)
    {
        return new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
    }

    // Quadrado com cantos arredondados (9-slice)
    static Sprite BuildRoundedSprite(int size, int radius)
    {
        var tex = NewTexture(size);
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
                             100f, 0, SpriteMeshType.FullRect,
                             new Vector4(radius, radius, radius, radius));
    }

    // Brilho suave ao redor de um quadrado arredondado
    static Sprite BuildGlowSprite(int size, int coreSize, int coreRadius, float falloff)
    {
        var tex = NewTexture(size);
        var pixels = new Color32[size * size];
        float half = size * 0.5f;
        float inner = coreSize * 0.5f - coreRadius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float qx = Mathf.Max(Mathf.Abs(x + 0.5f - half) - inner, 0f);
                float qy = Mathf.Max(Mathf.Abs(y + 0.5f - half) - inner, 0f);
                float dist = Mathf.Sqrt(qx * qx + qy * qy) - coreRadius; // distância até a borda do núcleo

                float a = dist <= 0f ? 1f : Mathf.Clamp01(1f - dist / falloff);
                a *= a; // queda mais suave
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // Símbolo de check (✓) desenhado por código
    static Sprite BuildCheckSprite(int size)
    {
        var tex = NewTexture(size);
        var pixels = new Color32[size * size];

        Vector2 a = new Vector2(size * 0.20f, size * 0.52f);
        Vector2 b = new Vector2(size * 0.42f, size * 0.27f);
        Vector2 c = new Vector2(size * 0.80f, size * 0.72f);
        float halfThickness = size * 0.085f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(DistToSegment(p, a, b), DistToSegment(p, b, c));
                float alpha = Mathf.Clamp01(halfThickness - d + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    // ---------- Mensagens e fade ----------

    // Troca a mensagem: some, esconde o teclado, muda o texto e aparece de novo
    IEnumerator Say(string msg)
    {
        if (panel.alpha > 0f) yield return Fade(0f);
        if (keyboardRoot != null) keyboardRoot.gameObject.SetActive(false);
        instructionText.text = msg;
        yield return Fade(1f);
    }

    IEnumerator ShowDone(string msg, float seconds)
    {
        yield return Say($"<color={GreenText}>{msg}</color>");
        yield return new WaitForSecondsRealtime(seconds);
    }

    IEnumerator Fade(float target)
    {
        return FadeGroup(panel, target);
    }

    IEnumerator FadeGroup(CanvasGroup group, float target)
    {
        if (group == null) yield break;

        if (fadeDuration <= 0f)
        {
            group.alpha = target;
            yield break;
        }

        float start = group.alpha;
        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(start, target, t / fadeDuration);
            yield return null;
        }
        group.alpha = target;
    }

    // ---------- Som ----------

    void Play(AudioClip clip)
    {
        if (clip != null) audioSource.PlayOneShot(clip, volume);
    }

    // ---------- Leitura de tecla (Input System novo ou antigo) ----------

    static bool IsPressed(Key key)
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current[key].isPressed;
#else
        return Input.GetKey((KeyCode)Enum.Parse(typeof(KeyCode), key.ToString()));
#endif
    }
}
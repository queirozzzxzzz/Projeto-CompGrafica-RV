using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Tutorial do jogo, 100% criado por código (não precisa de objeto, Canvas ou prefab).
//
//  - Canto superior ESQUERDO: "CONTROLES" — o mapeamento de teclas.
//    Cada tecla acende em verde assim que o jogador a usa.
//  - Canto superior DIREITO: "OBJETIVOS" — lista de ações do jogo.
//    Cada objetivo é marcado (check verde) quando o jogador o cumpre.
//  - Ao cumprir todos os objetivos obrigatórios, aparece "Parabéns! Tutorial Concluído"
//    e a interface some com fade.
//
// Visual minimalista: sem caixas nem molduras, só texto, linhas finas e um único verde,
// sobre um halo escuro bem suave (só para garantir a leitura).
//
// Como usar: coloque este arquivo em Assets/Scripts. Ele se cria sozinho
// na cena que tiver o Player (PlayerController).
public class KeyTutorial : MonoBehaviour
{
    // ---------- Ajustes rápidos (edite aqui) ----------
    private const float Margem = 44f;                // distância das bordas da tela
    private const float OpacidadeHalo = 0.38f;       // 0 = sem fundo escuro atrás do texto
    private const float EsperaAntesDoAviso = 0.9f;   // tempo vendo o último check antes do aviso
    private const float DuracaoAviso = 3.2f;         // tempo que o aviso fica na tela
    private const float AlcanceInteracao = 4f;       // alcance para detectar "mirando em algo interagível"
    private const float MovimentoMouseParaOlhar = 400f;

    // ---------- Paleta (neutros + um único verde) ----------
    private static readonly Color CorOk = new Color(0.30f, 0.85f, 0.50f, 1f);
    private static readonly Color CorTexto = new Color(0.94f, 0.96f, 0.98f, 1f);
    private static readonly Color CorTextoSuave = new Color(0.62f, 0.67f, 0.73f, 1f);
    private static readonly Color CorTitulo = new Color(0.62f, 0.67f, 0.73f, 0.75f);
    private static readonly Color CorLinhaTecla = new Color(1f, 1f, 1f, 0.28f);
    private static readonly Color CorLinhaFina = new Color(1f, 1f, 1f, 0.12f);
    private static readonly Color CorAnel = new Color(1f, 1f, 1f, 0.38f);

    // ---------- Estruturas ----------
    private class Tecla
    {
        public Image linha;
        public TextMeshProUGUI texto;
        public Func<bool> usada;
        public bool feito;
    }

    private class Objetivo
    {
        public string texto;
        public bool obrigatorio;
        public Func<bool> concluido;
        public bool feito;
        public float pop = -1f;
        public RectTransform marcaRt;
        public Image anel;
        public Image preenchimento;
        public Image marca;
        public TextMeshProUGUI rotulo;
    }

    private struct CapDef
    {
        public string texto;
        public float largura;
        public Func<bool> usada;
    }

    // ---------- Estado ----------
    private static bool jaConcluido; // depois de completar, não aparece de novo nesta execução

    private GameObject canvasGO;
    private CanvasGroup group;          // fade geral
    private CanvasGroup grupoPaineis;   // controles + objetivos
    private CanvasGroup grupoAviso;     // aviso final
    private RectTransform avisoRt;
    private Vector2 avisoPosicao;
    private bool finalizando;

    private readonly List<Tecla> teclas = new List<Tecla>();
    private readonly List<Tecla> wasd = new List<Tecla>();
    private readonly List<Objetivo> objetivos = new List<Objetivo>();
    private readonly List<UnityEngine.Object> criados = new List<UnityEngine.Object>();

    private Sprite sprHalo, sprCirculo, sprAnel, sprCheck;

    private TextMeshProUGUI contador;
    private RectTransform barraPreenchimento;
    private float progressoAtual;

    private SonarController sonar;
    private int pulsosIniciais;

    private float tempoInicio;
    private float lookAcumulado;
    private bool mirandoAgora;
    private bool mirandoAntes;

    // ---------- Criação automática ----------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        jaConcluido = false;
        CriarSeNecessario();
        SceneManager.sceneLoaded += (cena, modo) => CriarSeNecessario();
    }

    private static void CriarSeNecessario()
    {
        if (jaConcluido) return;
        if (FindFirstObjectByType<KeyTutorial>() != null) return;
        if (FindFirstObjectByType<PlayerController>() == null) return; // só na cena de gameplay

        new GameObject("KeyTutorial").AddComponent<KeyTutorial>();
    }

    // ---------- Ciclo de vida ----------
    private void Start()
    {
        tempoInicio = Time.unscaledTime;
        sonar = FindFirstObjectByType<SonarController>();
        if (sonar != null) pulsosIniciais = sonar.PulseUseCount;

        Construir();
    }

    private void OnDestroy()
    {
        if (canvasGO != null) Destroy(canvasGO);
        foreach (var o in criados)
            if (o != null) Destroy(o);
    }

    private void Update()
    {
        if (canvasGO == null || finalizando) return;
        float dt = Time.unscaledDeltaTime;

        // Fade-in inicial
        if (group.alpha < 1f) group.alpha = Mathf.MoveTowards(group.alpha, 1f, dt / 0.6f);

        // Dados de entrada do frame
        Mouse mouse = Mouse.current;
        // Ignora o primeiro segundo (a trava do cursor gera um salto falso) e limita saltos bruscos
        if (mouse != null && Time.unscaledTime - tempoInicio > 1f)
            lookAcumulado += Mathf.Min(mouse.delta.ReadValue().magnitude, 100f);
        mirandoAgora = MirandoInteragivel();

        // Teclas do painel de controles
        foreach (Tecla t in teclas)
        {
            if (!t.feito && t.usada()) t.feito = true;

            t.texto.color = Color.Lerp(t.texto.color, t.feito ? CorOk : CorTexto, 14f * dt);
            t.linha.color = Color.Lerp(t.linha.color, t.feito ? CorOk : CorLinhaTecla, 14f * dt);
        }

        // Objetivos
        int feitos = 0, total = 0;
        bool todosObrigatorios = true;

        foreach (Objetivo o in objetivos)
        {
            if (!o.feito && o.concluido())
            {
                o.feito = true;
                o.pop = 0f;
                o.rotulo.fontStyle = FontStyles.Strikethrough;
            }

            if (o.obrigatorio)
            {
                total++;
                if (o.feito) feitos++;
                else todosObrigatorios = false;
            }

            AnimarObjetivo(o, dt);
        }

        // Contador e barra de progresso
        contador.text = feitos + " / " + total;
        float alvo = total > 0 ? (float)feitos / total : 1f;
        progressoAtual = Mathf.MoveTowards(progressoAtual, alvo, dt * 1.5f);
        barraPreenchimento.anchorMax = new Vector2(progressoAtual, 1f);
        barraPreenchimento.offsetMin = Vector2.zero;
        barraPreenchimento.offsetMax = Vector2.zero;

        mirandoAntes = mirandoAgora;

        if (todosObrigatorios && total > 0)
            StartCoroutine(Finalizar());
    }

    private void AnimarObjetivo(Objetivo o, float dt)
    {
        float alvoAlpha = o.feito ? 1f : 0f;

        Color f = o.preenchimento.color;
        f.a = Mathf.MoveTowards(f.a, alvoAlpha, 6f * dt);
        o.preenchimento.color = f;

        Color m = o.marca.color;
        m.a = Mathf.MoveTowards(m.a, alvoAlpha, 6f * dt);
        o.marca.color = m;

        o.anel.color = Color.Lerp(o.anel.color, o.feito ? CorOk : CorAnel, 10f * dt);
        o.rotulo.color = Color.Lerp(o.rotulo.color, o.feito ? CorTextoSuave : CorTexto, 10f * dt);

        // "pop" rápido no círculo quando o objetivo é concluído
        if (o.pop >= 0f)
        {
            o.pop += dt;
            float k = Mathf.Clamp01(o.pop / 0.3f);
            o.marcaRt.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            if (k >= 1f)
            {
                o.pop = -1f;
                o.marcaRt.localScale = Vector3.one;
            }
        }
    }

    private IEnumerator Finalizar()
    {
        finalizando = true;
        contador.color = CorOk;

        // Um instante para ver o último check
        yield return new WaitForSecondsRealtime(EsperaAntesDoAviso);

        // Painéis saem
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            grupoPaineis.alpha = 1f - t / 0.5f;
            yield return null;
        }
        grupoPaineis.alpha = 0f;

        // Aviso "Parabéns! Tutorial Concluído" entra (fade + sobe suavemente)
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.5f);
            float suave = 1f - (1f - k) * (1f - k);
            grupoAviso.alpha = k;
            avisoRt.anchoredPosition = avisoPosicao + new Vector2(0f, -14f * (1f - suave));
            yield return null;
        }
        grupoAviso.alpha = 1f;
        avisoRt.anchoredPosition = avisoPosicao;

        yield return new WaitForSecondsRealtime(DuracaoAviso);

        // Aviso sai
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / 0.6f;
            yield return null;
        }

        jaConcluido = true;
        Destroy(gameObject); // OnDestroy remove o Canvas
    }

    // ---------- Detecção das ações ----------
    private static bool Pressionada(Key k)
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb[k].isPressed;
    }

    private static bool Apertou(Key k)
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb[k].wasPressedThisFrame;
    }

    private static bool CliqueEsquerdoPressionado()
    {
        Mouse m = Mouse.current;
        return m != null && m.leftButton.isPressed;
    }

    private static float ScrollAtual()
    {
        Mouse m = Mouse.current;
        return m != null ? m.scroll.ReadValue().y : 0f;
    }

    private static bool TodasFeitas(List<Tecla> lista)
    {
        foreach (Tecla t in lista)
            if (!t.feito) return false;
        return true;
    }

    private bool SonarUsado()
    {
        if (sonar != null) return sonar.PulseUseCount > pulsosIniciais;

        Mouse m = Mouse.current;
        return m != null && m.leftButton.wasPressedThisFrame;
    }

    private bool InteragiuComObjeto()
    {
        // Considera o frame atual e o anterior: se o objeto some ao ser pego
        // (SetActive(false)), o raycast deste frame já não o encontra.
        return Apertou(Key.E) && (mirandoAgora || mirandoAntes);
    }

    private bool TrocouDeItem()
    {
        return Mathf.Abs(ScrollAtual()) > 0.01f
            && Inventory.Instance != null
            && Inventory.Instance.Items.Count >= 2;
    }

    // Mesma ideia do InteractionController: raio saindo do centro da câmera.
    private bool MirandoInteragivel()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, AlcanceInteracao, ~0, QueryTriggerInteraction.Ignore);

        float melhor = float.MaxValue;
        IInteractable alvo = null;

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<PlayerController>() != null) continue; // ignora o próprio player
            if (hit.distance < melhor)
            {
                melhor = hit.distance;
                alvo = hit.collider.GetComponentInParent<IInteractable>();
            }
        }

        return alvo != null;
    }

    // ---------- Construção da interface ----------
    private void Construir()
    {
        sprHalo = CriarHalo(40);
        sprCirculo = CriarCirculo(0f);
        sprAnel = CriarCirculo(5f);
        sprCheck = CriarCheck();

        canvasGO = new GameObject("KeyTutorialCanvas", typeof(RectTransform));

        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        group = canvasGO.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.alpha = 0f;

        RectTransform raiz = canvasGO.GetComponent<RectTransform>();

        RectTransform paineis = NovoTela("Paineis", raiz);
        grupoPaineis = paineis.gameObject.AddComponent<CanvasGroup>();
        ConstruirControles(paineis);
        ConstruirObjetivos(paineis);

        RectTransform aviso = NovoTela("Aviso", raiz);
        grupoAviso = aviso.gameObject.AddComponent<CanvasGroup>();
        grupoAviso.alpha = 0f;
        ConstruirAviso(aviso);
    }

    private void ConstruirControles(RectTransform raiz)
    {
        const float largura = 280f;
        const float alturaLinha = 38f;
        const float xRotulo = 152f;

        var linhas = new List<KeyValuePair<string, CapDef[]>>
        {
            new KeyValuePair<string, CapDef[]>("Mover", new[]
            {
                Cap("W", 26f, () => Pressionada(Key.W)),
                Cap("A", 26f, () => Pressionada(Key.A)),
                Cap("S", 26f, () => Pressionada(Key.S)),
                Cap("D", 26f, () => Pressionada(Key.D)),
            }),
            new KeyValuePair<string, CapDef[]>("Olhar", new[]
            {
                Cap("MOUSE", 62f, () => lookAcumulado > 30f),
            }),
            new KeyValuePair<string, CapDef[]>("Interagir", new[]
            {
                Cap("E", 26f, () => Pressionada(Key.E)),
            }),
            new KeyValuePair<string, CapDef[]>("Inventário", new[]
            {
                Cap("TAB", 44f, () => Pressionada(Key.Tab)),
            }),
            new KeyValuePair<string, CapDef[]>("Sonar", new[]
            {
                Cap("CLIQUE", 62f, CliqueEsquerdoPressionado),
            }),
            new KeyValuePair<string, CapDef[]>("Trocar item", new[]
            {
                Cap("SCROLL", 62f, () => Mathf.Abs(ScrollAtual()) > 0.01f),
            }),
        };

        float altura = 34f + linhas.Count * alturaLinha + 6f;
        RectTransform painel = CriarPainel(raiz, new Vector2(0f, 1f), new Vector2(Margem, -Margem), new Vector2(largura, altura));

        RectTransform titulo = Novo("Titulo", painel, Vector2.zero, new Vector2(largura, 20f));
        TextMeshProUGUI tt = NovoTexto(titulo, "CONTROLES", 12f, CorTitulo, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
        tt.characterSpacing = 8f;

        float y = 34f;
        int indice = 0;
        foreach (var linha in linhas)
        {
            float x = 0f;
            foreach (CapDef cap in linha.Value)
            {
                Tecla t = CriarTecla(painel, cap, new Vector2(x, y + 4f));
                teclas.Add(t);
                if (indice == 0) wasd.Add(t);
                x += cap.largura + 8f;
            }

            RectTransform rt = Novo("Rotulo", painel, new Vector2(xRotulo, y + 4f), new Vector2(largura - xRotulo, 26f));
            NovoTexto(rt, linha.Key, 19f, CorTextoSuave, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);

            y += alturaLinha;
            indice++;
        }
    }

    private void ConstruirObjetivos(RectTransform raiz)
    {
        const float largura = 340f;
        const float alturaLinha = 34f;

        AdicionarObjetivo("Mover-se com W A S D", true, () => TodasFeitas(wasd));
        AdicionarObjetivo("Olhar ao redor com o mouse", true, () => lookAcumulado > MovimentoMouseParaOlhar);
        AdicionarObjetivo("Interagir com um objeto (E)", true, InteragiuComObjeto);
        AdicionarObjetivo("Abrir o inventário (Tab)", true, () => Apertou(Key.Tab));
        AdicionarObjetivo("Usar o sonar (botão esquerdo)", true, SonarUsado);
        AdicionarObjetivo("Trocar de item (scroll)", false, TrocouDeItem);

        float altura = 44f + objetivos.Count * alturaLinha + 6f;
        RectTransform painel = CriarPainel(raiz, new Vector2(1f, 1f), new Vector2(-Margem, -Margem), new Vector2(largura, altura));

        // Cabeçalho: contador à esquerda, título à direita
        RectTransform ctr = Novo("Contador", painel, Vector2.zero, new Vector2(100f, 20f));
        contador = NovoTexto(ctr, "0 / 0", 13f, CorTextoSuave, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

        RectTransform titulo = Novo("Titulo", painel, new Vector2(largura - 220f, 0f), new Vector2(220f, 20f));
        TextMeshProUGUI tt = NovoTexto(titulo, "OBJETIVOS", 12f, CorTitulo, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
        tt.characterSpacing = 8f;

        // Barra de progresso (linha fina)
        RectTransform fundoBarra = Novo("Barra", painel, new Vector2(0f, 26f), new Vector2(largura, 2f));
        Imagem(fundoBarra, null, CorLinhaFina);

        barraPreenchimento = new GameObject("Preenchimento", typeof(RectTransform)).GetComponent<RectTransform>();
        barraPreenchimento.SetParent(fundoBarra, false);
        barraPreenchimento.anchorMin = Vector2.zero;
        barraPreenchimento.anchorMax = new Vector2(0f, 1f);
        barraPreenchimento.offsetMin = Vector2.zero;
        barraPreenchimento.offsetMax = Vector2.zero;
        Imagem(barraPreenchimento, null, CorOk);

        // Linhas dos objetivos: texto à direita, com o marcador na ponta
        float y = 44f;
        foreach (Objetivo o in objetivos)
        {
            // Círculo (pivô no centro para o efeito "pop")
            RectTransform caixa = Novo("Marcador", painel, new Vector2(largura - 18f, y + 8f), new Vector2(18f, 18f));
            caixa.pivot = new Vector2(0.5f, 0.5f);
            caixa.anchoredPosition = new Vector2(largura - 18f + 9f, -(y + 8f + 9f));
            o.marcaRt = caixa;

            RectTransform anel = Novo("Anel", caixa, Vector2.zero, new Vector2(18f, 18f));
            o.anel = Imagem(anel, sprAnel, CorAnel);

            RectTransform fill = Novo("Preenchimento", caixa, Vector2.zero, new Vector2(18f, 18f));
            o.preenchimento = Imagem(fill, sprCirculo, new Color(CorOk.r, CorOk.g, CorOk.b, 0f));

            RectTransform tick = Novo("Check", caixa, new Vector2(3f, 3f), new Vector2(12f, 12f));
            o.marca = Imagem(tick, sprCheck, new Color(1f, 1f, 1f, 0f));

            RectTransform rt = Novo("Texto", painel, new Vector2(0f, y + 3f), new Vector2(largura - 18f - 14f, 28f));
            o.rotulo = NovoTexto(rt, o.texto, 18f, CorTexto, FontStyles.Normal, TextAlignmentOptions.MidlineRight);

            y += alturaLinha;
        }
    }

    private void ConstruirAviso(RectTransform raiz)
    {
        const float largura = 420f;
        const float altura = 130f;
        const float margemHalo = 44f;

        var go = new GameObject("Aviso", typeof(RectTransform));
        avisoRt = go.GetComponent<RectTransform>();
        avisoRt.SetParent(raiz, false);
        avisoRt.anchorMin = avisoRt.anchorMax = new Vector2(0.5f, 1f);
        avisoRt.pivot = new Vector2(0.5f, 1f);
        avisoPosicao = new Vector2(0f, -84f);
        avisoRt.anchoredPosition = avisoPosicao;
        avisoRt.sizeDelta = new Vector2(largura, altura);

        // Halo escuro suave atrás (fica por baixo de tudo)
        RectTransform halo = Novo("Halo", avisoRt, new Vector2(-margemHalo, -margemHalo), new Vector2(largura + margemHalo * 2f, altura + margemHalo * 2f));
        Imagem(halo, sprHalo, new Color(0f, 0f, 0f, OpacidadeHalo));

        // Ícone: círculo verde com check
        RectTransform icone = Novo("Icone", avisoRt, new Vector2((largura - 46f) * 0.5f, 0f), new Vector2(46f, 46f));
        Imagem(icone, sprCirculo, CorOk);
        RectTransform tick = Novo("Check", icone, new Vector2(9f, 9f), new Vector2(28f, 28f));
        Imagem(tick, sprCheck, Color.white);

        RectTransform titulo = Novo("Titulo", avisoRt, new Vector2(0f, 54f), new Vector2(largura, 40f));
        NovoTexto(titulo, "Parabéns!", 30f, CorTexto, FontStyles.Bold, TextAlignmentOptions.Center);

        RectTransform sub = Novo("Subtitulo", avisoRt, new Vector2(0f, 98f), new Vector2(largura, 26f));
        TextMeshProUGUI st = NovoTexto(sub, "Tutorial Concluído", 16f, CorOk, FontStyles.Normal, TextAlignmentOptions.Center);
        st.characterSpacing = 3f;
    }

    private void AdicionarObjetivo(string texto, bool obrigatorio, Func<bool> concluido)
    {
        string exibido = obrigatorio ? texto : texto + "  <size=75%><color=#7C838C>opcional</color></size>";
        objetivos.Add(new Objetivo { texto = exibido, obrigatorio = obrigatorio, concluido = concluido });
    }

    private static CapDef Cap(string texto, float largura, Func<bool> usada)
    {
        return new CapDef { texto = texto, largura = largura, usada = usada };
    }

    private Tecla CriarTecla(RectTransform pai, CapDef def, Vector2 posicao)
    {
        // Tecla minimalista: só a letra e uma linha fina embaixo (ficam verdes ao usar)
        RectTransform rt = Novo("Tecla_" + def.texto, pai, posicao, new Vector2(def.largura, 26f));
        bool curta = def.texto.Length <= 1;
        TextMeshProUGUI txt = NovoTexto(rt, def.texto, curta ? 19f : 12f, CorTexto, FontStyles.Bold, TextAlignmentOptions.Center);
        if (!curta) txt.characterSpacing = 3f;

        RectTransform lr = Novo("Linha", pai, new Vector2(posicao.x, posicao.y + 28f), new Vector2(def.largura, 2f));
        Image linha = Imagem(lr, null, CorLinhaTecla);

        return new Tecla { linha = linha, texto = txt, usada = def.usada };
    }

    private RectTransform CriarPainel(RectTransform pai, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        const float margemHalo = 36f;

        var go = new GameObject("Painel", typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = rt.anchorMax = ancora;
        rt.pivot = ancora;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;

        // Halo escuro suave atrás do conteúdo (sem bordas visíveis)
        RectTransform halo = Novo("Halo", rt, new Vector2(-margemHalo, -margemHalo), tamanho + new Vector2(margemHalo * 2f, margemHalo * 2f));
        Imagem(halo, sprHalo, new Color(0f, 0f, 0f, OpacidadeHalo));
        return rt;
    }

    // ---------- Helpers de UI ----------
    // Retângulo que ocupa a tela inteira (container de grupos).
    private static RectTransform NovoTela(string nome, Transform pai)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    // Cria um RectTransform ancorado no canto superior esquerdo do pai.
    // 'posicao' é a distância (x para a direita, y para baixo) a partir desse canto.
    private static RectTransform Novo(string nome, Transform pai, Vector2 posicao, Vector2 tamanho)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(pai, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(posicao.x, -posicao.y);
        rt.sizeDelta = tamanho;
        return rt;
    }

    private static Image Imagem(RectTransform rt, Sprite sprite, Color cor)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        img.color = cor;
        img.raycastTarget = false;
        return img;
    }

    private static TextMeshProUGUI NovoTexto(RectTransform rt, string conteudo, float tamanho, Color cor, FontStyles estilo, TextAlignmentOptions alinhamento)
    {
        // O texto vai num filho que preenche o RectTransform, para não conflitar com a Image do pai
        var go = new GameObject("Texto", typeof(RectTransform));
        var filho = go.GetComponent<RectTransform>();
        filho.SetParent(rt, false);
        filho.anchorMin = Vector2.zero;
        filho.anchorMax = Vector2.one;
        filho.offsetMin = Vector2.zero;
        filho.offsetMax = Vector2.zero;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = conteudo;
        tmp.fontSize = tamanho;
        tmp.fontStyle = estilo;
        tmp.alignment = alinhamento;
        tmp.color = cor;
        tmp.raycastTarget = false;
        return tmp;
    }

    // ---------- Sprites gerados por código ----------
    // Retângulo com borda totalmente esfumada (9-slice): sombra suave, sem contorno visível.
    private Sprite CriarHalo(int raio)
    {
        int tam = raio * 2 + 2;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        var pixels = new Color32[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, raio, tam - raio);
                float cy = Mathf.Clamp(py, raio, tam - raio);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));

                float t = Mathf.Clamp01(d / raio);
                float a = 1f - t * t * (3f - 2f * t); // smoothstep invertido

                pixels[y * tam + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(raio, raio, raio, raio));

        criados.Add(tex);
        criados.Add(sprite);
        return sprite;
    }

    // Círculo (espessura <= 0) ou anel (espessura > 0, em px da textura de 64).
    private Sprite CriarCirculo(float espessura)
    {
        const int tam = 64;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        float raio = tam * 0.5f - 0.5f;
        var centro = new Vector2(tam * 0.5f, tam * 0.5f);

        var pixels = new Color32[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro);
                float a = Mathf.Clamp01(raio - d + 0.5f);
                if (espessura > 0f)
                    a -= Mathf.Clamp01(raio - espessura - d + 0.5f);

                pixels[y * tam + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);

        criados.Add(tex);
        criados.Add(sprite);
        return sprite;
    }

    // Símbolo de "check" desenhado por código.
    private Sprite CriarCheck()
    {
        const int tam = 64;
        var tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        Vector2 a = new Vector2(14f, 33f);
        Vector2 b = new Vector2(27f, 19f);
        Vector2 c = new Vector2(51f, 46f);
        const float espessura = 6.5f;

        var pixels = new Color32[tam * tam];
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(DistanciaSegmento(p, a, b), DistanciaSegmento(p, b, c));
                float alfa = Mathf.Clamp01(espessura - d + 0.5f);
                pixels[y * tam + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alfa * 255f));
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f);

        criados.Add(tex);
        criados.Add(sprite);
        return sprite;
    }

    private static float DistanciaSegmento(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }
}
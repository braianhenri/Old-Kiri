using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Ajudas para montar interface por codigo (nao precisa montar nada na cena).
// Usado pela batalha do rato, pelo papel da lista e pelo NPC do band-aid.
public static class UIRapida
{
    private static TMP_FontAsset fonteCache;

    public static Canvas CriarCanvas(string nome, int ordem)
    {
        GameObject go = new GameObject(nome, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas cv = go.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = ordem;

        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        return cv;
    }

    public static void Esticar(RectTransform r, Vector2 anchorMin, Vector2 anchorMax)
    {
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }

    public static RectTransform Painel(Transform pai, string nome, Color cor, Vector2 anchorMin, Vector2 anchorMax, bool bloqueiaMouse = false)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(pai, false);
        Image img = go.GetComponent<Image>();
        img.color = cor;
        img.raycastTarget = bloqueiaMouse;
        RectTransform rt = go.GetComponent<RectTransform>();
        Esticar(rt, anchorMin, anchorMax);
        return rt;
    }

    // Caixa com borda lilas (mesmo clima das caixas de dialogo). Devolve a area interna.
    public static RectTransform Caixa(Transform pai, string nome, Vector2 anchorMin, Vector2 anchorMax)
    {
        RectTransform borda = Painel(pai, nome + "_Borda", new Color(0.62f, 0.45f, 0.9f, 1f), anchorMin, anchorMax);
        RectTransform miolo = Painel(borda, nome, new Color(0.08f, 0.06f, 0.13f, 0.97f), Vector2.zero, Vector2.one);
        miolo.offsetMin = new Vector2(5f, 5f);
        miolo.offsetMax = new Vector2(-5f, -5f);
        return miolo;
    }

    public static TextMeshProUGUI Texto(Transform pai, string nome, string conteudo, float tamanho, TextAlignmentOptions alinhamento, Color cor, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset f = AcharFonte();
        if (f != null) t.font = f;
        t.text = conteudo;
        t.fontSize = tamanho;
        t.alignment = alinhamento;
        t.color = cor;
        t.raycastTarget = false;
        Esticar(t.rectTransform, anchorMin, anchorMax);
        return t;
    }

    // Procura uma fonte personalizada ja usada pelo jogo (para a interface nova combinar com o resto).
    public static TMP_FontAsset AcharFonte()
    {
        if (fonteCache != null) return fonteCache;

        TMP_Text[] todos = Resources.FindObjectsOfTypeAll<TMP_Text>();
        TMP_FontAsset padrao = TMP_Settings.defaultFontAsset;
        for (int i = 0; i < todos.Length; i++)
        {
            TMP_Text t = todos[i];
            if (t == null || t.font == null || !t.gameObject.scene.IsValid()) continue;
            if (t.font != padrao)
            {
                fonteCache = t.font;
                break;
            }
        }
        return fonteCache;
    }

    // ===== Caixa de fala padrao =====
    // Layout unico de todos os dialogos (o mesmo da conversa da Alana): caixa roxa embaixo com rosto,
    // nome amarelo e texto, e caixa de opcoes em cima. Montada por codigo uma vez por cena e reaproveitada.
    public class CaixaDeFala
    {
        public Canvas canvas;
        public GameObject caixa;   // borda + miolo (e o que os dialogos ligam e desligam)
        public TMP_Text nome;
        public TMP_Text fala;
        public Image rosto;
    }

    private static CaixaDeFala caixaPadrao;

    public static CaixaDeFala CaixaPadrao()
    {
        if (caixaPadrao != null && caixaPadrao.caixa != null) return caixaPadrao;

        Canvas canvas = CriarCanvas("Dialogo (caixa padrao)", 4000);
        RectTransform miolo = Caixa(canvas.transform, "CaixaFala", new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.30f));

        GameObject goRosto = new GameObject("Rosto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        goRosto.transform.SetParent(miolo, false);
        Image rosto = goRosto.GetComponent<Image>();
        rosto.preserveAspect = true;
        rosto.raycastTarget = false;
        rosto.enabled = false;
        Esticar(rosto.rectTransform, new Vector2(0.015f, 0.06f), new Vector2(0.165f, 0.94f));

        TextMeshProUGUI nome = Texto(miolo, "Nome", "", 46f, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.9f, 0.45f, 1f), new Vector2(0.19f, 0.78f), new Vector2(0.6f, 0.98f));
        nome.fontStyle = FontStyles.Bold;

        TextMeshProUGUI fala = Texto(miolo, "Fala", "", 42f, TextAlignmentOptions.TopLeft, Color.white, new Vector2(0.19f, 0.12f), new Vector2(0.98f, 0.78f));
        fala.textWrappingMode = TextWrappingModes.Normal;

        caixaPadrao = new CaixaDeFala { canvas = canvas, caixa = miolo.parent.gameObject, nome = nome, fala = fala, rosto = rosto };
        caixaPadrao.caixa.SetActive(false);
        return caixaPadrao;
    }

    // Troca o nome mostrado na caixa de fala padrao (use "" para esconder o nome)
    public static void DefinirNome(string nome)
    {
        CaixaDeFala c = CaixaPadrao();
        if (c.nome != null) c.nome.text = nome ?? "";
    }

    // Caixa das opcoes (em cima, a direita da caixa de fala). Devolve a caixa inteira (destrua depois de escolher)
    // e a area interna, onde entra o MenuRapido. A largura cresce para caber a opcao mais longa.
    public static GameObject CaixaOpcoes(string[] textos, out RectTransform area)
    {
        CaixaDeFala c = CaixaPadrao();
        int n = Mathf.Max(1, textos.Length);
        int maior = 0;
        for (int i = 0; i < textos.Length; i++)
            if (textos[i] != null && textos[i].Length > maior) maior = textos[i].Length;

        float largura = Mathf.Clamp(maior * 0.0105f + 0.07f, 0.40f, 0.80f);
        float altura = 0.075f * n + 0.03f;
        RectTransform miolo = Caixa(c.canvas.transform, "CaixaOpcoes", new Vector2(0.90f - largura, 0.31f), new Vector2(0.90f, 0.31f + altura));
        area = Painel(miolo, "AreaOpcoes", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(10f, 10f);
        area.offsetMax = new Vector2(-10f, -10f);
        return miolo.parent.gameObject;
    }
}

// Lista de opcoes por teclado (setas + Enter/Espaco; Esc/Backspace volta) e por mouse.
// Funciona com Time.timeScale = 0. Use: yield return StartCoroutine(menu.Escolher(...)); depois leia menu.Escolha (-1 = voltou).
public class MenuRapido : MonoBehaviour
{
    public int Escolha { get; private set; }

    private RectTransform area;
    private int maxLinhas = 5;
    private float tamanhoFonte = 40f;
    private string[] rotulos = new string[0];
    private readonly List<TMP_Text> linhas = new List<TMP_Text>();
    private int selecionado;
    private int inicio;
    private bool ativo;
    private bool cancelavel;
    private bool pronto;

    public static MenuRapido Criar(RectTransform area, int maxLinhas, float tamanhoFonte)
    {
        MenuRapido m = area.gameObject.AddComponent<MenuRapido>();
        m.area = area;
        m.maxLinhas = Mathf.Max(1, maxLinhas);
        m.tamanhoFonte = tamanhoFonte;
        return m;
    }

    public IEnumerator Escolher(string[] opcoes, bool podeVoltar)
    {
        rotulos = opcoes;
        cancelavel = podeVoltar;
        selecionado = 0;
        inicio = 0;
        pronto = false;
        Escolha = -1;
        Desenhar();

        yield return null; // ignora a tecla que acabou de ser apertada
        ativo = true;
        while (!pronto) yield return null;
        ativo = false;
        Limpar();
    }

    private void Update()
    {
        if (!ativo || rotulos.Length == 0) return;

        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) Mover(-1);
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Mover(1);

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            Confirmar(selecionado);
        else if (cancelavel && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)))
        {
            Escolha = -1;
            GerenciadorSons.Tocar(Som.MenuVoltar);
            pronto = true;
        }
    }

    private void Mover(int delta)
    {
        int n = rotulos.Length;
        GerenciadorSons.Tocar(Som.MenuNavegar);
        selecionado = (selecionado + delta + n) % n;
        if (selecionado < inicio) inicio = selecionado;
        if (selecionado >= inicio + maxLinhas) inicio = selecionado - maxLinhas + 1;
        Desenhar();
    }

    private void Confirmar(int indice)
    {
        Escolha = indice;
        GerenciadorSons.Tocar(Som.MenuConfirmar);
        pronto = true;
    }

    private void Limpar()
    {
        for (int i = area.childCount - 1; i >= 0; i--) Destroy(area.GetChild(i).gameObject);
        linhas.Clear();
    }

    private void Desenhar()
    {
        Limpar();
        int total = Mathf.Min(rotulos.Length, maxLinhas);
        float altura = 1f / maxLinhas;

        for (int i = 0; i < total; i++)
        {
            int indice = inicio + i;

            GameObject linha = new GameObject("Opcao_" + indice, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(EventTrigger));
            linha.transform.SetParent(area, false);
            Image img = linha.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            RectTransform rt = linha.GetComponent<RectTransform>();
            UIRapida.Esticar(rt, new Vector2(0f, 1f - (i + 1) * altura), new Vector2(1f, 1f - i * altura));

            TextMeshProUGUI texto = UIRapida.Texto(linha.transform, "Texto", "", tamanhoFonte, TextAlignmentOptions.MidlineLeft, Color.white, Vector2.zero, Vector2.one);
            texto.rectTransform.offsetMin = new Vector2(18f, 0f);
            texto.rectTransform.offsetMax = new Vector2(-10f, 0f);
            texto.enableAutoSizing = true;
            texto.fontSizeMax = tamanhoFonte;
            texto.fontSizeMin = 14f;
            texto.textWrappingMode = TextWrappingModes.NoWrap;
            linhas.Add(texto);

            EventTrigger et = linha.GetComponent<EventTrigger>();
            int copia = indice;

            EventTrigger.Entry entra = new EventTrigger.Entry();
            entra.eventID = EventTriggerType.PointerEnter;
            entra.callback.AddListener(d => { if (selecionado != copia) GerenciadorSons.Tocar(Som.MenuNavegar); selecionado = copia; AtualizarCores(); });
            et.triggers.Add(entra);

            EventTrigger.Entry clique = new EventTrigger.Entry();
            clique.eventID = EventTriggerType.PointerClick;
            clique.callback.AddListener(d => { selecionado = copia; if (ativo) Confirmar(copia); });
            et.triggers.Add(clique);
        }

        AtualizarCores();
    }

    private void AtualizarCores()
    {
        for (int i = 0; i < linhas.Count; i++)
        {
            int indice = inicio + i;
            bool sel = indice == selecionado;
            linhas[i].text = (sel ? "> " : "   ") + rotulos[indice];
            linhas[i].color = sel ? new Color(1f, 0.9f, 0.45f, 1f) : Color.white;
        }
    }
}

using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Papel jogado no chao com a lista do que falta para quem mora ali ("Agua ou pao").
/// Perto dele aparece o icone "E". Ao apertar E, o papel abre no meio da tela com o texto.
/// Aperte E, Enter, Espaco ou clique para fechar. A interface de leitura e criada por codigo.
/// </summary>
public class PapelLista : MonoBehaviour
{
    /// <summary>true depois que o Xomi leu o papel (a moradora do band-aid reage a isso).</summary>
    public static bool JaLido { get; private set; }

    /// <summary>true enquanto o papel esta aberto (a conversa da Alana nao pode comecar junto).</summary>
    public static bool Lendo { get; private set; }

    /// <summary>Distancia do Xomi ate o papel quando ele pode ser lido agora; senao infinito. Usado para decidir quem responde ao E.</summary>
    public static float DistanciaXomi = float.MaxValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Resetar() { JaLido = false; Lendo = false; DistanciaXomi = float.MaxValue; }

    [Header("Interacao")]
    public float distanciaInteracao = 2.6f;
    public KeyCode teclaInteracao = KeyCode.E;
    [Tooltip("Icone \"E\" que aparece quando o jogador esta perto (pode ficar vazio)")]
    public GameObject iconeInteracao;
    [Tooltip("Altura do icone acima do papel (quando o icone e o prefab IconeTeclaE)")]
    public float alturaIcone = 1.8f;

    [Header("Arte da lista")]
    [Tooltip("Sprite pronto da lista (Lista de Compras em Pixel Art). Se vazio, o papel e desenhado por codigo com o texto abaixo.")]
    public Sprite spriteLista;

    [Header("Texto do papel")]
    public string titulo = "Lista do mês";
    public string subtitulo = "(só dá pra pagar um de cada)";
    [TextArea(3, 12)]
    public string[] linhas = new string[]
    {
        "1.  Água  ou  pão",
        "2.  Luz  ou  remédio",
        "3.  Gás  ou  passagem",
        "4.  Aluguel  ou  comida",
        "5.  <s>Caderno do Léo</s>",
        "",
        "<color=#A03238>Hoje: água.</color>"
    };

    private bool lendo;
    private bool podeFechar;
    private GameObject painel;
    private RectTransform folha;
    private CanvasGroup grupo;

private void Update()
    {
        if (lendo)
        {
            DistanciaXomi = float.MaxValue;
            if (podeFechar && QuerFechar()) StartCoroutine(Fechar());
            return;
        }

        Transform xomi = CutsceneUtil.AcharXomi();
        float dist = xomi != null ? Vector2.Distance(xomi.position, transform.position) : float.MaxValue;
        bool perto = xomi != null
            && MovimentoLiberado(xomi)
            && !BuscaSacoLixo.UsandoTeclaE
            && !NpcBandAid.EmConversa
            && dist <= distanciaInteracao
            && dist <= NpcBandAid.DistanciaXomi; // se a Alana esta mais perto, o E e dela

        DistanciaXomi = perto ? dist : float.MaxValue;
        AtualizarIcone(perto);

        if (perto && Input.GetKeyDown(teclaInteracao)) StartCoroutine(Abrir());
    }

    private void OnDisable()
    {
        if (lendo) Encerrar();
    }

    private void AtualizarIcone(bool mostrar)
    {
        if (iconeInteracao == null) return;

        IconeTeclaE icone = iconeInteracao.GetComponent<IconeTeclaE>();
        if (icone != null)
        {
            if (mostrar) icone.Mostrar(transform, alturaIcone);
            else icone.Esconder();
        }
        else if (iconeInteracao.activeSelf != mostrar)
        {
            iconeInteracao.SetActive(mostrar);
        }
    }

    private static bool QuerFechar()
    {
        return Input.GetKeyDown(KeyCode.E)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetMouseButtonDown(0);
    }

    private static bool MovimentoLiberado(Transform xomi)
    {
        bool achou = false;
        foreach (MonoBehaviour mb in xomi.GetComponents<MonoBehaviour>())
        {
            if (mb == null || mb.GetType().Name != "NewBehaviourScript") continue;
            achou = true;
            if (mb.enabled) return true;
        }
        return !achou;
    }

    private IEnumerator Abrir()
    {
        lendo = true;
        Lendo = true;
        DistanciaXomi = float.MaxValue;
        podeFechar = false;
        JaLido = true;
        GerenciadorSons.Tocar(Som.Papel);
        AtualizarIcone(false);
        CutsceneUtil.TravarXomi(true);

        Montar();

        float t = 0f;
        while (t < 0.28f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.28f);
            float escala = k < 0.75f ? Mathf.Lerp(0.55f, 1.04f, k / 0.75f) : Mathf.Lerp(1.04f, 1f, (k - 0.75f) / 0.25f);
            folha.localScale = Vector3.one * escala;
            grupo.alpha = Mathf.Clamp01(k * 1.6f);
            yield return null;
        }
        folha.localScale = Vector3.one;
        grupo.alpha = 1f;

        yield return new WaitForSecondsRealtime(0.12f);
        podeFechar = true;
    }

    private IEnumerator Fechar()
    {
        podeFechar = false;
        float t = 0f;
        while (t < 0.18f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.18f);
            folha.localScale = Vector3.one * Mathf.Lerp(1f, 0.75f, k);
            grupo.alpha = 1f - k;
            yield return null;
        }
        Encerrar();
    }

    private void Encerrar()
    {
        lendo = false;
        Lendo = false;
        podeFechar = false;
        if (painel != null) Destroy(painel);
        painel = null;
        CutsceneUtil.TravarXomi(false);
    }

    private void Montar()
    {
        Canvas cv = UIRapida.CriarCanvas("Leitura (" + name + ")", 4000);
        painel = cv.gameObject;
        grupo = painel.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;

        // fundo escuro (segura cliques)
        UIRapida.Painel(painel.transform, "Fundo", new Color(0.03f, 0.02f, 0.07f, 0.85f), Vector2.zero, Vector2.one, true);

        // arte pronta da lista (se tiver sprite configurado, usa ela no lugar do papel desenhado por codigo)
        if (spriteLista != null)
        {
            GameObject go = new GameObject("Folha", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(painel.transform, false);
            folha = go.GetComponent<RectTransform>();
            folha.anchorMin = new Vector2(0.18f, 0.05f);
            folha.anchorMax = new Vector2(0.82f, 0.95f);
            folha.offsetMin = Vector2.zero;
            folha.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = spriteLista;
            img.preserveAspect = true;
            img.raycastTarget = false;

            TextMeshProUGUI dicaArte = UIRapida.Texto(painel.transform, "Dica", "E para fechar", 34f, TextAlignmentOptions.Center, new Color(0.82f, 0.62f, 1f, 1f), new Vector2(0.3f, 0f), new Vector2(0.7f, 0.065f));
            dicaArte.raycastTarget = false;
            return;
        }

        // folha de papel levemente torta
        RectTransform borda = UIRapida.Painel(painel.transform, "Folha", new Color(0.38f, 0.33f, 0.27f, 1f), new Vector2(0.29f, 0.07f), new Vector2(0.71f, 0.93f));
        borda.localRotation = Quaternion.Euler(0f, 0f, -1.5f);
        folha = borda;
        RectTransform papel = UIRapida.Painel(borda, "Papel", new Color(0.93f, 0.9f, 0.81f, 1f), Vector2.zero, Vector2.one);
        papel.offsetMin = new Vector2(6f, 6f);
        papel.offsetMax = new Vector2(-6f, -6f);

        // margem vermelha
        UIRapida.Painel(papel, "Margem", new Color(0.8f, 0.41f, 0.41f, 0.9f), new Vector2(0.09f, 0f), new Vector2(0.095f, 1f));

        Color tinta = new Color(0.18f, 0.15f, 0.17f, 1f);

        TextMeshProUGUI tit = UIRapida.Texto(papel, "Titulo", titulo, 64f, TextAlignmentOptions.Center, tinta, new Vector2(0.12f, 0.82f), new Vector2(0.95f, 0.96f));
        tit.fontStyle = FontStyles.Bold;

        UIRapida.Texto(papel, "Subtitulo", subtitulo, 34f, TextAlignmentOptions.Center, new Color(0.4f, 0.34f, 0.34f, 1f), new Vector2(0.12f, 0.75f), new Vector2(0.95f, 0.82f));

        TextMeshProUGUI corpo = UIRapida.Texto(papel, "Linhas", string.Join("\n", linhas), 50f, TextAlignmentOptions.TopLeft, tinta, new Vector2(0.14f, 0.06f), new Vector2(0.95f, 0.73f));
        corpo.lineSpacing = 35f;
        corpo.enableAutoSizing = true;
        corpo.fontSizeMax = 50f;
        corpo.fontSizeMin = 24f;

        // dica
        TextMeshProUGUI dica = UIRapida.Texto(painel.transform, "Dica", "E para fechar", 34f, TextAlignmentOptions.Center, new Color(0.82f, 0.62f, 1f, 1f), new Vector2(0.3f, 0f), new Vector2(0.7f, 0.065f));
        dica.raycastTarget = false;
    }
}

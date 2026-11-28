using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Painel com os atributos do Xomi (Vida, Forca, Defesa, Sorte) que aparece ao lado do inventario
/// quando ele esta aberto. Mostra tambem o HP atual. Atualiza sozinho quando um atributo muda
/// (item usado, evento da historia...). Os valores vem do componente Atributos, que ja guarda tudo
/// no EstadoXomi para continuar igual em todas as cenas.
///
/// E criado por codigo pela IventarioJogador (nao precisa montar nada na cena) e fica como filho do
/// painel do inventario, entao aparece e some junto com ele.
/// </summary>
public class PainelAtributos : MonoBehaviour
{
    public enum Lado { Direita, Esquerda }

    [Header("Posicao")]
    [Tooltip("Lado do inventario em que o painel aparece. Se nao couber na tela, vai para o outro lado.")]
    public Lado lado = Lado.Direita;
    [Tooltip("Espaco entre o inventario e o painel")]
    public float folga = 20f;

    private static readonly Color CorPainel = new Color(0.18f, 0.09f, 0.07f, 0.96f);
    private static readonly Color CorCaixa = new Color(0.08f, 0.04f, 0.03f, 0.90f);
    private static readonly Color CorDestaque = new Color(0.70f, 0.28f, 0.18f, 1f);
    private static readonly Color CorDetalhe = new Color(0.86f, 0.72f, 0.62f, 1f);

    private const float Largura = 330f;
    private const float Altura = 560f;

    private Atributos atributos;
    private AtributosJogador jogador;
    private TMP_FontAsset fonte;
    private RectTransform rect;

    private TextMeshProUGUI textoHP;
    private RectTransform preenchimentoHP;
    private TextMeshProUGUI valorVida, valorForca, valorDefesa, valorSorte;
    private TextMeshProUGUI detalheVida, detalheForca;

    private int ultHPAtual = -1, ultHPMax = -1;
    private int ultVida = int.MinValue, ultForca = int.MinValue, ultDefesa = int.MinValue, ultSorte = int.MinValue;

    // Cria o painel dentro do painel do inventario (se ainda nao existir).
    public static PainelAtributos Criar(GameObject painelInventario, Atributos atributos, AtributosJogador jogador, TMP_FontAsset fonte)
    {
        if (painelInventario == null) return null;

        PainelAtributos existente = painelInventario.GetComponentInChildren<PainelAtributos>(true);
        if (existente != null) return existente;

        GameObject go = new GameObject("PainelAtributos", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(painelInventario.transform, false);

        PainelAtributos painel = go.AddComponent<PainelAtributos>();
        painel.atributos = atributos;
        painel.jogador = jogador;
        painel.fonte = fonte;
        painel.Montar();
        return painel;
    }

    private void OnEnable()
    {
        if (rect == null) return; // ainda nao montado
        Atualizar(true);
        AjustarLado();
    }

    private void Update()
    {
        Atualizar(false);
    }

    // ---------- dados ----------

    private void Atualizar(bool forcar)
    {
        if (atributos == null) atributos = Object.FindFirstObjectByType<Atributos>();
        if (atributos == null) return;
        if (jogador == null) jogador = atributos.GetComponent<AtributosJogador>();

        int hpAtual = VidaJogador.Atual;
        int hpMax = VidaJogador.Maxima;
        int vida = atributos.vida;
        int forca = atributos.for\u00e7a;
        int defesa = atributos.defesa;
        int sorte = atributos.sorte;

        if (!forcar && hpAtual == ultHPAtual && hpMax == ultHPMax
            && vida == ultVida && forca == ultForca && defesa == ultDefesa && sorte == ultSorte)
        {
            return;
        }

        ultHPAtual = hpAtual; ultHPMax = hpMax;
        ultVida = vida; ultForca = forca; ultDefesa = defesa; ultSorte = sorte;

        textoHP.text = hpAtual + "/" + hpMax;
        float fracao = hpMax > 0 ? Mathf.Clamp01(hpAtual / (float)hpMax) : 0f;
        preenchimentoHP.anchorMax = new Vector2(fracao, 1f);

        valorVida.text = vida.ToString();
        valorForca.text = forca.ToString();
        valorDefesa.text = defesa.ToString();
        valorSorte.text = sorte.ToString();

        int vidaMaxima = jogador != null ? jogador.VidaMaxima() : Mathf.Max(1, vida);
        int ataque = jogador != null ? jogador.Ataque() : 10 + forca * 2;
        detalheVida.text = "vida m\u00e1xima " + vidaMaxima;
        detalheForca.text = "ataque " + ataque;
    }

    // Fica ao lado do inventario; se nao couber na tela troca de lado.
    private void AjustarLado()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        RectTransform tela = canvas != null ? canvas.rootCanvas.GetComponent<RectTransform>() : null;

        Aplicar(lado);
        if (CabeNaTela(tela)) return;

        Lado outro = lado == Lado.Direita ? Lado.Esquerda : Lado.Direita;
        Aplicar(outro);
        if (CabeNaTela(tela)) return;

        Aplicar(lado); // nao coube em nenhum: usa o preferido mesmo assim
    }

    private void Aplicar(Lado l)
    {
        if (l == Lado.Direita)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(folga, 0f);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-folga, 0f);
        }
    }

    private bool CabeNaTela(RectTransform tela)
    {
        if (tela == null) return true;

        Vector3[] cantos = new Vector3[4];
        rect.GetWorldCorners(cantos);
        Rect limite = tela.rect;

        for (int i = 0; i < 4; i++)
        {
            Vector2 p = tela.InverseTransformPoint(cantos[i]);
            if (p.x < limite.xMin - 0.5f || p.x > limite.xMax + 0.5f ||
                p.y < limite.yMin - 0.5f || p.y > limite.yMax + 0.5f)
            {
                return false;
            }
        }
        return true;
    }

    // ---------- interface criada por codigo ----------

    private void Montar()
    {
        rect = GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(Largura, Altura);

        Image fundo = GetComponent<Image>();
        fundo.color = CorPainel;
        fundo.raycastTarget = false;

        // titulo
        TextoNovo(transform, "Titulo", "ATRIBUTOS", 50f, FontStyles.Bold, TextAlignmentOptions.Center, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(0f, 60f));

        // HP atual (texto + barra)
        RectTransform caixaHP = CaixaNova("HP", 80f, 100f);
        TextoNovo(caixaHP, "Rotulo", "HP", 34f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -10f), new Vector2(120f, 44f));
        textoHP = TextoNovo(caixaHP, "Valor", "0/0", 40f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Color.white,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -8f), new Vector2(180f, 48f));

        RectTransform fundoBarra = RetanguloNovo(caixaHP, "FundoBarra", new Color(0.03f, 0.01f, 0.01f, 1f));
        fundoBarra.anchorMin = new Vector2(0f, 0f);
        fundoBarra.anchorMax = new Vector2(1f, 0f);
        fundoBarra.pivot = new Vector2(0.5f, 0f);
        fundoBarra.sizeDelta = new Vector2(-36f, 20f);
        fundoBarra.anchoredPosition = new Vector2(0f, 14f);

        preenchimentoHP = RetanguloNovo(fundoBarra, "Preenchimento", CorDestaque);
        preenchimentoHP.anchorMin = new Vector2(0f, 0f);
        preenchimentoHP.anchorMax = new Vector2(1f, 1f);
        preenchimentoHP.pivot = new Vector2(0f, 0.5f);
        preenchimentoHP.offsetMin = Vector2.zero;
        preenchimentoHP.offsetMax = Vector2.zero;

        // os quatro atributos
        float topo = 192f;
        LinhaNova("VIDA", topo, true, out valorVida, out detalheVida);
        LinhaNova("FOR\u00c7A", topo + 90f, true, out valorForca, out detalheForca);
        TextMeshProUGUI semDetalhe;
        LinhaNova("DEFESA", topo + 180f, false, out valorDefesa, out semDetalhe);
        LinhaNova("SORTE", topo + 270f, false, out valorSorte, out semDetalhe);

        Aplicar(lado);
    }

    private void LinhaNova(string nome, float topo, bool temDetalhe, out TextMeshProUGUI valor, out TextMeshProUGUI detalhe)
    {
        RectTransform caixa = CaixaNova(nome, topo, 80f);

        TextoNovo(caixa, "Rotulo", nome, 36f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Color.white,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(18f, temDetalhe ? 12f : 0f), new Vector2(190f, 44f));

        valor = TextoNovo(caixa, "Valor", "0", 48f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, Color.white,
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-18f, 0f), new Vector2(100f, 60f));

        detalhe = null;
        if (temDetalhe)
        {
            detalhe = TextoNovo(caixa, "Detalhe", "", 22f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, CorDetalhe,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, -20f), new Vector2(200f, 30f));
        }
    }

    // caixa escura de largura total (menos margem) a partir de "topo" pixels do topo do painel
    private RectTransform CaixaNova(string nome, float topo, float altura)
    {
        RectTransform r = RetanguloNovo(transform, "Caixa_" + nome, CorCaixa);
        r.anchorMin = new Vector2(0f, 1f);
        r.anchorMax = new Vector2(1f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(-40f, altura);
        r.anchoredPosition = new Vector2(0f, -topo);
        return r;
    }

    private static RectTransform RetanguloNovo(Transform pai, string nome, Color cor)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(pai, false);
        Image img = go.GetComponent<Image>();
        img.color = cor;
        img.raycastTarget = false;
        return img.rectTransform;
    }

    private TextMeshProUGUI TextoNovo(Transform pai, string nome, string conteudo, float tamanho, FontStyles estilo,
        TextAlignmentOptions alinhamento, Color cor, Vector2 ancoraMin, Vector2 ancoraMax, Vector2 pivo, Vector2 posicao, Vector2 tamanhoCaixa)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (fonte != null) t.font = fonte;
        t.text = conteudo;
        t.fontSize = tamanho;
        t.fontStyle = estilo;
        t.alignment = alinhamento;
        t.color = cor;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;

        RectTransform r = t.rectTransform;
        r.anchorMin = ancoraMin;
        r.anchorMax = ancoraMax;
        r.pivot = pivo;
        r.anchoredPosition = posicao;
        r.sizeDelta = tamanhoCaixa;
        return t;
    }
}

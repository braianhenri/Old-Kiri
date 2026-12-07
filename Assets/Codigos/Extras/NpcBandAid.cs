using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Moradora (Clara) no topo direito do mapa da cena02. Aperte E perto dela para conversar.
/// O jeito que a conversa caminha decide se ela entrega o band-aid:
///  - Xomi admite que esta machucado (direto ou depois de ela insistir) -> ganha o band-aid;
///  - Xomi pergunta como eles aguentam e oferece ajuda -> ganha o band-aid;
///  - Xomi se faz de forte / vai embora -> sem band-aid (pode voltar e conversar de novo).
/// Se o Xomi ja leu o papel da lista, ela comenta isso. A interface e criada por codigo.
/// </summary>
public class NpcBandAid : MonoBehaviour
{
    [Header("Item entregue (prefab com o componente Item)")]
    public Item itemBandAid;

    [Header("Interacao")]
    public string nome = "Alana";

    [Header("Rosto na caixa de conversa (sprites da Alana falando)")]
    public Sprite[] rostos;
    [Tooltip("Segundos de cada quadro do rosto enquanto ela fala")]
    public float tempoCadaSprite = 0.25f;
    public float distanciaInteracao = 3.2f;
    public KeyCode teclaInteracao = KeyCode.E;
    [Tooltip("Icone \"E\" que aparece quando o jogador esta perto (pode ficar vazio)")]
    public GameObject iconeInteracao;
    [Tooltip("Altura do icone acima da moradora (quando o icone e o prefab IconeTeclaE)")]
    public float alturaIcone = 2.6f;
    [Tooltip("Segundos por letra")]
    public float velocidadeTexto = 0.03f;
    [Tooltip("Pausa (segundos) antes de avancar sozinho, igual aos outros dialogos")]
    public float tempoEntreFalas = 1.5f;

    private const string ChaveEntrega = "npc/clara/bandaid";

    /// <summary>true enquanto a conversa esta aberta (o papel da lista nao pode abrir junto).</summary>
    public static bool EmConversa { get; private set; }

    /// <summary>Distancia do Xomi ate a moradora quando ela pode conversar agora; senao infinito. Usado para decidir quem responde ao E.</summary>
    public static float DistanciaXomi = float.MaxValue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Resetar() { EmConversa = false; DistanciaXomi = float.MaxValue; }

    private bool conversando;
    private int escolha;
    private Canvas canvas;
    private TextMeshProUGUI textoNome;
    private TextMeshProUGUI textoFala;
    private TextMeshProUGUI dica;
    private Image rostoImagem;
    private readonly List<MonoBehaviour> desligados = new List<MonoBehaviour>();

private void Update()
    {
        if (conversando)
        {
            DistanciaXomi = float.MaxValue;
            return;
        }

        Transform xomi = CutsceneUtil.AcharXomi();
        float dist = xomi != null ? Vector2.Distance(xomi.position, transform.position) : float.MaxValue;
        bool perto = xomi != null
            && Time.timeScale > 0f
            && !BatalhaRato.EmBatalha
            && MovimentoLiberado(xomi)
            && !BuscaSacoLixo.UsandoTeclaE
            && !PapelLista.Lendo
            && dist <= distanciaInteracao
            && dist < PapelLista.DistanciaXomi; // se o papel esta mais perto, o E e dele

        DistanciaXomi = perto ? dist : float.MaxValue;
        AtualizarIcone(perto);

        if (perto && Input.GetKeyDown(teclaInteracao)) StartCoroutine(Conversa());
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

    private void OnDisable()
    {
        if (conversando) Encerrar();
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

    private static bool QuerAvancar()
    {
        return Input.GetKeyDown(KeyCode.E)
            || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter)
            || Input.GetKeyDown(KeyCode.Space)
            || Input.GetMouseButtonDown(0);
    }

    // ================= conversa =================

    private IEnumerator Conversa()
    {
        conversando = true;
        EmConversa = true;
        DistanciaXomi = float.MaxValue;
        AtualizarIcone(false);
        CutsceneUtil.TravarXomi(true);
        TravarOutros(true);
        MontarUI();

        yield return null; // ignora a tecla E que abriu a conversa

        if (EstadoXomi.FoiColetado(ChaveEntrega))
        {
            yield return StartCoroutine(Fala(nome, "Cuida desse corte, tá? Até curativo está caro por aqui."));
        }
        else
        {
            yield return StartCoroutine(Roteiro());
        }

        Encerrar();
    }

    private IEnumerator Roteiro()
    {
        // fala extra: só se o Xomi leu a lista no chão (aparece primeiro)
        if (PapelLista.JaLido)
            yield return StartCoroutine(Fala(nome, "Vi você lendo aquela lista no chão. É lá de casa... fui eu que joguei fora."));

        // fala normal (sempre aparece, antes das opções de resposta)
        yield return StartCoroutine(Fala(nome, "Ei, você aí. Tá com cara de quem não dorme faz dias."));



        yield return StartCoroutine(Escolher(
            "Tô bem. Só passando.",
            "Foi uma noite longa. Tô machucado.",
            "Como vocês aguentam por aqui?"));

        bool ganha = false;

        if (escolha == 1)
        {
            yield return StartCoroutine(Fala(nome, "Dá pra ver. Espera aí, eu tenho uma coisa."));
            ganha = true;
        }
        else if (escolha == 0)
        {
            yield return StartCoroutine(Fala(nome, "Hm. Todo mundo por aqui diz isso."));
            yield return StartCoroutine(Escolher(
                "Na verdade, tô com um corte, sim.",
                "Sério, tô bem. Tchau."));

            if (escolha == 0)
            {
                yield return StartCoroutine(Fala(nome, "Eu sabia. Vem cá."));
                ganha = true;
            }
            else
            {
                yield return StartCoroutine(Fala(nome, "Tá bom. Se mudar de ideia, eu fico por aqui."));
            }
        }
        else
        {
            if (PapelLista.JaLido)
                yield return StartCoroutine(Fala(nome, "Água ou pão. Luz ou remédio. A gente escolhe um e reza pro outro não faltar."));
            else
                yield return StartCoroutine(Fala(nome, "Um dia de cada vez. Água ou pão... a gente escolhe um e reza pro outro não faltar."));

            yield return StartCoroutine(Escolher(
                "Posso ajudar em alguma coisa?",
                "Entendo. Boa sorte."));

            if (escolha == 0)
            {
                yield return StartCoroutine(Fala(nome, "Só de perguntar já ajudou. Toma, é o último curativo da caixa. Você precisa mais do que eu."));
                ganha = true;
            }
            else
            {
                yield return StartCoroutine(Fala(nome, "Obrigada por parar pra ouvir. Isso já é raro por aqui."));
            }
        }

        if (ganha) yield return StartCoroutine(Entregar());
    }

    private IEnumerator Entregar()
    {
        Transform xomi = CutsceneUtil.AcharXomi();
        IventarioJogador inv = xomi != null ? xomi.GetComponent<IventarioJogador>() : null;

        if (itemBandAid == null || inv == null)
        {
            yield return StartCoroutine(Fala(nome, "Ih... achei que tinha um curativo aqui. Deixa pra lá."));
            yield break;
        }

        if (inv.AdicionarItem(itemBandAid))
        {
            EstadoXomi.MarcarColetado(ChaveEntrega);
            // popup do item recebido (igual ao refri); canvas proprio porque o da conversa e destruido ao encerrar
            Canvas canvasAviso = UIRapida.CriarCanvas("AvisoItem (" + nome + ")", 4100);
            Destroy(canvasAviso.gameObject, 3.5f);
            TMP_FontAsset fonteAviso = textoFala != null ? textoFala.font : null;
            PopupItemRecebido.Mostrar(itemBandAid.SpriteItem, 1, canvasAviso, fonteAviso);
        }
        else
        {
            yield return StartCoroutine(Fala(nome, "Seus bolsos estão cheios. Libera espaço e volta aqui."));
        }
    }

    // ================= interface =================

    private void MontarUI()
    {
        canvas = UIRapida.CriarCanvas("Conversa (" + nome + ")", 4000);

        RectTransform caixa = UIRapida.Caixa(canvas.transform, "CaixaFala", new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.30f));

        GameObject goRosto = new GameObject("Rosto", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        goRosto.transform.SetParent(caixa, false);
        rostoImagem = goRosto.GetComponent<Image>();
        rostoImagem.preserveAspect = true;
        rostoImagem.raycastTarget = false;
        rostoImagem.enabled = false;
        UIRapida.Esticar(rostoImagem.rectTransform, new Vector2(0.015f, 0.06f), new Vector2(0.165f, 0.94f));

        textoNome = UIRapida.Texto(caixa, "Nome", "", 46f, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.9f, 0.45f, 1f), new Vector2(0.19f, 0.78f), new Vector2(0.6f, 0.98f));
        textoNome.fontStyle = FontStyles.Bold;

        textoFala = UIRapida.Texto(caixa, "Fala", "", 42f, TextAlignmentOptions.TopLeft, Color.white, new Vector2(0.19f, 0.12f), new Vector2(0.98f, 0.78f));
        textoFala.textWrappingMode = TextWrappingModes.Normal;

        dica = UIRapida.Texto(caixa, "Dica", "E / Enter", 30f, TextAlignmentOptions.MidlineRight, new Color(0.82f, 0.62f, 1f, 1f), new Vector2(0.7f, 0f), new Vector2(0.98f, 0.14f));
        dica.gameObject.SetActive(false);
    }

    private const float VelocidadeTexto = 0.05f;

    private IEnumerator Fala(string quem, string texto)
    {
        textoNome.text = quem;

        bool mostrarRosto = rostoImagem != null && quem == nome && rostos != null && rostos.Length > 0;
        if (rostoImagem != null)
        {
            rostoImagem.enabled = mostrarRosto;
            if (mostrarRosto) rostoImagem.sprite = rostos[0];
        }
        float tempoRosto = 0f;
        int quadroRosto = 0;
        textoFala.text = texto;
        textoFala.maxVisibleCharacters = 0;
        dica.gameObject.SetActive(false);
        textoFala.ForceMeshUpdate();

        int total = textoFala.textInfo.characterCount;
        int visiveis = 0;
        float acumulado = 0f;
        float vel = VelocidadeTexto; // mesma velocidade dos outros dialogos

        while (visiveis < total)
        {
            if (QuerAvancar())
            {
                visiveis = total;
            }
            else
            {
                acumulado += Time.unscaledDeltaTime;
                while (acumulado >= vel && visiveis < total)
                {
                    acumulado -= vel;
                    visiveis++;
                }
            }
            textoFala.maxVisibleCharacters = visiveis;

            if (mostrarRosto && rostos.Length > 1 && visiveis < total)
            {
                tempoRosto += Time.unscaledDeltaTime;
                if (tempoRosto >= tempoCadaSprite)
                {
                    tempoRosto = 0f;
                    quadroRosto = (quadroRosto + 1) % rostos.Length;
                    rostoImagem.sprite = rostos[quadroRosto];
                }
            }

            yield return null;
        }

        textoFala.maxVisibleCharacters = total;
        if (mostrarRosto) rostoImagem.sprite = rostos[0]; // para de "falar" quando o texto termina
        yield return null; // a tecla que pulou a digitacao nao pode pular a fala tambem

        // igual aos outros dialogos: pausa curta e segue sozinho (E/Enter/Espaco pula a pausa)
        float espera = 0f;
        while (espera < tempoEntreFalas)
        {
            espera += Time.unscaledDeltaTime;
            if (espera > 0.3f && QuerAvancar()) break;
            yield return null;
        }


        dica.gameObject.SetActive(false);
    }

    private IEnumerator Escolher(params string[] opcoes)
    {
        int n = opcoes.Length;
        float altura = 0.075f * n + 0.03f;

        RectTransform caixa = UIRapida.Caixa(canvas.transform, "CaixaOpcoes", new Vector2(0.50f, 0.31f), new Vector2(0.90f, 0.31f + altura));
        RectTransform area = UIRapida.Painel(caixa, "AreaOpcoes", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
        area.offsetMin = new Vector2(10f, 10f);
        area.offsetMax = new Vector2(-10f, -10f);

        MenuRapido menu = MenuRapido.Criar(area, n, 38f);
        yield return StartCoroutine(menu.Escolher(opcoes, false));
        escolha = menu.Escolha;

        Destroy(caixa.parent.gameObject);
    }

    private void Encerrar()
    {
        conversando = false;
        EmConversa = false;
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = null;
        TravarOutros(false);
        CutsceneUtil.TravarXomi(false);
    }

    // Inventario (Q) e pausa nao podem abrir no meio da conversa
    private void TravarOutros(bool travar)
    {
        if (travar)
        {
            desligados.Clear();
            MonoBehaviour[] todos = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                MonoBehaviour mb = todos[i];
                if (mb == null || !mb.enabled) continue;
                string tipo = mb.GetType().Name;
                if (tipo == "IventarioJogador" || tipo == "PauseMenu")
                {
                    mb.enabled = false;
                    desligados.Add(mb);
                }
            }
        }
        else
        {
            for (int i = 0; i < desligados.Count; i++)
                if (desligados[i] != null) desligados[i].enabled = true;
            desligados.Clear();
        }
    }
}

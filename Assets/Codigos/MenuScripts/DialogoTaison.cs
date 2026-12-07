using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

// Este script reutiliza Quem, Fala e OpcaoDialogo do DialogoTulipa.cs.
// No DialogoTulipa.cs, adicione "Taison" no FINAL do enum Quem:
//
//   public enum Quem { Tulipa, Jogador, Taison }
//
// (no final pra nao bagunçar o que voce ja preencheu no Inspector)

public class DialogoTaison : MonoBehaviour
{
    public static string CenaAnteriorBatalha { get; set; }

    [Header("Interacao (apertar botao pra conversar)")]
    public GameObject iconeInteracao;           // a sprite/imagem do "aperte E"
    public KeyCode teclaInteracao = KeyCode.E;
    public bool podeRepetir = false;            // se true, da pra conversar de novo depois

    [Header("Interface")]
    public GameObject caixaDialogo;
    public TMP_Text textoFala;
    public Image rostoImagem;
    public TMP_Text textoNome; // opcional

    [Header("Rostos do Taison")]
    public Sprite[] rostos;
    public string nomeTaison = "Taison";

    [Header("Rostos do Jogador")]
    public Sprite[] rostosJogador;
    public string nomeJogador = "Xomi";

    [Header("Conversa antes da escolha")]
    public Fala[] falasIniciais;

    [Header("Escolhas")]
    public GameObject painelOpcoes;
    public Button[] botoesOpcao;     // arraste os botoes (ex: 3)
    public TMP_Text[] textosOpcao;   // o texto de cada botao, na MESMA ordem
    public OpcaoDialogo[] opcoes;    // cada opcao com sua resposta
    public bool jogadorFalaAOpcao = true; // o jogador "fala" a opcao escolhida

    [Header("Velocidade do texto")]
    public float velocidadeTexto = 0.05f;

    [Header("Tempo de cada sprite")]
    public float tempoCadaSprite = 0.25f;

    [Header("Tempo depois de cada fala")]
    public float tempoEntreFalas = 1.5f;

    [Header("Som de digitacao")]
    public AudioSource audioSource;
    public AudioClip somTeclado;
    public float intervaloSom = 0.08f;

    [Header("Travar o jogador")]
    public MonoBehaviour scriptMovimento;
    [Header("Posicao das opcoes (ao lado do Xomi)")]
    public float larguraOpcao = 800f;
    public float alturaOpcao = 80f;
    public float espacoEntreOpcoes = 15f;
    public float margemDoXomi = 40f;
    public int tamanhoFonteOpcao = 28;

    [Header("Batalha (transicao com fade)")]
    [Tooltip("Nome da cena de batalha (precisa estar no Build Settings)")]
    public string cenaBatalha = "ModoBatalha";
    public float tempoFadeBatalha = 1f;
    private bool batalhaIniciada;

    static Fala T(Quem q, string t, bool dar = false) { return new Fala { quem = q, texto = t, daItemDepois = dar }; }
    static OpcaoDialogo Op(string t, params Fala[] r) { return new OpcaoDialogo { textoOpcao = t, resposta = r }; }

    [Header("Vitoria: Taison entrega o dinheiro")]
    [Tooltip("Falas do Taison depois que o Xomi vence. A fala marcada com 'Da Item Depois' entrega o item de dinheiro.")]
    public Fala[] falasEntregaDinheiro = new Fala[]
    {
        T(Quem.Taison, "Parabéns menino… você ganhou"),
        T(Quem.Taison, "Toma, pode pegar, é tudo que eu tenho", true),
        T(Quem.Taison, "É pouco, mas é oque eu tenho… fala que eu preciso morar nessa casa"),
        T(Quem.Taison, "não tenho mas aonde ir, já tiraram tudo que eu tinha quando cheguei aqui… ")
    };

    [Tooltip("1a escolha depois da entrega. A opcao 1 continua a conversa; as outras encerram e o Xomi leva o dinheiro ao Senhorio.")]
    public OpcaoDialogo[] opcoesAposVitoria = new OpcaoDialogo[]
    {
        Op("Nossa… mas oq aconteceu com você para se ta nessa situação?",
            T(Quem.Taison, "A meu filho a história é longa"),
            T(Quem.Taison, "quando cheguei aqui, tinha apenas 100 Mamo’s"),
            T(Quem.Taison, "encontrei o senhorio e aluguei essa casa humilde"),
            T(Quem.Taison, "porém enquanto eu estava no meu trabalho, invadiram minha casa e pegaram tudo que eu tinha…")),
        Op("Obrigado senhor Taison, tenha um ótimo dia"),
        Op("...")
    };

    [Tooltip("2a escolha, depois da historia do Taison (aparece depois da opcao 1 acima).")]
    public EscolhaSeguinte[] escolhasSeguintesAposVitoria = new EscolhaSeguinte[]
    {
        new EscolhaSeguinte
        {
            aposOpcao = 0,
            opcoes = new OpcaoDialogo[]
            {
                Op("Nossa.. que tragédia, e vc foi atrás de quem fez isso?",
                    T(Quem.Taison, "Eu fui atrás da policia para descobrir quem fez…"),
                    T(Quem.Jogador, "E então??"),
                    T(Quem.Taison, "Não deu muito certo"),
                    T(Quem.Taison, "Quando cheguei na delegacia seu policial me olhou com uma cara de desprezo…"),
                    T(Quem.Taison, "Me tratou quase como um animal, perguntando se não tinha sido algum familiar meu"),
                    T(Quem.Taison, "ou alguem que eu conhecesse…"),
                    T(Quem.Taison, "e agora eu tento pagar as contas com oq da..."),
                    T(Quem.Jogador, "Preciso falar isso pro seu senhorio")),
                Op("é uma pena mesmo…"),
                Op("entendi, tenha um ótimo dia")
            }
        }
    };

    [Header("Dinheiro e seta de volta ao Senhorio")]
    [Tooltip("Item de dinheiro que o Taison entrega (objeto Item DESLIGADO na cena).")]
    public Item itemDinheiro;
    [Tooltip("Opcional: se ficar vazio, procura o inventario no Xomi")]
    public IventarioJogador inventario;
    [Tooltip("Onde o Senhorio esta: a seta guia aponta para ca depois da conversa.")]
    public Transform alvoSenhorio;
    public GameObject setaGuia;
    [Header("Voltar ao Senhorio")]
    [Tooltip("Ligado: depois da conversa com o Taison a tela escurece e vai direto para a cena do senhorio (sem andar a rua de volta). Desligado: o jeito antigo (seta + saida de baixo do mapa).")]
    public bool voltarDireto = true;
    public string cenaSenhorio = "cena03";
    public float tempoFadeVolta = 1f;

    [Header("Se o Xomi leu o papel da lista no caminho")]
    [Tooltip("Pensamento do Xomi antes de falar com o Taison, so se ele leu o papel. Deixe vazio para nao ter.")]
    [TextArea(1, 3)] public string pensamentoSeLeuPapel = "(Aquela lista no chão... água ou pão. Será que é assim por aqui?)";
    [Header("Falas DEPOIS da batalha: derrota e fuga (edite aqui no Inspector)")]
    [Tooltip("Se o Xomi perder (cair). Ele volta aqui de pé, com a vida cheia.")]
    public Fala[] falasDerrota = { new Fala { quem = Quem.Taison, texto = "Tá vendo? Não aguenta nem um round." } };
    [Tooltip("Se o Xomi fugir da luta.")]
    public Fala[] falasFuga = { new Fala { quem = Quem.Taison, texto = "Foge mesmo, playboy." } };


    [System.Serializable]
    public class EscolhaSeguinte
    {
        public int aposOpcao;           // indice da opcao (0 = primeira) depois da qual essa escolha aparece
        public OpcaoDialogo[] opcoes;   // novas opcoes, cada uma com sua resposta
    }

    [Header("Escolhas seguintes (depois da resposta de uma opcao)")]
    public EscolhaSeguinte[] escolhasSeguintes;

    private OpcaoDialogo[] opcoesAtuais;
    private bool mostrandoOpcoes = false;
    private Transform xomi;
    private Canvas canvasOpcoes;

    private bool jaFalou = false;
    private bool jogadorPerto = false;
    private bool dialogoAtivo = false;
    private int escolha = -1;

void Start()
    {
        caixaDialogo.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        if (iconeInteracao != null) iconeInteracao.SetActive(false);

        // caixa de fala padrao (mesmo layout da Alana)
        UIRapida.CaixaDeFala ui = UIRapida.CaixaPadrao();
        caixaDialogo = ui.caixa; textoFala = ui.fala; rostoImagem = ui.rosto; textoNome = ui.nome;

        // voltando da batalha: reabre a conversa com o Taison
        if (RetornoBatalha.Voltando && RetornoBatalha.Cena == SceneManager.GetActiveScene().name)
        {
            jaFalou = true;
            dialogoAtivo = true;
            StartCoroutine(AoVoltarDaBatalha(RetornoBatalha.Resultado));
        }
    }

    bool PodeInteragir()
    {
        return jogadorPerto && !dialogoAtivo && (!jaFalou || podeRepetir);
    }

    void AtualizarIcone()
    {
        if (iconeInteracao != null) iconeInteracao.SetActive(PodeInteragir());
    }

    void OnTriggerEnter2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player")) return;
        jogadorPerto = true;
        AtualizarIcone();
    }

    void OnTriggerExit2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player")) return;
        jogadorPerto = false;
        AtualizarIcone();
    }

    void Update()
    {
        if (PodeInteragir() && Input.GetKeyDown(teclaInteracao))
        {
            jaFalou = true;
            StartCoroutine(Dialogo());
        }
    }

    IEnumerator Dialogo()
    {
        dialogoAtivo = true;
        AtualizarIcone();
        if (scriptMovimento != null) scriptMovimento.enabled = false;
        CutsceneUtil.TravarXomi(true); // zera velocidade e animacao: o Xomi fica realmente parado
        // o Xomi leu o papel da lista no caminho: pensamento em balao sobre a cabeca dele (antes da caixa de dialogo)
        if (PapelLista.JaLido && !string.IsNullOrEmpty(pensamentoSeLeuPapel))
            yield return StartCoroutine(BalaoPensamento(pensamentoSeLeuPapel));

        caixaDialogo.SetActive(true);


                // Conversa antes da escolha
        foreach (Fala fala in falasIniciais)
        {
            yield return StartCoroutine(DigitarTexto(fala));
            if (fala.iniciaBatalhaDepois)
            {
                yield return StartCoroutine(IniciarBatalha());
                yield break;
            }
        }

        yield return StartCoroutine(Escolher(opcoes));
        if (batalhaIniciada) yield break; // a cena de batalha ja esta carregando

        caixaDialogo.SetActive(false);
        if (scriptMovimento != null) scriptMovimento.enabled = true;
        CutsceneUtil.TravarXomi(false);

        ArmarSenhorio();
        if (voltarDireto) { yield return StartCoroutine(IrAoSenhorio()); yield break; }
        dialogoAtivo = false;
        AtualizarIcone();
    }

    // Mostra uma lista de opcoes, espera a escolha, roda a resposta (e a escolha seguinte, se houver)
    IEnumerator Escolher(OpcaoDialogo[] lista)
    {
        if (lista == null || lista.Length == 0) yield break;
        opcoesAtuais = lista;
        {
            escolha = -1;

            // Caixa de opcoes padrao (mesmo layout da Alana); a caixa de fala continua com a ultima fala
            string[] textosEscolha = new string[lista.Length];
            for (int i = 0; i < lista.Length; i++) textosEscolha[i] = lista[i].textoOpcao;

            RectTransform areaOpcoes;
            GameObject caixaOpcoes = UIRapida.CaixaOpcoes(textosEscolha, out areaOpcoes);
            MenuRapido menu = MenuRapido.Criar(areaOpcoes, textosEscolha.Length, 38f);
            yield return StartCoroutine(menu.Escolher(textosEscolha, false));
            escolha = menu.Escolha;
            Destroy(caixaOpcoes);

            caixaDialogo.SetActive(true);

            int idx = escolha;
            OpcaoDialogo escolhida = lista[idx];

            // O jogador fala a opcao que escolheu
            if (jogadorFalaAOpcao)
            {
                Fala falaDoJogador = new Fala { quem = Quem.Jogador, texto = escolhida.textoOpcao };
                yield return StartCoroutine(DigitarTexto(falaDoJogador));
            }

            // Dispara o evento da opcao (dar item, etc)
            escolhida.aoEscolher?.Invoke();

            // Opcao que leva direto para a batalha (ex: "E te interessa?")
            if (escolhida.iniciaBatalhaAoEscolher)
            {
                yield return StartCoroutine(IniciarBatalha());
                yield break;
            }

            // Resposta especifica dessa escolha
            foreach (Fala fala in escolhida.resposta)
            {
                yield return StartCoroutine(DigitarTexto(fala));
                if (fala.iniciaBatalhaDepois)
                {
                    yield return StartCoroutine(IniciarBatalha());
                    yield break;
                }
            }

            // Escolha seguinte: depois dessa resposta, o jogador escolhe de novo
            EscolhaSeguinte[] seguintes = lista == opcoes ? escolhasSeguintes : (lista == opcoesAposVitoria ? escolhasSeguintesAposVitoria : null);
            if (seguintes != null)
                foreach (EscolhaSeguinte e in seguintes)
                    if (e.aposOpcao == idx && e.opcoes.Length > 0)
                    {
                        yield return StartCoroutine(Escolher(e.opcoes));
                        break;
                    }
        }
    }

    // Fade leve para preto e troca para a cena de batalha. Roda uma unica vez.
IEnumerator IniciarBatalha()
    {
        if (batalhaIniciada) yield break;
        batalhaIniciada = true;

        // guarda de onde o Xomi saiu para voltar exatamente para cá depois da luta
        RetornoBatalha.Limpar();
        RetornoBatalha.Cena = SceneManager.GetActiveScene().name;
        CenaAnteriorBatalha = RetornoBatalha.Cena;
        GameObject jogador = GameObject.FindGameObjectWithTag("Player");
        if (jogador != null)
        {
            RetornoBatalha.PosicaoXomi = jogador.transform.position;
            RetornoBatalha.TemPosicao = true;
        }

        CutsceneUtil.TravarXomi(true);
        TelaFade fade = TelaFade.Criar(0f);
        yield return StartCoroutine(fade.Animar(1f, tempoFadeBatalha));

        Time.timeScale = 1f;
        SceneManager.LoadScene(cenaBatalha);
    }

    // Depois da batalha (vitoria, derrota ou fuga): clareia a tela, devolve o Xomi ao lugar e o Taison fala.
    IEnumerator AoVoltarDaBatalha(ResultadoBatalha resultado)
    {
        TelaFade fade = TelaFade.Criar(1f);
        CutsceneUtil.TravarXomi(true);
        if (scriptMovimento != null) scriptMovimento.enabled = false;
        yield return null;
        RetornoBatalha.Resultado = ResultadoBatalha.Nenhum; // so limpa depois que a IntroCena02 já viu que está voltando

        if (RetornoBatalha.TemPosicao)
        {
            GameObject jogador = GameObject.FindGameObjectWithTag("Player");
            if (jogador != null)
            {
                jogador.transform.position = RetornoBatalha.PosicaoXomi;
                Rigidbody2D rb = jogador.GetComponent<Rigidbody2D>();
                if (rb != null) { rb.position = RetornoBatalha.PosicaoXomi; rb.velocity = Vector2.zero; }
                Physics2D.SyncTransforms();
            }
        }

        // sem posicao salva (batalha aberta direto): coloca o Xomi ao lado do Taison, onde a conversa acontece
        if (!RetornoBatalha.TemPosicao)
        {
            GameObject jog = GameObject.FindGameObjectWithTag("Player");
            if (jog != null)
            {
                Vector3 perto = transform.position + new Vector3(-2.5f, -1.2f, 0f);
                perto.z = jog.transform.position.z;
                jog.transform.position = perto;
                Rigidbody2D rbJog = jog.GetComponent<Rigidbody2D>();
                if (rbJog != null) { rbJog.position = perto; rbJog.velocity = Vector2.zero; }
                Physics2D.SyncTransforms();
            }
        }

        yield return StartCoroutine(fade.Animar(0f, tempoFadeBatalha));

// guarda como foi a luta (o senhorio e o final comentam)
        if (resultado == ResultadoBatalha.Vitoria) EstadoXomi.LutaTaison = 1;
        else if (resultado == ResultadoBatalha.Derrota) EstadoXomi.LutaTaison = 2;
        else if (resultado == ResultadoBatalha.Fuga) EstadoXomi.LutaTaison = 3;

                Fala[] falas = falasFuga;
        if (resultado == ResultadoBatalha.Vitoria) falas = falasEntregaDinheiro;
        else if (resultado == ResultadoBatalha.Derrota) falas = falasDerrota;

        if (falas != null && falas.Length > 0)
        {
            caixaDialogo.SetActive(true);
            foreach (Fala fala in falas) yield return StartCoroutine(DigitarTexto(fala));
            if (resultado != ResultadoBatalha.Vitoria) caixaDialogo.SetActive(false); // na vitoria a caixa fica ate as opcoes
        }

        if (resultado == ResultadoBatalha.Vitoria)
        {
            // o jogador escolhe: sair com o dinheiro ou continuar conversando
            yield return StartCoroutine(Escolher(opcoesAposVitoria));
            caixaDialogo.SetActive(false);
            MostrarSetaSenhorio();
        }

        ArmarSenhorio();
        if (voltarDireto) { yield return StartCoroutine(IrAoSenhorio()); yield break; }
        if (scriptMovimento != null) scriptMovimento.enabled = true;
        CutsceneUtil.TravarXomi(false);
        dialogoAtivo = false;
        AtualizarIcone();
    }

    void LateUpdate()
    {
        if (mostrandoOpcoes) SeguirXomi();
    }

    // Painel ("Opcoes dialogo") que contem o botao da opcao i
    Transform PainelDaOpcao(int i)
    {
        Transform pai = botoesOpcao[i].transform.parent;
        return (pai != null && pai != painelOpcoes.transform) ? pai : null;
    }

    bool OpcaoExiste(int i)
    {
        return i < opcoesAtuais.Length && i < textosOpcao.Length && i < botoesOpcao.Length;
    }

    // Ajusta tamanho/alinhamento das opcoes pra ficarem como texto flutuante a esquerda do Xomi
    void PrepararLayoutOpcoes()
    {
        for (int i = 0; i < botoesOpcao.Length && i < textosOpcao.Length; i++)
        {
            RectTransform painel = PainelDaOpcao(i) as RectTransform;
            if (painel == null) continue;

            painel.pivot = new Vector2(1f, 0.5f);
            painel.sizeDelta = new Vector2(larguraOpcao, alturaOpcao);

            // Botao ocupa o painel inteiro (a area clicavel e a linha toda)
            RectTransform botao = botoesOpcao[i].transform as RectTransform;
            botao.anchorMin = Vector2.zero;
            botao.anchorMax = Vector2.one;
            botao.offsetMin = Vector2.zero;
            botao.offsetMax = Vector2.zero;
            botao.SetAsFirstSibling();

            // Texto por cima do botao, alinhado a esquerda
            RectTransform texto = textosOpcao[i].rectTransform;
            texto.SetParent(painel, false);
            texto.anchorMin = Vector2.zero;
            texto.anchorMax = Vector2.one;
            texto.offsetMin = new Vector2(20f, 5f);
            texto.offsetMax = new Vector2(-20f, -5f);
            texto.SetAsLastSibling();
            textosOpcao[i].alignment = TextAlignmentOptions.MidlineLeft;
            textosOpcao[i].fontSize = tamanhoFonteOpcao;
            textosOpcao[i].raycastTarget = false; // o clique vai pro botao
        }
    }

    // Posiciona as opcoes empilhadas, a esquerda do Xomi, acompanhando ele na tela
    void SeguirXomi()
    {
        if (xomi == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p == null) return;
            xomi = p.transform;
        }
        if (canvasOpcoes == null) canvasOpcoes = painelOpcoes.GetComponentInParent<Canvas>();
        Camera cam = Camera.main;
        if (cam == null) return;

        float escala = canvasOpcoes != null ? canvasOpcoes.scaleFactor : 1f;

        Vector3 ponto = xomi.position;
        Renderer r = xomi.GetComponent<Renderer>();
        if (r != null) ponto = new Vector3(r.bounds.min.x, r.bounds.center.y, xomi.position.z);

        Vector3 tela = cam.WorldToScreenPoint(ponto);
        float x = Mathf.Max(tela.x - margemDoXomi * escala, (larguraOpcao + 10f) * escala);

        int total = 0;
        for (int i = 0; i < botoesOpcao.Length; i++) if (OpcaoExiste(i)) total++;

        float passo = (alturaOpcao + espacoEntreOpcoes) * escala;
        float topo = tela.y + (total - 1) * 0.5f * passo;

        int posicao = 0;
        for (int i = 0; i < botoesOpcao.Length; i++)
        {
            if (!OpcaoExiste(i)) continue;
            Transform painel = PainelDaOpcao(i);
            if (painel != null)
                painel.position = new Vector3(x, topo - posicao * passo, 0f);
            posicao++;
        }
    }

    // Pensamento do Xomi: balao com bolinhas acima da cabeca dele (sem nome/rosto), texto digitado letra por letra
    IEnumerator BalaoPensamento(string texto)
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        Camera cam = Camera.main;
        if (p == null || cam == null) yield break;

        Canvas canvas = UIRapida.CriarCanvas("BalaoPensamento", 4000);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        Camera camUI = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

        RectTransform balao = UIRapida.Caixa(canvas.transform, "Balao", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        balao.pivot = new Vector2(0.5f, 0f);
        balao.sizeDelta = new Vector2(900f, 190f);

        TextMeshProUGUI fala = UIRapida.Texto(balao, "Pensamento", "", 40f, TextAlignmentOptions.Center, Color.white, new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.92f));
        fala.fontStyle = FontStyles.Italic;
        fala.textWrappingMode = TextWrappingModes.Normal;
        if (textoFala != null) fala.font = textoFala.font;

        // bolinhas do balao de pensamento (grande perto do balao, pequena perto da cabeca)
        RectTransform bolaGrande = NovaBolinha(canvas.transform, 30f);
        RectTransform bolaPequena = NovaBolinha(canvas.transform, 18f);

        Renderer r = p.GetComponent<Renderer>();
        float acumulado = 0f, contadorSom = 0f, espera = 0f;
        int visiveis = 0;
        bool digitando = true;

        while (true)
        {
            // acompanha a cabeca do Xomi
            Vector3 topo = p.transform.position;
            if (r != null) topo = new Vector3(r.bounds.center.x, r.bounds.max.y, topo.z);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, cam.WorldToScreenPoint(topo), camUI, out local);
            float meia = canvasRect.rect.width * 0.5f - 460f;
            balao.anchoredPosition = new Vector2(Mathf.Clamp(local.x, -meia, meia), local.y + 85f);
            bolaGrande.anchoredPosition = local + new Vector2(0f, 55f);
            bolaPequena.anchoredPosition = local + new Vector2(0f, 28f);

            if (digitando)
            {
                acumulado += Time.deltaTime;
                while (acumulado >= velocidadeTexto && visiveis < texto.Length)
                {
                    acumulado -= velocidadeTexto;
                    char letra = texto[visiveis++];
                    if (letra != ' ' && audioSource != null && somTeclado != null && contadorSom <= 0f)
                    {
                        audioSource.PlayOneShot(somTeclado);
                        contadorSom = intervaloSom;
                    }
                    contadorSom -= velocidadeTexto;
                }
                fala.text = texto.Substring(0, visiveis);
                if (visiveis >= texto.Length) digitando = false;
            }
            else
            {
                espera += Time.deltaTime;
                bool pular = espera > 0.3f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space));
                if (espera >= tempoEntreFalas || pular) break;
            }

            yield return null;
        }

        Destroy(canvas.gameObject);
    }

    RectTransform NovaBolinha(Transform pai, float tamanho)
    {
        GameObject borda = new GameObject("Bolinha", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        borda.transform.SetParent(pai, false);
        Image img = borda.GetComponent<Image>();
        img.color = new Color(0.82f, 0.55f, 1f, 1f);
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(tamanho, tamanho);

        GameObject miolo = new GameObject("Miolo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        miolo.transform.SetParent(borda.transform, false);
        Image im = miolo.GetComponent<Image>();
        im.color = new Color(0.07f, 0.04f, 0.13f, 1f);
        im.raycastTarget = false;
        RectTransform rm = im.rectTransform;
        rm.anchorMin = Vector2.zero;
        rm.anchorMax = Vector2.one;
        rm.offsetMin = new Vector2(4f, 4f);
        rm.offsetMax = new Vector2(-4f, -4f);
        return rt;
    }

    // Digita a opcao letra por letra, igual as falas
    IEnumerator DigitarOpcao(TMP_Text alvo, string texto)
    {
        alvo.text = "";
        float contadorSom = 0f;

        foreach (char letra in texto)
        {
            alvo.text += letra;

            if (letra != ' ' && audioSource != null && somTeclado != null)
            {
                if (contadorSom <= 0f)
                {
                    audioSource.PlayOneShot(somTeclado);
                    contadorSom = intervaloSom;
                }
            }
            contadorSom -= velocidadeTexto;

            yield return new WaitForSeconds(velocidadeTexto);
        }

        yield return new WaitForSeconds(0.2f);
    }

    IEnumerator DigitarTexto(Fala fala)
    {
        textoFala.text = "";

        // Qualquer fala que nao seja do Jogador e do Taison (NPC deste script)
        bool ehJogador = fala.quem == Quem.Jogador;
        Sprite[] faces = ehJogador ? rostosJogador : rostos;
        if (textoNome != null)
            textoNome.text = ehJogador ? nomeJogador : nomeTaison;

        if (rostoImagem != null) rostoImagem.enabled = faces.Length > 0;

        int spriteAtual = 0;
        float contadorSprite = 0f;
        float contadorSom = 0f;

        if (faces.Length > 0 && rostoImagem != null) rostoImagem.sprite = faces[0];

        foreach (char letra in fala.texto)
        {
            textoFala.text += letra;

            if (letra != ' ' && audioSource != null && somTeclado != null)
            {
                if (contadorSom <= 0f)
                {
                    audioSource.PlayOneShot(somTeclado);
                    contadorSom = intervaloSom;
                }
            }
            contadorSom -= velocidadeTexto;

            contadorSprite += velocidadeTexto;
            if (contadorSprite >= tempoCadaSprite && faces.Length > 1)
            {
                contadorSprite = 0f;
                spriteAtual = (spriteAtual + 1) % faces.Length;
                if (rostoImagem != null) rostoImagem.sprite = faces[spriteAtual];
            }

            yield return new WaitForSeconds(velocidadeTexto);
        }

        if (faces.Length > 0 && rostoImagem != null) rostoImagem.sprite = faces[0];

        yield return new WaitForSeconds(tempoEntreFalas);

        if (fala.daItemDepois) DarItem();
    }

    // Entrega o item de dinheiro (mesmo mecanismo da Tulipa) e mostra o aviso na tela
    void DarItem()
    {
        if (itemDinheiro == null)
        {
            Debug.LogWarning("DialogoTaison: uma fala esta marcada para dar item, mas 'Item Dinheiro' esta vazio.", this);
            return;
        }

        if (inventario == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) inventario = p.GetComponentInParent<IventarioJogador>();
            if (inventario == null) inventario = FindFirstObjectByType<IventarioJogador>();
        }

        if (inventario == null)
        {
            Debug.LogWarning("DialogoTaison: nao achei o IventarioJogador para entregar o dinheiro.", this);
            return;
        }

        if (inventario.AdicionarItem(itemDinheiro))
        {
            Canvas canvasAviso = caixaDialogo != null ? caixaDialogo.GetComponentInParent<Canvas>() : null;
            TMP_FontAsset fonteAviso = textoFala != null ? textoFala.font : null;
            PopupItemRecebido.Mostrar(itemDinheiro.SpriteItem, 1, canvasAviso, fonteAviso);
        }
        else
        {
            Debug.LogWarning("DialogoTaison: o inventario nao aceitou o dinheiro (cheio?).", this);
        }
    }

// Depois do Taison: um respiro, fade e vai direto para o senhorio (cena03), sem andar a rua de volta
    IEnumerator IrAoSenhorio()
    {
        if (caixaDialogo != null) caixaDialogo.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);
        CutsceneUtil.TravarXomi(true);
        yield return new WaitForSeconds(0.6f);

        TelaFade fade = TelaFade.Criar(0f);
        yield return StartCoroutine(fade.Animar(1f, tempoFadeVolta));

        Time.timeScale = 1f;
        SceneManager.LoadScene(cenaSenhorio);
    }

        // Depois da conversa: a seta guia volta, agora apontando para o Senhorio
    // O senhorio espera na cena03 (ver SaidaParaSenhorio e RetornoAoSenhorio).

void ArmarSenhorio()
    {
        // o senhorio fica na cena03: libera a saida de baixo e aponta a seta para ela
        EstadoXomi.VoltarAoSenhorio = true;
        MostrarSetaSenhorio();
    }

    void MostrarSetaSenhorio()
    {
        if (voltarDireto) return; // sem caminhada de volta, nao precisa da seta
        SetaGuia seta = setaGuia != null ? setaGuia.GetComponent<SetaGuia>() : FindFirstObjectByType<SetaGuia>(FindObjectsInactive.Include);
        if (seta == null) return;
        if (alvoSenhorio != null) seta.alvo = alvoSenhorio;
        seta.gameObject.SetActive(true);
    }
}

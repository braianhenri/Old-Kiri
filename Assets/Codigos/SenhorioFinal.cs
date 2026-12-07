using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Final da cena02: o Xomi volta ao senhorio e escolhe o que fazer com o dinheiro do Taison.
// Fica no objeto do senhorio (SpriteRenderer). O DialogoTaison arma isso quando a conversa/luta com o Taison termina.
public class SenhorioFinal : MonoBehaviour
{
    [Header("Quando comeca")]
    public bool armado = false;
    public float distanciaConversa = 3.5f;

    [Header("Sprites do senhorio")]
    public Sprite parado;
    public Sprite[] andandoBaixo;
    public float tempoFrame = 0.12f;

    [Header("Interface (mesma caixa do Taison)")]
    public GameObject caixaDialogo;
    public TMP_Text textoFala;
    public Image rostoImagem;
    public Sprite[] rostosSenhorio;
    public Sprite[] rostosJogador;

    [Header("Opcoes na tela")]
    public GameObject painelOpcoes;
    public Button[] botoesOpcao;
    public TMP_Text[] textosOpcao;
    public float larguraOpcao = 800f;
    public float alturaOpcao = 80f;
    public float espacoEntreOpcoes = 15f;
    public float margemDoXomi = 40f;
    public int tamanhoFonteOpcao = 40;

    [Header("Texto e som")]
    public float velocidadeTexto = 0.05f;
    public float tempoCadaSprite = 0.25f;
    public float tempoEntreFalas = 1.5f;
    public AudioSource audioSource;
    public AudioClip somTeclado;
    public float intervaloSom = 0.08f;

    [Header("Dinheiro do Taison")]
    [Tooltip("Parte do nome do item de dinheiro no inventario")]
    public string nomeItemDinheiro = "Dinheiro";

    [Header("Reacao ao que o Xomi fez com o Taison (so sabor, nao muda o final)")]
    [TextArea(1, 3)] public string falaSeVenceu = "Voltou inteiro e com cara de quem resolveu. Gosto disso.";
    [TextArea(1, 3)] public string falaSePerdeu = "Voltou todo amassado… um velho bêbado te deu uma surra?";
    [TextArea(1, 3)] public string falaSeFugiu = "Voltou correndo, né? Medroso.";

    [Header("Pensamento do Xomi antes dos creditos (final do 'Nada nao')")]
    [TextArea(1, 3)] public string[] pensamentoFinalCalado = new string[]
    {
        "Ele não mentiu. Eu sei que não.",
        "Mas eu fiquei calado."
    };

    [Header("Levar o Xomi pela mao")]
    public float velocidadeChegada = 6f;
    public float velocidadeLevar = 5f;
    public float tempoLevar = 2.5f;
    [Tooltip("Onde o Xomi fica em relacao ao senhorio enquanto e levado")]
    public Vector2 posicaoXomiAoLado = new Vector2(-1.9f, -0.2f);

    [Header("Fim do jogo")]
    public FinalJogo finalJogo;
    public SetaGuia setaGuia;

    SpriteRenderer sr;
    Transform xomi;
    Canvas canvasOpcoes;
    bool iniciou;
    bool mostrandoOpcoes;
    int totalOpcoes;
    int escolha = -1;

    Sprite[] animAtual;
    bool animando;
    int frame;
    float tFrame;

    public void Armar() { armado = true; }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (sr != null && parado != null) sr.sprite = parado;
        if (caixaDialogo != null) caixaDialogo.SetActive(false);
        if (painelOpcoes != null) painelOpcoes.SetActive(false);

        // caixa de fala padrao (mesmo layout da Alana)
        UIRapida.CaixaDeFala ui = UIRapida.CaixaPadrao();
        caixaDialogo = ui.caixa; textoFala = ui.fala; rostoImagem = ui.rosto;
    }

    void Update()
    {
        if (animando && animAtual != null && animAtual.Length > 0 && sr != null)
        {
            tFrame += Time.deltaTime;
            if (tFrame >= tempoFrame)
            {
                tFrame = 0f;
                frame = (frame + 1) % animAtual.Length;
                sr.sprite = animAtual[frame];
            }
        }

        if (!armado || iniciou) return;
        if (xomi == null) xomi = CutsceneUtil.AcharXomi();
        if (xomi == null) return;

        if (Vector2.Distance(xomi.position, transform.position) <= distanciaConversa)
        {
            iniciou = true;
            StartCoroutine(Cena());
        }
    }

    void LateUpdate()
    {
        if (mostrandoOpcoes) SeguirXomi();
    }

    void Andar(Sprite[] frames)
    {
        animAtual = frames;
        animando = frames != null && frames.Length > 0 && sr != null;
        frame = 0;
        tFrame = 0f;
        if (animando) sr.sprite = frames[0];
    }

    void Parar()
    {
        animando = false;
        if (sr != null && parado != null) sr.sprite = parado;
    }

    // ---------- dinheiro ----------

    int AcharDinheiro()
    {
        for (int i = 0; i < EstadoXomi.Itens.Length; i++)
        {
            DadosItem item = EstadoXomi.Itens[i];
            if (item != null && EstadoXomi.Quantidades[i] > 0 &&
                item.Nome.IndexOf(nomeItemDinheiro, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return -1;
    }

    void TirarDinheiro()
    {
        int i = AcharDinheiro();
        if (i < 0) return;
        EstadoXomi.Quantidades[i] = 0;
        EstadoXomi.Itens[i] = null;
    }

string ReacaoLuta()
    {
        if (EstadoXomi.LutaTaison == 1) return falaSeVenceu;
        if (EstadoXomi.LutaTaison == 2) return falaSePerdeu;
        if (EstadoXomi.LutaTaison == 3) return falaSeFugiu;
        return "";
    }

        // ---------- conversa ----------

    IEnumerator Cena()
    {
        if (setaGuia != null) setaGuia.gameObject.SetActive(false);
        CutsceneUtil.TravarXomi(true);
        CutsceneUtil.XomiOlhar(false);
        yield return new WaitForSeconds(0.3f);

// o senhorio comenta como foi a luta com o Taison (se houve)
        string reacao = ReacaoLuta();
        if (!string.IsNullOrEmpty(reacao)) yield return StartCoroutine(Falar(false, reacao));

                // opcao 1 so existe se o Xomi realmente tem o dinheiro
        List<string> textos = new List<string>();
        List<int> caminhos = new List<int>();
        if (AcharDinheiro() >= 0)
        {
            textos.Add("Toma, ta aqui seu dinheiro");
            caminhos.Add(0);
        }
        textos.Add("Infelizmente não consegui pegar…");
        caminhos.Add(1);
        textos.Add("Seu senhorio… a gente precisa falar sobre o Taison…");
        caminhos.Add(2);

        yield return StartCoroutine(Escolher(textos));
        int caminho = caminhos[escolha];
        yield return StartCoroutine(Falar(true, textos[escolha]));

        if (caminho == 0) yield return StartCoroutine(FinalEntrega());
        else if (caminho == 1) yield return StartCoroutine(FinalNaoPegou());
        else yield return StartCoroutine(ConversaTaison());
    }

    // Entregou o dinheiro: convite de emprego -> primeiro final
    IEnumerator FinalEntrega()
    {
        TirarDinheiro();

        yield return StartCoroutine(Falar(false, "Boa muleque, aparentemente se tem dom pra isso, oq acha de trabalhar para mim?"));

        List<string> op = new List<string> { "Sim", "Não" };
        yield return StartCoroutine(Escolher(op));
        int r = escolha;
        yield return StartCoroutine(Falar(true, op[r]));

        yield return StartCoroutine(Falar(false, "HAHAHAHAHAHA"));
        if (r == 1) yield return StartCoroutine(Falar(false, "Como se você tivesse escolha"));

        caixaDialogo.SetActive(false);
        yield return StartCoroutine(Levar());
    }

    // Nao pegou o dinheiro: senhorio xinga e o Xomi fica livre para descer ate o caminhao-pipa
    IEnumerator FinalNaoPegou()
    {
        yield return StartCoroutine(Falar(false, "P*t@ que P%riu em, mas é um incompetente mesmo, igual todos aqui"));
        caixaDialogo.SetActive(false);
        LiberarParaCaminhao();
    }

    IEnumerator ConversaTaison()
    {
        yield return StartCoroutine(Falar(false, "A, aquele velho bebado?"));
        yield return StartCoroutine(Falar(false, "ele é só um louco, marginal e vagabundo que quer nada da vida"));
        yield return StartCoroutine(Falar(false, "Fica inventando história pra se fazer de coitado"));
        yield return StartCoroutine(Falar(false, "Se fazendo de vitima como sempre… todos eles são assim"));
        yield return StartCoroutine(Falar(false, "Oque ele te falou??"));

        List<string> op = new List<string>
        {
            "Nada não…só tava curioso",
            "Vc não ta sendo meio preconceituoso?",
            "..."
        };
        yield return StartCoroutine(Escolher(op));
        int r = escolha;
        yield return StartCoroutine(Falar(true, op[r]));

        if (r == 1)
        {
            yield return StartCoroutine(Falar(false, "..."));
            yield return StartCoroutine(Falar(false, "HAHAHAHAHAAHAH"));
            yield return StartCoroutine(Falar(false, "Muito engraçado sua piada, saia da minha frente antes que eu me arrependa de falar com você"));
            caixaDialogo.SetActive(false);
            LiberarParaCaminhao();
        }
        else
        {
            yield return StartCoroutine(Falar(false, "Foi oq eu pensei"));
            if (pensamentoFinalCalado != null)
                foreach (string pensamento in pensamentoFinalCalado)
                    yield return StartCoroutine(Falar(true, pensamento));
            caixaDialogo.SetActive(false);
            if (finalJogo != null) finalJogo.IniciarCreditos(false);
            else Debug.LogWarning("SenhorioFinal: 'Final Jogo' esta vazio, os creditos nao vao subir.", this);
        }
    }

    // Xomi volta a andar; a seta guia aponta para o caminhao-pipa (gatilho do FinalJogo)
    void LiberarParaCaminhao()
    {
        CutsceneUtil.TravarXomi(false);
        if (finalJogo == null)
        {
            Debug.LogWarning("SenhorioFinal: 'Final Jogo' esta vazio, o caminhao-pipa nao vai aparecer.", this);
            return;
        }
        finalJogo.Armar();
        if (setaGuia != null)
        {
            setaGuia.alvo = finalJogo.transform;
            setaGuia.gameObject.SetActive(true);
        }
    }

    // O senhorio pega o Xomi pela mao, os dois descem juntos e sobem os creditos
    IEnumerator Levar()
    {
        if (xomi == null) xomi = CutsceneUtil.AcharXomi();

        Rigidbody2D rbx = xomi.GetComponent<Rigidbody2D>();
        if (rbx != null) { rbx.velocity = Vector2.zero; rbx.bodyType = RigidbodyType2D.Kinematic; }
        foreach (Collider2D c in xomi.GetComponents<Collider2D>()) c.enabled = false;
        CutsceneUtil.XomiOlhar(false);
        Animator ax = xomi.GetComponent<Animator>();

        // senhorio chega ao lado do Xomi
        Andar(andandoBaixo);
        Vector3 destino = xomi.position - (Vector3)posicaoXomiAoLado;
        destino.z = transform.position.z;
        while ((destino - transform.position).magnitude > 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, destino, velocidadeChegada * Time.deltaTime);
            yield return null;
        }

        // os dois descem juntos
        if (ax != null) ax.SetBool("Andando", true);
        float t = 0f;
        while (t < tempoLevar)
        {
            Vector3 passo = Vector3.down * velocidadeLevar * Time.deltaTime;
            xomi.position += passo;
            transform.position += passo;
            t += Time.deltaTime;
            yield return null;
        }
        if (ax != null) ax.SetBool("Andando", false);
        Parar();
        yield return new WaitForSeconds(0.8f);

        if (finalJogo != null) finalJogo.IniciarCreditos(false);
        else Debug.LogWarning("SenhorioFinal: 'Final Jogo' esta vazio, os creditos nao vao subir.", this);
    }

    IEnumerator Falar(bool jogador, string texto)
    {
        if (!caixaDialogo.activeSelf) caixaDialogo.SetActive(true);
        textoFala.text = "";
        UIRapida.DefinirNome(jogador ? "Xomi" : "Senhorio");
        Sprite[] faces = jogador ? rostosJogador : rostosSenhorio;
        bool temFace = faces != null && faces.Length > 0;
        if (rostoImagem != null)
        {
            rostoImagem.enabled = temFace;
            if (temFace) rostoImagem.sprite = faces[0];
        }

        int atual = 0;
        float cSprite = 0f;
        float cSom = 0f;
        foreach (char letra in texto)
        {
            textoFala.text += letra;

            if (letra != ' ' && audioSource != null && somTeclado != null && cSom <= 0f)
            {
                audioSource.PlayOneShot(somTeclado);
                cSom = intervaloSom;
            }
            cSom -= velocidadeTexto;

            cSprite += velocidadeTexto;
            if (cSprite >= tempoCadaSprite && temFace && faces.Length > 1)
            {
                cSprite = 0f;
                atual = (atual + 1) % faces.Length;
                if (rostoImagem != null) rostoImagem.sprite = faces[atual];
            }
            yield return new WaitForSeconds(velocidadeTexto);
        }

        if (temFace && rostoImagem != null) rostoImagem.sprite = faces[0];
        yield return new WaitForSeconds(tempoEntreFalas);
    }

    // ---------- opcoes (mesmo visual do Taison) ----------

    IEnumerator Escolher(List<string> textos)
    {
        escolha = -1;

        // Caixa de opcoes padrao (mesmo layout da Alana); a caixa de fala continua com a ultima fala
        string[] lista = textos.ToArray();
        RectTransform areaOpcoes;
        GameObject caixaOpcoes = UIRapida.CaixaOpcoes(lista, out areaOpcoes);
        MenuRapido menu = MenuRapido.Criar(areaOpcoes, lista.Length, 38f);
        yield return StartCoroutine(menu.Escolher(lista, false));
        escolha = menu.Escolha;
        Destroy(caixaOpcoes);

        caixaDialogo.SetActive(true);
    }

    IEnumerator DigitarOpcao(TMP_Text alvo, string texto)
    {
        alvo.text = "";
        float cSom = 0f;
        foreach (char letra in texto)
        {
            alvo.text += letra;
            if (letra != ' ' && audioSource != null && somTeclado != null && cSom <= 0f)
            {
                audioSource.PlayOneShot(somTeclado);
                cSom = intervaloSom;
            }
            cSom -= velocidadeTexto;
            yield return new WaitForSeconds(velocidadeTexto);
        }
        yield return new WaitForSeconds(0.2f);
    }

    Transform PainelDaOpcao(int i)
    {
        Transform pai = botoesOpcao[i].transform.parent;
        return (pai != null && pai != painelOpcoes.transform) ? pai : null;
    }

    void PrepararLayoutOpcoes()
    {
        for (int i = 0; i < botoesOpcao.Length && i < textosOpcao.Length; i++)
        {
            RectTransform painel = PainelDaOpcao(i) as RectTransform;
            if (painel == null) continue;

            painel.pivot = new Vector2(1f, 0.5f);
            painel.sizeDelta = new Vector2(larguraOpcao, alturaOpcao);

            RectTransform botao = botoesOpcao[i].transform as RectTransform;
            botao.anchorMin = Vector2.zero;
            botao.anchorMax = Vector2.one;
            botao.offsetMin = Vector2.zero;
            botao.offsetMax = Vector2.zero;
            botao.SetAsFirstSibling();

            RectTransform texto = textosOpcao[i].rectTransform;
            texto.SetParent(painel, false);
            texto.anchorMin = Vector2.zero;
            texto.anchorMax = Vector2.one;
            texto.offsetMin = new Vector2(20f, 5f);
            texto.offsetMax = new Vector2(-20f, -5f);
            texto.SetAsLastSibling();
            textosOpcao[i].alignment = TextAlignmentOptions.MidlineLeft;
            textosOpcao[i].fontSize = tamanhoFonteOpcao;
            textosOpcao[i].raycastTarget = false;
        }
    }

    void SeguirXomi()
    {
        if (xomi == null) xomi = CutsceneUtil.AcharXomi();
        if (xomi == null || painelOpcoes == null) return;
        if (canvasOpcoes == null) canvasOpcoes = painelOpcoes.GetComponentInParent<Canvas>();
        Camera cam = Camera.main;
        if (cam == null) return;

        float escala = canvasOpcoes != null ? canvasOpcoes.scaleFactor : 1f;

        Vector3 ponto = xomi.position;
        Renderer r = xomi.GetComponent<Renderer>();
        if (r != null) ponto = new Vector3(r.bounds.min.x, r.bounds.center.y, xomi.position.z);

        Vector3 tela = cam.WorldToScreenPoint(ponto);
        float x = Mathf.Max(tela.x - margemDoXomi * escala, (larguraOpcao + 10f) * escala);

        float passo = (alturaOpcao + espacoEntreOpcoes) * escala;
        float topo = tela.y + (totalOpcoes - 1) * 0.5f * passo;

        for (int i = 0; i < totalOpcoes; i++)
        {
            Transform painel = PainelDaOpcao(i);
            if (painel != null) painel.position = new Vector3(x, topo - i * passo, 0f);
        }
    }
}

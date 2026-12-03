using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Modo de batalha contra o rato, direto na cena (sem trocar de cena).
// Fade para preto, tela de batalha criada por codigo, turnos: Atacar / Itens / Fugir.
// No turno do rato, DESVIE apertando uma seta ou Espaco na hora certa.
// Quem inicia e o ContatoRato (quando o Xomi encosta no rato).
public class BatalhaRato : MonoBehaviour
{
    public static bool EmBatalha { get; private set; }

    private string nomeInimigo = "Rato";
    private int vidaMax = 30;
    private int vida = 30;
    private int danoInimigo = 6;
    private float precisaoInimigo = 0.8f;
    private Sprite spriteInimigo;
    private Sprite[] spritesAtaque; // quadros da animacao do rato atacando (opcional)

    private bool flipInimigo;
    private GameObject objetoRato;
    private System.Action<ResultadoBatalha> aoTerminar;

    private AtributosJogador atrib;
    private float escalaAnterior = 1f;
    private readonly List<MonoBehaviour> desligados = new List<MonoBehaviour>();

    private Canvas canvas;
    private RectTransform raiz;
    private RectTransform imagemRato;
    private RectTransform barraRato;
    private RectTransform barraXomi;
    private TMP_Text textoRato;
    private TMP_Text textoXomi;
    private TMP_Text textoMensagem;
    private Image flash;
    private MenuRapido menu;

    private bool itemUsado;
    private bool fugiu;

public static void Iniciar(GameObject rato, Sprite sprite, bool flipX, string nome, int vida, int dano, float precisao, System.Action<ResultadoBatalha> aoTerminar, Sprite[] ataque = null)
    {
        if (EmBatalha) return;

        GameObject go = new GameObject("BatalhaRato (automatico)");
        BatalhaRato b = go.AddComponent<BatalhaRato>();
        b.objetoRato = rato;
        b.spriteInimigo = sprite;
        b.spritesAtaque = ataque;
        b.flipInimigo = flipX;
        b.nomeInimigo = string.IsNullOrEmpty(nome) ? "Rato" : nome;
        b.vidaMax = Mathf.Max(1, vida);
        b.vida = b.vidaMax;
        b.danoInimigo = Mathf.Max(1, dano);
        b.precisaoInimigo = Mathf.Clamp01(precisao);
        b.aoTerminar = aoTerminar;

        EmBatalha = true;
        b.StartCoroutine(b.Rodar());
    }

    private void OnDestroy()
    {
        EmBatalha = false;
    }

    // ================= fluxo principal =================

    private IEnumerator Rodar()
    {
        escalaAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;

        Transform xomi = CutsceneUtil.AcharXomi();
        if (xomi != null) atrib = xomi.GetComponent<AtributosJogador>();

        CutsceneUtil.TravarXomi(true);
        TravarOutros(true);
        Time.timeScale = 0f;

        AudioSource somRato = objetoRato != null ? objetoRato.GetComponent<AudioSource>() : null;
        if (somRato != null) somRato.Pause();

        TelaFade fade = TelaFade.Criar(0f);
        yield return StartCoroutine(fade.Animar(1f, 0.45f));
        ConstruirUI();
        yield return StartCoroutine(fade.Animar(0f, 0.45f));
        Destroy(fade.grupo.gameObject);

        ResultadoBatalha resultado = ResultadoBatalha.Nenhum;

        Mensagem(nomeInimigo + " selvagem apareceu!");
        yield return new WaitForSecondsRealtime(1.6f);

        while (resultado == ResultadoBatalha.Nenhum)
        {
            // ---------- turno do jogador ----------
            bool gastouTurno = false;
            while (!gastouTurno)
            {
                Mensagem("O que Xomi vai fazer?");
                yield return StartCoroutine(menu.Escolher(new string[] { "Atacar", "Itens", "Fugir" }, false));

                int escolha = menu.Escolha;
                if (escolha == 0)
                {
                    yield return StartCoroutine(AtaqueJogador());
                    gastouTurno = true;
                }
                else if (escolha == 1)
                {
                    yield return StartCoroutine(MenuItens());
                    gastouTurno = itemUsado;
                }
                else if (escolha == 2)
                {
                    yield return StartCoroutine(TentarFugir());
                    gastouTurno = true;
                }
            }

            if (fugiu) { resultado = ResultadoBatalha.Fuga; break; }
            if (vida <= 0) { resultado = ResultadoBatalha.Vitoria; break; }

            // ---------- turno do rato ----------
            yield return StartCoroutine(TurnoInimigo());
            if (VidaJogador.Atual <= 0) resultado = ResultadoBatalha.Derrota;
        }

        // ---------- fim ----------
        switch (resultado)
        {
            case ResultadoBatalha.Vitoria: Mensagem(nomeInimigo + " fugiu assustado. Vitória!"); break;
            case ResultadoBatalha.Derrota: Mensagem("Xomi desabou... Derrota."); break;
            default: Mensagem("Xomi escapou do " + nomeInimigo.ToLower() + "."); break;
        }
        yield return new WaitForSecondsRealtime(2f);

        TelaFade saida = TelaFade.Criar(0f);
        yield return StartCoroutine(saida.Animar(1f, 0.5f));

        if (canvas != null) Destroy(canvas.gameObject);

        if (resultado == ResultadoBatalha.Derrota) VidaJogador.Definir(VidaJogador.Maxima); // volta de pe, com a vida cheia

        if (objetoRato != null)
        {
            if (resultado == ResultadoBatalha.Fuga)
            {
                if (somRato != null) somRato.UnPause();
            }
            else
            {
                if (somRato != null) somRato.Stop();
                objetoRato.SetActive(false);
            }
        }

        Time.timeScale = escalaAnterior;
        TravarOutros(false);
        CutsceneUtil.TravarXomi(false);
        EmBatalha = false;

        yield return StartCoroutine(saida.Animar(0f, 0.5f));
        Destroy(saida.grupo.gameObject);

        if (aoTerminar != null) aoTerminar(resultado);
        Destroy(gameObject);
    }

    // Inventario (Q) e pausa nao podem abrir no meio da batalha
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

    // ================= acoes =================

    private float SorteJogador()
    {
        return (atrib != null && atrib.atributos != null) ? atrib.atributos.sorte : 0f;
    }

    private IEnumerator AtaqueJogador()
    {
        Mensagem("Xomi ataca " + nomeInimigo + "!");
        yield return new WaitForSecondsRealtime(0.5f);

        float sorte = SorteJogador();
        if (Random.value > Mathf.Clamp01(0.9f + sorte * 0.005f))
        {
            Mensagem("Errou! " + nomeInimigo + " desviou.");
            yield return StartCoroutine(Esquivar());
            yield return new WaitForSecondsRealtime(0.5f);
            yield break;
        }

        int ataque = atrib != null ? atrib.Ataque() : 10;
        float dano = ataque * Random.Range(0.9f, 1.1f);
        bool critico = Random.value < 0.1f + sorte * 0.02f;
        if (critico) dano *= 1.5f;
        int danoFinal = Mathf.Max(1, Mathf.RoundToInt(dano));

        vida = Mathf.Max(0, vida - danoFinal);
        Mensagem((critico ? "Golpe crítico! " : "") + "Acertou " + nomeInimigo + ": " + danoFinal + " de dano.");
        yield return StartCoroutine(Tremer(imagemRato, 0.3f, 18f));
        yield return new WaitForSecondsRealtime(0.5f);
    }

    private IEnumerator Esquivar()
    {
        Vector2 origem = imagemRato.anchoredPosition;
        float lado = Random.value < 0.5f ? -1f : 1f;
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI);
            imagemRato.anchoredPosition = origem + new Vector2(lado * 120f * k, 0f);
            yield return null;
        }
        imagemRato.anchoredPosition = origem;
    }

    private IEnumerator TentarFugir()
    {
        Mensagem("Xomi tenta fugir...");
        yield return new WaitForSecondsRealtime(0.8f);

        if (Random.value < Mathf.Clamp01(0.7f + SorteJogador() * 0.01f))
        {
            fugiu = true;
        }
        else
        {
            Mensagem("Não deu certo! " + nomeInimigo + " bloqueou o caminho.");
            yield return new WaitForSecondsRealtime(1f);
        }
    }

    private IEnumerator MenuItens()
    {
        itemUsado = false;

        List<int> slots = new List<int>();
        List<string> rotulos = new List<string>();
        for (int i = 0; i < EstadoXomi.Itens.Length; i++)
        {
            if (EstadoXomi.Itens[i] == null) continue;
            slots.Add(i);
            rotulos.Add(IventarioJogador.NomeDoItem(EstadoXomi.Itens[i]) + " (" + EstadoXomi.Quantidades[i] + "x)");
        }

        if (slots.Count == 0)
        {
            Mensagem("Xomi não tem nenhum item.");
            yield return new WaitForSecondsRealtime(1.2f);
            yield break;
        }

        Mensagem("Qual item usar?  (Esc volta)");
        yield return StartCoroutine(menu.Escolher(rotulos.ToArray(), true));
        if (menu.Escolha < 0) yield break;

        int slot = slots[menu.Escolha];
        DadosItem item = EstadoXomi.Itens[slot];
        string nome = IventarioJogador.NomeDoItem(item);

        bool cura = item.Caracteristica == CaracteristicaItem.RecuperarVida || item.Caracteristica == CaracteristicaItem.Vida;

        if (item.Caracteristica == CaracteristicaItem.Nenhuma || item.Valor == 0)
        {
            Mensagem(nome + " não pode ser usado.");
            yield return new WaitForSecondsRealtime(1.2f);
            yield break;
        }
        if (cura && VidaJogador.EstaCheia)
        {
            Mensagem("A vida de Xomi já está cheia.");
            yield return new WaitForSecondsRealtime(1.2f);
            yield break;
        }
        if (!cura && (atrib == null || atrib.atributos == null))
        {
            Mensagem("Xomi não consegue usar isso agora.");
            yield return new WaitForSecondsRealtime(1.2f);
            yield break;
        }

        if (cura)
        {
            int curou = VidaJogador.Curar(item.Valor);
            Mensagem("Xomi usa " + nome + " e recupera " + curou + " de vida.");
        }
        else
        {
            int total = atrib.atributos.Somar(item.Caracteristica, item.Valor);
            Mensagem("Xomi usa " + nome + ": " + item.Valor.ToString("+#;-#") + " (agora " + total + ").");
        }

        EstadoXomi.Quantidades[slot]--;
        if (EstadoXomi.Quantidades[slot] <= 0)
        {
            EstadoXomi.Quantidades[slot] = 0;
            EstadoXomi.Itens[slot] = null;
        }

        itemUsado = true;
        yield return new WaitForSecondsRealtime(1.2f);
    }

private IEnumerator TurnoInimigo()
    {
        Mensagem(nomeInimigo + " avança sobre Xomi!");
        yield return new WaitForSecondsRealtime(0.6f);

        Mensagem("DESVIE agora: aperte uma seta ou Espaço!");
        bool desviou = false;
        float t = 0f;
        Vector2 origem = imagemRato.anchoredPosition;

        Image imgRato = imagemRato.GetComponent<Image>();
        bool temAnim = imgRato != null && spritesAtaque != null && spritesAtaque.Length > 0;
        float lado = flipInimigo ? -1f : 1f;
        int quadroAtual = -1;

        while (t < 0.8f)
        {
            t += Time.unscaledDeltaTime;
            if (!desviou && (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) ||
                             Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                             Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.Space)))
            {
                desviou = true;
            }

            // o rato se encolhe e salta para cima do jogador, passando pelos quadros do ataque
            float k = Mathf.Clamp01(t / 0.8f);
            if (temAnim)
            {
                int q = Mathf.Min(spritesAtaque.Length - 1, (int)(k * spritesAtaque.Length));
                if (q != quadroAtual)
                {
                    quadroAtual = q;
                    if (spritesAtaque[q] != null) imgRato.sprite = spritesAtaque[q];
                }
            }

            float escala = 1f + 0.35f * k * k;
            imagemRato.localScale = new Vector3(lado * escala, escala, 1f);
            imagemRato.anchoredPosition = origem + new Vector2(0f, -60f * k * k);
            yield return null;
        }
        imagemRato.localScale = new Vector3(lado, 1f, 1f);
        imagemRato.anchoredPosition = origem;

        if (desviou)
        {
            Mensagem("Xomi desviou do golpe!");
        }
        else if (Random.value > precisaoInimigo)
        {
            Mensagem(nomeInimigo + " errou o bote!");
        }
        else
        {
            int defesa = (atrib != null && atrib.atributos != null) ? atrib.atributos.defesa : 0;
            int dano = Mathf.Max(1, danoInimigo + Random.Range(-1, 2) - defesa);
            VidaJogador.Definir(VidaJogador.Atual - dano);
            Mensagem(nomeInimigo + " mordeu Xomi! -" + dano + " de vida.");
            yield return StartCoroutine(PulsoDeDano());
        }

        if (temAnim) imgRato.sprite = spriteInimigo; // volta a pose normal
        yield return new WaitForSecondsRealtime(0.9f);
    }

    // ================= efeitos =================

    private IEnumerator Tremer(RectTransform alvo, float duracao, float forca)
    {
        Vector2 origem = alvo.anchoredPosition;
        float t = 0f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / duracao);
            alvo.anchoredPosition = origem + new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * forca * k;
            yield return null;
        }
        alvo.anchoredPosition = origem;
    }

    private IEnumerator PulsoDeDano()
    {
        float t = 0f;
        const float duracao = 0.35f;
        while (t < duracao)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / duracao);
            if (flash != null) flash.color = new Color(0.7f, 0.1f, 0.25f, 0.45f * k);
            raiz.anchoredPosition = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 12f * k;
            yield return null;
        }
        if (flash != null) flash.color = new Color(0.7f, 0.1f, 0.25f, 0f);
        raiz.anchoredPosition = Vector2.zero;
    }

    private void Mensagem(string texto)
    {
        if (textoMensagem != null) textoMensagem.text = texto;
    }

    private void Update()
    {
        if (canvas == null) return;

        float fr = vidaMax > 0 ? Mathf.Clamp01((float)vida / vidaMax) : 0f;
        float fx = VidaJogador.Maxima > 0 ? Mathf.Clamp01((float)VidaJogador.Atual / VidaJogador.Maxima) : 0f;

        AjustarBarra(barraRato, fr);
        AjustarBarra(barraXomi, fx);

        if (textoRato != null) textoRato.text = nomeInimigo + "   " + vida + "/" + vidaMax;
        if (textoXomi != null) textoXomi.text = "Xomi   " + VidaJogador.Atual + "/" + VidaJogador.Maxima;
    }

    private static void AjustarBarra(RectTransform barra, float alvo)
    {
        if (barra == null) return;
        float atual = barra.anchorMax.x;
        atual = Mathf.MoveTowards(atual, alvo, Time.unscaledDeltaTime * 0.8f);
        barra.anchorMax = new Vector2(atual, 1f);
    }

    // ================= interface =================

    private void ConstruirUI()
    {
        canvas = UIRapida.CriarCanvas("BatalhaRato (UI)", 4000);

        raiz = UIRapida.Painel(canvas.transform, "Raiz", new Color(0.04f, 0.03f, 0.08f, 1f), Vector2.zero, Vector2.one, true);

        // chao
        UIRapida.Painel(raiz, "Chao", new Color(0.09f, 0.07f, 0.14f, 1f), new Vector2(0f, 0.30f), new Vector2(1f, 0.40f));

        // rato
        GameObject goRato = new GameObject("Rato", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        goRato.transform.SetParent(raiz, false);
        Image imgRato = goRato.GetComponent<Image>();
        imgRato.sprite = spriteInimigo;
        imgRato.preserveAspect = true;
        imgRato.raycastTarget = false;
        imagemRato = goRato.GetComponent<RectTransform>();
        UIRapida.Esticar(imagemRato, new Vector2(0.34f, 0.36f), new Vector2(0.66f, 0.86f));
        if (flipInimigo) imagemRato.localScale = new Vector3(-1f, 1f, 1f);

        // vida do rato (topo)
        textoRato = UIRapida.Texto(raiz, "NomeRato", nomeInimigo, 44f, TextAlignmentOptions.Center, Color.white, new Vector2(0.3f, 0.925f), new Vector2(0.7f, 0.99f));
        RectTransform fundoRato = UIRapida.Painel(raiz, "BarraRato_Fundo", new Color(0.2f, 0.2f, 0.25f, 1f), new Vector2(0.34f, 0.89f), new Vector2(0.66f, 0.92f));
        barraRato = UIRapida.Painel(fundoRato, "BarraRato", new Color(0.85f, 0.25f, 0.3f, 1f), Vector2.zero, Vector2.one);

        // vida do Xomi
        textoXomi = UIRapida.Texto(raiz, "NomeXomi", "Xomi", 40f, TextAlignmentOptions.MidlineLeft, Color.white, new Vector2(0.04f, 0.335f), new Vector2(0.4f, 0.39f));
        RectTransform fundoXomi = UIRapida.Painel(raiz, "BarraXomi_Fundo", new Color(0.2f, 0.2f, 0.25f, 1f), new Vector2(0.04f, 0.31f), new Vector2(0.34f, 0.335f));
        barraXomi = UIRapida.Painel(fundoXomi, "BarraXomi", new Color(0.35f, 0.8f, 0.45f, 1f), Vector2.zero, Vector2.one);

        // caixa de mensagem e menu
        RectTransform caixaMsg = UIRapida.Caixa(raiz, "CaixaMensagem", new Vector2(0.04f, 0.04f), new Vector2(0.64f, 0.29f));
        textoMensagem = UIRapida.Texto(caixaMsg, "Mensagem", "", 40f, TextAlignmentOptions.TopLeft, Color.white, Vector2.zero, Vector2.one);
        textoMensagem.rectTransform.offsetMin = new Vector2(28f, 18f);
        textoMensagem.rectTransform.offsetMax = new Vector2(-28f, -18f);

        RectTransform caixaMenu = UIRapida.Caixa(raiz, "CaixaMenu", new Vector2(0.67f, 0.04f), new Vector2(0.96f, 0.29f));
        RectTransform areaMenu = UIRapida.Painel(caixaMenu, "AreaMenu", new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
        areaMenu.offsetMin = new Vector2(10f, 10f);
        areaMenu.offsetMax = new Vector2(-10f, -10f);
        menu = MenuRapido.Criar(areaMenu, 4, 42f);

        // flash de dano (por cima de tudo)
        RectTransform rf = UIRapida.Painel(raiz, "Flash", new Color(0.7f, 0.1f, 0.25f, 0f), Vector2.zero, Vector2.one);
        flash = rf.GetComponent<Image>();
        barraRato.anchorMax = new Vector2(1f, 1f);
        barraXomi.anchorMax = new Vector2(Mathf.Clamp01((float)VidaJogador.Atual / Mathf.Max(1, VidaJogador.Maxima)), 1f);
    }
}

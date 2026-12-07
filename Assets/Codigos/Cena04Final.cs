using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Cena04: o Xomi explora o bairro livremente, conversa com os moradores (E) e ve a realidade da fila do caminhao-pipa.
// Depois de ouvir moradores suficientes e chegar perto do caminhao, o jogo acaba (creditos).
public class Cena04Final : MonoBehaviour
{
    [Header("Conversas")]
    public float distanciaInteracao = 2.8f;
    public KeyCode teclaInteracao = KeyCode.E;
    [Tooltip("Quantos moradores diferentes o Xomi precisa ouvir antes do fim liberar")]
    public int conversasParaFim = 6;

    [Header("Fim")]
    [Tooltip("Ponto perto do caminhao-pipa. Com conversas suficientes, chegar aqui encerra o jogo.")]
    public Transform pontoFim;
    public float raioFim = 3.5f;
    [TextArea(2, 4)] public string[] falasFinais;
    public FinalJogo finalJogo;
    public float tempoFadeEntrada = 1.5f;

    [Header("Interface (mesma caixa dos outros dialogos)")]
    public GameObject caixaDialogo;
    public TMP_Text textoFala;
    public Image rostoImagem;
    public Sprite[] rostosJogador;

    [Header("Texto e som")]
    public float velocidadeTexto = 0.04f;
    public float tempoCadaSprite = 0.25f;
    public float tempoEntreFalas = 1.4f;
    public AudioSource audioSource;
    public AudioClip somTeclado;
    public float intervaloSom = 0.08f;

    Transform xomi;
    MoradorFala[] moradores;
    HashSet<MoradorFala> ouvidos = new HashSet<MoradorFala>();
    MoradorFala proximo;
    bool ocupado;
    TMP_Text hud;
    TMP_Text dica;

    [Header("Icone da tecla E")]
    [Tooltip("Objeto com o sprite da tecla E (o mesmo icone da cena do Taison). Aparece acima do morador mais proximo.")]
    public Transform iconeE;

    IEnumerator Start()
    {
        // Sem icone ligado na cena: usa o prefab Assets/Resources/IconeTeclaE (o mesmo E da cena do Taison)
        if (iconeE == null)
        {
            GameObject prefabIcone = Resources.Load<GameObject>("IconeTeclaE");
            if (prefabIcone != null)
            {
                GameObject inst = Instantiate(prefabIcone);
                inst.name = "IconeTeclaE";
                inst.SetActive(false);
                iconeE = inst.transform;
            }
        }

        if (caixaDialogo != null) caixaDialogo.SetActive(false);
        moradores = FindObjectsByType<MoradorFala>(FindObjectsSortMode.None);
        CriarHud();
        AtualizarHud();

        // caixa de fala padrao (mesmo layout da Alana)
        UIRapida.CaixaDeFala ui = UIRapida.CaixaPadrao();
        caixaDialogo = ui.caixa; textoFala = ui.fala; rostoImagem = ui.rosto;

        TelaFade fade = TelaFade.Criar(1f);
        ocupado = true;
        CutsceneUtil.TravarXomi(true);
        yield return null;
        yield return StartCoroutine(fade.Animar(0f, tempoFadeEntrada));
        CutsceneUtil.TravarXomi(false);
        ocupado = false;
    }

    void Update()
    {
        if (ocupado) { MostrarIcone(null); return; }
        if (xomi == null) xomi = CutsceneUtil.AcharXomi();
        if (xomi == null) return;

        // fim: conversas suficientes + chegar perto do caminhao
        if (pontoFim != null && ouvidos.Count >= conversasParaFim &&
            Vector2.Distance(xomi.position, pontoFim.position) <= raioFim)
        {
            StartCoroutine(Encerrar());
            return;
        }

        // morador mais proximo
        proximo = null;
        float melhor = distanciaInteracao;
        foreach (MoradorFala m in moradores)
        {
            if (m == null || !m.gameObject.activeInHierarchy) continue;
            float d = Vector2.Distance(xomi.position, m.transform.position);
            if (d < melhor) { melhor = d; proximo = m; }
        }

        MostrarIcone(proximo);

        if (proximo != null && Input.GetKeyDown(teclaInteracao))
            StartCoroutine(Conversar(proximo));
    }

    IEnumerator Conversar(MoradorFala m)
    {
        ocupado = true;
        CutsceneUtil.TravarXomi(true);

        caixaDialogo.SetActive(true);
        UIRapida.DefinirNome("");
        foreach (string f in m.falas) yield return StartCoroutine(Falar(f, m.rostos));
        caixaDialogo.SetActive(false);

        ouvidos.Add(m);
        AtualizarHud();
        CutsceneUtil.TravarXomi(false);
        ocupado = false;
    }

    IEnumerator Encerrar()
    {
        ocupado = true;
        CutsceneUtil.TravarXomi(true);
        CutsceneUtil.XomiOlhar(true);
        if (hud != null) hud.gameObject.SetActive(false);

        if (falasFinais != null && falasFinais.Length > 0)
        {
            caixaDialogo.SetActive(true);
            UIRapida.DefinirNome("Xomi");
            List<string> linhasFinais = new List<string>(falasFinais);
            if (EstadoXomi.LutaTaison == 1) linhasFinais.Add("E eu ainda bati em um deles…");
            foreach (string f in linhasFinais) yield return StartCoroutine(Falar(f, rostosJogador));
            caixaDialogo.SetActive(false);
        }

        if (finalJogo != null) finalJogo.IniciarCreditos(false);
        else Debug.LogWarning("Cena04Final: 'Final Jogo' esta vazio, os creditos nao vao subir.", this);
    }

    IEnumerator Falar(string texto, Sprite[] faces)
    {
        textoFala.text = "";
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

    // ---------- avisos na tela ----------

    void CriarHud()
    {
        Canvas cv = caixaDialogo != null ? caixaDialogo.GetComponentInParent<Canvas>() : null;
        if (cv == null) return;

        hud = CriarTexto(cv, "HudCena04", new Vector2(0f, 1f), new Vector2(30f, -30f), TextAlignmentOptions.TopLeft, 34);
        dica = CriarTexto(cv, "DicaFalar", new Vector2(0.5f, 0f), new Vector2(0f, 140f), TextAlignmentOptions.Center, 38);
        dica.text = "[E] Falar";
        dica.gameObject.SetActive(false);
    }

    TMP_Text CriarTexto(Canvas cv, string nome, Vector2 ancora, Vector2 pos, TextAlignmentOptions alinhamento, int tamanho)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(cv.transform, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (textoFala != null) t.font = textoFala.font;
        t.fontSize = tamanho;
        t.alignment = alinhamento;
        t.color = Color.white;
        t.raycastTarget = false;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = ancora;
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(1000f, 100f);
        return t;
    }

    void AtualizarHud()
    {
        if (hud == null) return;
        if (ouvidos.Count >= conversasParaFim)
            hud.text = "Vá até o caminhão-pipa.";
        else
            hud.text = "Explore o bairro e fale com os moradores (" + ouvidos.Count + "/" + conversasParaFim + ")";
    }

    // Icone da tecla E (prefab IconeTeclaE, o mesmo sprite da cena do Taison) acima do morador mais proximo.
    void MostrarIcone(MoradorFala alvo)
    {
        bool mostrar = alvo != null && !ocupado;

        if (iconeE == null)
        {
            // plano B: sem o sprite configurado, usa o texto
            if (dica != null) dica.gameObject.SetActive(mostrar);
            return;
        }

        if (dica != null && dica.gameObject.activeSelf) dica.gameObject.SetActive(false);

        float topo = 2.5f;
        if (alvo != null)
        {
            if (alvo.alturaIcone > 0f) topo = alvo.alturaIcone;
            else
            {
                SpriteRenderer sr = alvo.GetComponent<SpriteRenderer>();
                if (sr != null) topo = sr.bounds.max.y - alvo.transform.position.y + 0.8f;
            }
        }

        IconeTeclaE icone = iconeE.GetComponent<IconeTeclaE>();
        if (icone != null)
        {
            if (mostrar) icone.Mostrar(alvo.transform, topo);
            else icone.Esconder();
            return;
        }

        // icone simples (sem o script IconeTeclaE): so liga/desliga e balanca
        if (iconeE.gameObject.activeSelf != mostrar) iconeE.gameObject.SetActive(mostrar);
        if (!mostrar) return;
        Vector3 p = alvo.transform.position;
        iconeE.position = new Vector3(p.x, p.y + topo + Mathf.Sin(Time.time * 4f) * 0.12f, p.z);
    }
}

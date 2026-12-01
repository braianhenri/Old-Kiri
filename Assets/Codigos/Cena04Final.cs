using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Morador/NPC que fala quando o Xomi aperta E perto dele. So fala, sem escolhas.
public class MoradorFala : MonoBehaviour
{
    [TextArea(2, 4)] public string[] falas;
    [Tooltip("Rosto mostrado na caixa de dialogo (sprites da animacao de fala)")]
    public Sprite[] rostos;
}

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

    IEnumerator Start()
    {
        if (caixaDialogo != null) caixaDialogo.SetActive(false);
        moradores = FindObjectsByType<MoradorFala>(FindObjectsSortMode.None);
        CriarHud();
        AtualizarHud();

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
        if (ocupado) { if (dica != null) dica.gameObject.SetActive(false); return; }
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

        if (dica != null) dica.gameObject.SetActive(proximo != null);

        if (proximo != null && Input.GetKeyDown(teclaInteracao))
            StartCoroutine(Conversar(proximo));
    }

    IEnumerator Conversar(MoradorFala m)
    {
        ocupado = true;
        CutsceneUtil.TravarXomi(true);

        caixaDialogo.SetActive(true);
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
            foreach (string f in falasFinais) yield return StartCoroutine(Falar(f, rostosJogador));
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
}

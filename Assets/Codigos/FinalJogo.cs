using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Fim do jogo: cena do caminhao-pipa (opcional) e creditos subindo com musica.
// Fica num objeto com um Collider2D (Is Trigger): quando armado, o Xomi encostando nele passa pela cena do caminhao-pipa e sobem os creditos.
// O SenhorioFinal tambem chama IniciarCreditos(...) direto nos finais em que nao ha caminhada.
public class FinalJogo : MonoBehaviour
{
    [Header("Gatilho do caminhao-pipa")]
    [Tooltip("O SenhorioFinal arma isso quando libera o Xomi para andar ate o caminhao.")]
    public bool armado = false;

    [Header("Cena do caminhao-pipa")]
    public Sprite caminhaoPipa;
    public float alturaCaminhao = 620f;
    public float tempoCaminhao = 6f;
    [Tooltip("Direcao em que o caminhao atravessa a tela. (0,-1) = desce, (1,0) = vai para a direita.")]
    public Vector2 direcaoCaminhao = new Vector2(0f, -1f);
    public AudioClip somCaminhao;

    [Header("Creditos")]
    public AudioClip musicaCreditos;
    [Range(0f, 1f)] public float volumeMusica = 0.8f;
    public TMP_FontAsset fonte;
    public int tamanhoFonte = 48;
    public float velocidadeCreditos = 110f;
    public float tempoFade = 1f;
    [TextArea(1, 3)]
    public string[] linhasCreditos = new string[]
    {
        "FIM",
        "Obrigado por jogar!"
    };
    [Tooltip("Cena para onde o jogo volta quando os creditos acabam")]
    public string cenaMenu = "MenuPrincipal";

    [Header("Cena do bairro (cena04)")]
    [Tooltip("Se preenchido, o gatilho do caminhao-pipa escurece a tela e carrega esta cena (a fila no caminhao). Deixe vazio para usar so a animacao simples.")]
    public string cenaCaminhao = "cena04";

    bool rodando;

    public void Armar() { armado = true; }

    void OnTriggerEnter2D(Collider2D outro)
    {
        if (armado && outro.CompareTag("Player")) IniciarCreditos(true);
    }

    // comCaminhao = true: mostra a cena do caminhao-pipa antes dos creditos
    public void IniciarCreditos(bool comCaminhao)
    {
        if (rodando) return;
        rodando = true;
        StartCoroutine(Sequencia(comCaminhao));
    }

    IEnumerator Sequencia(bool comCaminhao)
    {
        CutsceneUtil.TravarXomi(true);

        TelaFade fade = TelaFade.Criar(0f);
        yield return StartCoroutine(fade.Animar(1f, tempoFade));

        if (comCaminhao && !string.IsNullOrEmpty(cenaCaminhao))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(cenaCaminhao);
            yield break;
        }

        // tudo desenhado por cima da tela preta
        Canvas cv = CriarCanvas(5001);
        AudioSource som = cv.gameObject.AddComponent<AudioSource>();
        som.playOnAwake = false;
        som.spatialBlend = 0f;

        if (comCaminhao && caminhaoPipa != null)
            yield return StartCoroutine(CenaCaminhao(cv, som));

        yield return StartCoroutine(Creditos(cv, som));
        yield return new WaitForSeconds(1.5f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(cenaMenu);
    }

    Canvas CriarCanvas(int ordem)
    {
        GameObject go = new GameObject("FinalJogo (automatico)");
        Canvas cv = go.AddComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = ordem;

        CanvasScaler cs = go.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.matchWidthOrHeight = 0.5f;
        return cv;
    }

    IEnumerator CenaCaminhao(Canvas cv, AudioSource som)
    {
        GameObject go = new GameObject("CaminhaoPipa", typeof(RectTransform));
        go.transform.SetParent(cv.transform, false);

        Image img = go.AddComponent<Image>();
        img.sprite = caminhaoPipa;
        img.preserveAspect = true;
        img.raycastTarget = false;

        float h = alturaCaminhao;
        float w = h * (caminhaoPipa.rect.width / caminhaoPipa.rect.height);
        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);

        Vector2 dir = direcaoCaminhao.sqrMagnitude > 0f ? direcaoCaminhao.normalized : Vector2.down;
        Vector2 inicio = new Vector2(-dir.x * (960f + w / 2f), -dir.y * (540f + h / 2f));
        Vector2 fim = -inicio;

        if (somCaminhao != null) som.PlayOneShot(somCaminhao);

        float t = 0f;
        while (t < tempoCaminhao)
        {
            t += Time.deltaTime;
            rt.anchoredPosition = Vector2.Lerp(inicio, fim, t / tempoCaminhao);
            yield return null;
        }

        Destroy(go);
        yield return new WaitForSeconds(0.5f);
    }

    IEnumerator Creditos(Canvas cv, AudioSource som)
    {
        if (musicaCreditos != null)
        {
            som.clip = musicaCreditos;
            som.volume = volumeMusica;
            som.loop = false;
            som.Play();
        }

        GameObject go = new GameObject("TextoCreditos", typeof(RectTransform));
        go.transform.SetParent(cv.transform, false);

        TextMeshProUGUI tx = go.AddComponent<TextMeshProUGUI>();
        if (fonte != null) tx.font = fonte;
        tx.fontSize = tamanhoFonte;
        tx.alignment = TextAlignmentOptions.Center;
        tx.color = Color.white;
        tx.raycastTarget = false;
        tx.text = string.Join("\n\n", linhasCreditos);

        float largura = 1400f;
        float altura = tx.GetPreferredValues(tx.text, largura, 0f).y;
        RectTransform rt = tx.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(largura, altura);

        // sobe de baixo da tela ate sumir por cima
        float y = -(540f + altura / 2f);
        float yFim = 540f + altura / 2f;
        while (y < yFim)
        {
            y += velocidadeCreditos * Time.deltaTime;
            rt.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
    }
}

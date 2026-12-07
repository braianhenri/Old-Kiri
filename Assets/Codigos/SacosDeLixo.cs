using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sorteia, uma vez por jogo, qual saco de lixo esconde a faca e mostra o resultado da busca.
/// </summary>
public class SacosDeLixo : MonoBehaviour
{
    [Tooltip("Sacos que participam do sorteio")]
    public BuscaSacoLixo[] sacos;

    [Tooltip("Prefab com o componente Item da faca")]
    public Item itemFaca;

    [Header("Chance de achar a faca no saco sorteado (%)")]
    [Range(0, 100)] public float chanceBase = 40f;
    [Tooltip("Quanto cada ponto de Sorte soma (Sorte negativa diminui)")]
    public float bonusPorSorte = 5f;
    [Range(0, 100)] public float chanceMinima = 10f;
    [Range(0, 100)] public float chanceMaxima = 95f;

    private Canvas canvas;
    private TMP_Text mensagem;
    private Coroutine mensagemAtual;

    private void Start()
    {
        if (string.IsNullOrEmpty(EstadoXomi.SacoComFaca) && sacos != null && sacos.Length > 0)
        {
            EstadoXomi.SacoComFaca = sacos[Random.Range(0, sacos.Length)].Id;
        }
    }

    public float Chance(int sorte)
    {
        return Mathf.Clamp(chanceBase + sorte * bonusPorSorte, chanceMinima, chanceMaxima);
    }

    public void Revistar(BuscaSacoLixo saco, Transform jogador)
    {
        bool temFaca = saco.Id == EstadoXomi.SacoComFaca;

        // Se a faca ja foi achada mas nao coube no inventario, nao sorteia de novo.
        if (temFaca && !EstadoXomi.FacaAchada)
        {
            Atributos atributos = jogador.GetComponent<Atributos>();
            int sorte = atributos != null ? atributos.sorte : 0;
            EstadoXomi.FacaAchada = Random.value * 100f < Chance(sorte);
        }

        if (!temFaca || !EstadoXomi.FacaAchada)
        {
            saco.Concluir();
            MostrarMensagem("Você não achou nada.");
            return;
        }

        IventarioJogador inventario = jogador.GetComponent<IventarioJogador>();

        if (itemFaca == null || inventario == null)
        {
            Debug.LogError("SacosDeLixo: falta o item da faca ou o inventário do Xomi.", this);
            return;
        }

        if (!inventario.AdicionarItem(itemFaca))
        {
            MostrarMensagem("Inventário cheio.");
            return;
        }

        saco.Concluir();
        MostrarMensagem("Você achou uma faca!");
        GerenciadorSons.Tocar(Som.Faca);
        PopupItemRecebido.Mostrar(itemFaca.SpriteItem, 1, canvas, mensagem.font);
    }

    private void MostrarMensagem(string texto)
    {
        if (canvas == null) CriarInterface();

        if (mensagemAtual != null) StopCoroutine(mensagemAtual);
        mensagemAtual = StartCoroutine(Exibir(texto));
    }

    private IEnumerator Exibir(string texto)
    {
        mensagem.text = texto;
        mensagem.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(2.5f);
        mensagem.gameObject.SetActive(false);
    }

    private void CriarInterface()
    {
        GameObject go = new GameObject("AvisoSacos", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);

        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3000;

        CanvasScaler escala = go.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        GameObject goTexto = new GameObject("Mensagem", typeof(RectTransform));
        goTexto.transform.SetParent(go.transform, false);
        TextMeshProUGUI t = goTexto.AddComponent<TextMeshProUGUI>();
        t.fontSize = 48f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;

        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(1200f, 90f);
        r.anchoredPosition = new Vector2(0f, 120f);

        mensagem = t;
    }
}

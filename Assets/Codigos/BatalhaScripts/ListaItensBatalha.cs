using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lista dos itens do inventario do Xomi (EstadoXomi) mostrada na batalha, no lugar do menu de acoes.
/// A interface e criada por codigo (nada para montar na cena) e copia o fundo do menu de acoes.
/// Quem decide o que fazer com o item escolhido e o ControladorCombate.
/// </summary>
public class ListaItensBatalha
{
    private const int LinhasVisiveis = 4;

    private static readonly Color CorNormal = new Color(0.08f, 0.05f, 0.05f, 1f);
    private static readonly Color CorSelecionada = new Color(0.85f, 0.15f, 0.2f, 1f);

    // posicoes do EstadoXomi que tem item
    private readonly List<int> slots = new List<int>();

    private RectTransform painel;
    private Camera camera;
    private RectTransform[] linhas;
    private Image[] destaques;
    private Image[] icones;
    private TextMeshProUGUI[] nomes;
    private TextMeshProUGUI[] quantidades;
    private TextMeshProUGUI contador;

    private int selecionado; // indice dentro de "slots"
    private int topo;        // primeiro indice visivel

    public bool Aberta { get { return painel != null && painel.gameObject.activeSelf; } }

    /// <summary>Posicao (no EstadoXomi) do item escolhido.</summary>
    public int Slot { get { return slots[selecionado]; } }

    public static ListaItensBatalha Criar(RectTransform painelAcoes, TMP_Text referenciaFonte)
    {
        if (painelAcoes == null || painelAcoes.parent == null) return null;

        ListaItensBatalha lista = new ListaItensBatalha();
        lista.Construir(painelAcoes, referenciaFonte);
        return lista;
    }

    /// <summary>Le o inventario e mostra a lista. Devolve false se nao ha nenhum item.</summary>
    public bool Abrir()
    {
        slots.Clear();
        for (int i = 0; i < EstadoXomi.Espacos; i++)
        {
            if (EstadoXomi.Itens[i] != null && EstadoXomi.Quantidades[i] > 0) slots.Add(i);
        }

        if (slots.Count == 0) return false;

        selecionado = 0;
        topo = 0;
        painel.gameObject.SetActive(true);
        Redesenhar();
        return true;
    }

    public void Fechar()
    {
        if (painel != null) painel.gameObject.SetActive(false);
    }

    /// <summary>Move a selecao. Devolve true se mudou de item.</summary>
    public bool Mover(int delta)
    {
        int novo = Mathf.Clamp(selecionado + delta, 0, slots.Count - 1);
        if (novo == selecionado) return false;

        selecionado = novo;
        Redesenhar();
        return true;
    }

    /// <summary>Seleciona o item que esta sob o mouse. Devolve true se o mouse esta sobre uma linha.</summary>
    public bool SelecionarPorMouse(Vector2 posicaoTela, out bool mudou)
    {
        mudou = false;
        for (int i = 0; i < LinhasVisiveis; i++)
        {
            int indice = topo + i;
            if (indice >= slots.Count) break;

            if (RectTransformUtility.RectangleContainsScreenPoint(linhas[i], posicaoTela, camera))
            {
                if (indice != selecionado)
                {
                    selecionado = indice;
                    mudou = true;
                    Redesenhar();
                }
                return true;
            }
        }
        return false;
    }

    // ================= desenho =================

    private void Redesenhar()
    {
        // mantem o item escolhido dentro da janela de linhas visiveis
        if (selecionado < topo) topo = selecionado;
        if (selecionado >= topo + LinhasVisiveis) topo = selecionado - LinhasVisiveis + 1;
        topo = Mathf.Clamp(topo, 0, Mathf.Max(0, slots.Count - LinhasVisiveis));

        for (int i = 0; i < LinhasVisiveis; i++)
        {
            int indice = topo + i;
            bool existe = indice < slots.Count;
            linhas[i].gameObject.SetActive(existe);
            if (!existe) continue;

            int slot = slots[indice];
            DadosItem item = EstadoXomi.Itens[slot];
            bool escolhido = indice == selecionado;

            icones[i].sprite = item.SpriteItem;
            icones[i].enabled = item.SpriteItem != null;
            nomes[i].text = IventarioJogador.NomeDoItem(item);
            quantidades[i].text = EstadoXomi.Quantidades[slot] + "x";

            Color cor = escolhido ? CorSelecionada : CorNormal;
            nomes[i].color = cor;
            quantidades[i].color = cor;
            destaques[i].enabled = escolhido;
        }

        contador.gameObject.SetActive(slots.Count > LinhasVisiveis);
        contador.text = (selecionado + 1) + "/" + slots.Count;
    }

    // ================= interface criada por codigo =================

    private void Construir(RectTransform acoes, TMP_Text referencia)
    {
        GameObject raiz = new GameObject("ListaItens_UI", typeof(RectTransform));
        painel = raiz.GetComponent<RectTransform>();
        painel.SetParent(acoes.parent, false);
        painel.anchorMin = acoes.anchorMin;
        painel.anchorMax = acoes.anchorMax;
        painel.pivot = acoes.pivot;
        painel.anchoredPosition = acoes.anchoredPosition;
        painel.sizeDelta = acoes.sizeDelta;
        painel.localScale = acoes.localScale;
        // logo acima do menu de acoes (a vida do Xomi, que vem depois, continua por cima)
        painel.SetSiblingIndex(acoes.GetSiblingIndex() + 1);

        Canvas canvas = painel.GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            canvas = canvas.rootCanvas;
            camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        }

        // mesmo fundo do menu de acoes
        Image fundo = raiz.AddComponent<Image>();
        Image fundoAcoes = acoes.GetComponent<Image>();
        if (fundoAcoes != null)
        {
            fundo.sprite = fundoAcoes.sprite;
            fundo.type = fundoAcoes.type;
            fundo.color = fundoAcoes.color;
            fundo.material = fundoAcoes.material;
        }
        else
        {
            fundo.color = new Color(0.9f, 0.85f, 0.8f, 1f);
        }
        fundo.raycastTarget = false;

        float alturaPainel = Mathf.Max(60f, painel.rect.height);
        float margem = 10f;
        float alturaLinha = (alturaPainel - margem * 2f) / LinhasVisiveis;

        linhas = new RectTransform[LinhasVisiveis];
        destaques = new Image[LinhasVisiveis];
        icones = new Image[LinhasVisiveis];
        nomes = new TextMeshProUGUI[LinhasVisiveis];
        quantidades = new TextMeshProUGUI[LinhasVisiveis];

        for (int i = 0; i < LinhasVisiveis; i++)
        {
            GameObject go = new GameObject("Linha_" + i, typeof(RectTransform));
            RectTransform linha = go.GetComponent<RectTransform>();
            linha.SetParent(painel, false);
            linha.anchorMin = new Vector2(0.04f, 1f);
            linha.anchorMax = new Vector2(0.62f, 1f);
            linha.pivot = new Vector2(0.5f, 1f);
            linha.sizeDelta = new Vector2(0f, alturaLinha);
            linha.anchoredPosition = new Vector2(0f, -(margem + i * alturaLinha));
            linhas[i] = linha;

            Image destaque = go.AddComponent<Image>();
            destaque.color = new Color(1f, 1f, 1f, 0.35f);
            destaque.raycastTarget = false;
            destaques[i] = destaque;

            float lado = alturaLinha - 6f;
            GameObject goIcone = new GameObject("Icone", typeof(RectTransform));
            RectTransform rtIcone = goIcone.GetComponent<RectTransform>();
            rtIcone.SetParent(linha, false);
            rtIcone.anchorMin = rtIcone.anchorMax = new Vector2(0f, 0.5f);
            rtIcone.pivot = new Vector2(0f, 0.5f);
            rtIcone.sizeDelta = new Vector2(lado, lado);
            rtIcone.anchoredPosition = new Vector2(6f, 0f);
            Image icone = goIcone.AddComponent<Image>();
            icone.preserveAspect = true;
            icone.raycastTarget = false;
            icones[i] = icone;

            nomes[i] = NovoTexto("Nome", linha, referencia, TextAlignmentOptions.MidlineLeft);
            RectTransform rtNome = nomes[i].rectTransform;
            rtNome.anchorMin = Vector2.zero;
            rtNome.anchorMax = Vector2.one;
            rtNome.offsetMin = new Vector2(lado + 16f, 0f);
            rtNome.offsetMax = new Vector2(-70f, 0f);

            quantidades[i] = NovoTexto("Quantidade", linha, referencia, TextAlignmentOptions.MidlineRight);
            RectTransform rtQtd = quantidades[i].rectTransform;
            rtQtd.anchorMin = new Vector2(1f, 0f);
            rtQtd.anchorMax = new Vector2(1f, 1f);
            rtQtd.pivot = new Vector2(1f, 0.5f);
            rtQtd.sizeDelta = new Vector2(64f, 0f);
            rtQtd.anchoredPosition = new Vector2(-8f, 0f);
        }

        // "1/6" quando ha mais itens do que linhas
        contador = NovoTexto("Contador", painel, referencia, TextAlignmentOptions.TopRight);
        RectTransform rtContador = contador.rectTransform;
        rtContador.anchorMin = new Vector2(0.62f, 1f);
        rtContador.anchorMax = new Vector2(0.62f, 1f);
        rtContador.pivot = new Vector2(0f, 1f);
        rtContador.sizeDelta = new Vector2(90f, 36f);
        rtContador.anchoredPosition = new Vector2(10f, -margem);
        contador.color = CorNormal;

        raiz.SetActive(false);
    }

    private static TextMeshProUGUI NovoTexto(string nome, Transform pai, TMP_Text referencia, TextAlignmentOptions alinhamento)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (referencia != null) t.font = referencia.font;
        t.alignment = alinhamento;
        t.color = CorNormal;
        t.raycastTarget = false;
        t.enableAutoSizing = true;
        t.fontSizeMin = 18f;
        t.fontSizeMax = 60f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }
}

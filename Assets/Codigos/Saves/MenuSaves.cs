using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tela dos 3 saves (criada por codigo, nao precisa montar nada na cena).
// Slot vazio: [Novo jogo]. Slot com save: [Entrar] e [Excluir] (clique duas vezes para confirmar).
// Esc ou [Voltar] fecham.
public class MenuSaves : MonoBehaviour
{
    private static MenuSaves aberto;

    private RectTransform linhas;
    private int confirmarExclusao = -1;
    private float expiraConfirmacao;
    private bool saindo;

    public static void Abrir()
    {
        if (aberto != null) return;

        Canvas cv = UIRapida.CriarCanvas("MenuSaves (UI)", 3000);
        aberto = cv.gameObject.AddComponent<MenuSaves>();
        aberto.Montar();
    }

    private void OnDestroy()
    {
        if (aberto == this) aberto = null;
    }

    private void Update()
    {
        if (saindo) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Fechar();
            return;
        }

        if (confirmarExclusao >= 0 && Time.unscaledTime > expiraConfirmacao)
        {
            confirmarExclusao = -1;
            Atualizar();
        }
    }

    private void Fechar()
    {
        Destroy(gameObject);
    }

    // ================= interface =================

    private void Montar()
    {
        UIRapida.Painel(transform, "Fundo", new Color(0.03f, 0.02f, 0.07f, 0.94f), Vector2.zero, Vector2.one, true);

        TextMeshProUGUI titulo = UIRapida.Texto(transform, "Titulo", "Escolha um save", 70f, TextAlignmentOptions.Center, Color.white, new Vector2(0.2f, 0.82f), new Vector2(0.8f, 0.96f));
        titulo.fontStyle = FontStyles.Bold;

        linhas = UIRapida.Painel(transform, "Linhas", new Color(0f, 0f, 0f, 0f), new Vector2(0f, 0.2f), new Vector2(1f, 0.82f));

        CriarBotao(transform, "Voltar", "Voltar", new Vector2(0.4f, 0.06f), new Vector2(0.6f, 0.15f), new Color(0.35f, 0.3f, 0.5f, 1f), Fechar);

        Atualizar();
    }

    private void Atualizar()
    {
        for (int i = linhas.childCount - 1; i >= 0; i--) Destroy(linhas.GetChild(i).gameObject);

        float altura = 1f / SistemaSaves.MaxSlots;
        for (int slot = 0; slot < SistemaSaves.MaxSlots; slot++)
        {
            float topo = 1f - slot * altura;
            float base0 = topo - altura;
            CriarLinha(slot, new Vector2(0.12f, base0 + 0.03f), new Vector2(0.88f, topo - 0.03f));
        }
    }

    private void CriarLinha(int slot, Vector2 amin, Vector2 amax)
    {
        RectTransform caixa = UIRapida.Caixa(linhas, "Slot" + (slot + 1), amin, amax);
        DadosSave d = SistemaSaves.Ler(slot);
        bool ocupado = d != null;

        TextMeshProUGUI cab = UIRapida.Texto(caixa, "Cabecalho", "SAVE " + (slot + 1), 46f, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.9f, 0.45f, 1f), new Vector2(0.03f, 0.55f), new Vector2(0.55f, 0.95f));
        cab.fontStyle = FontStyles.Bold;

        string info = ocupado
            ? "Cena: " + d.cena + "   |   Vida " + d.vidaAtual + "/" + d.vidaMaxima + "\n" + d.data
            : "Vazio";
        UIRapida.Texto(caixa, "Info", info, 34f, TextAlignmentOptions.TopLeft, ocupado ? Color.white : new Color(0.7f, 0.7f, 0.8f, 1f), new Vector2(0.03f, 0.05f), new Vector2(0.58f, 0.58f));

        int copia = slot;
        if (!ocupado)
        {
            CriarBotao(caixa, "Novo", "Novo jogo", new Vector2(0.6f, 0.18f), new Vector2(0.97f, 0.82f), new Color(0.45f, 0.3f, 0.75f, 1f), () => NovoJogo(copia));
            return;
        }

        CriarBotao(caixa, "Entrar", "Entrar", new Vector2(0.6f, 0.18f), new Vector2(0.78f, 0.82f), new Color(0.2f, 0.55f, 0.3f, 1f), () => Entrar(copia));

        bool confirmando = confirmarExclusao == slot;
        CriarBotao(caixa, "Excluir", confirmando ? "Confirmar?" : "Excluir", new Vector2(0.8f, 0.18f), new Vector2(0.97f, 0.82f), confirmando ? new Color(0.85f, 0.15f, 0.2f, 1f) : new Color(0.6f, 0.25f, 0.3f, 1f), () => Excluir(copia));
    }

    private void CriarBotao(Transform pai, string nome, string texto, Vector2 amin, Vector2 amax, Color cor, UnityAction acao)
    {
        RectTransform r = UIRapida.Painel(pai, "Botao" + nome, cor, amin, amax, true);
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = r.GetComponent<Image>();

        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f, 1f);
        cb.selectedColor = cb.normalColor;
        b.colors = cb;
        b.onClick.AddListener(acao);

        TextMeshProUGUI t = UIRapida.Texto(r, "Texto", texto, 38f, TextAlignmentOptions.Center, Color.white, Vector2.zero, Vector2.one);
        t.enableAutoSizing = true;
        t.fontSizeMax = 38f;
        t.fontSizeMin = 18f;
        t.fontStyle = FontStyles.Bold;
    }

    // ================= acoes =================

    private void NovoJogo(int slot)
    {
        if (saindo) return;
        saindo = true;
        SistemaSaves.NovoJogo(slot);
    }

    private void Entrar(int slot)
    {
        if (saindo) return;
        saindo = true;
        SistemaSaves.Carregar(slot);
    }

    private void Excluir(int slot)
    {
        if (saindo) return;

        if (confirmarExclusao == slot)
        {
            SistemaSaves.Excluir(slot);
            confirmarExclusao = -1;
        }
        else
        {
            confirmarExclusao = slot;
            expiraConfirmacao = Time.unscaledTime + 3f;
        }
        Atualizar();
    }
}

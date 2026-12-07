using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Lista de teclas do jogo. Cria-se sozinho (nao precisa de nada na cena) e aparece como um botao
/// "Teclas [T]" no menu principal e no menu de pausa. Abre/fecha com T ou clique.
/// A interface e criada por codigo no mesmo estilo do resto do jogo.
/// </summary>
public class PainelControles : MonoBehaviour
{
    private const string CenaMenuPrincipal = "MenuPrincipal";

    private static PainelControles instancia;

    private Canvas canvas;
    private RectTransform botao;
    private GameObject painel;
    private bool aberto;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        if (instancia != null) return;
        new GameObject("PainelControles").AddComponent<PainelControles>();
    }

    private void Awake()
    {
        if (instancia != null && instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        instancia = this;
        DontDestroyOnLoad(gameObject);
        Montar();
    }

    private void Montar()
    {
        canvas = UIRapida.CriarCanvas("Controles (teclas)", 5000);
        DontDestroyOnLoad(canvas.gameObject);
        if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

        Color amarelo = new Color(1f, 0.9f, 0.45f, 1f);
        Color roxo = new Color(0.82f, 0.62f, 1f, 1f);

        // botao no canto
        botao = UIRapida.Caixa(canvas.transform, "BotaoTeclas", new Vector2(0.82f, 0.02f), new Vector2(0.98f, 0.095f));
        UIRapida.Texto(botao, "Texto", "Teclas  [T]", 34f, TextAlignmentOptions.Center, Color.white, Vector2.zero, Vector2.one);

        // painel com a lista
        RectTransform fundo = UIRapida.Painel(canvas.transform, "FundoTeclas", new Color(0f, 0f, 0f, 0.65f), Vector2.zero, Vector2.one, true);
        painel = fundo.gameObject;
        RectTransform caixa = UIRapida.Caixa(fundo, "CaixaTeclas", new Vector2(0.10f, 0.08f), new Vector2(0.90f, 0.92f));

        TextMeshProUGUI titulo = UIRapida.Texto(caixa, "Titulo", "TECLAS", 56f, TextAlignmentOptions.Center, amarelo, new Vector2(0f, 0.86f), new Vector2(1f, 0.98f));
        titulo.fontStyle = FontStyles.Bold;

        string h = "<color=#FFE673>";
        string k = "<color=#D29CFF>";
        string f = "</color>";

        string esquerda =
            h + "EXPLORAR" + f + "\n\n" +
            k + "Setas / WASD" + f + "  andar\n" +
            k + "E" + f + "  falar, pegar, interagir\n" +
            k + "Q" + f + "  inventário\n" +
            k + "Esc" + f + "  pausar\n\n" +
            h + "CONVERSAS" + f + "\n\n" +
            k + "E / Enter / Espaço / clique" + f + "  avançar\n" +
            k + "Setas + Enter" + f + " ou " + k + "mouse" + f + "  escolher resposta";

        string direita =
            h + "BATALHA" + f + "\n\n" +
            k + "Setas" + f + " ou " + k + "mouse" + f + "  escolher\n" +
            k + "Enter / Espaço" + f + " ou " + k + "clique" + f + "  confirmar\n" +
            k + "Esc / Backspace" + f + "  voltar\n" +
            k + "Enter / Espaço / Z / clique" + f + "  barra de ataque\n" +
            k + "Setas / A / D / Espaço / Shift" + f + "  desviar do golpe";

        TextMeshProUGUI colEsq = UIRapida.Texto(caixa, "Exploracao", esquerda, 34f, TextAlignmentOptions.TopLeft, Color.white, new Vector2(0.04f, 0.12f), new Vector2(0.50f, 0.84f));
        colEsq.textWrappingMode = TextWrappingModes.Normal;
        TextMeshProUGUI colDir = UIRapida.Texto(caixa, "Batalha", direita, 34f, TextAlignmentOptions.TopLeft, Color.white, new Vector2(0.53f, 0.12f), new Vector2(0.97f, 0.84f));
        colDir.textWrappingMode = TextWrappingModes.Normal;

        UIRapida.Texto(caixa, "Rodape", "T ou clique para fechar", 30f, TextAlignmentOptions.Center, roxo, new Vector2(0f, 0.02f), new Vector2(1f, 0.11f));

        painel.SetActive(false);
        botao.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (canvas == null) return;

        bool menuPrincipal = SceneManager.GetActiveScene().name == CenaMenuPrincipal;
        bool podeMostrar = menuPrincipal;
        if (canvas.gameObject.activeSelf != podeMostrar) canvas.gameObject.SetActive(podeMostrar);

        if (!podeMostrar)
        {
            if (aberto) Definir(false);
            botao.gameObject.SetActive(false);
            return;
        }

        botao.gameObject.SetActive(!aberto);

        bool clicouBotao = !aberto && Input.GetMouseButtonDown(0) && MouseSobre(botao);
        if (Input.GetKeyDown(KeyCode.T) || clicouBotao)
            Definir(!aberto);
        else if (aberto && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            Definir(false);
    }

    private void Definir(bool abrir)
    {
        aberto = abrir;
        painel.SetActive(abrir);
        botao.gameObject.SetActive(!abrir);
    }

    private bool MouseSobre(RectTransform rt)
    {
        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        return RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, cam);
    }
}

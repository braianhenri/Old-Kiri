using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sistema de saves: no maximo 3 slots, cada um em um arquivo JSON (save_1.json ... save_3.json)
// dentro de Application.persistentDataPath.
// - Novo jogo / Entrar / Excluir: pelo MenuSaves (botao Jogar do menu principal).
// - Salva sozinho: ao entrar numa cena, ao pausar (Esc) e ao fechar o jogo.
// - Rodando uma cena direto pelo Editor (sem escolher slot) nada e gravado.

[Serializable]
public class ItemSalvo
{
    public int slot;
    public string nome;
    public string sprite;
    public string descricao;
    public int caracteristica;
    public int valor;
    public int quantidade;
}

[Serializable]
public class DadosSave
{
    public string cena;
    public bool temPosicao;
    public float x;
    public float y;

    public int vidaAtual;
    public int vidaMaxima;

    public bool temAtributos;
    public int attVida;
    public int attForca;
    public int attDefesa;
    public int attSorte;

    public List<ItemSalvo> itens = new List<ItemSalvo>();
    public string[] coletados;

    public string sacoComFaca;
    public bool facaAchada;
    public bool dicaInventario;
    public bool voltarSenhorio;
    public int versao;
    public bool introVista;
    public int lutaTaison;

    public string data;
}

public static class SistemaSaves
{
    public const int MaxSlots = 3;
    public const string CenaInicial = "cena teste";

    /// <summary>Slot em uso (0 a 2). -1 = nenhum, entao nao salva.</summary>
    public static int SlotAtual = -1;

    private static DadosSave pendente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Resetar()
    {
        SlotAtual = -1;
        pendente = null;
    }

    private static string Caminho(int slot)
    {
        return Path.Combine(Application.persistentDataPath, "save_" + (slot + 1) + ".json");
    }

    public static bool Existe(int slot)
    {
        return slot >= 0 && slot < MaxSlots && File.Exists(Caminho(slot));
    }

    public static DadosSave Ler(int slot)
    {
        if (!Existe(slot)) return null;
        try
        {
            return JsonUtility.FromJson<DadosSave>(File.ReadAllText(Caminho(slot)));
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save " + (slot + 1) + " ilegivel: " + e.Message);
            return null;
        }
    }

    public static void Excluir(int slot)
    {
        if (!Existe(slot)) return;
        try { File.Delete(Caminho(slot)); }
        catch (Exception e) { Debug.LogWarning("Nao deu para excluir o save: " + e.Message); }
        if (SlotAtual == slot) SlotAtual = -1;
    }

    // ================= entrar =================

    /// <summary>Comeca um jogo novo num slot vazio.</summary>
    public static void NovoJogo(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return;

        Time.timeScale = 1f;
        EstadoXomi.NovoJogo();
        SlotAtual = slot;
        pendente = null;

        DadosSave d = new DadosSave();
        d.cena = CenaInicial;
        d.versao = 1;
        d.vidaAtual = VidaJogador.Atual;
        d.vidaMaxima = VidaJogador.Maxima;
        d.data = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        Gravar(slot, d);

        SceneManager.LoadScene(CenaInicial);
    }

    /// <summary>Entra num save existente.</summary>
    public static void Carregar(int slot)
    {
        DadosSave d = Ler(slot);
        if (d == null) return;

        Time.timeScale = 1f;
        Aplicar(d);
        SlotAtual = slot;
        pendente = d;

        string cena = Application.CanStreamedLevelBeLoaded(d.cena) ? d.cena : CenaInicial;
        SceneManager.LoadScene(cena);
    }

    private static void Aplicar(DadosSave d)
    {
        EstadoXomi.NovoJogo();

        CatalogoItens catalogo = Resources.Load<CatalogoItens>("CatalogoItens");
        for (int i = 0; i < d.itens.Count; i++)
        {
            ItemSalvo s = d.itens[i];
            if (s.slot < 0 || s.slot >= EstadoXomi.Espacos) continue;

            Sprite sp = catalogo != null ? catalogo.Achar(s.sprite) : null;
            EstadoXomi.Itens[s.slot] = new DadosItem(s.nome, sp, s.descricao, (CaracteristicaItem)s.caracteristica, s.valor);
            EstadoXomi.Quantidades[s.slot] = Mathf.Max(1, s.quantidade);
        }

        EstadoXomi.RestaurarColetados(d.coletados);
        EstadoXomi.SacoComFaca = d.sacoComFaca;
        EstadoXomi.FacaAchada = d.facaAchada;
        EstadoXomi.DicaInventarioMostrada = d.dicaInventario;
        EstadoXomi.VoltarAoSenhorio = d.voltarSenhorio;
        // saves antigos (versao 0) com posicao gravada ja passaram da intro
        EstadoXomi.IntroInicialVista = d.introVista || (d.versao == 0 && d.temPosicao);
        EstadoXomi.LutaTaison = d.lutaTaison;

        if (d.temAtributos) EstadoXomi.DefinirAtributos(d.attVida, d.attForca, d.attDefesa, d.attSorte);
    }

    /// <summary>Chamado pelo AutoSave quando a cena do save termina de carregar.</summary>
    public static void AplicarPendente(string nomeCena)
    {
        if (pendente == null) return;
        DadosSave d = pendente;
        pendente = null;

        VidaJogador.DefinirMaxima(Mathf.Max(1, d.vidaMaxima));
        VidaJogador.Definir(d.vidaAtual);

        if (!d.temPosicao || d.cena != nomeCena) return;

        Transform xomi = CutsceneUtil.AcharXomi();
        if (xomi == null) return;

        Vector3 antes = xomi.position;
        Vector3 depois = new Vector3(d.x, d.y, antes.z);
        xomi.position = depois;

        Rigidbody2D rb = xomi.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.position = depois;
            rb.velocity = Vector2.zero;
        }

        AvisarCamera(xomi, depois - antes);
    }

    // Faz a camera (Cinemachine) pular junto em vez de deslizar ate o Xomi.
    private static void AvisarCamera(Transform alvo, Vector3 delta)
    {
        try
        {
            MonoBehaviour[] todos = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                MonoBehaviour mb = todos[i];
                if (mb == null || mb.GetType().Name != "CinemachineVirtualCamera") continue;
                System.Reflection.MethodInfo m = mb.GetType().GetMethod("OnTargetObjectWarped");
                if (m != null) m.Invoke(mb, new object[] { alvo, delta });
            }
        }
        catch (Exception) { }
    }

    // ================= salvar =================

    public static DadosSave Capturar()
    {
        DadosSave d = new DadosSave();
        d.cena = SceneManager.GetActiveScene().name;

        Transform xomi = CutsceneUtil.AcharXomi();
        if (xomi != null)
        {
            d.temPosicao = true;
            d.x = xomi.position.x;
            d.y = xomi.position.y;
        }

        d.vidaAtual = VidaJogador.Atual;
        d.vidaMaxima = VidaJogador.Maxima;

        Atributos at = UnityEngine.Object.FindFirstObjectByType<Atributos>(FindObjectsInactive.Include);
        if (at != null) EstadoXomi.GuardarAtributos(at);
        EstadoXomi.LerAtributos(out d.temAtributos, out d.attVida, out d.attForca, out d.attDefesa, out d.attSorte);

        for (int i = 0; i < EstadoXomi.Itens.Length; i++)
        {
            DadosItem it = EstadoXomi.Itens[i];
            if (it == null) continue;

            ItemSalvo s = new ItemSalvo();
            s.slot = i;
            s.nome = it.Nome;
            s.sprite = it.SpriteItem != null ? it.SpriteItem.name : "";
            s.descricao = it.DescricaoItem;
            s.caracteristica = (int)it.Caracteristica;
            s.valor = it.Valor;
            s.quantidade = EstadoXomi.Quantidades[i];
            d.itens.Add(s);
        }

        d.coletados = EstadoXomi.ColetadosParaSave();
        d.sacoComFaca = EstadoXomi.SacoComFaca;
        d.facaAchada = EstadoXomi.FacaAchada;
        d.dicaInventario = EstadoXomi.DicaInventarioMostrada;
        d.voltarSenhorio = EstadoXomi.VoltarAoSenhorio;
        d.versao = 1;
        d.introVista = EstadoXomi.IntroInicialVista;
        d.lutaTaison = EstadoXomi.LutaTaison;
        d.data = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        return d;
    }

    /// <summary>Grava o progresso no slot em uso. Nao faz nada se nao ha slot, no menu ou durante batalha.</summary>
    public static void SalvarAtual()
    {
        if (SlotAtual < 0 || SlotAtual >= MaxSlots) return;

        string cena = SceneManager.GetActiveScene().name;
        if (cena == "MenuPrincipal" || cena == "ModoBatalha") return;
        if (BatalhaRato.EmBatalha) return;
        if (pendente != null) return; // ainda carregando um save

        Gravar(SlotAtual, Capturar());
    }

    private static void Gravar(int slot, DadosSave d)
    {
        try { File.WriteAllText(Caminho(slot), JsonUtility.ToJson(d, true)); }
        catch (Exception e) { Debug.LogWarning("Nao deu para gravar o save: " + e.Message); }
    }
}

// Objeto invisivel que sobrevive entre cenas e cuida do salvamento automatico.
public class AutoSave : MonoBehaviour
{
    private static AutoSave instancia;
    private bool pausadoAntes;
    private const float IntervaloSave = 60f; // segundos entre salvamentos automaticos
    private float proximoSave;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Criar()
    {
        if (instancia != null) return;
        GameObject go = new GameObject("SistemaSaves (automatico)");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<AutoSave>();
    }

    private void OnEnable() { SceneManager.sceneLoaded += AoCarregarCena; }
    private void OnDisable() { SceneManager.sceneLoaded -= AoCarregarCena; }

private void Update()
    {
        bool pausado = PauseMenu.jogoPausado;
        if (pausado && !pausadoAntes) SistemaSaves.SalvarAtual();
        pausadoAntes = pausado;

        // a cada minuto (tempo real, mesmo pausado)
        if (Time.unscaledTime >= proximoSave)
        {
            proximoSave = Time.unscaledTime + IntervaloSave;
            SistemaSaves.SalvarAtual();
        }
    }

    private void OnApplicationQuit()
    {
        SistemaSaves.SalvarAtual();
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        StartCoroutine(Depois(cena.name));
    }

    private IEnumerator Depois(string nomeCena)
    {
        // espera os Start() da cena rodarem (a vida e os atributos se ajustam la)
        yield return null;
        yield return null;
        SistemaSaves.AplicarPendente(nomeCena);
        SistemaSaves.SalvarAtual();
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Dados de um item guardado no inventario. Nao depende do objeto da cena,
/// por isso continua existindo quando a cena troca.
/// </summary>
public class DadosItem
{
    public readonly string Nome;
    public readonly Sprite SpriteItem;
    public readonly string DescricaoItem;
    public readonly CaracteristicaItem Caracteristica;
    public readonly int Valor;

    public DadosItem(string nome, Sprite sprite, string descricao, CaracteristicaItem caracteristica, int valor)
    {
        Nome = nome;
        SpriteItem = sprite;
        DescricaoItem = descricao;
        Caracteristica = caracteristica;
        Valor = valor;
    }

    
public DadosItem(Item item)
    {
        Nome = item.name;
        SpriteItem = item.SpriteItem;
        DescricaoItem = item.DescricaoItem;
        Caracteristica = item.Caracteristica;
        Valor = item.Valor;
    }
}

/// <summary>
/// Tudo o que o Xomi leva de uma cena para outra: inventario, atributos e itens ja coletados.
/// A vida atual fica em VidaJogador. Vale enquanto o jogo esta aberto.
/// </summary>
public static class EstadoXomi
{
    public const int Espacos = 10;

    public static readonly DadosItem[] Itens = new DadosItem[Espacos];
    public static readonly int[] Quantidades = new int[Espacos];

    private static readonly HashSet<string> itensColetados = new HashSet<string>();

    // Sorteio da faca nos sacos de lixo.
    public static string SacoComFaca;
    public static bool FacaAchada;

    // Ligado quando o aviso "Aperte Q para abrir o inventário" já foi mostrado (primeiro item pego).
    public static bool DicaInventarioMostrada;

    // Ligado depois da conversa/luta com o Taison: o Xomi precisa voltar ao senhorio.
    public static bool VoltarAoSenhorio;

    // Ligado quando as falas iniciais (e o fade de acordar) da cena inicial ja foram vistas.
    // Entrando por um save elas nao devem voltar.
    public static bool IntroInicialVista;

    // Como terminou a luta com o Taison: 0 = nao lutou, 1 = venceu, 2 = perdeu, 3 = fugiu.
    // O senhorio e o final da cena04 comentam isso.
    public static int LutaTaison;

    private static bool temAtributos;
    private static int vida;
    private static int forca;
    private static int defesa;
    private static int sorte;

    // Comeca limpo a cada Play (mesmo com "Enter Play Mode Options" ligado).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void AoAbrirJogo()
    {
        Limpar();
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    /// <summary>Zera o progresso do Xomi (botao Jogar do menu).</summary>
    public static void NovoJogo()
    {
        Limpar();
        VidaJogador.DefinirMaxima(VidaJogador.VidaMaximaPadrao);
        VidaJogador.Definir(VidaJogador.VidaMaximaPadrao);
    }

    private static void Limpar()
    {
        System.Array.Clear(Itens, 0, Itens.Length);
        System.Array.Clear(Quantidades, 0, Quantidades.Length);
        itensColetados.Clear();
        SacoComFaca = null;
        FacaAchada = false;
        DicaInventarioMostrada = false;
        VoltarAoSenhorio = false;
        IntroInicialVista = false;
        LutaTaison = 0;
        temAtributos = false;
    }

    public static void MarcarColetado(string id)
    {
        if (!string.IsNullOrEmpty(id)) itensColetados.Add(id);
    }

    public static bool FoiColetado(string id)
    {
        return !string.IsNullOrEmpty(id) && itensColetados.Contains(id);
    }

    /// <summary>Na primeira vez guarda os valores do componente; depois aplica os guardados nele.</summary>
    public static void SincronizarAtributos(Atributos a)
    {
        if (!temAtributos)
        {
            GuardarAtributos(a);
            return;
        }

        a.vida = vida;
        a.força = forca;
        a.defesa = defesa;
        a.sorte = sorte;
    }

    public static void GuardarAtributos(Atributos a)
    {
        vida = a.vida;
        forca = a.força;
        defesa = a.defesa;
        sorte = a.sorte;
        temAtributos = true;
    }

    // ---------- usado pelo sistema de saves ----------

    public static string[] ColetadosParaSave()
    {
        string[] lista = new string[itensColetados.Count];
        itensColetados.CopyTo(lista);
        return lista;
    }

    public static void RestaurarColetados(string[] ids)
    {
        itensColetados.Clear();
        if (ids == null) return;
        for (int i = 0; i < ids.Length; i++) itensColetados.Add(ids[i]);
    }

    public static void LerAtributos(out bool tem, out int v, out int f, out int d, out int s)
    {
        tem = temAtributos;
        v = vida;
        f = forca;
        d = defesa;
        s = sorte;
    }

    public static void DefinirAtributos(int v, int f, int d, int s)
    {
        vida = v;
        forca = f;
        defesa = d;
        sorte = s;
        temAtributos = true;
    }

    
// Roda depois do Awake e antes do Start. Inclui objetos desativados
    // (na ModoBatalha o Xomi fica desativado e o Awake dele nao roda).
    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        foreach (Atributos a in Object.FindObjectsByType<Atributos>(
            FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            SincronizarAtributos(a);
        }

        AtributosJogador jogador = Object.FindFirstObjectByType<AtributosJogador>(FindObjectsInactive.Include);

        if (jogador != null && jogador.atributos != null)
        {
            VidaJogador.DefinirMaxima(jogador.VidaMaxima());
        }
    }
}

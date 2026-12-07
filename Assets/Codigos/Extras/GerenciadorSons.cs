using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Lista de sons do jogo. Para criar um som novo: adicione o nome aqui e use "Completar lista de sons" no GerenciadorSons.</summary>
public enum Som
{
    Passo,
    MenuNavegar,
    MenuConfirmar,
    MenuVoltar,
    PausaAbrir,
    PausaFechar,
    InventarioAbrir,
    InventarioFechar,
    ItemPego,
    ItemUsado,
    Papel,
    Faca
}

[Serializable]
public class EntradaSom
{
    public Som som;

    [Tooltip("Arraste um ou mais sons. Com varios, toca um sorteado a cada vez (bom para passos).")]
    public AudioClip[] clips;

    [Range(0f, 1f)] public float volume = 1f;

    [Tooltip("Variacao aleatoria de tom para o som nao ficar repetitivo (0 = sempre igual).")]
    [Range(0f, 0.3f)] public float variacaoDeTom = 0.05f;

    [NonSerialized] public int ultimoClip = -1;
}

/// <summary>
/// Central de sons do jogo. Fica no prefab Assets/Resources/GerenciadorSons e e criado sozinho em qualquer cena
/// (nao precisa colocar nada na cena). Para tocar um som por codigo: GerenciadorSons.Tocar(Som.ItemPego);
/// Toca sozinho: passos do Xomi, hover/clique dos botoes, pausa, inventario, pegar/usar item e menus de escolha.
/// </summary>
public class GerenciadorSons : MonoBehaviour
{
    public static GerenciadorSons Instancia { get; private set; }

    [Header("Sons (uma linha por som: arraste os clips em 'Clips')")]
    public EntradaSom[] sons;

    [Header("Volume")]
    [Range(0f, 1f)] public float volumeGeral = 1f;

    [Header("Musica de fundo (toca em loop, uma por vez)")]
    [Tooltip("Toca na cena MenuPrincipal e para sozinha quando o jogo comeca.")]
    public AudioClip musicaMenu;
    [Tooltip("Som ambiente das cenas do jogo. Na cena de batalha ela para (a batalha tem a propria musica).")]
    public AudioClip musicaCenario;
    [Range(0f, 1f)] public float volumeMusica = 0.25f;
    public string cenaDoMenu = "MenuPrincipal";
    public string cenaDeBatalha = "ModoBatalha";

    [Header("Volume das Opcoes")]
    [Tooltip("MainMixer: o slider de volume das Opcoes controla ele. Todos os sons passam por aqui.")]
    public AudioMixer mixer;

    
[Header("Passos do Xomi")]
    public bool passosAutomaticos = true;
    [Tooltip("Segundos entre um passo e outro. Menor = passos mais rapidos.")]
    public float intervaloEntrePassos = 0.35f;
    [Tooltip("Velocidade minima (unidades por segundo) para contar como andando.")]
    public float velocidadeMinima = 0.5f;

    [Header("Automaticos")]
    [Tooltip("Som ao passar o mouse e clicar em qualquer Button da cena.")]
    public bool sonsDeBotaoAutomaticos = true;
    [Tooltip("Som ao abrir/fechar a pausa e o inventario.")]
    public bool sonsDePausaEInventarioAutomaticos = true;

    private const int TamanhoDoPool = 6;
    private AudioSource[] pool;
    private int proximaFonte;
    private AudioSource fonteMusica;
    private AudioSource fontePassos;

    private AudioMixerGroup grupoMixer;


    // passos
    private Transform xomi;
    private NewBehaviourScript movimento;
    private Vector3 ultimaPosicao;
    private float proximoPasso;
    private float proximaBuscaXomi;
    private bool andandoAntes;

    // pausa / inventario
    private bool pausadoAntes;
    private bool inventarioAbertoAntes;
    private IventarioJogador inventario;
    private float proximaBuscaInventario;

    // ================= criacao =================

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CriarAoIniciar()
    {
        if (Instancia != null) return;
        GerenciadorSons prefab = Resources.Load<GerenciadorSons>("GerenciadorSons");
        if (prefab == null) return;
        Instantiate(prefab);
    }

private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        name = "GerenciadorSons";
        DontDestroyOnLoad(gameObject);

        if (mixer != null)
        {
            AudioMixerGroup[] grupos = mixer.FindMatchingGroups("Master");
            if (grupos.Length > 0) grupoMixer = grupos[0];
        }

        pool = new AudioSource[TamanhoDoPool];
        for (int i = 0; i < TamanhoDoPool; i++)
        {
            AudioSource a = gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.outputAudioMixerGroup = grupoMixer;
            pool[i] = a;
        }

        fonteMusica = gameObject.AddComponent<AudioSource>();
        fonteMusica.playOnAwake = false;
        fonteMusica.spatialBlend = 0f;
        fonteMusica.loop = true;
        fonteMusica.outputAudioMixerGroup = grupoMixer;

        fontePassos = gameObject.AddComponent<AudioSource>();
        fontePassos.playOnAwake = false;
        fontePassos.spatialBlend = 0f;
        fontePassos.loop = true;
        fontePassos.outputAudioMixerGroup = grupoMixer;

        AplicarVolumeSalvo();
        
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    private void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    // Preenche a lista com uma linha para cada som do enum (sem apagar o que ja foi arrastado).
    private void Reset()
    {
        Completar();
    }

    [ContextMenu("Completar lista de sons")]
    public void Completar()
    {
        Som[] todos = (Som[])Enum.GetValues(typeof(Som));
        System.Collections.Generic.List<EntradaSom> lista = new System.Collections.Generic.List<EntradaSom>();
        if (sons != null) lista.AddRange(sons);

        for (int i = 0; i < todos.Length; i++)
        {
            bool achou = false;
            for (int j = 0; j < lista.Count; j++)
            {
                if (lista[j] != null && lista[j].som == todos[i]) { achou = true; break; }
            }
            if (!achou)
            {
                EntradaSom e = new EntradaSom();
                e.som = todos[i];
                e.volume = todos[i] == Som.Passo ? 0.6f : 1f;
                e.variacaoDeTom = todos[i] == Som.Passo ? 0.08f : 0.03f;
                lista.Add(e);
            }
        }

        sons = lista.ToArray();
    }

    // ================= tocar =================

    /// <summary>Toca um som da lista. Se nao houver clip para ele, nao faz nada.</summary>
    public static void Tocar(Som som)
    {
        if (Instancia != null) Instancia.Reproduzir(som);
    }

    private void Reproduzir(Som som)
    {
        if (sons == null || pool == null) return;

        EntradaSom entrada = null;
        for (int i = 0; i < sons.Length; i++)
        {
            if (sons[i] != null && sons[i].som == som) { entrada = sons[i]; break; }
        }
        if (entrada == null || entrada.clips == null || entrada.clips.Length == 0) return;

        // sorteia um clip diferente do ultimo
        int escolhido = 0;
        if (entrada.clips.Length > 1)
        {
            do { escolhido = UnityEngine.Random.Range(0, entrada.clips.Length); }
            while (escolhido == entrada.ultimoClip);
        }
        entrada.ultimoClip = escolhido;

        AudioClip clip = entrada.clips[escolhido];
        if (clip == null) return;

        AudioSource fonte = pool[proximaFonte];
        proximaFonte = (proximaFonte + 1) % pool.Length;
        fonte.pitch = 1f + UnityEngine.Random.Range(-entrada.variacaoDeTom, entrada.variacaoDeTom);
        fonte.PlayOneShot(clip, entrada.volume * volumeGeral);
    }

    // ================= automaticos =================

private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        xomi = null;
        movimento = null;
        inventario = null;
        andandoAntes = false;
        pausadoAntes = PauseMenu.jogoPausado;
        inventarioAbertoAntes = false;
        proximaBuscaXomi = 0f;
        proximaBuscaInventario = 0f;

        if (fontePassos != null) { fontePassos.Stop(); fontePassos.clip = null; }
        AplicarVolumeSalvo();
        LigarSonsNoMixer();
        TocarMusicaDaCena(cena.name);

        if (sonsDeBotaoAutomaticos) AdicionarSomNosBotoes();
    }

    // ================= musica e volume =================

    // O slider das Opcoes grava "volume" no PlayerPrefs; aqui ele vale em qualquer cena, nao so no menu.
    private void AplicarVolumeSalvo()
    {
        if (mixer == null) return;
        float valor = PlayerPrefs.GetFloat("volume", 1f);
        mixer.SetFloat("MasterVolume", Mathf.Log10(Mathf.Max(valor, 0.0001f)) * 20f);
    }

    // Qualquer AudioSource da cena sem grupo (rato, buraco, Tulipa...) passa a obedecer o slider de volume.
    private void LigarSonsNoMixer()
    {
        if (grupoMixer == null) return;
        AudioSource[] todas = FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < todas.Length; i++)
        {
            if (todas[i].outputAudioMixerGroup == null) todas[i].outputAudioMixerGroup = grupoMixer;
        }
    }

    private void TocarMusicaDaCena(string nomeDaCena)
    {
        if (fonteMusica == null) return;
        
AudioClip desejada = null;
        if (nomeDaCena == cenaDoMenu) desejada = musicaMenu;
        else if (nomeDaCena != cenaDeBatalha) desejada = musicaCenario;

        if (desejada == null)
        {
            fonteMusica.Stop();
            fonteMusica.clip = null;
            return;
        }

        fonteMusica.volume = volumeMusica;
        // mesma musica continua de onde esta (nao reinicia ao trocar de cena do jogo)
        if (fonteMusica.clip == desejada && fonteMusica.isPlaying) return;

        fonteMusica.clip = desejada;
        fonteMusica.Play();
    }

private void Start()
    {
        LigarSonsNoMixer();
        // a primeira cena carrega antes do sceneLoaded deste objeto existir: toca a musica dela agora
        TocarMusicaDaCena(SceneManager.GetActiveScene().name);
        if (sonsDeBotaoAutomaticos) AdicionarSomNosBotoes();
    }

    private static void AdicionarSomNosBotoes()
    {
        Button[] botoes = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < botoes.Length; i++)
        {
            if (botoes[i].GetComponent<SomBotaoUI>() == null)
                botoes[i].gameObject.AddComponent<SomBotaoUI>();
        }
    }

    private void Update()
    {
        if (passosAutomaticos) AtualizarPassos();
        if (sonsDePausaEInventarioAutomaticos) AtualizarPausaEInventario();
    }

private void AtualizarPassos()
    {
        if (xomi == null)
        {
            ParouDeAndar();
            if (Time.unscaledTime >= proximaBuscaXomi)
            {
                proximaBuscaXomi = Time.unscaledTime + 0.5f;
                xomi = CutsceneUtil.AcharXomi();
                if (xomi != null)
                {
                    movimento = xomi.GetComponent<NewBehaviourScript>();
                    ultimaPosicao = xomi.position;
                }
            }
            return;
        }

        if (Time.timeScale <= 0f || Time.deltaTime <= 0f)
        {
            ultimaPosicao = xomi.position;
            ParouDeAndar();
            return;
        }

        Vector3 pos = xomi.position;
        float velocidade = (pos - ultimaPosicao).magnitude / Time.deltaTime;
        ultimaPosicao = pos;

        // velocidade absurda = teletransporte (carregar save, trocar de lugar): nao e passo
        bool andando = velocidade >= velocidadeMinima && velocidade < 40f && (movimento == null || movimento.enabled);
        if (!andando)
        {
            ParouDeAndar();
            return;
        }

        // O arquivo Passos e longo (varios passos seguidos): toca em loop enquanto anda e pausa quando para.
        EntradaSom entrada = ProcurarEntrada(Som.Passo);
        if (entrada == null || entrada.clips == null || entrada.clips.Length == 0 || entrada.clips[0] == null) return;

        if (fontePassos.clip != entrada.clips[0])
        {
            fontePassos.clip = entrada.clips[0];
            fontePassos.Stop();
        }
        fontePassos.volume = entrada.volume * volumeGeral;
        if (!fontePassos.isPlaying)
        {
            fontePassos.UnPause(); // continua de onde parou
            if (!fontePassos.isPlaying) fontePassos.Play();
        }
    }

    private void ParouDeAndar()
    {
        if (fontePassos != null && fontePassos.isPlaying) fontePassos.Pause();
    }

    private EntradaSom ProcurarEntrada(Som som)
    {
        if (sons == null) return null;
        for (int i = 0; i < sons.Length; i++)
        {
            if (sons[i] != null && sons[i].som == som) return sons[i];
        }
        return null;
    }

    private void AtualizarPausaEInventario()
    {
        bool pausado = PauseMenu.jogoPausado;
        if (pausado != pausadoAntes)
        {
            pausadoAntes = pausado;
            Tocar(pausado ? Som.PausaAbrir : Som.PausaFechar);
        }

        if (inventario == null)
        {
            if (Time.unscaledTime >= proximaBuscaInventario)
            {
                proximaBuscaInventario = Time.unscaledTime + 0.5f;
                inventario = FindFirstObjectByType<IventarioJogador>();
            }
            return;
        }

        bool aberto = inventario.EstaAberto;
        if (aberto != inventarioAbertoAntes)
        {
            inventarioAbertoAntes = aberto;
            Tocar(aberto ? Som.InventarioAbrir : Som.InventarioFechar);
        }
    }
}

/// <summary>Colocado sozinho em cada Button: som ao passar o mouse e ao clicar.</summary>
public class SomBotaoUI : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    private Button botao;

    private void Awake()
    {
        botao = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData dados)
    {
        if (botao != null && botao.interactable) GerenciadorSons.Tocar(Som.MenuNavegar);
    }

    public void OnPointerClick(PointerEventData dados)
    {
        if (botao == null || !botao.interactable) return;

        string nome = name.ToLowerInvariant();
        bool voltar = nome.Contains("voltar") || nome.Contains("sair") || nome.Contains("fechar");
        GerenciadorSons.Tocar(voltar ? Som.MenuVoltar : Som.MenuConfirmar);
    }
}

using UnityEngine;

/// <summary>
/// Saco de lixo que pode ser revistado uma vez: perto dele aparece o icone "E".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BuscaSacoLixo : MonoBehaviour
{
    public SacosDeLixo gerenciador;
    public GameObject iconeInteracao;
    public KeyCode tecla = KeyCode.E;

    private static BuscaSacoLixo sacoPerto;
    private static int frameBusca = -1;

    private Transform jogador;

    /// <summary>Verdadeiro quando a tecla E pertence a um saco (evita abrir outro objeto junto).</summary>
    public static bool UsandoTeclaE
    {
        get { return (sacoPerto != null && !sacoPerto.Revistado) || Time.frameCount == frameBusca; }
    }

    public string Id
    {
        get { return gameObject.scene.name + "/" + name; }
    }

    public bool Revistado
    {
        get { return EstadoXomi.FoiColetado(Id); }
    }

    private void Start()
    {
        MostrarIcone(false);
    }

    private void Update()
    {
        bool disponivel = jogador != null && !Revistado && Time.timeScale > 0f && MovimentoLiberado();
        MostrarIcone(disponivel);

        if (disponivel && Input.GetKeyDown(tecla))
        {
            frameBusca = Time.frameCount;
            gerenciador.Revistar(this, jogador);
        }
    }

    public void Concluir()
    {
        EstadoXomi.MarcarColetado(Id);
        MostrarIcone(false);
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player")) return;

        jogador = outro.transform;
        sacoPerto = this;
    }

    private void OnTriggerExit2D(Collider2D outro)
    {
        if (outro.CompareTag("Player")) Soltar();
    }

    private void OnDisable()
    {
        Soltar();
    }

    private void Soltar()
    {
        jogador = null;
        if (sacoPerto == this) sacoPerto = null;
        MostrarIcone(false);
    }

    // O script de movimento fica desligado durante dialogos e cutscenes.
    private bool MovimentoLiberado()
    {
        NewBehaviourScript movimento = jogador.GetComponent<NewBehaviourScript>();
        return movimento == null || movimento.enabled;
    }

    private void MostrarIcone(bool mostrar)
    {
        if (iconeInteracao != null && iconeInteracao.activeSelf != mostrar)
            iconeInteracao.SetActive(mostrar);
    }
}

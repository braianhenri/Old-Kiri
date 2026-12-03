using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Garante que so UMA interface fica aberta por vez (criado sozinho ao iniciar o jogo, em qualquer cena):
///  - durante conversas/cutscenes (movimento do Xomi travado) nao abre inventario (Q) nem pausa (Esc);
///  - com o menu de pausa aberto, o Q nao abre o inventario;
///  - com o inventario aberto, o Esc fecha o inventario (em vez de abrir a pausa);
///  - se uma conversa comecar com o inventario aberto, o inventario fecha.
/// Roda antes dos outros scripts (execution order -1000) e so liga/desliga PauseMenu e IventarioJogador.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class GuardaUI : MonoBehaviour
{
    // Seguranca: se algo deixar o Xomi travado por tempo demais, a pausa volta a funcionar.
    private const float TempoMaximoDeBloqueio = 120f;

    private static GuardaUI instancia;

    private PauseMenu pausa;
    private IventarioJogador inventario;
    private NewBehaviourScript movimento;
    private float tempoTravado;
    private float proximaBusca;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Criar()
    {
        if (instancia != null) return;
        GameObject go = new GameObject("GuardaUI (automatico)");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<GuardaUI>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        pausa = null;
        inventario = null;
        movimento = null;
        tempoTravado = 0f;
        proximaBusca = 0f;
    }

    private void Update()
    {
        if (pausa == null || inventario == null || movimento == null)
        {
            if (Time.unscaledTime >= proximaBusca)
            {
                proximaBusca = Time.unscaledTime + 0.5f;
                if (pausa == null) pausa = FindFirstObjectByType<PauseMenu>();
                if (inventario == null) inventario = FindFirstObjectByType<IventarioJogador>();
                if (movimento == null)
                {
                    Transform xomi = CutsceneUtil.AcharXomi();
                    if (xomi != null) movimento = xomi.GetComponent<NewBehaviourScript>();
                }
            }
        }

        // conversa / cutscene = o script de movimento do Xomi esta desligado
        bool travado = movimento != null && !movimento.enabled;
        tempoTravado = travado ? tempoTravado + Time.unscaledDeltaTime : 0f;
        bool emConversa = travado && tempoTravado < TempoMaximoDeBloqueio;

        bool pausado = PauseMenu.jogoPausado;
        bool inventarioAberto = inventario != null && inventario.EstaAberto;

        if (inventario != null)
        {
            // uma conversa que comeca com o inventario aberto fecha o inventario
            if (emConversa && inventarioAberto)
            {
                inventario.FecharInventario();
            }

            // Q so funciona fora de conversa e sem o menu de pausa aberto (aberto, ele pode fechar)
            bool bloquearInventario = (emConversa || pausado) && !inventarioAberto;
            if (inventario.enabled == bloquearInventario) inventario.enabled = !bloquearInventario;
        }

        if (pausa != null)
        {
            // Esc com o inventario aberto so fecha o inventario
            if (inventarioAberto && Input.GetKeyDown(KeyCode.Escape))
            {
                inventario.FecharInventario();
            }

            // Esc nao abre a pausa em conversa nem com o inventario aberto (se ja esta pausado, continua podendo despausar)
            bool bloquearPausa = !pausado && (emConversa || inventarioAberto);
            if (pausa.enabled == bloquearPausa) pausa.enabled = !bloquearPausa;
        }
    }
}

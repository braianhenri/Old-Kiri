using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Controla SO o fluxo de turnos da batalha: jogador -> inimigo -> jogador... ate vitoria, derrota ou fuga.
/// O que acontece em cada acao fica no ControladorCombate; o que acontece depois da batalha tambem.
/// </summary>
public class GerenciadorBatalha : MonoBehaviour
{
    public enum EstadoBatalha { Inativo, TurnoJogador, TurnoInimigo, Vitoria, Derrota, Fuga }

    public static GerenciadorBatalha Instancia { get; private set; }

    // Avisos para o ControladorCombate
    public static event Action<int> OnTurnoMudou;      // comecou o turno N do jogador
    public static event Action OnAcaoInimiga;          // e a vez do inimigo agir
    public static event Action OnBatalhaTerminou;      // veja ObterEstadoAtual() para saber como acabou

    [Header("Referencias")]
    [SerializeField] private BarraHP barraHPJogador;

    [Header("Tempo")]
    [Tooltip("Pausa (segundos) entre o fim do turno do jogador e o inimigo agir.")]
    [SerializeField] private float delayAcaoInimigo = 1.5f;

    private EstadoBatalha estado = EstadoBatalha.Inativo;
    private int turno;

    private void Awake() { Instancia = this; }

    private void OnDestroy() { if (Instancia == this) Instancia = null; }

    public EstadoBatalha ObterEstadoAtual() { return estado; }

    // ---------- fluxo ----------

    public void AtivarBatalha()
    {
        if (estado != EstadoBatalha.Inativo) return;
        turno = 0;
        ComecarTurnoJogador();
    }

    private void ComecarTurnoJogador()
    {
        turno++;
        estado = EstadoBatalha.TurnoJogador;
        if (OnTurnoMudou != null) OnTurnoMudou(turno);
    }

    /// <summary>O jogador terminou a acao dele: passa a vez para o inimigo.</summary>
    public void FinalizarTurnoJogador()
    {
        if (estado != EstadoBatalha.TurnoJogador) return;
        estado = EstadoBatalha.TurnoInimigo;
        StartCoroutine(EsperarEAgirInimigo());
    }

    private IEnumerator EsperarEAgirInimigo()
    {
        yield return new WaitForSeconds(delayAcaoInimigo);
        if (estado != EstadoBatalha.TurnoInimigo) yield break;

        if (OnAcaoInimiga != null) OnAcaoInimiga();
        else TerminarTurnoInimigo();
    }

    /// <summary>O inimigo terminou a acao dele: volta para o jogador.</summary>
    public void TerminarTurnoInimigo()
    {
        if (estado != EstadoBatalha.TurnoInimigo) return;
        ComecarTurnoJogador();
    }

    // ---------- fim da batalha ----------

    public void FinalizarBatalha(bool jogadorVenceu)
    {
        Terminar(jogadorVenceu ? EstadoBatalha.Vitoria : EstadoBatalha.Derrota);
    }

    public void FugirDaBatalha()
    {
        Terminar(EstadoBatalha.Fuga);
    }

    private void Terminar(EstadoBatalha final)
    {
        if (estado == EstadoBatalha.Vitoria || estado == EstadoBatalha.Derrota || estado == EstadoBatalha.Fuga) return;
        estado = final;
        Time.timeScale = 1f;
        if (OnBatalhaTerminou != null) OnBatalhaTerminou();
    }

    // ---------- vida do jogador ----------

    public void AplicarDanoJogador(int quantidade)
    {
        if (barraHPJogador == null) return;
        barraHPJogador.ReceberDano(quantidade);
        if (barraHPJogador.ObterVidaAtual() <= 0) FinalizarBatalha(false);
    }

    public void CurarJogador(int quantidade)
    {
        if (barraHPJogador != null) barraHPJogador.Curar(quantidade);
    }
}

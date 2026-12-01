using UnityEngine;

public enum ResultadoBatalha { Nenhum, Vitoria, Derrota, Fuga }

/// <summary>
/// Ponte entre a cena do mapa e a cena de batalha.
/// O DialogoTaison grava Cena e PosicaoXomi ao iniciar a luta; o ControladorCombate grava o Resultado
/// ao terminar; o DialogoTaison le tudo de volta ao reabrir a cena.
/// </summary>
public static class RetornoBatalha
{
    public static string Cena;
    public static Vector3 PosicaoXomi;
    public static bool TemPosicao;
    public static ResultadoBatalha Resultado = ResultadoBatalha.Nenhum;

    public static bool Voltando { get { return Resultado != ResultadoBatalha.Nenhum; } }

    public static void Limpar()
    {
        Cena = null;
        TemPosicao = false;
        Resultado = ResultadoBatalha.Nenhum;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Resetar() { Limpar(); }
}

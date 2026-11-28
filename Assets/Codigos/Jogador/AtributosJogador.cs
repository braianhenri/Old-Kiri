using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AtributosJogador : MonoBehaviour
{
    public Atributos atributos;

    private int vidaMaximaCache;
    private int ataqueCache;
    private int ataqueCriticoCache;

    void Start()
    {
        AtualizarCache();
    }

    private void AtualizarCache()
    {
        // A Vida definida no Inspector (componente Atributos) e o proprio HP maximo: Vida 100 = 100 de HP.
        vidaMaximaCache = Mathf.Max(1, atributos.vida);
        ataqueCache = 10 + atributos.força * 2;
        ataqueCriticoCache = atributos.força * 10;
    }

    public int VidaMaxima()
    {
        AtualizarCache();
        return vidaMaximaCache;
    }

    public int Ataque()
    {
        AtualizarCache();
        return ataqueCache;
    }

    public int AtaqueCritico()
    {
        AtualizarCache();
        return ataqueCriticoCache;
    }
}

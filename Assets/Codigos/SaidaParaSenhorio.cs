using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Cena02: saida de baixo do mapa. Depois da conversa/luta com o Taison, leva o Xomi de volta ao senhorio.
[RequireComponent(typeof(Collider2D))]
public class SaidaParaSenhorio : MonoBehaviour
{
    public string cenaSenhorio = "cena03";
    public float tempoFade = 1f;

    bool saindo;

    void OnTriggerEnter2D(Collider2D outro) { Tentar(outro); }
    void OnTriggerStay2D(Collider2D outro) { Tentar(outro); }

    void Tentar(Collider2D outro)
    {
        if (saindo || !EstadoXomi.VoltarAoSenhorio || !outro.CompareTag("Player")) return;

        saindo = true;
        StartCoroutine(Sair());
    }

    IEnumerator Sair()
    {
        CutsceneUtil.TravarXomi(true);
        TelaFade fade = TelaFade.Criar(0f);
        yield return StartCoroutine(fade.Animar(1f, tempoFade));
        Time.timeScale = 1f;
        SceneManager.LoadScene(cenaSenhorio);
    }
}

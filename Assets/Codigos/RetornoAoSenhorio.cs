using System.Collections;
using UnityEngine;

// Cena03: quando o Xomi volta da cena02, pula a Marta e a abordagem e deixa o senhorio esperando por ele.
public class RetornoAoSenhorio : MonoBehaviour
{
    [Tooltip("Objetos da primeira passagem (Marta e senhorio da abordagem)")]
    public GameObject[] desligarNoRetorno;
    [Tooltip("Senhorio que espera o Xomi (fica DESLIGADO na cena)")]
    public SenhorioFinal senhorio;
    public GameObject setaGuia;
    [Tooltip("Onde o Xomi aparece ao voltar (topo do mapa)")]
    public Vector2 chegadaXomi = new Vector2(0f, 31f);
    public float tempoFade = 1f;

    void Awake()
    {
        if (!EstadoXomi.VoltarAoSenhorio) return;

        foreach (GameObject objeto in desligarNoRetorno)
            if (objeto != null) objeto.SetActive(false);

        Transform xomi = CutsceneUtil.AcharXomi();
        if (xomi != null)
        {
            xomi.position = new Vector3(chegadaXomi.x, chegadaXomi.y, xomi.position.z);
            Rigidbody2D rb = xomi.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = chegadaXomi;

            // a camera ja comeca no Xomi, sem deslizar pelo mapa
            foreach (var camera in FindObjectsByType<Cinemachine.CinemachineVirtualCamera>(FindObjectsSortMode.None))
            {
                Vector3 p = camera.transform.position;
                camera.transform.position = new Vector3(chegadaXomi.x, chegadaXomi.y, p.z);
                camera.PreviousStateIsValid = false;
            }
        }

        senhorio.gameObject.SetActive(true);
        senhorio.Armar();
        if (setaGuia != null) setaGuia.SetActive(true);
    }

    IEnumerator Start()
    {
        if (!EstadoXomi.VoltarAoSenhorio) yield break;

        TelaFade fade = TelaFade.Criar(1f);
        CutsceneUtil.XomiOlhar(false);
        yield return null;
        yield return StartCoroutine(fade.Animar(0f, tempoFade));
    }
}

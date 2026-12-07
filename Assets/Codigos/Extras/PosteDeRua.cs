using UnityEngine;

// Poste de rua: o colisor fica so na base (no objeto raiz). O desenho passa por tras do Xomi quando ele esta
// na frente do poste (mais abaixo na tela) e por cima dele quando ele esta atras (mais acima).
public class PosteDeRua : MonoBehaviour
{
    [Tooltip("Desenho do poste. Se ficar vazio, usa o primeiro SpriteRenderer dos filhos.")]
    public SpriteRenderer desenho;
    [Tooltip("Ordem do desenho quando o Xomi esta na frente do poste")]
    public int ordemAtras = -1;
    [Tooltip("Ordem do desenho quando o Xomi esta atras do poste")]
    public int ordemFrente = 2;

    [Tooltip("Quanto a base do poste fica abaixo do ponto do objeto (use -2.7 so no poste da Alana, cujo objeto fica no meio do desenho)")]
    public float deslocamentoBaseY = 0f;

    Transform xomi;
    Collider2D colisorXomi;

    void Awake()
    {
        if (desenho == null) desenho = GetComponentInChildren<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (desenho == null) return;

        if (xomi == null)
        {
            xomi = CutsceneUtil.AcharXomi();
            if (xomi == null) return;
            colisorXomi = xomi.GetComponent<Collider2D>();
        }

        float pes = colisorXomi != null ? colisorXomi.bounds.min.y : xomi.position.y - 1.7f;
        desenho.sortingOrder = pes > transform.position.y + deslocamentoBaseY ? ordemFrente : ordemAtras;
    }
}

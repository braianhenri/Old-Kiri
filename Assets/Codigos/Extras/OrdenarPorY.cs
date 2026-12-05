using UnityEngine;

// Faz o desenho respeitar a profundidade: quem esta mais abaixo na tela aparece na frente.
// Assim o Xomi passa ATRAS de um morador quando esta acima dele, e na FRENTE quando esta abaixo,
// em vez de parecer que atravessa o sprite.
// Usa o pe do personagem: base do collider (ou o centro dele, se for um collider baixo so nos pes);
// sem collider, a base do sprite.
// Uma filha chamada "Sombra" (com SpriteRenderer) fica logo atras do personagem.
[DisallowMultipleComponent]
public class OrdenarPorY : MonoBehaviour
{
    [Tooltip("Valor somado a ordem final. Deixe 0 para personagens e postes.")]
    public int ordemBase = 0;
    [Tooltip("Quantos niveis de ordem por unidade de altura. 10 e suficiente.")]
    public float precisao = 10f;
    [Tooltip("Ajuste fino da altura do pe usada na ordenacao.")]
    public float ajusteY = 0f;

    SpriteRenderer sr;
    Collider2D col;
    SpriteRenderer sombra;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        Transform s = transform.Find("Sombra");
        if (s != null) sombra = s.GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (sr == null) return;

        float y;
        if (col != null && col.enabled)
        {
            Bounds b = col.bounds;
            y = b.size.y < 1.5f ? b.center.y : b.min.y;   // collider baixo = faixa dos pes
        }
        else
        {
            y = sr.bounds.min.y;
        }

        int ordem = ordemBase - Mathf.RoundToInt((y + ajusteY) * precisao);
        sr.sortingOrder = ordem;
        if (sombra != null) sombra.sortingOrder = ordem - 1;
    }
}

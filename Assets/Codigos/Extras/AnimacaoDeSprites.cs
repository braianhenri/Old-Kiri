using UnityEngine;

/// <summary>
/// Animacao simples de sprites (ex.: gatinho parado respirando). Arraste os quadros em ordem.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AnimacaoDeSprites : MonoBehaviour
{
    public Sprite[] quadros;
    [Tooltip("Quadros por segundo")]
    public float velocidade = 6f;
    [Tooltip("Cada bichinho comeca num quadro diferente (nao ficam todos sincronizados)")]
    public bool comecarEmQuadroAleatorio = true;

    private SpriteRenderer sr;
    private float tempo;
    private int atual;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (comecarEmQuadroAleatorio && quadros != null && quadros.Length > 0)
            atual = Random.Range(0, quadros.Length);
    }

    private void Update()
    {
        if (quadros == null || quadros.Length < 2) return;

        tempo += Time.deltaTime * velocidade;
        while (tempo >= 1f)
        {
            tempo -= 1f;
            atual = (atual + 1) % quadros.Length;
        }
        sr.sprite = quadros[atual];
    }
}

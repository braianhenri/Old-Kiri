using UnityEngine;

/// <summary>
/// Icone da tecla E (o mesmo sprite roxo da cena do Taison) que aparece flutuando acima de quem da pra interagir.
/// Prefab: Assets/Resources/IconeTeclaE.prefab.
///
/// Como se comporta:
///  - Mostrar(alvo, altura): liga o icone, "pula" para dentro (animacao rapida) e fica balancando acima do alvo.
///  - Esconder(): encolhe e desliga sozinho.
/// Quem usa decide QUANDO mostrar (ex.: Cena04Final mostra no morador mais perto do Xomi).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class IconeTeclaE : MonoBehaviour
{
    [Header("Aparencia")]
    [Tooltip("Tamanho final do icone (0.5 = igual ao da cena do Taison)")]
    public float escala = 0.5f;
    [Tooltip("Ordem de desenho: alto para ficar sempre na frente dos personagens")]
    public int ordemDeDesenho = 50;

    [Header("Movimento")]
    public float amplitudeBalanco = 0.12f;
    public float velocidadeBalanco = 4f;

    [Header("Entrada e saida")]
    [Tooltip("Segundos da animacao de aparecer e sumir")]
    public float duracao = 0.15f;

    private Transform alvo;
    private float altura;
    private bool visivel;
    private float progresso;
    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = ordemDeDesenho;
        transform.localScale = Vector3.zero;
    }

    /// <summary>Mostra o icone flutuando a "alturaAcima" unidades acima do centro do alvo.</summary>
    public void Mostrar(Transform novoAlvo, float alturaAcima)
    {
        bool trocouAlvo = novoAlvo != alvo;
        alvo = novoAlvo;
        altura = alturaAcima;
        visivel = true;

        if (!gameObject.activeSelf)
        {
            progresso = 0f;
            gameObject.SetActive(true);
        }
        else if (trocouAlvo)
        {
            progresso = 0f; // reinicia a animacao ao mudar de morador
        }

        Posicionar();
    }

    /// <summary>Esconde o icone (com animacao) e desliga o objeto.</summary>
    public void Esconder()
    {
        visivel = false;
    }

    private void Update()
    {
        float passo = duracao > 0f ? Time.unscaledDeltaTime / duracao : 1f;
        progresso = Mathf.MoveTowards(progresso, visivel ? 1f : 0f, passo);

        transform.localScale = Vector3.one * (escala * Suavizar(progresso));

        if (visivel) Posicionar();
        else if (progresso <= 0f) gameObject.SetActive(false);
    }

    private void Posicionar()
    {
        if (alvo == null) return;
        float balanco = Mathf.Sin(Time.unscaledTime * velocidadeBalanco) * amplitudeBalanco;
        Vector3 p = alvo.position;
        transform.position = new Vector3(p.x, p.y + altura + balanco, p.z);
    }

    // "pulinho" ao aparecer (passa um pouco do tamanho final e volta)
    private static float Suavizar(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }
}

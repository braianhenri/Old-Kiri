using UnityEngine;

/// <summary>
/// Bicho de ambientacao: troca os quadros da folha de sprites e, se quiser, anda de um lado
/// para o outro (ex: rato atravessando a rua). Nao tem colisao, so enfeita a cena.
/// Os quadros desenhados olhando para a direita; o flip e feito automaticamente ao andar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class AnimalAmbiente : MonoBehaviour
{
    [Header("Animacao")]
    public Sprite[] quadros;
    public float quadrosPorSegundo = 6f;
    [Tooltip("Sprites originais olham para a esquerda? (marque se o bicho anda de costas ao andar para a direita)")]
    public bool desenhoOlhaParaEsquerda = false;

    [Header("Caminhada (opcional)")]
    public bool andar = false;
    [Tooltip("Metade do percurso: o bicho anda entre (x - distancia) e (x + distancia).")]
    public float distancia = 3f;
    public float velocidade = 1.2f;
    [Tooltip("Tempo parado em cada ponta.")]
    public Vector2 pausaMinMax = new Vector2(1.5f, 4f);

    private SpriteRenderer sr;
    private float tempoQuadro;
    private int quadroAtual;
    private float xInicial;
    private int direcao = 1;
    private float pausaAte;
    private bool parado;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        xInicial = transform.position.x;
        tempoQuadro = Random.value; // bichos nao ficam todos sincronizados
        quadroAtual = quadros != null && quadros.Length > 0 ? Random.Range(0, quadros.Length) : 0;
        direcao = Random.value < 0.5f ? -1 : 1;
        if (andar) pausaAte = Time.time + Random.Range(0f, pausaMinMax.y);
    }

    private void Update()
    {
        if (quadros != null && quadros.Length > 1)
        {
            // so anima os quadros de caminhada enquanto anda; parado fica no 1o quadro (cabeca baixa)
            bool animar = !andar || !parado;
            if (animar)
            {
                tempoQuadro += Time.deltaTime;
                float passo = 1f / Mathf.Max(0.1f, quadrosPorSegundo);
                while (tempoQuadro >= passo)
                {
                    tempoQuadro -= passo;
                    quadroAtual = (quadroAtual + 1) % quadros.Length;
                }
            }
            else
            {
                quadroAtual = 0;
            }
            sr.sprite = quadros[quadroAtual];
        }

        if (!andar) return;

        if (Time.time < pausaAte)
        {
            parado = true;
            return;
        }
        parado = false;

        Vector3 p = transform.position;
        p.x += direcao * velocidade * Time.deltaTime;

        float limite = xInicial + direcao * distancia;
        if ((direcao > 0 && p.x >= limite) || (direcao < 0 && p.x <= limite))
        {
            p.x = limite;
            direcao = -direcao;
            pausaAte = Time.time + Random.Range(pausaMinMax.x, pausaMinMax.y);
        }

        transform.position = p;
        sr.flipX = desenhoOlhaParaEsquerda ? direcao > 0 : direcao < 0;
    }
}

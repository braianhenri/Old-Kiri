using UnityEngine;

// Fica num objeto filho do rato (com BoxCollider2D "Is Trigger").
// Quando o Xomi encosta no rato, comeca o modo de batalha (BatalhaRato).
public class ContatoRato : MonoBehaviour
{
    [Header("Rato (objeto com o SpriteRenderer). Se vazio, usa o pai deste objeto")]
    public GameObject rato;

    [Header("Atributos do rato")]
    public string nome = "Rato";
    public int vida = 30;
    public int dano = 6;
    [Range(0f, 1f)] public float precisao = 0.8f;

    [Header("Animacao do ataque do rato na batalha (quadros em ordem)")]
    public Sprite[] spritesAtaque;


    private bool jaLutou;

    private void Awake()
    {
        if (rato == null && transform.parent != null) rato = transform.parent.gameObject;

        // ajusta o colisor ao tamanho do sprite do rato
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        SpriteRenderer sr = rato != null ? rato.GetComponent<SpriteRenderer>() : null;
        if (col != null)
        {
            col.isTrigger = true;
            if (sr != null && sr.sprite != null)
            {
                col.size = sr.sprite.bounds.size;
                col.offset = sr.sprite.bounds.center;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (jaLutou || BatalhaRato.EmBatalha) return;
        if (!outro.CompareTag("Player")) return;

        SpriteRenderer sr = rato != null ? rato.GetComponent<SpriteRenderer>() : null;
        Sprite sprite = sr != null ? sr.sprite : null;
        bool flip = sr != null && sr.flipX;

        jaLutou = true;
        BatalhaRato.Iniciar(rato, sprite, flip, nome, vida, dano, precisao, null, spritesAtaque);
    }
}

using UnityEngine;

// Animacao simples de "respirar" para NPCs parados: alterna entre poucos quadros do sprite.
[RequireComponent(typeof(SpriteRenderer))]
public class IdleQuadros : MonoBehaviour
{
    public Sprite[] quadros;
    [Tooltip("Segundos que cada quadro fica na tela")]
    public float intervalo = 0.6f;

    SpriteRenderer sr;
    float tempo;
    int atual;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        // comeca em um ponto aleatorio para varios NPCs nao "respirarem" juntos
        tempo = Random.value * intervalo;
    }

    void Update()
    {
        if (quadros == null || quadros.Length < 2) return;
        tempo += Time.deltaTime;
        if (tempo < intervalo) return;
        tempo = 0f;
        atual = (atual + 1) % quadros.Length;
        sr.sprite = quadros[atual];
    }
}

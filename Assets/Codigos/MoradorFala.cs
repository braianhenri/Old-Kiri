using UnityEngine;

// Morador/NPC que fala quando o Xomi aperta E perto dele. So fala, sem escolhas.
// (Fica em arquivo proprio: o Unity so guarda o script no objeto se o arquivo tiver o mesmo nome da classe.)
public class MoradorFala : MonoBehaviour
{
    [TextArea(2, 4)] public string[] falas;

    [Tooltip("Rosto mostrado na caixa de dialogo (sprites da animacao de fala)")]
    public Sprite[] rostos;

    [Tooltip("Altura (acima do centro do sprite) onde o icone da tecla E aparece. 0 = calcula pelo sprite.")]
    public float alturaIcone = 0f;
}

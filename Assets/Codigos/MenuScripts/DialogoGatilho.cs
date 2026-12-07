using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DialogoGatilho : MonoBehaviour
{
    [Header("Caixa de diálogo")]
    public GameObject caixaDialogo;
    public TMP_Text texto;

    [Header("Rosto")]
    public Image rostoImagem;
    public Sprite rostoParado;
    public Sprite rostoFalando;

    [Header("Fala")]
    [TextArea(3, 5)]
    public string fala;

    [Tooltip("Nome mostrado na caixa de fala")]
    public string nomeFalante = "Xomi";

    [Header("Velocidade")]
    public float velocidadeTexto = 0.05f;

    [Header("Tempo até desaparecer")]
    public float tempoAteSumir = 3f;

    [Header("Som de digitação")]
    public AudioSource audioSource;
    public AudioClip somTeclado;
    public float intervaloSom = 0.08f;

    private bool jaFalou = false;

    private void Start()
    {
        caixaDialogo.SetActive(false);

        // caixa de fala padrao (mesmo layout da Alana)
        UIRapida.CaixaDeFala ui = UIRapida.CaixaPadrao();
        caixaDialogo = ui.caixa; texto = ui.fala; rostoImagem = ui.rosto;
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (outro.CompareTag("Player") && !jaFalou)
        {
            jaFalou = true;
            StartCoroutine(MostrarDialogo());
        }
    }

    IEnumerator MostrarDialogo()
    {
        CutsceneUtil.TravarXomi(true); // Xomi fica parado durante a fala
        UIRapida.DefinirNome(nomeFalante);
        caixaDialogo.SetActive(true);
        texto.text = "";

        if (rostoImagem != null && rostoParado != null)
        {
            rostoImagem.enabled = true;
            rostoImagem.sprite = rostoParado;
        }

        float contadorSom = 0f;

        foreach (char letra in fala)
        {
            texto.text += letra;

            if (letra != ' ')
            {
                if (audioSource != null && somTeclado != null && contadorSom <= 0f)
                {
                    audioSource.PlayOneShot(somTeclado);
                    contadorSom = intervaloSom;
                }

                if (rostoImagem != null && rostoParado != null && rostoFalando != null)
                {
                    rostoImagem.sprite =
                        (rostoImagem.sprite == rostoParado) ? rostoFalando : rostoParado;
                }
            }

            contadorSom -= velocidadeTexto;
            yield return new WaitForSeconds(velocidadeTexto);
        }

        if (rostoImagem != null && rostoParado != null)
            rostoImagem.sprite = rostoParado;

        yield return new WaitForSeconds(tempoAteSumir);
        CutsceneUtil.TravarXomi(false);
        caixaDialogo.SetActive(false);
    }
}
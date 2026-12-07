using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Brilho do jogo inteiro (menu, cenas, dialogos, creditos). Uma camada por cima de tudo escurece
/// (valor negativo) ou clareia (valor positivo). O slider das Opcoes (-2 a 2) chama Definir().
/// O valor fica salvo no PlayerPrefs "brilho" e e aplicado ao iniciar o jogo. Nao precisa colocar nada na cena.
/// </summary>
public static class BrilhoGlobal
{
    private const float AlfaMaximoEscuro = 0.8f;
    private const float AlfaMaximoClaro = 0.4f;

    private static Image camada;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Iniciar()
    {
        camada = null;
        Definir(PlayerPrefs.GetFloat("brilho", 0f));
    }

    public static void Definir(float valor)
    {
        PlayerPrefs.SetFloat("brilho", valor);
        GarantirCamada();

        float k = Mathf.Clamp(valor, -2f, 2f) / 2f; // -1 .. 1
        if (k < 0f) camada.color = new Color(0f, 0f, 0f, -k * AlfaMaximoEscuro);
        else camada.color = new Color(1f, 1f, 1f, k * AlfaMaximoClaro);
    }

    private static void GarantirCamada()
    {
        if (camada != null) return;

        GameObject go = new GameObject("BrilhoGlobal", typeof(Canvas), typeof(CanvasScaler));
        Object.DontDestroyOnLoad(go);

        Canvas cv = go.GetComponent<Canvas>();
        cv.renderMode = RenderMode.ScreenSpaceOverlay;
        cv.sortingOrder = 32000; // acima de qualquer outra interface

        GameObject img = new GameObject("Camada", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        img.transform.SetParent(go.transform, false);
        RectTransform rt = img.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        camada = img.GetComponent<Image>();
        camada.raycastTarget = false; // nao atrapalha cliques
    }
}

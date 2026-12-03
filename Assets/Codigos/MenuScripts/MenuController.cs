using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuController : MonoBehaviour
{
public void Jogar()
    {
        // abre a tela dos 3 saves (novo jogo / entrar / excluir)
        MenuSaves.Abrir();
    }
}
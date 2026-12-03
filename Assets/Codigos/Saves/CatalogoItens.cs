using UnityEngine;

// Lista de sprites de itens, para o save conseguir devolver o icone certo de cada item ao carregar.
// Fica em Assets/Resources/CatalogoItens.asset. Para atualizar quando criar um item novo:
// menu Old-Kiri > Atualizar catalogo de itens (saves).
public class CatalogoItens : ScriptableObject
{
    public Sprite[] sprites;

    public Sprite Achar(string nome)
    {
        if (string.IsNullOrEmpty(nome) || sprites == null) return null;
        for (int i = 0; i < sprites.Length; i++)
            if (sprites[i] != null && sprites[i].name == nome) return sprites[i];
        return null;
    }
}

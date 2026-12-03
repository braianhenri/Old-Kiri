using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Monta o CatalogoItens com os sprites de todos os Items (prefabs, cenas do Build Settings e pasta Sprites/itens).
public static class CatalogoItensEditor
{
    private const string Pasta = "Assets/Resources";
    private const string Caminho = "Assets/Resources/CatalogoItens.asset";

    [MenuItem("Old-Kiri/Atualizar catalogo de itens (saves)")]
    public static void Reconstruir()
    {
        List<Sprite> lista = new List<Sprite>();

        // prefabs
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (go == null) continue;
            foreach (Item it in go.GetComponentsInChildren<Item>(true)) Adicionar(lista, it.SpriteItem);
        }

        // pasta de itens
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/itens" }))
        {
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                Adicionar(lista, o as Sprite);
        }

        // cenas
        foreach (EditorBuildSettingsScene cena in EditorBuildSettings.scenes)
        {
            Scene sc = SceneManager.GetSceneByPath(cena.path);
            bool jaAberta = sc.IsValid() && sc.isLoaded;
            if (!jaAberta) sc = EditorSceneManager.OpenScene(cena.path, OpenSceneMode.Additive);

            foreach (GameObject raiz in sc.GetRootGameObjects())
                foreach (Item it in raiz.GetComponentsInChildren<Item>(true)) Adicionar(lista, it.SpriteItem);

            if (!jaAberta) EditorSceneManager.CloseScene(sc, true);
        }

        if (!AssetDatabase.IsValidFolder(Pasta)) AssetDatabase.CreateFolder("Assets", "Resources");

        CatalogoItens catalogo = AssetDatabase.LoadAssetAtPath<CatalogoItens>(Caminho);
        if (catalogo == null)
        {
            catalogo = ScriptableObject.CreateInstance<CatalogoItens>();
            AssetDatabase.CreateAsset(catalogo, Caminho);
        }

        catalogo.sprites = lista.ToArray();
        EditorUtility.SetDirty(catalogo);
        AssetDatabase.SaveAssets();
        Debug.Log("CatalogoItens atualizado: " + lista.Count + " sprites.");
    }

    private static void Adicionar(List<Sprite> lista, Sprite s)
    {
        if (s != null && !lista.Contains(s)) lista.Add(s);
    }
}

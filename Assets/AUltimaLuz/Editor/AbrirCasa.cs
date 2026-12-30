using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Um projeto recém-copiado abre numa cena vazia e sem nome. Nesse caso, abre a cena Casa sozinho.
/// </summary>
[InitializeOnLoad]
public static class AbrirCasa
{
    private const string Cena = "Assets/AUltimaLuz/Casa.unity";

    static AbrirCasa()
    {
        EditorApplication.delayCall += AbrirSeEstiverVazio;
    }

    private static void AbrirSeEstiverVazio()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Scene atual = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(atual.path) && !atual.isDirty) EditorSceneManager.OpenScene(Cena);
    }

    [MenuItem("A Última Luz/Abrir a cena Casa")]
    private static void Abrir()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(Cena);
    }
}

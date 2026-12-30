using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Quando o arquivo da cena Casa muda no disco, abre a versão nova sozinho.
/// Não faz nada durante o Play nem se houver mudanças que ainda não foram salvas.
/// </summary>
[InitializeOnLoad]
public static class AtualizarCena
{
    private const string Cena = "Assets/AUltimaLuz/Casa.unity";
    private const string Chave = "AUltimaLuz.VersaoDaCena3";
    private static double proximaChecagem;
    private static bool avisou;
    private static string importada;

    // A própria Unity pode reabrir a cena antes de compilar os scripts novos, e aí os campos novos
    // ficam vazios. Por isso só vale a versão aberta aqui, já com tudo compilado.
    static AtualizarCena()
    {
        EditorSceneManager.sceneSaved += Anotar;
        EditorApplication.update += Checar;
    }

    private static string VersaoNoDisco() => File.GetLastWriteTimeUtc(Cena).Ticks.ToString();

    private static void Anotar(Scene cena)
    {
        if (cena.path != Cena) return;
        SessionState.SetString(Chave, VersaoNoDisco());
        avisou = false;
    }

    private static void Checar()
    {
        if (EditorApplication.timeSinceStartup < proximaChecagem) return;
        proximaChecagem = EditorApplication.timeSinceStartup + 1.0;

        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        Scene atual = SceneManager.GetActiveScene();
        if (atual.path != Cena || SceneManager.sceneCount != 1 || !File.Exists(Cena)) return;
        if (SessionState.GetString(Chave, "") == VersaoNoDisco()) return;

        if (atual.isDirty)
        {
            if (!avisou) Debug.LogWarning("A cena Casa tem uma versão nova, mas a aberta tem mudanças não salvas. Use o menu A Última Luz > Abrir a cena Casa.");
            avisou = true;
            return;
        }

        // Importa antes as peças e os scripts novos, senão a cena abre com peças faltando.
        // Só abre na checagem seguinte: a compilação começa depois do Refresh, e com os scripts
        // antigos os campos novos ficariam vazios.
        if (importada != VersaoNoDisco())
        {
            importada = VersaoNoDisco();
            AssetDatabase.Refresh();
            return;
        }

        Anotar(EditorSceneManager.OpenScene(Cena));
        Debug.Log("A cena Casa foi atualizada para a versão mais nova.");
    }
}

using UnityEditor;

/// <summary>
/// Se um script muda com o jogo em Play, a Unity recarrega tudo no meio da partida e o jogo quebra.
/// Aqui a atualização espera o Play terminar.
/// </summary>
[InitializeOnLoad]
public static class SemRecarregarNoPlay
{
    private static bool travado;

    static SemRecarregarNoPlay()
    {
        EditorApplication.playModeStateChanged += AoMudar;
    }

    private static void AoMudar(PlayModeStateChange estado)
    {
        if (estado == PlayModeStateChange.EnteredPlayMode && !travado)
        {
            travado = true;
            EditorApplication.LockReloadAssemblies();
        }
        else if (estado == PlayModeStateChange.ExitingPlayMode && travado)
        {
            travado = false;
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}

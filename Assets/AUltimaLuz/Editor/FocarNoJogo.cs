using UnityEditor;

/// <summary>
/// Ao apertar Play, mostra a aba Game e coloca o foco nela.
/// Sem isso, a Unity pode continuar na aba Scene, onde não dá para controlar o jogador.
/// </summary>
[InitializeOnLoad]
public static class FocarNoJogo
{
    static FocarNoJogo()
    {
        EditorApplication.playModeStateChanged += AoMudarModo;
    }

    private static void AoMudarModo(PlayModeStateChange modo)
    {
        if (modo == PlayModeStateChange.EnteredPlayMode) EditorApplication.ExecuteMenuItem("Window/General/Game");
    }
}

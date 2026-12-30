using UnityEngine;

/// <summary>
/// Os dois volumes que o jogador escolhe, de 0 a 1, guardados entre uma partida e outra.
/// O volume geral vale para tudo. O dos efeitos vale para tudo menos a música e o vídeo da abertura,
/// que ignoram o volume do AudioListener e seguem só o geral. Efeitos novos já entram sozinhos nessa conta.
/// </summary>
public static class VolumeGeral
{
    private const string ChaveGeral = "VolumeGeral";
    private const string ChaveEfeitos = "VolumeDosEfeitos";

    private static float geral = 1f;
    private static float efeitos = 1f;

    public static float Geral
    {
        get => geral;
        set => Mudar(ref geral, value, ChaveGeral);
    }

    public static float Efeitos
    {
        get => efeitos;
        set => Mudar(ref efeitos, value, ChaveEfeitos);
    }

    /// <summary>Por quanto multiplicar o volume da música e do vídeo da abertura.</summary>
    public static float ForcaDaMusica => Forca(geral);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Carregar()
    {
        geral = Mathf.Clamp01(PlayerPrefs.GetFloat(ChaveGeral, 1f));
        efeitos = Mathf.Clamp01(PlayerPrefs.GetFloat(ChaveEfeitos, 1f));
        Aplicar();
    }

    private static void Mudar(ref float volume, float novo, string chave)
    {
        volume = Mathf.Clamp01(novo);
        PlayerPrefs.SetFloat(chave, volume);
        Aplicar();
    }

    private static void Aplicar() => AudioListener.volume = Forca(geral) * Forca(efeitos);

    // O ouvido percebe pouco as mudanças perto do máximo; ao quadrado, metade da barra soa perto da metade.
    private static float Forca(float volume) => volume * volume;
}

using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Toca o vídeo da abertura com o jogo parado, em uma imagem que a tela de menu mostra.
/// Existe só enquanto o vídeo passa.
/// </summary>
public class VideoDeAbertura : MonoBehaviour
{
    // Se o vídeo travar, a partida começa mesmo assim.
    private const float FolgaEmSegundos = 5f;

    private VideoPlayer video;
    private AudioSource som;
    private RenderTexture imagem;
    private float limite;

    /// <summary>Verdadeiro quando o vídeo chegou ao fim ou não pôde tocar.</summary>
    public bool Acabou { get; private set; }

    /// <summary>Começa a tocar e devolve a imagem onde o vídeo aparece.</summary>
    public Texture Tocar(VideoClip clipe)
    {
        imagem = new RenderTexture((int)clipe.width, (int)clipe.height, 0);
        // Sem isto, a primeira imagem poderia mostrar lixo da memória de vídeo.
        RenderTexture anterior = RenderTexture.active;
        RenderTexture.active = imagem;
        GL.Clear(false, true, Color.black);
        RenderTexture.active = anterior;

        som = gameObject.AddComponent<AudioSource>();
        som.playOnAwake = false;
        som.spatialBlend = 0f;
        som.ignoreListenerPause = true; // os outros sons estão pausados
        som.ignoreListenerVolume = true; // segue o volume geral, e não o dos efeitos
        som.volume = VolumeGeral.ForcaDaMusica;

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = imagem;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // o tempo do jogo está parado
        video.audioOutputMode = VideoAudioOutputMode.AudioSource;
        video.controlledAudioTrackCount = 1;
        video.EnableAudioTrack(0, true);
        video.SetTargetAudioSource(0, som);
        video.source = VideoSource.VideoClip;
        video.clip = clipe;
        video.loopPointReached += _ => Acabou = true;
        video.errorReceived += (_, erro) =>
        {
            Debug.LogWarning("A cena de abertura não tocou: " + erro, this);
            Acabou = true;
        };

        limite = Time.unscaledTime + (float)clipe.length + FolgaEmSegundos;
        video.Play();
        return imagem;
    }

    private void Update()
    {
        if (Time.unscaledTime > limite) Acabou = true;
    }

    private void OnDestroy()
    {
        if (video != null) Destroy(video);
        if (som != null) Destroy(som);
        if (imagem != null)
        {
            imagem.Release();
            Destroy(imagem);
        }
    }
}

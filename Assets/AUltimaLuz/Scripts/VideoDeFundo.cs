using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Dá movimento ao fundo das telas. Procura em Resources/TelasAnimadas um vídeo com o mesmo nome da imagem
/// e o repete no lugar dela. Sem vídeo, ou se ele falhar, a imagem parada continua na tela.
/// </summary>
public class VideoDeFundo : MonoBehaviour
{
    public const string Pasta = "TelasAnimadas/";

    private RawImage destino;
    private VideoPlayer video;
    private RenderTexture quadro;

    /// <summary>Troca a imagem do destino pelo vídeo dela, assim que o primeiro quadro estiver pronto.</summary>
    public void Tocar(RawImage imagem)
    {
        Parar();
        // O vídeo da abertura também passa por aqui, mas em uma RenderTexture, que não tem versão animada.
        Texture parada = imagem.texture;
        if (!(parada is Texture2D) || string.IsNullOrEmpty(parada.name)) return;
        var clipe = Resources.Load<VideoClip>(Pasta + parada.name);
        if (clipe == null) return;

        destino = imagem;
        quadro = new RenderTexture((int)clipe.width, (int)clipe.height, 0);

        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = true;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = quadro;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime; // o tempo do jogo está parado
        video.audioOutputMode = VideoAudioOutputMode.None;
        video.source = VideoSource.VideoClip;
        video.clip = clipe;
        video.sendFrameReadyEvents = true;
        video.frameReady += MostrarPrimeiroQuadro;
        video.errorReceived += (_, erro) => Debug.LogWarning("O fundo animado não tocou: " + erro, this);
        video.Play();
    }

    /// <summary>Para o vídeo e solta a memória dele.</summary>
    public void Parar()
    {
        if (video != null)
        {
            video.frameReady -= MostrarPrimeiroQuadro;
            video.Stop();
            Destroy(video);
            video = null;
        }
        if (quadro != null)
        {
            if (destino != null && destino.texture == quadro) destino.texture = null;
            quadro.Release();
            Destroy(quadro);
            quadro = null;
        }
        destino = null;
    }

    private void OnDestroy() => Parar();

    private void MostrarPrimeiroQuadro(VideoPlayer origem, long numero)
    {
        if (origem != video) return;
        origem.sendFrameReadyEvents = false;
        destino.texture = quadro;
    }
}

using UnityEngine;

/// <summary>
/// Troca aos poucos entre a música do menu e a da partida.
/// Continua tocando com o jogo parado, porque as telas pausam todos os outros sons.
/// </summary>
public class Musica : MonoBehaviour
{
    [SerializeField] private Telas telas;

    [Header("Menu, derrota e vitória")]
    [SerializeField] private AudioClip musicaDoMenu;
    [SerializeField, Range(0f, 1f)] private float volumeDoMenu = 0.5f;

    [Header("Partida")]
    [SerializeField] private AudioClip musicaDaPartida;
    [Tooltip("Baixo de propósito: os passos e a respiração do vilão precisam ser ouvidos.")]
    [SerializeField, Range(0f, 1f)] private float volumeDaPartida = 0.25f;

    [Header("Sustos")]
    [Tooltip("Toca enquanto a entidade persegue ou caça o jogador.")]
    [SerializeField, Range(0f, 1f)] private float volumeDaCacada = 0.4f;
    [Tooltip("Em quanto tempo a música some antes de um susto. A volta é mais lenta.")]
    [SerializeField] private float segundosParaCalar = 0.6f;
    [SerializeField] private float segundosParaVoltar = 5f;

    [SerializeField] private float segundosParaTrocar = 2.5f;

    /// <summary>Os sustos calam a música da partida um pouco antes e a soltam depois.</summary>
    public bool Calada { get; set; }

    // O nível é o da troca entre as músicas; o volume da fonte ainda leva em conta o que o jogador escolheu.
    private class Faixa
    {
        public AudioSource Fonte;
        public float Nivel;
    }

    private Faixa menu;
    private Faixa partida;
    private Faixa cacada;
    private Entidade entidade;

    private void Awake()
    {
        menu = CriarFaixa(musicaDoMenu);
        partida = CriarFaixa(musicaDaPartida);
        cacada = CriarFaixa(Resources.Load<AudioClip>("Sustos/MusicaCacada"));
        entidade = FindAnyObjectByType<Entidade>();
    }

    private void Update()
    {
        bool jogando = !telas.ForaDaPartida;
        bool noMenu = telas.ForaDaPartida && !telas.TocandoAbertura;
        bool perigo = jogando && !Calada && entidade != null && entidade.enabled && (entidade.EstaPerseguindo || entidade.Cacando);
        bool calma = jogando && !Calada && !perigo;
        Aproximar(menu, noMenu ? volumeDoMenu : 0f, volumeDoMenu, segundosParaTrocar);
        Aproximar(partida, calma ? volumeDaPartida : 0f, volumeDaPartida,
            calma ? segundosParaVoltar : Calada || perigo ? segundosParaCalar : segundosParaTrocar);
        Aproximar(cacada, perigo ? volumeDaCacada : 0f, volumeDaCacada, perigo || Calada ? segundosParaCalar : segundosParaTrocar);
    }

    private static void Aproximar(Faixa faixa, float alvo, float volumeCheio, float segundos)
    {
        float passo = volumeCheio * Time.unscaledDeltaTime / Mathf.Max(0.01f, segundos);
        faixa.Nivel = Mathf.MoveTowards(faixa.Nivel, alvo, passo);
        AudioSource fonte = faixa.Fonte;
        fonte.volume = faixa.Nivel * VolumeGeral.ForcaDaMusica;
        if (fonte.clip == null) return;
        if (alvo > 0f && !fonte.isPlaying) fonte.Play();
        else if (faixa.Nivel <= 0f && fonte.isPlaying) fonte.Stop();
    }

    private Faixa CriarFaixa(AudioClip musica)
    {
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.clip = musica;
        fonte.loop = true;
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f;
        fonte.volume = 0f;
        fonte.ignoreListenerPause = true;
        fonte.ignoreListenerVolume = true; // segue o volume geral, e não o dos efeitos
        return new Faixa { Fonte = fonte };
    }
}

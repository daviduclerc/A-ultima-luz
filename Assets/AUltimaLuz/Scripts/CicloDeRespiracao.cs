using UnityEngine;

/// <summary>Tempos de uma respiração, em segundos, e quanto cada ciclo pode variar.</summary>
[System.Serializable]
public class RitmoDaRespiracao
{
    [Tooltip("Segundos puxando o ar. Deve ser menor que o tempo de soltar.")]
    public float puxar;
    [Tooltip("Pequena pausa com o peito cheio.")]
    public float pausaNoTopo;
    [Tooltip("Segundos soltando o ar, mais devagar e relaxado.")]
    public float soltar;
    [Tooltip("Descanso com o peito vazio, antes do próximo ciclo.")]
    public float descanso;
    [Tooltip("Quanto a duração muda de um ciclo para outro (0,2 = até 20%).")]
    [Range(0f, 0.5f)] public float variacaoDaDuracao = 0.2f;
    [Tooltip("Quanto a profundidade muda de um ciclo para outro.")]
    [Range(0f, 0.5f)] public float variacaoDaProfundidade = 0.25f;

    public RitmoDaRespiracao(float puxar, float pausaNoTopo, float soltar, float descanso)
    {
        this.puxar = puxar;
        this.pausaNoTopo = pausaNoTopo;
        this.soltar = soltar;
        this.descanso = descanso;
    }

    /// <summary>Deixa este ritmo entre outros dois: 0 é o primeiro e 1 é o segundo.</summary>
    public void Misturar(RitmoDaRespiracao a, RitmoDaRespiracao b, float parte)
    {
        puxar = Mathf.Lerp(a.puxar, b.puxar, parte);
        pausaNoTopo = Mathf.Lerp(a.pausaNoTopo, b.pausaNoTopo, parte);
        soltar = Mathf.Lerp(a.soltar, b.soltar, parte);
        descanso = Mathf.Lerp(a.descanso, b.descanso, parte);
        variacaoDaDuracao = Mathf.Lerp(a.variacaoDaDuracao, b.variacaoDaDuracao, parte);
        variacaoDaProfundidade = Mathf.Lerp(a.variacaoDaProfundidade, b.variacaoDaProfundidade, parte);
    }
}

public enum FaseDaRespiracao { Puxando, PausaNoTopo, Soltando, Descanso }

/// <summary>
/// Um ciclo de respiração que nunca se repete igual: puxa rápido, para um instante e solta devagar.
/// O som e o movimento leem os mesmos valores, por isso andam sempre juntos.
/// </summary>
public class CicloDeRespiracao
{
    private RitmoDaRespiracao ritmo;
    private float semente;
    private int numeroDoCiclo;
    private float progresso;
    private float desvioDaDuracao;
    private float arNoInicio;
    private float arNoFim;

    public FaseDaRespiracao Fase { get; private set; } = FaseDaRespiracao.Descanso;

    /// <summary>Quanto ar há no peito: 0 vazio, perto de 1 cheio.</summary>
    public float Ar { get; private set; }

    /// <summary>Volume do som, de 0 a 1: abre no começo de cada sopro e fecha antes de o próximo começar.</summary>
    public float Fluxo { get; private set; }

    /// <summary>Quantos segundos a fase atual dura no ritmo de agora.</summary>
    public float SegundosDaFase { get; private set; } = 1f;

    /// <summary>Muda a cada fase nova, para quem precisa saber que ela começou.</summary>
    public int Contagem { get; private set; }

    /// <param name="velocidade">1 é o ritmo normal; maior que 1 respira mais rápido.</param>
    public void Avancar(float dt, RitmoDaRespiracao novoRitmo, float velocidade = 1f)
    {
        bool primeiraVez = ritmo == null;
        // Um ritmo novo só apressa ou acalma a fase atual. Nunca corta o ar no meio.
        ritmo = novoRitmo;
        if (primeiraVez)
        {
            semente = Random.Range(0f, 100f);
            Comecar(FaseDaRespiracao.Puxando);
        }

        SegundosDaFase = DuracaoDaFase() / velocidade;
        progresso += dt / SegundosDaFase;
        if (progresso >= 1f)
        {
            Ar = arNoFim;
            Comecar((FaseDaRespiracao)(((int)Fase + 1) % 4));
            SegundosDaFase = DuracaoDaFase() / velocidade;
        }
        Atualizar();
    }

    /// <summary>Segura o ar onde está. O som some bem rápido, mas sem estalo.</summary>
    public void Prender(float dt) => Fluxo = Mathf.MoveTowards(Fluxo, 0f, dt * 8f);

    /// <summary>Depois de prender: solta o ar que ficou no peito ou, se estava vazio, puxa.</summary>
    public void VoltarARespirar() => Comecar(Ar > 0.3f ? FaseDaRespiracao.Soltando : FaseDaRespiracao.Puxando);

    private void Comecar(FaseDaRespiracao fase)
    {
        Fase = fase;
        Contagem++;
        progresso = 0f;
        arNoInicio = Ar;
        arNoFim = Ar;
        if (ritmo == null) return;

        switch (fase)
        {
            case FaseDaRespiracao.Puxando:
                numeroDoCiclo++;
                arNoFim = 1f + Ruido(1) * ritmo.variacaoDaProfundidade;
                break;
            case FaseDaRespiracao.Soltando:
                arNoFim = 0f;
                break;
        }
        desvioDaDuracao = Ruido(2 + (int)fase);
    }

    private float DuracaoDaFase()
    {
        float segundos = Fase == FaseDaRespiracao.Puxando ? ritmo.puxar
            : Fase == FaseDaRespiracao.PausaNoTopo ? ritmo.pausaNoTopo
            : Fase == FaseDaRespiracao.Soltando ? ritmo.soltar
            : ritmo.descanso;
        return Mathf.Max(0.02f, segundos * (1f + desvioDaDuracao * ritmo.variacaoDaDuracao));
    }

    private void Atualizar()
    {
        float t = progresso;
        float curva = 0f;
        if (Fase == FaseDaRespiracao.Puxando)
        {
            // Começa e termina suave (ease-in-out).
            curva = Mathf.SmoothStep(0f, 1f, t);
        }
        else if (Fase == FaseDaRespiracao.Soltando)
        {
            // Solta mais no começo e vai relaxando até o fim.
            float relaxado = 1f - Mathf.Pow(1f - t, 1.6f);
            curva = Mathf.SmoothStep(0f, 1f, relaxado);
        }
        Ar = Mathf.Lerp(arNoInicio, arNoFim, curva);

        // A gravação já tem a força natural do sopro. Aqui o som só abre e fecha, para nenhum atropelar o outro.
        bool passandoAr = Fase == FaseDaRespiracao.Puxando || Fase == FaseDaRespiracao.Soltando;
        float abertura = passandoAr ? Mathf.SmoothStep(0f, 1f, t / 0.06f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.18f) : 0f;
        Fluxo = Mathf.Clamp01(abertura * Mathf.Sqrt(Mathf.Abs(arNoFim - arNoInicio)));
    }

    /// <summary>Ruído de Perlin entre -1 e 1: muda a cada ciclo, sem saltos bruscos.</summary>
    private float Ruido(int linha) =>
        Mathf.Clamp((Mathf.PerlinNoise(semente + numeroDoCiclo * 0.63f, linha * 7.31f) - 0.5f) * 2.6f, -1f, 1f);
}

/// <summary>
/// Toca a respiração seguindo o ciclo, com sopros gravados um a um.
/// O áudio tem 6 puxadas e depois 6 soltadas, cada uma em um espaço de tamanho fixo que termina em silêncio.
/// Cada fase sorteia um sopro diferente do anterior e o ajusta à duração da fase.
/// </summary>
public class VozDaRespiracao
{
    private const int SoprosPorFase = 6;
    private const float RazaoDaSoltada = 1.3f;  // o espaço da soltada é maior que o da puxada
    private const float ParteComSom = 0.85f;    // o resto do espaço é silêncio

    private readonly AudioSource fonte;
    private int fasesVistas = -1;
    private int ultimoSopro;
    private float fimDoSopro;
    private float ajuste = 1f;

    public VozDaRespiracao(AudioSource fonte)
    {
        this.fonte = fonte;
        fonte.playOnAwake = false;
        fonte.loop = false;
        fonte.volume = 0f;
    }

    public void Tocar(CicloDeRespiracao ciclo, AudioClip clipe, float volume, float tom = 1f)
    {
        // Só entra no começo de uma fase: quem chega no meio espera o próximo sopro.
        bool faseNova = fasesVistas != -1 && fasesVistas != ciclo.Contagem;
        fasesVistas = ciclo.Contagem;
        if (faseNova) ComecarSopro(ciclo, clipe, volume);

        // O espaço acabou: para antes de ouvir o sopro seguinte da gravação.
        if (fonte.isPlaying && fonte.time >= fimDoSopro) fonte.Stop();
        fonte.volume = volume * ciclo.Fluxo;
        fonte.pitch = tom * ajuste;
    }

    private void ComecarSopro(CicloDeRespiracao ciclo, AudioClip clipe, float volume)
    {
        fonte.Stop();
        bool puxando = ciclo.Fase == FaseDaRespiracao.Puxando;
        if (clipe == null || volume <= 0f || (!puxando && ciclo.Fase != FaseDaRespiracao.Soltando)) return;

        ultimoSopro = (ultimoSopro + Random.Range(1, SoprosPorFase)) % SoprosPorFase;
        float puxada = clipe.length / (SoprosPorFase * (1f + RazaoDaSoltada));
        float espaco = puxando ? puxada : puxada * RazaoDaSoltada;
        float inicio = (puxando ? 0f : puxada * SoprosPorFase) + ultimoSopro * espaco;
        fimDoSopro = inicio + espaco * 0.93f;
        // Limite pequeno, para a voz não ficar fina nem grossa demais.
        ajuste = Mathf.Clamp(espaco * ParteComSom / ciclo.SegundosDaFase, 0.85f, 1.3f);

        fonte.clip = clipe;
        fonte.time = inicio;
        fonte.Play();
    }

    public void Parar()
    {
        fonte.Stop();
        fonte.volume = 0f;
        fasesVistas = -1;
    }
}

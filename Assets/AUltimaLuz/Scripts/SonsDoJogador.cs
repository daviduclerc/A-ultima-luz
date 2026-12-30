using UnityEngine;

/// <summary>Passos do jogador e a respiração ofegante quando o fôlego da corrida acaba.</summary>
[RequireComponent(typeof(JogadorPrimeiraPessoa), typeof(Respiracao))]
public class SonsDoJogador : MonoBehaviour
{
    [Header("Passos")]
    [SerializeField] private AudioClip[] passos;
    [SerializeField] private float metrosPorPassoAndando = 1.5f;
    [SerializeField] private float metrosPorPassoCorrendo = 2f;
    [SerializeField, Range(0f, 1f)] private float volumeAndando = 0.22f;
    [SerializeField, Range(0f, 1f)] private float volumeCorrendo = 0.5f;

    [Header("Cansaço")]
    [SerializeField] private AudioClip ofegante;
    [SerializeField, Range(0f, 1f)] private float volumeOfegante = 0.6f;

    private JogadorPrimeiraPessoa jogador;
    private AudioSource fonteDosPassos;
    private Respiracao respiracao;
    private VozDaRespiracao vozDoCansaco;
    private float volumeDoCansaco;
    private Vector3 posicaoAnterior;
    private float distancia;
    private int ultimoPasso;

    private void Awake()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        fonteDosPassos = CriarFonte();
        respiracao = GetComponent<Respiracao>();
        vozDoCansaco = new VozDaRespiracao(CriarFonte());
        posicaoAnterior = transform.position;
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return; // jogo parado em uma tela
        AtualizarPassos();
        AtualizarCansaco();
    }

    private void AtualizarPassos()
    {
        float andou = Vector3.ProjectOnPlane(transform.position - posicaoAnterior, Vector3.up).magnitude;
        posicaoAnterior = transform.position;
        // No armário ou quando acorda no quarto, quem move o corpo não são os pés.
        if (jogador.ArmarioAtual != null || andou > 1f) return;

        float velocidade = andou / Time.deltaTime;
        if (velocidade < 0.5f)
        {
            distancia = 0f;
            return;
        }
        bool correndo = velocidade > 4f;
        distancia += andou;
        if (distancia < (correndo ? metrosPorPassoCorrendo : metrosPorPassoAndando)) return;

        distancia = 0f;
        // Nunca repete o mesmo som duas vezes seguidas.
        ultimoPasso = (ultimoPasso + Random.Range(1, passos.Length)) % passos.Length;
        fonteDosPassos.pitch = Random.Range(0.92f, 1.08f);
        fonteDosPassos.PlayOneShot(passos[ultimoPasso], correndo ? volumeCorrendo : volumeAndando);
    }

    private void AtualizarCansaco()
    {
        // Dentro do armário, quem cuida do som é a respiração de lá.
        bool ouvir = respiracao.enabled && jogador.ArmarioAtual == null;
        // Ao recuperar o fôlego, o volume baixa junto com o ritmo, até sumir.
        float desejado = ouvir ? volumeOfegante * Mathf.SmoothStep(0f, 1f, respiracao.Cansaco) : 0f;
        volumeDoCansaco = Mathf.MoveTowards(volumeDoCansaco, desejado, 4f * Time.deltaTime);
        vozDoCansaco.Tocar(respiracao.Ciclo, ofegante, volumeDoCansaco);
    }

    private AudioSource CriarFonte()
    {
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f;
        return fonte;
    }
}

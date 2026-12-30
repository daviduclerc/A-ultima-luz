using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Respiração do Yuri: balança a câmera de leve o tempo todo e faz som dentro do armário.
/// No armário, segurar a tecla prende o ar e gasta a barra; soltar recupera.
/// Quando o ar acaba, o jogador fica ofegante e só consegue prender de novo depois de recuperar um pouco.
/// </summary>
[RequireComponent(typeof(JogadorPrimeiraPessoa))]
public class Respiracao : MonoBehaviour
{
    [SerializeField] private InputAction acaoPrender = new InputAction("Prender a respiração", InputActionType.Button, "<Keyboard>/space");
    [Tooltip("Quantos segundos dá para prender o ar com a barra cheia. Deve durar mais que a procura da entidade.")]
    [SerializeField] private float segundosSemRespirar = 8f;
    [Tooltip("Quantos segundos a barra leva para encher de novo.")]
    [SerializeField] private float segundosParaRecuperar = 6f;
    [Tooltip("Depois de ficar sem ar, só prende de novo ao recuperar esta parte da barra.")]
    [SerializeField, Range(0f, 1f)] private float arParaPrenderDeNovo = 0.3f;

    [Header("Ritmo")]
    [SerializeField] private RitmoDaRespiracao ritmoCalmo = new RitmoDaRespiracao(1.1f, 0.18f, 1.8f, 0.35f);
    [SerializeField] private RitmoDaRespiracao ritmoSemAr = new RitmoDaRespiracao(0.45f, 0.05f, 0.65f, 0.05f);
    [Tooltip("Segundos para a respiração rápida desacelerar e baixar até a normal, depois de recuperar o fôlego.")]
    [SerializeField, Min(0.1f)] private float segundosParaAcalmar = 6f;
    [Tooltip("Quantas vezes mais rápido Yuri respira com a entidade ao lado.")]
    [SerializeField] private float rapidezComMedo = 1.35f;

    [Header("Balanço da câmera")]
    [Tooltip("Quanto a câmera sobe com o peito cheio, em metros. Zero desliga.")]
    [SerializeField] private float subidaDaCamera = 0.012f;
    [Tooltip("Quanto o olhar levanta com o peito cheio, em graus.")]
    [SerializeField] private float inclinacaoDaCamera = 0.45f;
    [Tooltip("Quantas vezes maior fica o balanço quando ele está sem ar.")]
    [SerializeField] private float balancoSemAr = 1.8f;
    [Tooltip("Atraso da cabeça em relação ao peito, em segundos.")]
    [SerializeField] private float atrasoDaCabeca = 0.14f;

    [Header("Som")]
    [SerializeField] private AudioClip som;
    [SerializeField] private AudioClip somOfegante;
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f;
    [SerializeField, Range(0f, 1f)] private float volumeOfegante = 0.9f;
    [Tooltip("A partir desta distância da entidade, em metros, a respiração fica mais alta e mais rápida.")]
    [SerializeField] private float distanciaDoMedo = 8f;

    private JogadorPrimeiraPessoa jogador;
    private VozDaRespiracao voz;
    private Entidade entidade;
    private Transform camera1aPessoa;
    private float alturaDaCamera;
    private float volumeAtual;
    private float balanco;
    private float velocidadeDoBalanco;
    private readonly RitmoDaRespiracao ritmoAtual = new RitmoDaRespiracao(1f, 0.1f, 1f, 0.1f);
    // Subir é rápido, mas não instantâneo, para não quebrar a respiração que já estava no meio.
    private const float SegundosParaCansar = 0.5f;

    /// <summary>O ciclo que o som e a câmera seguem.</summary>
    public CicloDeRespiracao Ciclo { get; } = new CicloDeRespiracao();

    /// <summary>0 é a respiração normal e 1 é sem fôlego. Sobe rápido e desce aos poucos.</summary>
    public float Cansaco { get; private set; }

    /// <summary>Ar restante, de 0 a 1.</summary>
    public float Ar { get; private set; } = 1f;

    /// <summary>Verdadeiro enquanto o jogador está em silêncio.</summary>
    public bool Prendendo { get; private set; }

    /// <summary>Verdadeiro depois que o ar acaba, até recuperar o bastante. A entidade ouve mais rápido.</summary>
    public bool Ofegante { get; private set; }

    private void Awake()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.spatialBlend = 0f;
        voz = new VozDaRespiracao(fonte);
        camera1aPessoa = GetComponentInChildren<Camera>().transform;
        alturaDaCamera = camera1aPessoa.localPosition.y;
    }

    private void Start()
    {
        entidade = FindAnyObjectByType<Entidade>();
    }

    private void OnEnable() => acaoPrender.Enable();

    private void OnDisable()
    {
        acaoPrender.Disable();
        Prendendo = false;
        volumeAtual = 0f;
        voz.Parar();
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return; // jogo parado em uma tela
        bool dentro = jogador.ArmarioAtual != null;
        bool prendia = Prendendo;
        Prendendo = dentro && !Ofegante && acaoPrender.IsPressed();

        if (Prendendo)
        {
            Ar = Mathf.Max(0f, Ar - Time.deltaTime / segundosSemRespirar);
            if (Ar <= 0f)
            {
                Ofegante = true;
                Prendendo = false;
            }
        }
        else
        {
            Ar = Mathf.Min(1f, Ar + Time.deltaTime / segundosParaRecuperar);
            if (Ar >= arParaPrenderDeNovo) Ofegante = false;
        }

        // Quanto mais perto ela está, mais nervosa fica a respiração. De 0 a 1.
        float medo = entidade == null || !entidade.Presente ? 0f : 1f - Mathf.Clamp01(Vector3.Distance(transform.position, entidade.transform.position) / distanciaDoMedo);
        AvancarCiclo(prendia, medo);
        AtualizarSom(dentro, medo);
    }

    private void AvancarCiclo(bool prendia, float medo)
    {
        if (Prendendo)
        {
            Ciclo.Prender(Time.deltaTime);
            return;
        }
        if (prendia) Ciclo.VoltarARespirar();
        bool semAr = Ofegante || jogador.SemFolego;
        Cansaco = Mathf.MoveTowards(Cansaco, semAr ? 1f : 0f, Time.deltaTime / (semAr ? SegundosParaCansar : segundosParaAcalmar));
        ritmoAtual.Misturar(ritmoCalmo, ritmoSemAr, Cansaco);
        Ciclo.Avancar(Time.deltaTime, ritmoAtual, Mathf.Lerp(1f, rapidezComMedo, medo * (1f - Cansaco)));
    }

    /// <summary>A cabeça acompanha o peito com um pequeno atraso. Roda depois que o mouse já virou a câmera.</summary>
    private void LateUpdate()
    {
        // Agachado no cofre, quem move a cabeça é o Cofre.
        if (Time.deltaTime <= 0f || !jogador.enabled || jogador.Ocupado) return;
        float forca = Mathf.Lerp(1f, balancoSemAr, Cansaco);
        balanco = Mathf.SmoothDamp(balanco, Ciclo.Ar * forca, ref velocidadeDoBalanco, atrasoDaCabeca);

        Vector3 posicao = camera1aPessoa.localPosition;
        posicao.y = alturaDaCamera + balanco * subidaDaCamera;
        camera1aPessoa.localPosition = posicao;
        camera1aPessoa.localRotation *= Quaternion.Euler(-balanco * inclinacaoDaCamera, 0f, 0f);
    }

    private void AtualizarSom(bool dentro, float medo)
    {
        float normal = Mathf.Lerp(volume, volumeOfegante * 0.75f, medo);
        float desejado = !dentro || Prendendo ? 0f : Mathf.Lerp(normal, volumeOfegante, Cansaco);
        volumeAtual = Mathf.MoveTowards(volumeAtual, desejado, Time.deltaTime * 4f);
        voz.Tocar(Ciclo, Cansaco > 0.5f ? somOfegante : som, volumeAtual, Mathf.Lerp(1f, 1.1f, medo * (1f - Cansaco)));
    }
}

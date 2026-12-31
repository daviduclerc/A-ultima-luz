using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cofre com quatro números. O jogador se abaixa diante dele com E, gira os números e tenta abrir.
/// O código vem do SorteioDaPartida. Errar faz barulho, e a entidade vem ver o que foi.
/// Enquanto o jogador mexe no cofre, o jogo não para.
/// </summary>
public class Cofre : MonoBehaviour, IInteragivel
{
    [Header("Peças")]
    [SerializeField] private Transform porta;
    [SerializeField] private Collider colisorDaPorta;
    [Tooltip("Os quatro rolos, da esquerda para a direita de quem olha.")]
    [SerializeField] private Transform[] rolos;
    [Tooltip("Lugar e direção da câmera com o jogador abaixado, na altura dos números.")]
    [SerializeField] private Transform olhar;
    [SerializeField] private Light luzDeUso;
    [Tooltip("O que está guardado. Só aparece quando o cofre abre.")]
    [SerializeField] private GameObject conteudo;

    [Header("Movimento")]
    [SerializeField] private float segundosParaChegarPerto = 0.8f;
    [SerializeField] private float segundosParaAbrir = 1.8f;
    [SerializeField] private float anguloAberta = 118f;

    [Header("Barulho ao errar")]
    [Tooltip("Até onde a entidade ouve, em metros.")]
    [SerializeField] private float raioDoBarulho = 20f;
    [SerializeField] private float segundosDeBarulho = 0.6f;

    [Header("Sons")]
    [SerializeField] private AudioClip somDoNumero;
    [SerializeField] private AudioClip somDoErro;
    [SerializeField] private AudioClip somDeAbrir;

    private const float GrausPorNumero = 36f;
    // Quanto o rolo fica para a frente dentro da janela, em metros.
    private const float ProfundidadeNormal = 0.018f;
    private const float ProfundidadeEscolhido = 0.028f;

    /// <summary>O cofre que o jogador está usando. Nulo quando não está em nenhum.</summary>
    public static Cofre EmUso { get; private set; }

    /// <summary>O Esc que sai do cofre não pode abrir também a pausa.</summary>
    public static bool UsandoEsc => EmUso != null || Time.frameCount == quadroDaSaida;

    private static int quadroDaSaida = -1;

    public bool Aberto { get; private set; }

    /// <summary>Aberto e com a chave ainda lá dentro.</summary>
    public bool TemOQuePegar => Aberto && conteudo != null;

    private readonly int[] codigo = { 1, 2, 3, 4 };
    private readonly int[] numeros = new int[4];
    private readonly float[] angulos = new float[4];
    private int escolhido;
    private int quadroDaEntrada;
    private float aproximacao;
    private bool saindo;
    private float tranco;
    private Quaternion portaFechada;
    private Vector3 lugarDaCamera;
    private Quaternion giroDaCamera;
    private Transform cabeca;
    private AudioSource fonte;
    private JogadorPrimeiraPessoa jogador;
    private Lanterna lanterna;
    private FimDeJogo fim;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Zerar()
    {
        EmUso = null;
        quadroDaSaida = -1;
    }

    private void Awake()
    {
        portaFechada = porta.localRotation;
        luzDeUso.enabled = false;
        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 1f;
        fonte.dopplerLevel = 0f;
        fonte.minDistance = 1.5f;
        fonte.maxDistance = 25f;
        if (conteudo != null) conteudo.SetActive(false);
    }

    private void OnDestroy()
    {
        if (EmUso == this) EmUso = null;
    }

    /// <summary>Troca o código e volta os números para zero. Depois de aberto, não muda mais.</summary>
    public void TrocarCodigo(int[] novo)
    {
        if (Aberto) return;
        for (int i = 0; i < codigo.Length; i++)
        {
            codigo[i] = novo[i];
            numeros[i] = 0;
        }
    }

    public void Interagir(GameObject quem)
    {
        if (Aberto)
        {
            // Olhar para qualquer parte do cofre aberto já serve: a chave fica no fundo de um vão estreito.
            if (conteudo != null) conteudo.GetComponent<IInteragivel>()?.Interagir(quem);
            return;
        }
        if (EmUso != null) return;
        jogador = quem.GetComponent<JogadorPrimeiraPessoa>();
        lanterna = quem.GetComponentInChildren<Lanterna>();
        fim = quem.GetComponent<FimDeJogo>();
        cabeca = quem.GetComponentInChildren<Camera>().transform;
        lugarDaCamera = cabeca.localPosition;
        giroDaCamera = cabeca.localRotation;

        EmUso = this;
        saindo = false;
        aproximacao = 0f;
        escolhido = 0;
        quadroDaEntrada = Time.frameCount;
        jogador.Ocupado = true;
        lanterna.Guardada = true; // as duas mãos ficam no cofre
        luzDeUso.enabled = true;
    }

    private void Update()
    {
        GirarRolos();
        if (EmUso != this || saindo || fim.JogadorPausado || Time.frameCount == quadroDaEntrada) return;

        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;
        if (teclado.escapeKey.wasPressedThisFrame)
        {
            saindo = true;
            return;
        }
        if (teclado.aKey.wasPressedThisFrame || teclado.leftArrowKey.wasPressedThisFrame) Escolher(-1);
        if (teclado.dKey.wasPressedThisFrame || teclado.rightArrowKey.wasPressedThisFrame) Escolher(1);
        if (teclado.wKey.wasPressedThisFrame || teclado.upArrowKey.wasPressedThisFrame) Girar(1);
        if (teclado.sKey.wasPressedThisFrame || teclado.downArrowKey.wasPressedThisFrame) Girar(-1);
        if (teclado.eKey.wasPressedThisFrame) Tentar();
    }

    // Depois de todos os outros, para a câmera não ser movida por mais ninguém no mesmo quadro.
    private void LateUpdate()
    {
        if (EmUso != this) return;
        if (fim.JogadorPausado)
        {
            // Foi pego enquanto mexia no cofre: devolve a câmera na hora, e o susto cuida do resto.
            cabeca.localPosition = lugarDaCamera;
            Largar();
            return;
        }

        aproximacao = Mathf.MoveTowards(aproximacao, saindo ? 0f : 1f, Time.deltaTime / segundosParaChegarPerto);
        float t = Mathf.SmoothStep(0f, 1f, aproximacao);
        Transform corpo = cabeca.parent;
        cabeca.SetPositionAndRotation(
            Vector3.Lerp(corpo.TransformPoint(lugarDaCamera), olhar.position, t),
            Quaternion.Slerp(corpo.rotation * giroDaCamera, olhar.rotation, t));
        if (!saindo || aproximacao > 0f) return;

        cabeca.localPosition = lugarDaCamera;
        cabeca.localRotation = giroDaCamera;
        Largar();
    }

    private void Largar()
    {
        EmUso = null;
        quadroDaSaida = Time.frameCount;
        jogador.Ocupado = false;
        lanterna.Guardada = false;
        luzDeUso.enabled = false;
    }

    private void Escolher(int lado) => escolhido = (escolhido + lado + rolos.Length) % rolos.Length;

    private void Girar(int passo)
    {
        numeros[escolhido] = (numeros[escolhido] + passo + 10) % 10;
        Tocar(somDoNumero, 0.5f);
    }

    private void Tentar()
    {
        for (int i = 0; i < codigo.Length; i++)
        {
            if (numeros[i] == codigo[i]) continue;
            tranco = 1f;
            Tocar(somDoErro, 1f);
            jogador.FazerBarulho(raioDoBarulho, segundosDeBarulho);
            return;
        }
        StartCoroutine(Abrir());
    }

    private IEnumerator Abrir()
    {
        Aberto = true;
        saindo = true;
        colisorDaPorta.enabled = false;
        if (conteudo != null) conteudo.SetActive(true);
        Tocar(somDeAbrir, 1f);
        var sustos = FindAnyObjectByType<Sustos>();
        if (sustos != null) sustos.AbrirCofre();

        yield return new WaitForSeconds(0.4f); // os ferrolhos correm antes de a porta girar
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundosParaAbrir)
        {
            porta.localRotation = portaFechada * Quaternion.Euler(0f, anguloAberta * Mathf.SmoothStep(0f, 1f, t), 0f);
            yield return null;
        }
        porta.localRotation = portaFechada * Quaternion.Euler(0f, anguloAberta, 0f);
    }

    private void GirarRolos()
    {
        tranco = Mathf.MoveTowards(tranco, 0f, Time.deltaTime * 3f);
        for (int i = 0; i < rolos.Length; i++)
        {
            float alvo = numeros[i] * GrausPorNumero;
            angulos[i] = Mathf.MoveTowardsAngle(angulos[i], alvo, 260f * Time.deltaTime);
            float tremor = tranco * Mathf.Sin(Time.time * 60f + i) * 3f;
            rolos[i].localRotation = Quaternion.Euler(angulos[i] + tremor, 0f, 0f);
            // O rolo escolhido fica um pouco para a frente.
            bool destaque = EmUso == this && !saindo && i == escolhido;
            Vector3 lugar = rolos[i].localPosition;
            lugar.z = Mathf.MoveTowards(lugar.z, destaque ? ProfundidadeEscolhido : ProfundidadeNormal, Time.deltaTime * 0.06f);
            rolos[i].localPosition = lugar;
        }
    }

    private void Tocar(AudioClip som, float volume)
    {
        if (som != null) fonte.PlayOneShot(som, volume);
    }
}

using UnityEngine;

/// <summary>
/// Ensina os comandos no quarto, um aviso por vez. Cada aviso some quando o jogador faz a ação.
/// A entidade começa fora do jogo. Quem a solta para a ronda é o script Sustos, na segunda folha lida.
/// A porta do quarto fica presa até a visita: quando o jogador se esconde no guarda-roupa, a entidade entra,
/// para diante das portas e vai embora, sem pegar ninguém. A visita acontece em toda partida nova.
/// Nenhum aviso espera para sempre: quem não faz a ação passa para o próximo.
/// Os avisos do armário são do HudJogador, porque valem na casa toda.
/// </summary>
[RequireComponent(typeof(JogadorPrimeiraPessoa), typeof(InteracaoJogador))]
public class Tutorial : MonoBehaviour
{
    [SerializeField] private string avisoAndar = "WASD: andar      Mouse: olhar";
    [SerializeField] private string avisoLanterna = "Botão direito: lanterna";
    [SerializeField] private string avisoEsconder = "Esconda-se no guarda-roupa";
    [SerializeField] private string avisoPorta = "E: abrir a porta";
    [SerializeField] private string avisoCorrer = "Shift: correr";

    [Tooltip("O jogador saiu do quarto quando a posição Z dele passa deste valor (a parede do corredor fica em Z = 8).")]
    [SerializeField] private float limiteDoQuarto = 8.2f;
    [SerializeField] private float metrosParaAprenderAAndar = 1f;
    [SerializeField] private float grausParaAprenderAOlhar = 40f;
    [Tooltip("O aviso de correr some depois deste tempo, mesmo que o jogador não corra.")]
    [SerializeField] private float segundosDoAvisoCorrer = 12f;

    [Tooltip("Os avisos de andar e da lanterna somem depois deste tempo, mesmo sem a ação.")]
    [SerializeField] private float segundosPorAviso = 6f;

    [Header("Visita da entidade")]
    [SerializeField] private string mensagemDaPortaPresa = "Tem alguém no corredor.";
    [Tooltip("De onde ela vem e para onde volta: o corredor, do outro lado da porta do quarto.")]
    [SerializeField] private Vector3 entradaDaEntidade = new Vector3(4.8f, 0f, 9.2f);
    [Tooltip("Tempo entre o jogador se esconder e ela aparecer.")]
    [SerializeField] private float segundosAteAVisita = 1f;
    [Tooltip("Tempo que ela fica parada diante do guarda-roupa. A visita toda dura uns 10 segundos.")]
    [SerializeField] private float segundosDiante = 1.5f;

    // Continua valendo quando a cena recarrega: quem recomeça a partida já sabe os comandos.
    private static bool jaEnsinou;

    private JogadorPrimeiraPessoa jogador;
    private InteracaoJogador interacao;
    private Lanterna lanterna;
    private Entidade entidade;
    private Sustos sustos;
    private Transform olhos;
    private Vector3 posicaoAnterior;
    private Quaternion olharAnterior;
    private float metrosAndados;
    private float grausOlhados;
    private float tempoNoCorredor;
    private bool lanternaEstavaLigada;
    private bool usouLanterna;
    private bool correu;
    private bool saiuDoQuarto;
    private bool chamouAVisita;
    private float tempoEscondido;
    private float tempoDoAndar;
    private float tempoDaLanterna;
    private bool tentouAPorta;
    private Porta portaDoQuarto;
    private bool primeiroQuadro = true;

    /// <summary>O que mostrar agora. Vazio quando não há nada para ensinar.</summary>
    public string Aviso { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Zerar() => jaEnsinou = false;

    private void Start()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        interacao = GetComponent<InteracaoJogador>();
        lanterna = GetComponentInChildren<Lanterna>();
        olhos = GetComponentInChildren<Camera>().transform;
        entidade = FindAnyObjectByType<Entidade>();
        sustos = GetComponent<Sustos>();
        if (entidade != null) entidade.Aguardando = true;
        if (entidade != null) PrenderAPorta();
        GuardarQuadro();
    }

    private void OnDestroy()
    {
        if (portaDoQuarto != null) portaDoQuarto.TentouAbrirPresa -= TentarAPorta;
    }

    private void PrenderAPorta()
    {
        foreach (Porta porta in Porta.Todas)
        {
            if (Vector3.Distance(porta.transform.position, entradaDaEntidade) < 3f) portaDoQuarto = porta;
        }
        if (portaDoQuarto == null) return;
        portaDoQuarto.Presa = true;
        portaDoQuarto.TentouAbrirPresa += TentarAPorta;
    }

    private void TentarAPorta()
    {
        if (!tentouAPorta && sustos != null) sustos.Esmurrar(portaDoQuarto, 0.7f);
        tentouAPorta = true;
        GetComponent<HudJogador>().MostrarMensagem(mensagemDaPortaPresa);
    }

    private void Update()
    {
        if (primeiroQuadro)
        {
            primeiroQuadro = false;
            // Quem começa pelo menu, e não por "Recomeçar", vê os avisos.
            var telas = FindAnyObjectByType<Telas>();
            if (telas != null && telas.ForaDaPartida) jaEnsinou = false;
        }
        if (Time.deltaTime <= 0f || !jogador.enabled) return; // em uma tela ou no susto

        Observar();
        if (!saiuDoQuarto && transform.position.z > limiteDoQuarto) saiuDoQuarto = true;
        if (!saiuDoQuarto && entidade != null) CuidarDaVisita();
        Aviso = sustos != null && sustos.Ocupado ? "" : EscolherAviso();
        GuardarQuadro();
    }

    private void Observar()
    {
        if (jogador.ArmarioAtual == null)
        {
            metrosAndados += Vector3.ProjectOnPlane(transform.position - posicaoAnterior, Vector3.up).magnitude;
            grausOlhados += Quaternion.Angle(olharAnterior, olhos.rotation);
        }
        if (lanterna.Ligada != lanternaEstavaLigada) usouLanterna = true;
        if (jogador.Correndo) correu = true;
    }

    private void CuidarDaVisita()
    {
        Armario armario = jogador.ArmarioAtual;
        if (!chamouAVisita && armario != null)
        {
            interacao.SaidaBloqueada = true;
            if (armario.EmMovimento) return;
            tempoEscondido += Time.deltaTime;
            if (tempoEscondido < segundosAteAVisita) return;
            chamouAVisita = true;
            entidade.Visitar(entradaDaEntidade, armario, segundosDiante);
        }
        interacao.SaidaBloqueada = entidade.Visitando;
        if (chamouAVisita && !entidade.Visitando && portaDoQuarto != null) portaDoQuarto.Presa = false;
    }

    private string EscolherAviso()
    {
        bool faltaAVisita = !chamouAVisita && !saiuDoQuarto && entidade != null;
        // Quem já jogou, ou já tentou sair, só precisa saber que tem de se esconder.
        if (jaEnsinou || (faltaAVisita && tentouAPorta)) return faltaAVisita ? avisoEsconder : "";
        if (saiuDoQuarto)
        {
            tempoNoCorredor += Time.deltaTime;
            if (!correu && tempoNoCorredor < segundosDoAvisoCorrer) return avisoCorrer;
            jaEnsinou = true;
            return "";
        }
        if (interacao.AlvoNaMira is Porta porta && !porta.Aberta && !porta.Presa) return avisoPorta;
        bool andou = metrosAndados >= metrosParaAprenderAAndar && grausOlhados >= grausParaAprenderAOlhar;
        if (!andou && (tempoDoAndar += Time.deltaTime) < segundosPorAviso) return avisoAndar;
        if (!usouLanterna && (tempoDaLanterna += Time.deltaTime) < segundosPorAviso) return avisoLanterna;
        return faltaAVisita ? avisoEsconder : "";
    }

    private void GuardarQuadro()
    {
        posicaoAnterior = transform.position;
        olharAnterior = olhos.rotation;
        lanternaEstavaLigada = lanterna.Ligada;
    }
}

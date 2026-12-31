using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

/// <summary>
/// As telas do jogo: menu, opções, controles, pausa, notas, desmaio, derrota e vitória.
/// Enquanto uma delas está aberta, o jogo e os sons ficam parados e o mouse fica livre.
/// </summary>
[RequireComponent(typeof(PainelDeMenu))]
public class Telas : MonoBehaviour
{
    [SerializeField] private FimDeJogo fim;

    [Header("Imagens de fundo, com o brilho atrás do título")]
    [SerializeField] private Texture2D fundoDoMenu;
    [SerializeField] private Texture2D fundoDosControles;
    [SerializeField] private Texture2D fundoDaPausa;
    [SerializeField] private Texture2D fundoDaNota;
    [SerializeField] private Texture2D fundoDaDerrota;
    [SerializeField] private Texture2D fundoDaVitoria;
    [Tooltip("Na ordem: falta 1 dia, faltam 2 dias, faltam 3 dias.")]
    [SerializeField] private Texture2D[] fundosDoDesmaio;

    [Header("Cena de abertura")]
    [Tooltip("Toca depois de apertar Jogar. Vazio: a partida começa direto.")]
    [SerializeField] private VideoClip videoDaAbertura;

    private const float Margem = 154f;

    private static readonly Color CorDaTinta = new Color32(38, 30, 34, 255);
    private static readonly Color CorDaDerrota = new Color32(214, 70, 46, 255);
    private static readonly Color CorDaVitoria = new Color32(250, 226, 178, 255);

    private static readonly string[,] Controles =
    {
        { "W A S D", "Andar" },
        { "Mouse", "Olhar em volta" },
        { "Shift", "Correr, mas faz barulho" },
        { "Botão direito", "Ligar e apagar a lanterna" },
        { "E", "Usar e pegar" },
        { "Botão esquerdo", "Jogar a garrafa, para atrair o vilão" },
        { "Espaço", "Prender a respiração no armário" },
        { "Esc", "Pausar o jogo" }
    };

    // Continua valendo quando a cena recarrega: quem pede para recomeçar não passa pelo menu.
    private static bool pularMenu;

    /// <summary>No menu ou em uma tela de fim. Pausa e notas ainda contam como partida.</summary>
    public bool ForaDaPartida { get; private set; }

    /// <summary>A cena de abertura já tem a própria música.</summary>
    public bool TocandoAbertura => abertura != null;

    /// <summary>Verdadeiro enquanto uma folha está aberta.</summary>
    public bool LendoNota => lendoNota;

    private PainelDeMenu painel;
    private Action aoApertarEsc;
    private VideoDeAbertura abertura;
    private AudioSource exemplo;
    private bool lendoNota;
    private int quadroDaNota = -1;
    private int quadroDaAbertura = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Zerar() => pularMenu = false;

    private void Awake() => painel = GetComponent<PainelDeMenu>();

    private void Start()
    {
        if (pularMenu) Continuar();
        else MostrarMenu();
        pularMenu = false;
    }

    private void OnDestroy() => PararJogo(false);

    private void Update()
    {
        bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (!painel.Aberto)
        {
            // Durante o susto o jogador já está sem controle, e a pausa espera. No cofre, Esc só se afasta dele.
            if (esc && !fim.JogadorPausado && !Cofre.UsandoEsc) MostrarPausa();
        }
        else if (abertura != null)
        {
            if (abertura.Acabou || (Time.frameCount != quadroDaAbertura && ApertouParaPular())) FecharAbertura();
        }
        else if (lendoNota && Time.frameCount != quadroDaNota && ApertouE()) FecharNota();
        else if (esc && aoApertarEsc != null) aoApertarEsc();
        else painel.Atualizar();
    }

    private void MostrarMenu()
    {
        Abrir(fundoDoMenu, null);
        ForaDaPartida = true;
        painel.EscreverTitulo("A Última", Margem, 330f, 156, painel.CorDoTexto);
        painel.EscreverTitulo("Luz", Margem, 493f, 156, painel.CorDoTexto);
        painel.AdicionarBotao("Jogar", Margem, 660f, 56, MostrarAbertura);
        painel.AdicionarBotao("Opções", Margem, 742f, 56, () => MostrarOpcoes(Resources.Load<Texture2D>("Telas/FundoOpcoes"), MostrarMenu));
        painel.AdicionarBotao("Controles", Margem, 824f, 56, MostrarControles);
        painel.AdicionarBotao("Sair", Margem, 906f, 56, Sair);
        painel.Escrever("Use o mouse ou as setas e Enter", Margem, 1010f, 28, painel.CorDiscreta);
    }

    /// <summary>Conta como Yuri foi parar na casa. Quem recomeça ou acorda em outro dia não vê de novo.</summary>
    private void MostrarAbertura()
    {
        if (videoDaAbertura == null)
        {
            Continuar();
            return;
        }
        abertura = gameObject.AddComponent<VideoDeAbertura>();
        Abrir(abertura.Tocar(videoDaAbertura), null);
        quadroDaAbertura = Time.frameCount;
        Cursor.visible = false;
        painel.Escrever("Espaço para pular", 1610f, 1040f, 30, painel.CorDiscreta);
    }

    private void FecharAbertura()
    {
        Destroy(abertura);
        abertura = null;
        Continuar();
    }

    private static bool ApertouParaPular() => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

    private void MostrarControles()
    {
        Abrir(fundoDosControles, MostrarMenu);
        painel.EscreverTitulo("Controles", Margem, 300f, 122, painel.CorDoTexto);
        ListarControles(Margem, 520f, 400f, 66f, 46);
        painel.AdicionarBotao("Voltar", Margem, 965f, 56, MostrarMenu);
    }

    private void MostrarPausa()
    {
        Abrir(fundoDaPausa, Continuar);
        painel.EscreverTitulo("Pausa", Margem, 300f, 122, painel.CorDoTexto);
        painel.EscreverTitulo("Controles", 1090f, 300f, 50, painel.CorDoTexto);
        ListarControles(1090f, 1370f, 392f, 62f, 38);
        painel.AdicionarBotao("Continuar", Margem, 470f, 50, Continuar);
        painel.AdicionarBotao("Recomeçar", Margem, 548f, 50, Recomecar);
        painel.AdicionarBotao("Opções", Margem, 626f, 50, () => MostrarOpcoes(fundoDaPausa, MostrarPausa));
        painel.AdicionarBotao("Menu principal", Margem, 704f, 50, VoltarAoMenu);
    }

    /// <summary>Os volumes. Abre do menu e da pausa, e volta para a tela de onde veio.</summary>
    private void MostrarOpcoes(Texture2D fundo, Action voltar)
    {
        Abrir(fundo, voltar);
        painel.EscreverTitulo("Opções", Margem, 300f, 122, painel.CorDoTexto);
        painel.AdicionarBarra("Volume geral", Margem, 480f, 56, VolumeGeral.Geral, valor => VolumeGeral.Geral = valor, null);
        // Os efeitos estão parados junto com o jogo, então um som de porta mostra como ficou.
        painel.AdicionarBarra("Efeitos sonoros", Margem, 570f, 56, VolumeGeral.Efeitos,
            valor => VolumeGeral.Efeitos = valor, TocarExemplo);
        painel.AdicionarBotao("Voltar", Margem, 740f, 56, voltar);
    }

    private void TocarExemplo()
    {
        if (exemplo == null)
        {
            exemplo = gameObject.AddComponent<AudioSource>();
            exemplo.playOnAwake = false;
            exemplo.spatialBlend = 0f;
            exemplo.ignoreListenerPause = true;
            exemplo.clip = Resources.Load<AudioClip>("Portas/PortaFecha1");
        }
        if (exemplo.clip != null) exemplo.Play();
    }

    /// <summary>Abre a folha com o texto. E, Esc ou o botão fecham.</summary>
    public void MostrarNota(string texto)
    {
        // A mesma tecla abre e fecha: sem isto, fechar abriria a nota de novo no mesmo quadro.
        if (Time.frameCount == quadroDaNota) return;
        Abrir(fundoDaNota, FecharNota);
        lendoNota = true;
        quadroDaNota = Time.frameCount;
        painel.EscreverNota(texto, 640f, 150f, new Vector2(640f, 800f), 46, CorDaTinta);
        painel.AdicionarBotao("Fechar", 1500f, 965f, 50, FecharNota);
    }

    private void FecharNota()
    {
        lendoNota = false;
        quadroDaNota = Time.frameCount;
        Continuar();
    }

    private static bool ApertouE() => Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;

    /// <summary>O jogador foi pego, mas ainda tem dias para fugir.</summary>
    public void MostrarDesmaio(int diasRestantes, Action acordar)
    {
        int indice = Mathf.Clamp(diasRestantes, 1, fundosDoDesmaio.Length) - 1;
        Abrir(fundosDoDesmaio[indice], null, true);
        painel.EscreverTitulo("Você", Margem, 390f, 118, painel.CorDoTexto);
        painel.EscreverTitulo("desmaiou", Margem, 525f, 118, painel.CorDoTexto);
        string prazo = diasRestantes == 1 ? "Este é o seu último dia para fugir." : "Faltam " + diasRestantes + " dias para fugir.";
        painel.Escrever(prazo, Margem, 620f, 46, painel.CorDoTexto);
        painel.AdicionarBotao("Acordar no quarto", Margem, 790f, 50, () =>
        {
            Continuar();
            acordar();
        });
    }

    /// <summary>O jogador foi pego no último dia.</summary>
    public void MostrarDerrota(int totalDeDias)
    {
        string total = totalDeDias == 4 ? "quatro" : totalDeDias.ToString();
        MostrarFim(fundoDaDerrota, "Ele te pegou", CorDaDerrota, "Seus " + total + " dias acabaram.", "Tentar de novo");
    }

    /// <summary>O jogador saiu da casa.</summary>
    public void MostrarVitoria() => MostrarFim(fundoDaVitoria, "Você escapou", CorDaVitoria, "A última luz ficou para trás.", "Jogar de novo");

    private void MostrarFim(Texture2D fundo, string titulo, Color cor, string frase, string recomecar)
    {
        Abrir(fundo, null, true);
        ForaDaPartida = true;
        painel.EscreverTitulo(titulo, Margem, 390f, 112, cor);
        painel.Escrever(frase, Margem, 480f, 42, painel.CorDoTexto);
        painel.AdicionarBotao(recomecar, Margem, 650f, 50, Recomecar);
        painel.AdicionarBotao("Menu principal", Margem, 728f, 50, VoltarAoMenu);
    }

    private void ListarControles(float colunaDaTecla, float colunaDaAcao, float primeiraLinha, float passo, int tamanho)
    {
        for (int i = 0; i < Controles.GetLength(0); i++)
        {
            float linha = primeiraLinha + i * passo;
            painel.Escrever(Controles[i, 0], colunaDaTecla, linha, tamanho, painel.CorDeDestaque);
            painel.Escrever(Controles[i, 1], colunaDaAcao, linha, tamanho, painel.CorDoTexto);
        }
    }

    private void Abrir(Texture fundo, Action quandoApertarEsc, bool aparecerAosPoucos = false)
    {
        aoApertarEsc = quandoApertarEsc;
        PararJogo(true);
        fim.PausarJogador(true);
        JogadorPrimeiraPessoa.PrenderMouse(false);
        painel.Abrir(fundo, aparecerAosPoucos);
    }

    private void Continuar()
    {
        painel.Fechar();
        ForaDaPartida = false;
        PararJogo(false);
        fim.PausarJogador(false);
        JogadorPrimeiraPessoa.PrenderMouse(true);
    }

    private static void PararJogo(bool parar)
    {
        Time.timeScale = parar ? 0f : 1f;
        AudioListener.pause = parar;
    }

    private static void Recomecar()
    {
        pularMenu = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static void VoltarAoMenu() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    private static void Sair()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

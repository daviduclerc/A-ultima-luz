using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD minimalista: bateria, fôlego (some quando está cheio), respiração (só no armário), mira e avisos.
/// Os elementos são criados por código quando o jogo começa.
/// </summary>
public class HudJogador : MonoBehaviour
{
    [SerializeField] private Lanterna lanterna;
    [SerializeField] private JogadorPrimeiraPessoa jogador;
    [SerializeField] private Texture2D iconeDaBateria;
    [SerializeField] private Texture2D iconeDoFolego;
    [SerializeField] private Texture2D iconeDaRespiracao;
    [SerializeField] private Font fonte;
    [SerializeField] private float segundosDaMensagem = 3f;

    [Header("Avisos do armário")]
    [SerializeField] private string avisoParaEntrar = "E: esconder";
    [SerializeField] private string avisoSoPrender = "Espaço: prender a respiração";
    [SerializeField] private string avisoDentro = "Espaço: prender a respiração      E: sair";

    [Header("Aviso do cofre")]
    [SerializeField] private string avisoParaUsarOCofre = "E: abrir o cofre";
    [SerializeField] private string avisoDaChave = "E: pegar a chave";
    [SerializeField] private string avisoDoCofre = "A e D: escolher      W e S: girar      E: abrir      Esc: sair";

    [Header("Cores")]
    [SerializeField] private Color corDaBateria = new Color32(242, 142, 52, 255);
    [SerializeField] private Color corDoFolego = new Color32(226, 217, 196, 255);
    [SerializeField] private Color corDaRespiracao = new Color32(150, 190, 212, 255);
    [Tooltip("Cor da bateria e da respiração quando estão acabando.")]
    [SerializeField] private Color corDeAlerta = new Color32(214, 40, 28, 255);

    private const float AlturaDaLinhaDaBateria = 40f;
    // O fôlego e a respiração dividem o lugar: um só aparece fora do armário, e a outra só dentro.
    private const float AlturaDaSegundaLinha = 98f;

    private Image barraBateria;
    private Image barraFolego;
    private Image barraRespiracao;
    private GameObject linhaDoFolego;
    private GameObject linhaDaRespiracao;
    private Respiracao respiracao;
    private InteracaoJogador interacao;
    private Text textoMensagem;
    private Text textoDasTeclas;
    private Tutorial tutorial;
    private Arremesso arremesso;
    private string mensagem = "";
    private float tempoDaMensagem;

    /// <summary>Mostra uma mensagem por alguns segundos.</summary>
    public void MostrarMensagem(string texto)
    {
        mensagem = texto;
        tempoDaMensagem = segundosDaMensagem;
    }

    private void Awake()
    {
        Transform tela = CriarTela();
        barraBateria = CriarBarra("Bateria", tela, AlturaDaLinhaDaBateria, 14f, iconeDaBateria);
        barraFolego = CriarBarra("Folego", tela, AlturaDaSegundaLinha, 8f, iconeDoFolego);
        barraFolego.color = corDoFolego;
        linhaDoFolego = tela.Find("Folego").gameObject;
        barraRespiracao = CriarBarra("Respiracao", tela, AlturaDaSegundaLinha, 14f, iconeDaRespiracao);
        linhaDaRespiracao = tela.Find("Respiracao").gameObject;
        respiracao = jogador.GetComponent<Respiracao>();
        CriarMira(tela);
        textoMensagem = CriarTexto("Mensagem", tela, 0.15f, 0.25f, 36);
        interacao = jogador.GetComponent<InteracaoJogador>();
        // Para mudar os textos do tutorial no Inspector, basta colocar o componente Tutorial no Jogador.
        if (!TryGetComponent(out tutorial)) tutorial = gameObject.AddComponent<Tutorial>();
        if (!TryGetComponent<Sustos>(out _)) gameObject.AddComponent<Sustos>();
        if (!TryGetComponent(out arremesso)) arremesso = gameObject.AddComponent<Arremesso>();
        textoDasTeclas = CriarTexto("Aviso das teclas", tela, 0.08f, 0.15f, 30);
    }

    private void Update()
    {
        AjustarLargura(barraBateria, lanterna.Carga);
        barraBateria.color = lanterna.Carga > 0.2f ? corDaBateria : corDeAlerta;

        AjustarLargura(barraFolego, jogador.FolegoNormalizado);
        bool noArmario = jogador.ArmarioAtual != null;
        linhaDoFolego.SetActive(!noArmario && jogador.FolegoNormalizado < 0.999f);

        linhaDaRespiracao.SetActive(noArmario);
        AjustarLargura(barraRespiracao, respiracao.Ar);
        barraRespiracao.color = respiracao.Ofegante || respiracao.Ar < 0.25f ? corDeAlerta : corDaRespiracao;

        AtualizarMensagem();
        textoDasTeclas.text = AvisoDasTeclas();
    }

    /// <summary>O que as teclas fazem agora: no cofre e no armário, sempre; nos outros lugares, só o que o tutorial ensina.</summary>
    private string AvisoDasTeclas()
    {
        if (!jogador.MousePreso || !jogador.enabled) return "";
        if (Cofre.EmUso != null) return avisoDoCofre;
        if (jogador.ArmarioAtual != null)
        {
            if (jogador.ArmarioAtual.EmMovimento) return "";
            return interacao.SaidaBloqueada ? avisoSoPrender : avisoDentro;
        }
        if (interacao.AlvoNaMira is Armario) return avisoParaEntrar;
        if (interacao.AlvoNaMira is Chave) return avisoDaChave;
        if (interacao.AlvoNaMira is Cofre cofre)
        {
            if (!cofre.Aberto) return avisoParaUsarOCofre;
            if (cofre.TemOQuePegar) return avisoDaChave;
        }
        return arremesso.Aviso != "" ? arremesso.Aviso : tutorial.Aviso;
    }

    private void AtualizarMensagem()
    {
        if (!jogador.MousePreso)
        {
            textoMensagem.text = "Clique na tela para jogar";
            return;
        }
        tempoDaMensagem -= Time.deltaTime;
        textoMensagem.text = tempoDaMensagem > 0f ? mensagem : "";
    }

    private static Transform CriarTela()
    {
        var tela = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        tela.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escala = tela.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        return tela.transform;
    }

    private static void CriarMira(Transform pai)
    {
        var mira = new GameObject("Mira", typeof(RectTransform), typeof(Image));
        mira.transform.SetParent(pai, false);
        mira.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.35f);
        mira.GetComponent<RectTransform>().sizeDelta = new Vector2(5f, 5f);
    }

    private Text CriarTexto(string nome, Transform pai, float baseDaArea, float topoDaArea, int tamanho)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Text));
        objeto.transform.SetParent(pai, false);
        Esticar(objeto.GetComponent<RectTransform>(), baseDaArea, topoDaArea);

        var texto = objeto.GetComponent<Text>();
        texto.font = fonte;
        texto.fontSize = tamanho;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.color = new Color32(226, 217, 196, 255);
        texto.text = "";
        // Contorno escuro, para ler também sobre o piso iluminado.
        var sombra = objeto.AddComponent<Shadow>();
        sombra.effectColor = new Color(0f, 0f, 0f, 0.8f);
        sombra.effectDistance = new Vector2(2f, -2f);
        return texto;
    }

    /// <summary>Uma linha no canto da tela: o ícone e, ao lado, a barra com moldura. Devolve a parte que enche.</summary>
    private static Image CriarBarra(string nome, Transform pai, float distanciaDaBase, float altura, Texture2D icone)
    {
        var linha = new GameObject(nome, typeof(RectTransform));
        linha.transform.SetParent(pai, false);
        var area = linha.GetComponent<RectTransform>();
        area.anchorMin = area.anchorMax = area.pivot = Vector2.zero;
        area.anchoredPosition = new Vector2(44f, distanciaDaBase);
        area.sizeDelta = new Vector2(320f, 48f);

        var desenho = new GameObject("Icone", typeof(RectTransform), typeof(RawImage));
        desenho.transform.SetParent(linha.transform, false);
        desenho.GetComponent<RawImage>().texture = icone;
        PosicionarNaLinha(desenho.GetComponent<RectTransform>(), 0f, new Vector2(48f, 48f));

        Image moldura = CriarCaixa("Moldura", linha.transform, new Color32(226, 217, 196, 180));
        PosicionarNaLinha(moldura.rectTransform, 60f, new Vector2(260f, altura + 8f));

        Image fundo = CriarCaixa("Fundo", moldura.transform, new Color32(14, 12, 11, 255));
        Encaixar(fundo.rectTransform, 2f);

        // O espaço da carga fica parado; só o nível dentro dele muda de largura.
        var espaco = new GameObject("Espaco", typeof(RectTransform));
        espaco.transform.SetParent(fundo.transform, false);
        Encaixar(espaco.GetComponent<RectTransform>(), 2f);

        Image nivel = CriarCaixa("Nivel", espaco.transform, Color.white);
        Esticar(nivel.rectTransform, 0f, 1f);
        return nivel;
    }

    private static Image CriarCaixa(string nome, Transform pai, Color cor)
    {
        var objeto = new GameObject(nome, typeof(RectTransform), typeof(Image));
        objeto.transform.SetParent(pai, false);
        var caixa = objeto.GetComponent<Image>();
        caixa.color = cor;
        return caixa;
    }

    /// <summary>Alinha à esquerda, no meio da altura da linha.</summary>
    private static void PosicionarNaLinha(RectTransform area, float x, Vector2 tamanho)
    {
        area.anchorMin = area.anchorMax = area.pivot = new Vector2(0f, 0.5f);
        area.anchoredPosition = new Vector2(x, 0f);
        area.sizeDelta = tamanho;
    }

    /// <summary>Ocupa o pai inteiro, menos uma margem igual nos quatro lados.</summary>
    private static void Encaixar(RectTransform area, float margem)
    {
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(margem, margem);
        area.offsetMax = new Vector2(-margem, -margem);
    }

    /// <summary>Ocupa toda a largura do pai, entre duas alturas (0 é a base e 1 é o topo).</summary>
    private static void Esticar(RectTransform area, float baseDaArea, float topoDaArea)
    {
        area.anchorMin = new Vector2(0f, baseDaArea);
        area.anchorMax = new Vector2(1f, topoDaArea);
        area.offsetMin = area.offsetMax = Vector2.zero;
    }

    private static void AjustarLargura(Image barra, float valor)
    {
        barra.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(valor), 1f);
    }
}

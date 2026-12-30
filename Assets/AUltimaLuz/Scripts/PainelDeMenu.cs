using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Desenha uma tela cheia com imagem de fundo, textos e botões, e lê o mouse e o teclado.
/// As posições usam pixels de uma imagem de 1920 x 1080, contados a partir do canto de cima, à esquerda.
/// </summary>
public class PainelDeMenu : MonoBehaviour
{
    [SerializeField] private Font fonte;
    [SerializeField] private Font fonteDosTitulos;
    [SerializeField] private Font fonteDasNotas;
    [Tooltip("Chama que aparece ao lado do botão escolhido.")]
    [SerializeField] private Texture2D chama;
    [SerializeField] private Color corDoTexto = new Color32(226, 217, 196, 255);
    [SerializeField] private Color corDeDestaque = new Color32(242, 142, 52, 255);
    [SerializeField] private Color corDiscreta = new Color32(158, 151, 138, 255);
    [SerializeField] private float segundosParaAparecer = 0.5f;

    // Quanto a fonte desce abaixo da linha de base, em fração do tamanho da letra.
    private const float DescidaDaFonte = 0.298f;
    private const float DescidaDosTitulos = 0.373f;
    private const float LarguraDoBotao = 620f;

    // Barras de volume: onde começam, contando a partir do texto, e como respondem ao teclado.
    private const float InicioDaBarra = 400f;
    private const float LarguraDaBarra = 280f;
    private const float LarguraDaLinhaComBarra = 890f;
    private const float FolgaDaBarra = 24f;
    private const float PassoDaBarra = 0.05f;
    private const float SegundosParaRepetir = 0.35f;
    private const float SegundosEntrePassos = 0.07f;

    // A chama animada é uma folha com 8 x 8 quadros, lida da esquerda para a direita e de cima para baixo.
    private const int QuadrosPorLado = 8;
    private const float QuadrosPorSegundo = 24f;
    private const float LadoDaChama = 256f;
    private const float AlturaDoPavio = 0.42f; // de onde a chama cresce ao acender

    private class Botao
    {
        public Text Texto;
        public RectTransform Area;
        public float LinhaDeBase;
        public Action AoEscolher;
        public Barra Barra; // vazio nos botões comuns
    }

    private class Barra
    {
        public RectTransform Trilho;
        public RectTransform Cheio;
        public RectTransform Pino;
        public Text Numero;
        public float Valor;
        public Action<float> AoMudar;
        public Action AoSoltar;
    }

    private readonly List<Botao> botoes = new List<Botao>();
    private GameObject tela;
    private CanvasGroup opacidade;
    private RectTransform quadro;
    private RawImage imagem;
    private RectTransform marcador;
    private int escolhido;
    private VideoDeFundo fundoAnimado;
    private Texture2D folhaDaChama;
    private RawImage imagemDaChama;
    private float quandoAcendeu;
    private Barra arrastando;
    private Barra naTecla;
    private float proximoPasso;

    public Color CorDeDestaque => corDeDestaque;
    public Color CorDiscreta => corDiscreta;
    public Color CorDoTexto => corDoTexto;

    /// <summary>Verdadeiro enquanto uma tela cobre o jogo.</summary>
    public bool Aberto => tela.activeSelf;

    private void Awake()
    {
        tela = new GameObject("Telas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = tela.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // na frente do HUD
        var escala = tela.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // cabe em qualquer formato de monitor
        opacidade = tela.GetComponent<CanvasGroup>();

        RectTransform preto = CriarArea("Preto", tela.transform);
        preto.anchorMin = Vector2.zero;
        preto.anchorMax = Vector2.one;
        preto.offsetMin = preto.offsetMax = Vector2.zero;
        preto.gameObject.AddComponent<Image>().color = Color.black;

        RectTransform fundo = CriarArea("Fundo", tela.transform);
        fundo.sizeDelta = new Vector2(1920f, 1080f);
        imagem = fundo.gameObject.AddComponent<RawImage>();
        fundoAnimado = new GameObject("FundoAnimado").AddComponent<VideoDeFundo>();
        fundoAnimado.transform.SetParent(transform, false);
        folhaDaChama = Resources.Load<Texture2D>(VideoDeFundo.Pasta + "ChamaAnimada");

        tela.SetActive(false);
    }

    /// <summary>Abre uma tela nova, ainda sem textos e sem botões.</summary>
    public void Abrir(Texture fundo, bool aparecerAosPoucos)
    {
        if (quadro != null) Destroy(quadro.gameObject);
        botoes.Clear();
        arrastando = naTecla = null;
        escolhido = 0;

        quadro = CriarArea("Conteudo", tela.transform);
        quadro.sizeDelta = new Vector2(1920f, 1080f);
        fundoAnimado.Parar();
        imagem.texture = fundo;
        fundoAnimado.Tocar(imagem);
        marcador = CriarArea("Chama", quadro);
        CriarChama();
        marcador.gameObject.SetActive(false); // só aparece ao lado de um botão

        opacidade.alpha = aparecerAosPoucos ? 0f : 1f;
        tela.SetActive(true);
    }

    public void Fechar()
    {
        fundoAnimado.Parar();
        tela.SetActive(false);
    }

    private void CriarChama()
    {
        // A imagem fica dentro do marcador para poder crescer a partir do pavio.
        RectTransform area = CriarArea("Imagem", marcador);
        imagemDaChama = area.gameObject.AddComponent<RawImage>();
        imagemDaChama.texture = folhaDaChama != null ? folhaDaChama : chama;
        marcador.sizeDelta = folhaDaChama != null ? new Vector2(LadoDaChama, LadoDaChama) : new Vector2(chama.width, chama.height);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.pivot = new Vector2(0.5f, AlturaDoPavio);
        area.offsetMin = area.offsetMax = Vector2.zero;
        AnimarChama();
    }

    private void Update()
    {
        if (Aberto && imagemDaChama != null) AnimarChama();
    }

    private void AnimarChama()
    {
        if (folhaDaChama == null) return;

        int quadroAtual = (int)(Time.unscaledTime * QuadrosPorSegundo) % (QuadrosPorLado * QuadrosPorLado);
        const float lado = 1f / QuadrosPorLado;
        // Nas coordenadas da textura, a primeira linha é a de baixo.
        imagemDaChama.uvRect = new Rect(quadroAtual % QuadrosPorLado * lado, 1f - (quadroAtual / QuadrosPorLado + 1) * lado, lado, lado);

        // Ao mudar de botão, a chama acende com um pequeno pulo.
        float idade = Time.unscaledTime - quandoAcendeu;
        float tamanho = Mathf.Max(0f, 1f - Mathf.Exp(-idade * 10f) * Mathf.Cos(idade * 9f));
        imagemDaChama.rectTransform.localScale = new Vector3(tamanho, tamanho, 1f);
    }

    /// <summary>Escreve uma linha do título.</summary>
    public void EscreverTitulo(string texto, float x, float linhaDeBase, int tamanho, Color cor)
    {
        Text titulo = Escrever(texto, x, linhaDeBase, tamanho, cor);
        titulo.font = fonteDosTitulos;
        // Cada fonte desce uma medida diferente abaixo da linha de base.
        titulo.rectTransform.anchoredPosition = new Vector2(x, -(linhaDeBase + tamanho * DescidaDosTitulos));
    }

    /// <summary>Escreve uma linha. A altura é a da linha de base das letras.</summary>
    public Text Escrever(string texto, float x, float linhaDeBase, int tamanho, Color cor)
    {
        RectTransform area = CriarArea(texto, quadro);
        Posicionar(area, x, linhaDeBase + tamanho * DescidaDaFonte, new Vector2(1000f, tamanho * 1.5f));

        var escrito = area.gameObject.AddComponent<Text>();
        escrito.font = fonte;
        escrito.fontSize = tamanho;
        escrito.color = cor;
        escrito.alignment = TextAnchor.LowerLeft;
        escrito.horizontalOverflow = HorizontalWrapMode.Overflow;
        escrito.verticalOverflow = VerticalWrapMode.Overflow;
        escrito.text = texto;
        return escrito;
    }

    /// <summary>Escreve um texto de várias linhas com letra de mão, a partir do canto de cima da área.</summary>
    public void EscreverNota(string texto, float x, float topo, Vector2 tamanhoDaArea, int tamanho, Color cor)
    {
        Text nota = Escrever(texto, x, topo, tamanho, cor);
        nota.font = fonteDasNotas;
        nota.alignment = TextAnchor.UpperLeft;
        nota.horizontalOverflow = HorizontalWrapMode.Wrap;
        Posicionar(nota.rectTransform, x, topo + tamanhoDaArea.y, tamanhoDaArea);
    }

    /// <summary>Adiciona um botão. O primeiro já começa escolhido.</summary>
    public void AdicionarBotao(string texto, float x, float linhaDeBase, int tamanho, Action aoEscolher)
    {
        RectTransform area = CriarArea("Area de " + texto, quadro);
        Posicionar(area, x - 60f, linhaDeBase + tamanho * 0.5f, new Vector2(LarguraDoBotao, tamanho * 1.5f));

        botoes.Add(new Botao
        {
            Texto = Escrever(texto, x, linhaDeBase, tamanho, corDoTexto),
            Area = area,
            LinhaDeBase = linhaDeBase,
            AoEscolher = aoEscolher
        });
        Destacar(escolhido);
    }

    /// <summary>Adiciona uma linha com barra de 0 a 100%. Muda com o mouse ou com as setas para os lados.</summary>
    public void AdicionarBarra(string texto, float x, float linhaDeBase, int tamanho, float valor, Action<float> aoMudar, Action aoSoltar)
    {
        AdicionarBotao(texto, x, linhaDeBase, tamanho, null);
        Botao linha = botoes[botoes.Count - 1];
        linha.Area.sizeDelta = new Vector2(LarguraDaLinhaComBarra, linha.Area.sizeDelta.y);

        float meio = linhaDeBase - tamanho * 0.3f;
        var barra = new Barra { AoMudar = aoMudar, AoSoltar = aoSoltar };
        barra.Trilho = CriarRetangulo("Trilho", new Color(corDiscreta.r, corDiscreta.g, corDiscreta.b, 0.4f));
        Posicionar(barra.Trilho, x + InicioDaBarra, meio + 2f, new Vector2(LarguraDaBarra, 4f));
        barra.Cheio = CriarRetangulo("Cheio", corDeDestaque);
        Posicionar(barra.Cheio, x + InicioDaBarra, meio + 3f, new Vector2(LarguraDaBarra, 6f));
        barra.Pino = CriarRetangulo("Pino", corDoTexto);
        Posicionar(barra.Pino, x + InicioDaBarra, meio, new Vector2(16f, 16f));
        barra.Pino.pivot = new Vector2(0.5f, 0.5f);
        barra.Pino.localRotation = Quaternion.Euler(0f, 0f, 45f);
        barra.Numero = Escrever("", x + InicioDaBarra + LarguraDaBarra + 36f, linhaDeBase, Mathf.RoundToInt(tamanho * 0.7f), corDoTexto);

        linha.Barra = barra;
        Mostrar(barra, valor);
        Destacar(escolhido);
    }

    private RectTransform CriarRetangulo(string nome, Color cor)
    {
        RectTransform area = CriarArea(nome, quadro);
        area.gameObject.AddComponent<Image>().color = cor;
        return area;
    }

    private static void Mostrar(Barra barra, float valor)
    {
        barra.Valor = valor;
        Vector2 tamanho = barra.Cheio.sizeDelta;
        barra.Cheio.sizeDelta = new Vector2(LarguraDaBarra * valor, tamanho.y);
        Vector2 lugar = barra.Pino.anchoredPosition;
        barra.Pino.anchoredPosition = new Vector2(barra.Trilho.anchoredPosition.x + LarguraDaBarra * valor, lugar.y);
        barra.Numero.text = Mathf.RoundToInt(valor * 100f) + "%";
    }

    private static void Mudar(Barra barra, float valor)
    {
        valor = Mathf.Clamp01(Mathf.Round(valor * 100f) / 100f);
        if (Mathf.Approximately(valor, barra.Valor)) return;
        Mostrar(barra, valor);
        barra.AoMudar(valor);
    }

    /// <summary>Faz a tela aparecer e responde ao mouse, às setas e ao Enter. Chamar uma vez por quadro.</summary>
    public void Atualizar()
    {
        // O jogo está parado, então o tempo normal não anda.
        opacidade.alpha = Mathf.MoveTowards(opacidade.alpha, 1f, Time.unscaledDeltaTime / segundosParaAparecer);
        if (opacidade.alpha < 1f || botoes.Count == 0) return;

        if (LerMouse() || LerTeclado()) botoes[escolhido].AoEscolher?.Invoke();
    }

    private bool LerMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return false;

        if (arrastando != null)
        {
            if (mouse.leftButton.isPressed) Mudar(arrastando, LugarNaBarra(arrastando, mouse.position.ReadValue()));
            else
            {
                arrastando.AoSoltar?.Invoke();
                arrastando = null;
            }
            return false;
        }

        bool clicou = mouse.leftButton.wasPressedThisFrame;
        // Com o mouse parado, quem manda são as setas.
        if (!clicou && mouse.delta.ReadValue() == Vector2.zero) return false;

        Vector2 ponteiro = mouse.position.ReadValue();
        int embaixo = botoes.FindIndex(b => RectTransformUtility.RectangleContainsScreenPoint(b.Area, ponteiro));
        if (embaixo < 0) return false;

        Destacar(embaixo);
        Barra barra = botoes[embaixo].Barra;
        if (barra == null) return clicou;

        float lugar = LugarNaBarra(barra, ponteiro);
        const float folga = FolgaDaBarra / LarguraDaBarra;
        if (clicou && lugar >= -folga && lugar <= 1f + folga)
        {
            arrastando = barra;
            Mudar(barra, lugar);
        }
        return false;
    }

    /// <summary>0 no começo da barra e 1 no fim. Fora dela, passa desses limites.</summary>
    private static float LugarNaBarra(Barra barra, Vector2 ponteiro)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(barra.Trilho, ponteiro, null, out Vector2 lugar);
        return lugar.x / LarguraDaBarra; // o pivô do trilho fica no começo dele
    }

    private void LerSetasDaBarra(Keyboard teclado)
    {
        Barra barra = botoes[escolhido].Barra;
        int lado = 0;
        if (teclado.rightArrowKey.isPressed || teclado.dKey.isPressed) lado++;
        if (teclado.leftArrowKey.isPressed || teclado.aKey.isPressed) lado--;

        if (naTecla != null && (lado == 0 || barra != naTecla))
        {
            naTecla.AoSoltar?.Invoke();
            naTecla = null;
        }
        if (barra == null || lado == 0) return;

        bool comecou = naTecla == null;
        if (!comecou && Time.unscaledTime < proximoPasso) return;
        naTecla = barra;
        proximoPasso = Time.unscaledTime + (comecou ? SegundosParaRepetir : SegundosEntrePassos);
        Mudar(barra, barra.Valor + lado * PassoDaBarra);
    }

    private bool LerTeclado()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null) return false;

        if (teclado.downArrowKey.wasPressedThisFrame || teclado.sKey.wasPressedThisFrame) Destacar((escolhido + 1) % botoes.Count);
        if (teclado.upArrowKey.wasPressedThisFrame || teclado.wKey.wasPressedThisFrame) Destacar((escolhido + botoes.Count - 1) % botoes.Count);
        LerSetasDaBarra(teclado);
        return teclado.enterKey.wasPressedThisFrame || teclado.numpadEnterKey.wasPressedThisFrame;
    }

    private void Destacar(int indice)
    {
        if (indice != escolhido || !marcador.gameObject.activeSelf) quandoAcendeu = Time.unscaledTime;
        escolhido = indice;
        for (int i = 0; i < botoes.Count; i++)
        {
            Color cor = i == indice ? corDeDestaque : corDoTexto;
            botoes[i].Texto.color = cor;
            if (botoes[i].Barra != null) botoes[i].Barra.Numero.color = cor;
        }

        Botao botao = botoes[indice];
        marcador.gameObject.SetActive(true);
        float centroX = botao.Area.anchoredPosition.x + 31f;
        Vector2 tamanho = marcador.sizeDelta;
        Posicionar(marcador, centroX - tamanho.x * 0.5f, botao.LinhaDeBase - 22f + tamanho.y * 0.5f, tamanho);
    }

    private static RectTransform CriarArea(string nome, Transform pai)
    {
        var objeto = new GameObject(nome, typeof(RectTransform));
        objeto.transform.SetParent(pai, false);
        return objeto.GetComponent<RectTransform>();
    }

    /// <summary>Coloca o canto de baixo, à esquerda, no ponto pedido (y cresce para baixo).</summary>
    private static void Posicionar(RectTransform area, float x, float y, Vector2 tamanho)
    {
        area.anchorMin = area.anchorMax = new Vector2(0f, 1f);
        area.pivot = Vector2.zero;
        area.anchoredPosition = new Vector2(x, -y);
        area.sizeDelta = tamanho;
    }
}

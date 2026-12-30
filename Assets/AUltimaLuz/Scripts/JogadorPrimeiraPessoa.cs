using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimento do Yuri em primeira pessoa: andar (WASD), olhar (mouse) e correr (Shift) com fôlego.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class JogadorPrimeiraPessoa : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField] private Transform cabeca;

    [Header("Velocidade (metros por segundo)")]
    [SerializeField] private float velocidadeAndando = 3f;
    [SerializeField] private float velocidadeCorrendo = 5.5f;
    [SerializeField] private float gravidade = -20f;

    [Header("Olhar")]
    [SerializeField] private float sensibilidadeMouse = 0.1f;
    [SerializeField] private float sensibilidadeControle = 150f;
    [SerializeField] private float limiteVertical = 85f;

    [Header("Dentro do armário (graus)")]
    [SerializeField] private float giroNoArmario = 12f;
    [SerializeField] private float inclinacaoNoArmario = 15f;

    [Header("Fôlego (segundos)")]
    [SerializeField] private float folegoMaximo = 5f;
    [SerializeField] private float recuperacaoPorSegundo = 0.8f;
    [Tooltip("Quando o fôlego zera, o jogador fica sem ar e não corre até a barra voltar a esta parte (0,3 = 30%).")]
    [SerializeField, Range(0f, 1f)] private float folegoParaSeRecuperar = 0.3f;

    [Header("Ruído (até onde a entidade ouve, em metros)")]
    [SerializeField] private float ruidoAndando = 4f;
    [SerializeField] private float ruidoCorrendo = 12f;

    private CharacterController controle;
    private InputAction acaoMover;
    private InputAction acaoOlhar;
    private InputAction acaoCorrer;
    private float folego;
    private float anguloVertical;
    private float velocidadeVertical;
    private bool exausto;
    private float giroDentro;
    private Lanterna lanterna;

    /// <summary>O fôlego zerou e ainda não voltou o bastante para correr de novo.</summary>
    public bool SemFolego => exausto;

    /// <summary>Fôlego restante, de 0 a 1.</summary>
    public float FolegoNormalizado => folegoMaximo > 0f ? folego / folegoMaximo : 0f;

    /// <summary>Verdadeiro quando o mouse está controlando a câmera.</summary>
    public bool MousePreso => Cursor.lockState == CursorLockMode.Locked;

    /// <summary>Distância em que o jogador pode ser ouvido agora. A IA da entidade usa este valor.</summary>
    public float RaioDeRuido { get; private set; }

    public bool Correndo { get; private set; }

    /// <summary>Armário onde o jogador está, entrando ou saindo. Nulo quando está fora.</summary>
    public Armario ArmarioAtual { get; private set; }

    /// <summary>Parado e com as mãos em alguma coisa, como o cofre. Quem liga também desliga.</summary>
    public bool Ocupado { get; set; }

    private float raioDoBarulho;
    private float fimDoBarulho;

    private void Awake()
    {
        lanterna = GetComponentInChildren<Lanterna>();
        controle = GetComponent<CharacterController>();
        folego = folegoMaximo;
        exausto = false;
        anguloVertical = 0f;
        velocidadeVertical = 0f;

        // Usa as ações que já existem em Assets/InputSystem_Actions.
        InputActionAsset acoes = InputSystem.actions;
        if (acoes == null || cabeca == null)
        {
            Debug.LogError("Jogador sem configuração: confira o campo Cabeca e Project Settings > Input System Package.", this);
            enabled = false;
            return;
        }

        acaoMover = acoes.FindAction("Player/Move", true);
        acaoOlhar = acoes.FindAction("Player/Look", true);
        acaoCorrer = acoes.FindAction("Player/Sprint", true);
        acoes.FindActionMap("Player", true).Enable();
    }

    /// <summary>Leva o jogador para outro lugar, olhando para a frente e com o fôlego cheio.</summary>
    public void Teletransportar(Vector3 posicao, Quaternion rotacao)
    {
        if (ArmarioAtual != null)
        {
            ArmarioAtual.Fechar();
            SairDoArmario();
        }
        controle.enabled = false; // o CharacterController desfaz mudanças de posição enquanto está ligado
        transform.SetPositionAndRotation(posicao, rotacao);
        controle.enabled = true;
        anguloVertical = 0f;
        velocidadeVertical = 0f;
        folego = folegoMaximo;
        exausto = false;
        RaioDeRuido = 0f;
        fimDoBarulho = 0f;
        cabeca.localRotation = Quaternion.identity;
    }

    /// <summary>Tira o controle do corpo e guarda a lanterna. Quem move o jogador é o armário.</summary>
    public void EntrarNoArmario(Armario armario)
    {
        ArmarioAtual = armario;
        controle.enabled = false;
        lanterna.Guardada = true;
        Correndo = false;
        RaioDeRuido = 0f;
        velocidadeVertical = 0f;
        giroDentro = 0f;
    }

    public void SairDoArmario()
    {
        ArmarioAtual = null;
        controle.enabled = true;
        lanterna.Guardada = false;
    }

    /// <summary>Um barulho que não vem dos passos. A entidade ouve até a distância dada, em metros.</summary>
    public void FazerBarulho(float raio, float segundos)
    {
        raioDoBarulho = raio;
        fimDoBarulho = Time.time + segundos;
    }

    private float BarulhoAgora() => Time.time < fimDoBarulho ? raioDoBarulho : 0f;

    /// <summary>Leva o olhar de volta para a frente. De 0 (nada) a 1 (já reto).</summary>
    public void EndireitarCabeca(float quanto)
    {
        anguloVertical = Mathf.Lerp(anguloVertical, 0f, quanto);
        cabeca.localRotation = Quaternion.Euler(anguloVertical, 0f, 0f);
    }

    /// <summary>Preso, o mouse controla a câmera. Solto, aparece na tela.</summary>
    public static void PrenderMouse(bool prender)
    {
        Cursor.lockState = prender ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !prender;
    }

    private void Update()
    {
        // Se o mouse se soltou, por exemplo ao trocar de janela, um clique prende de novo.
        if (!MousePreso && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) PrenderMouse(true);

        if (Ocupado)
        {
            Correndo = false;
            RaioDeRuido = BarulhoAgora();
            AtualizarFolego(false);
            return;
        }
        if (ArmarioAtual != null)
        {
            AtualizarFolego(false);
            if (!ArmarioAtual.EmMovimento) OlharPelaAbertura();
            return;
        }
        Olhar();
        Mover();
    }

    private void Olhar()
    {
        Vector2 entrada = LerOlhar();
        anguloVertical = Mathf.Clamp(anguloVertical - entrada.y, -limiteVertical, limiteVertical);
        cabeca.localRotation = Quaternion.Euler(anguloVertical, 0f, 0f);
        transform.Rotate(0f, entrada.x, 0f);
    }

    private void OlharPelaAbertura()
    {
        Vector2 entrada = LerOlhar();
        giroDentro = Mathf.Clamp(giroDentro + entrada.x, -giroNoArmario, giroNoArmario);
        anguloVertical = Mathf.Clamp(anguloVertical - entrada.y, -inclinacaoNoArmario, inclinacaoNoArmario);
        cabeca.localRotation = Quaternion.Euler(anguloVertical, 0f, 0f);
        transform.rotation = ArmarioAtual.transform.rotation * Quaternion.Euler(0f, giroDentro, 0f);
    }

    /// <summary>Quantos graus o olhar anda neste quadro.</summary>
    private Vector2 LerOlhar()
    {
        if (!MousePreso) return Vector2.zero;

        Vector2 entrada = acaoOlhar.ReadValue<Vector2>();
        // O mouse já informa quanto andou no quadro; o controle informa uma direção contínua.
        bool usandoControle = acaoOlhar.activeControl != null && acaoOlhar.activeControl.device is Gamepad;
        return entrada * (usandoControle ? sensibilidadeControle * Time.deltaTime : sensibilidadeMouse);
    }

    private void Mover()
    {
        Vector2 entrada = Vector2.ClampMagnitude(acaoMover.ReadValue<Vector2>(), 1f);
        bool andando = entrada.sqrMagnitude > 0.01f;
        bool correndo = andando && !exausto && acaoCorrer.IsPressed();

        Correndo = correndo;
        AtualizarFolego(correndo);
        RaioDeRuido = Mathf.Max(BarulhoAgora(), correndo ? ruidoCorrendo : andando ? ruidoAndando : 0f);

        if (controle.isGrounded && velocidadeVertical < 0f) velocidadeVertical = -2f;
        velocidadeVertical += gravidade * Time.deltaTime;

        Vector3 direcao = transform.right * entrada.x + transform.forward * entrada.y;
        Vector3 deslocamento = direcao * (correndo ? velocidadeCorrendo : velocidadeAndando);
        deslocamento.y = velocidadeVertical;
        controle.Move(deslocamento * Time.deltaTime);
    }

    private void AtualizarFolego(bool correndo)
    {
        float variacao = correndo ? -Time.deltaTime : recuperacaoPorSegundo * Time.deltaTime;
        folego = Mathf.Clamp(folego + variacao, 0f, folegoMaximo);

        if (folego <= 0f) exausto = true;
        else if (FolegoNormalizado >= folegoParaSeRecuperar) exausto = false;
    }
}

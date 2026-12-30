using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Descobre para qual objeto o jogador está olhando de perto e o usa com a tecla E.</summary>
public class InteracaoJogador : MonoBehaviour
{
    [SerializeField] private Transform cabeca;
    [SerializeField] private float alcance = 2.5f;
    [Tooltip("Folga da mira, em metros, para não exigir pontaria perfeita.")]
    [SerializeField] private float folga = 0.15f;

    /// <summary>O que a tecla E usaria agora. Nulo dentro do armário ou longe de tudo.</summary>
    public IInteragivel AlvoNaMira { get; private set; }

    /// <summary>No tutorial, o jogador espera a entidade ir embora antes de sair do armário.</summary>
    public bool SaidaBloqueada { get; set; }

    private InputAction acaoInteragir;
    private JogadorPrimeiraPessoa jogador;

    private void Awake()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        acaoInteragir = InputSystem.actions.FindAction("Player/Interact", true);
    }

    private void Update()
    {
        if (jogador.Ocupado)
        {
            AlvoNaMira = null;
            return;
        }
        // De dentro do armário, a tecla só serve para sair.
        IInteragivel alvo = jogador.ArmarioAtual != null ? jogador.ArmarioAtual : ProcurarAlvo();
        AlvoNaMira = jogador.ArmarioAtual == null ? alvo : null;
        if (jogador.ArmarioAtual != null && SaidaBloqueada) return;
        if (acaoInteragir.WasPressedThisFrame()) alvo?.Interagir(gameObject);
    }

    private IInteragivel ProcurarAlvo()
    {
        bool acertou = Physics.SphereCast(cabeca.position, folga, cabeca.forward, out RaycastHit alvo, alcance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return acertou ? alvo.collider.GetComponentInParent<IInteragivel>() : null;
    }
}

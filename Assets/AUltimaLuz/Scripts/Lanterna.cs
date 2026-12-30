using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lanterna com bateria: liga e desliga com o botão direito do mouse, gasta enquanto está ligada e pisca quando está acabando.
/// </summary>
public class Lanterna : MonoBehaviour
{
    [SerializeField] private Light luz;
    [SerializeField] private InputAction acaoAlternar = new InputAction("Lanterna", InputActionType.Button, "<Mouse>/rightButton");

    [Header("Bateria")]
    [Tooltip("Quantos segundos a bateria cheia dura com a lanterna ligada.")]
    [SerializeField] private float duracaoEmSegundos = 180f;
    [SerializeField, Range(0f, 1f)] private float nivelParaPiscar = 0.2f;

    private float intensidadeNormal;
    private float carga;
    private bool ligada;

    /// <summary>Carga restante, de 0 a 1.</summary>
    public float Carga => carga;

    /// <summary>Verdadeiro quando está iluminando. A IA da entidade usa isto para perceber o jogador.</summary>
    public bool EstaAcesa => ligada && !Guardada && carga > 0f;

    /// <summary>O que o jogador escolheu com o botão, mesmo sem bateria ou com a lanterna guardada.</summary>
    public bool Ligada => ligada;

    /// <summary>Dentro do armário a lanterna fica guardada. Ao sair, volta como estava.</summary>
    public bool Guardada { get; set; }

    /// <summary>Mau contato proposital, usado nos sustos.</summary>
    public bool Piscando { get; set; }

    /// <summary>Apagada à força por um susto. A bateria e a escolha do jogador não mudam.</summary>
    public bool Falhou { get; set; }

    /// <summary>Recarrega a bateria ao pegar uma pilha. A quantidade vai de 0 a 1.</summary>
    public void Recarregar(float quantidade)
    {
        carga = Mathf.Clamp01(carga + quantidade);
    }

    /// <summary>Garante uma carga mínima, para o jogador não voltar da derrota sem luz.</summary>
    public void GarantirCarga(float minimo) => carga = Mathf.Max(carga, minimo);

    private void Awake()
    {
        if (luz == null)
        {
            Debug.LogError("Lanterna sem luz: arraste a Spot Light para o campo Luz.", this);
            enabled = false;
            return;
        }
        intensidadeNormal = luz.intensity;
        carga = 1f;
        ligada = true;
    }

    private void OnEnable() => acaoAlternar.Enable();
    private void OnDisable() => acaoAlternar.Disable();

    private void Update()
    {
        if (!Guardada && acaoAlternar.WasPressedThisFrame()) ligada = !ligada;

        if (EstaAcesa) carga = Mathf.Max(0f, carga - Time.deltaTime / duracaoEmSegundos);

        luz.enabled = EstaAcesa && !Falhou;
        luz.intensity = intensidadeNormal * CalcularBrilho();
    }

    private float CalcularBrilho()
    {
        if (Piscando) return Mathf.PerlinNoise(Time.time * 18f, 5f) > 0.45f ? 0.9f : 0.08f;
        if (carga > nivelParaPiscar) return 1f;
        // O ruído de Perlin varia de forma irregular, como mau contato, e não como um pisca-pisca.
        return Mathf.PerlinNoise(Time.time * 12f, 0f) > 0.35f ? 0.8f : 0.15f;
    }
}

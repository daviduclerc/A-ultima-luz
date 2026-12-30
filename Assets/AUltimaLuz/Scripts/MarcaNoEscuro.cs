using UnityEngine;

/// <summary>
/// Número pintado com uma tinta que só aparece quando a lanterna está apagada.
/// O número é sorteado pelo SorteioDaPartida; os risquinhos embaixo dizem a posição dele no cofre.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class MarcaNoEscuro : MonoBehaviour
{
    [Tooltip("Posição deste número no cofre, de 1 a 4.")]
    [SerializeField, Range(1, 4)] private int ordem = 1;
    [SerializeField] private float segundosParaAparecer = 1.2f;
    [SerializeField] private float segundosParaSumir = 0.25f;

    private static readonly int IdDoDigito = Shader.PropertyToID("_Digito");
    private static readonly int IdDosRiscos = Shader.PropertyToID("_Riscos");
    private static readonly int IdDoBrilho = Shader.PropertyToID("_Brilho");

    private MeshRenderer desenho;
    private Material tinta; // uma cópia do material só para esta marca
    private Lanterna lanterna;
    private int digito;
    private float brilho;

    public int Ordem => ordem;

    private void Awake()
    {
        desenho = GetComponent<MeshRenderer>();
        tinta = desenho.material;
        Atualizar();
    }

    private void OnDestroy() => Destroy(tinta);

    private void Start() => lanterna = FindAnyObjectByType<Lanterna>();

    /// <summary>Troca o número pintado, de 0 a 9.</summary>
    public void Escrever(int novoDigito)
    {
        digito = novoDigito;
        Atualizar();
    }

    private void Update()
    {
        bool aparece = lanterna != null && !lanterna.EstaAcesa;
        float antes = brilho;
        float segundos = Mathf.Max(0.01f, aparece ? segundosParaAparecer : segundosParaSumir);
        brilho = Mathf.MoveTowards(brilho, aparece ? 1f : 0f, Time.deltaTime / segundos);
        if (brilho != antes) Atualizar();
    }

    private void Atualizar()
    {
        if (tinta == null) return;
        desenho.enabled = brilho > 0f;
        tinta.SetFloat(IdDoDigito, digito);
        tinta.SetFloat(IdDosRiscos, ordem);
        tinta.SetFloat(IdDoBrilho, brilho * brilho);
    }
}

using UnityEngine;

/// <summary>
/// Anima o esqueleto da entidade por código: parada, andando e perseguindo.
/// O passo acompanha a distância percorrida, então os pés não escorregam quando a velocidade muda.
/// </summary>
public class EntidadeAnimacao : MonoBehaviour
{
    [Tooltip("Objeto com o modelo 3D (Vilao).")]
    [SerializeField] private Transform modelo;
    [SerializeField] private float metrosPorCicloAndando = 1.4f;
    [SerializeField] private float metrosPorCicloCorrendo = 2.3f;

    [Header("Respiração")]
    [SerializeField] private RitmoDaRespiracao ritmoNormal = new RitmoDaRespiracao(1.7f, 0.25f, 3f, 0.5f);
    [SerializeField] private RitmoDaRespiracao ritmoPerseguindo = new RitmoDaRespiracao(0.75f, 0.08f, 1.15f, 0.1f);
    [Tooltip("Quanto o peito abre e levanta, em graus.")]
    [SerializeField] private float aberturaDoPeito = 4.5f;
    [Tooltip("Quanto o peito cresce com o ar (0,03 = 3%).")]
    [SerializeField, Range(0f, 0.1f)] private float crescimentoDoPeito = 0.03f;
    [Tooltip("Quanto os ombros sobem, em metros.")]
    [SerializeField] private float subidaDosOmbros = 0.018f;
    [Tooltip("Quanto a cabeça balança, em graus.")]
    [SerializeField] private float balancoDaCabeca = 3.5f;
    [Tooltip("Atraso dos ombros e da cabeça em relação ao peito, em segundos.")]
    [SerializeField] private float atrasoDosOmbros = 0.16f;
    [SerializeField] private float atrasoDaCabeca = 0.32f;

    private static readonly string[] Nomes =
    {
        "Quadril", "Coluna", "Peito", "Pescoco", "Cabeca",
        "BracoE", "AntebracoE", "MaoE", "DedosE", "BracoD", "AntebracoD", "MaoD", "DedosD",
        "CoxaE", "CanelaE", "PeE", "CoxaD", "CanelaD", "PeD"
    };

    private Transform[] ossos;
    private Quaternion[] poseBase;
    private float[] angulos;
    private Vector3 posicaoAnterior;
    private Vector3 posicaoDoModelo;
    private float alturaDoPe;
    private float fase;
    private float andando;
    private float furia;
    private int passosDados;
    private Vector3 posicaoDoBracoE;
    private Vector3 posicaoDoBracoD;
    private Vector3 escalaDoPeito;
    private Vector3[] escalaDosFilhosDoPeito;
    private float arNosOmbros;
    private float arNaCabeca;
    private float velocidadeDosOmbros;
    private float velocidadeDaCabeca;

    /// <summary>O ciclo que o corpo e o som seguem.</summary>
    public CicloDeRespiracao Respiracao { get; } = new CicloDeRespiracao();

    /// <summary>Verdadeiro enquanto a entidade deve ficar inclinada e com os braços estendidos.</summary>
    public bool Perseguindo { get; set; }

    /// <summary>Osso da cabeça, usado para enxergar e para o susto.</summary>
    public Transform Cabeca { get; private set; }

    /// <summary>Avisa a cada pé que toca o chão.</summary>
    public event System.Action Pisou;

    private void Awake()
    {
        ossos = new Transform[Nomes.Length];
        poseBase = new Quaternion[Nomes.Length];
        angulos = new float[Nomes.Length];
        Transform[] todos = modelo.GetComponentsInChildren<Transform>();
        for (int i = 0; i < Nomes.Length; i++)
        {
            ossos[i] = System.Array.Find(todos, t => t.name == Nomes[i]);
            if (ossos[i] == null)
            {
                Debug.LogError("O modelo da entidade não tem o osso " + Nomes[i], this);
                enabled = false;
                return;
            }
            poseBase[i] = ossos[i].localRotation;
        }
        Cabeca = ossos[4];
        posicaoDoBracoE = ossos[5].localPosition;
        posicaoDoBracoD = ossos[9].localPosition;
        escalaDoPeito = ossos[2].localScale;
        escalaDosFilhosDoPeito = new Vector3[ossos[2].childCount];
        for (int i = 0; i < escalaDosFilhosDoPeito.Length; i++) escalaDosFilhosDoPeito[i] = ossos[2].GetChild(i).localScale;
        posicaoDoModelo = modelo.localPosition;
        posicaoAnterior = transform.position;
        alturaDoPe = AlturaDoPeMaisBaixo();
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float distancia = Vector3.Distance(transform.position, posicaoAnterior);
        posicaoAnterior = transform.position;
        if (distancia > 1f) distancia = 0f; // foi teletransportada

        andando = Mathf.MoveTowards(andando, distancia / dt > 0.15f ? 1f : 0f, dt * 5f);
        furia = Mathf.MoveTowards(furia, Perseguindo ? 1f : 0f, dt * 3f);
        fase += distancia / Mathf.Lerp(metrosPorCicloAndando, metrosPorCicloCorrendo, furia) * Mathf.PI * 2f;

        AvisarPassos();
        Respirar(dt);
        CalcularAngulos();
        AplicarPose();
    }

    private void AvisarPassos()
    {
        // Cada pé encosta no chão quando a perna chega à frente: duas vezes por ciclo.
        int passos = Mathf.FloorToInt(fase / Mathf.PI - 0.5f);
        if (passos != passosDados && andando > 0.3f) Pisou?.Invoke();
        passosDados = passos;
    }

    /// <summary>O peito puxa o movimento; os ombros vêm logo depois e a cabeça por último.</summary>
    private void Respirar(float dt)
    {
        Respiracao.Avancar(dt, Perseguindo ? ritmoPerseguindo : ritmoNormal);
        arNosOmbros = Mathf.SmoothDamp(arNosOmbros, Respiracao.Ar, ref velocidadeDosOmbros, atrasoDosOmbros);
        arNaCabeca = Mathf.SmoothDamp(arNaCabeca, Respiracao.Ar, ref velocidadeDaCabeca, atrasoDaCabeca);
    }

    private void CalcularAngulos()
    {
        // Peito cheio abre para trás; vazio, o corpo volta a curvar.
        float peitoAbre = (Respiracao.Ar - 0.4f) * aberturaDoPeito;
        float quadril = Mathf.Lerp(3f, 8f, furia);
        float coluna = Mathf.Lerp(4f, 9f, furia) - peitoAbre * 0.3f;
        float peito = Mathf.Lerp(2f, 6f, furia) - peitoAbre * 0.7f;
        // Os braços compensam o tronco com atraso, por isso balançam um pouco depois do peito.
        float tronco = quadril + coluna + peito + peitoAbre - (arNosOmbros - 0.4f) * aberturaDoPeito;

        angulos[0] = quadril;
        angulos[1] = coluna;
        angulos[2] = peito;
        angulos[3] = -Mathf.Lerp(3f, 10f, furia) + peitoAbre;
        angulos[4] = -Mathf.Lerp(2f, 9f, furia) - (arNaCabeca - 0.4f) * balancoDaCabeca;
        CalcularLado(5, 13, fase, quadril, tronco);
        CalcularLado(9, 16, fase + Mathf.PI, quadril, tronco);
    }

    private void CalcularLado(int braco, int coxa, float f, float quadril, float tronco)
    {
        float seno = Mathf.Sin(f);
        float anguloDaCoxa = -andando * (Mathf.Lerp(20f, 34f, furia) * seno + Mathf.Lerp(4f, 12f, furia)) - quadril;
        float joelho = andando * (8f + Mathf.Lerp(30f, 62f, furia) * Mathf.Max(0f, Mathf.Cos(f)));

        angulos[coxa] = anguloDaCoxa;
        angulos[coxa + 1] = joelho;
        angulos[coxa + 2] = -(quadril + anguloDaCoxa + joelho) * 0.75f;

        angulos[braco] = -Mathf.Lerp(0f, 68f, furia) + andando * Mathf.Lerp(12f, 7f, furia) * seno - tronco;
        angulos[braco + 1] = -Mathf.Lerp(10f, 18f, furia);
        angulos[braco + 2] = Mathf.Lerp(0f, 25f, furia);
        angulos[braco + 3] = -Mathf.Lerp(6f, 30f, furia) - Mathf.Sin(Time.time * 3f + braco) * 5f;
    }

    private void AplicarPose()
    {
        for (int i = 0; i < ossos.Length; i++) ossos[i].localRotation = poseBase[i];
        ossos[5].localPosition = posicaoDoBracoE;
        ossos[9].localPosition = posicaoDoBracoD;
        EncherPeito();

        // Do pai para o filho: gira cada osso em torno do eixo lateral da entidade.
        Vector3 lado = transform.right;
        for (int i = 0; i < ossos.Length; i++)
        {
            ossos[i].rotation = Quaternion.AngleAxis(angulos[i], lado) * ossos[i].rotation;
        }

        Vector3 ombros = Vector3.up * (arNosOmbros * subidaDosOmbros);
        ossos[5].position += ombros;
        ossos[9].position += ombros;

        // A cabeça treme de vez em quando, de um jeito que não parece humano.
        if (Mathf.PerlinNoise(Time.time * 0.7f, 5f) > 0.62f)
        {
            float tique = (Mathf.PerlinNoise(Time.time * 18f, 9f) - 0.5f) * 40f;
            Cabeca.rotation = Quaternion.AngleAxis(tique, transform.forward) * Cabeca.rotation;
        }

        modelo.localPosition = posicaoDoModelo;
        modelo.position += Vector3.up * (alturaDoPe - AlturaDoPeMaisBaixo());
    }

    /// <summary>Só o peito cresce. O pescoço e os braços, presos a ele, mantêm o tamanho.</summary>
    private void EncherPeito()
    {
        float tamanho = 1f + Respiracao.Ar * crescimentoDoPeito;
        ossos[2].localScale = escalaDoPeito * tamanho;
        for (int i = 0; i < escalaDosFilhosDoPeito.Length; i++) ossos[2].GetChild(i).localScale = escalaDosFilhosDoPeito[i] / tamanho;
    }

    private float AlturaDoPeMaisBaixo()
    {
        return Mathf.Min(ossos[15].position.y, ossos[18].position.y) - transform.position.y;
    }
}

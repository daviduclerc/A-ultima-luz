using UnityEngine;

/// <summary>
/// Lâmpada fraca em uma das luminárias do teto. Fica acesa, pisca quando o susto manda e estoura com faíscas.
/// O modelo da luminária já tem o vidro quebrado: aqui entra um bulbo inteiro por cima dele, que some no estouro.
/// </summary>
public class LampadaQueEstoura : MonoBehaviour
{
    [SerializeField] private Color cor = new Color(1f, 0.72f, 0.42f);
    [SerializeField] private float intensidade = 5f;
    [SerializeField] private float alcance = 7f;
    [Header("Estouro")]
    [Tooltip("Quantas vezes o clarão é mais forte do que a lâmpada acesa.")]
    [SerializeField] private float forcaDoClarao = 14f;
    [SerializeField] private float segundosDoClarao = 0.3f;
    [SerializeField] private float alcanceDoClarao = 14f;
    [Tooltip("Por quanto tempo o fio ainda solta curtos, que iluminam o corredor aos trancos.")]
    [SerializeField] private float segundosDeCurto = 2f;
    [SerializeField] private float forcaDoCurto = 3f;
    [SerializeField] private int quantasFaiscas = 220;
    [SerializeField] private int quantosCacos = 45;

    [Header("Lugar")]
    [Tooltip("Centro do bulbo, a partir do teto.")]
    [SerializeField] private Vector3 lugarDoBulbo = new Vector3(-0.009f, -0.486f, -0.014f);

    private Light luz;
    private GameObject bulbo;
    private ParticleSystem faiscas;
    private ParticleSystem cacos;
    private float desdeOEstouro = -1f;
    private Quaternion parada;
    private float semente;

    /// <summary>Verdadeiro enquanto o mau contato está forte, antes de estourar.</summary>
    public bool Piscando { get; set; }

    public bool Estourou => desdeOEstouro >= 0f;

    public Vector3 Bulbo => transform.TransformPoint(lugarDoBulbo);

    /// <summary>Cria o bulbo, a luz e as faíscas. O material precisa brilhar sozinho, como o da chama das velas.</summary>
    public void Montar(Material brilho)
    {
        parada = transform.localRotation;
        semente = Random.value * 50f;

        bulbo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulbo.name = "Bulbo";
        Destroy(bulbo.GetComponent<Collider>());
        bulbo.transform.SetParent(transform, false);
        bulbo.transform.localPosition = lugarDoBulbo;
        bulbo.transform.localScale = new Vector3(0.068f, 0.085f, 0.068f);
        var desenho = bulbo.GetComponent<MeshRenderer>();
        desenho.sharedMaterial = brilho;
        desenho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var objetoDaLuz = new GameObject("Luz da lampada");
        objetoDaLuz.transform.SetParent(transform, false);
        objetoDaLuz.transform.localPosition = lugarDoBulbo + Vector3.down * 0.08f;
        luz = objetoDaLuz.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = cor;
        luz.range = alcance;
        luz.intensity = intensidade;
        luz.shadows = LightShadows.None;

        faiscas = CriarFaiscas(brilho);
        Material[] doModelo = GetComponentInChildren<MeshRenderer>().sharedMaterials;
        cacos = CriarCacos(doModelo[doModelo.Length - 1]); // a última parte do modelo é o vidro quebrado
    }

    public void Estourar()
    {
        if (Estourou) return;
        desdeOEstouro = 0f;
        Piscando = false;
        bulbo.SetActive(false);
        luz.range = alcanceDoClarao;
        faiscas.Play();
        cacos.Play();
    }

    private void Update()
    {
        if (luz == null) return;
        if (!Estourou)
        {
            // Acesa ela quase não treme; piscando, some e volta de forma irregular.
            float ruido = Mathf.PerlinNoise(semente, Time.time * (Piscando ? 20f : 2f));
            float forca = Piscando ? (ruido > 0.45f ? 1.15f : 0.05f) : 0.85f + 0.15f * ruido;
            luz.intensity = intensidade * forca;
            bulbo.SetActive(forca > 0.1f);
            return;
        }

        desdeOEstouro += Time.deltaTime;
        // Um clarão forte e, depois, curtos cada vez mais fracos, que deixam ver quem está no corredor.
        float clarao = forcaDoClarao * Mathf.Clamp01(1f - desdeOEstouro / segundosDoClarao);
        float resto = Mathf.Clamp01(1f - desdeOEstouro / Mathf.Max(0.01f, segundosDeCurto));
        float curto = Mathf.PerlinNoise(semente, Time.time * 24f) > 0.42f ? forcaDoCurto * resto : 0f;
        luz.intensity = intensidade * Mathf.Max(clarao, curto);
        luz.enabled = luz.intensity > 0.01f;
        // A luminária balança e vai parando.
        float balanco = desdeOEstouro < 8f ? 20f * Mathf.Exp(-desdeOEstouro * 0.6f) * Mathf.Sin(desdeOEstouro * 5f) : 0f;
        transform.localRotation = parada * Quaternion.Euler(balanco, 0f, balanco * 0.6f);
    }

    private ParticleSystem CriarFaiscas(Material brilho)
    {
        var objeto = new GameObject("Faiscas");
        objeto.SetActive(false); // o sistema só pode ser configurado parado
        objeto.transform.SetParent(transform, false);
        objeto.transform.localPosition = lugarDoBulbo;
        var sistema = objeto.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule geral = sistema.main;
        geral.playOnAwake = false;
        geral.loop = false;
        geral.duration = 1f;
        geral.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.7f);
        geral.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 8f);
        geral.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.026f);
        geral.gravityModifier = 0.9f;
        geral.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emissao = sistema.emission;
        emissao.rateOverTime = 0f;
        emissao.SetBursts(new[] { 
            new ParticleSystem.Burst(0f, (short)quantasFaiscas),
            new ParticleSystem.Burst(0.35f, (short)(quantasFaiscas / 3)),
            new ParticleSystem.Burst(0.8f, (short)(quantasFaiscas / 6))
         });

        ParticleSystem.ShapeModule forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.03f;

        ParticleSystem.SizeOverLifetimeModule tamanho = sistema.sizeOverLifetime;
        tamanho.enabled = true;
        tamanho.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        Quicar(sistema, 0.35f);

        var desenho = objeto.GetComponent<ParticleSystemRenderer>();
        desenho.renderMode = ParticleSystemRenderMode.Stretch;
        desenho.velocityScale = 0.03f;
        desenho.lengthScale = 2f;
        desenho.sharedMaterial = brilho;
        desenho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        objeto.SetActive(true);
        return sistema;
    }

    private ParticleSystem CriarCacos(Material vidro)
    {
        var objeto = new GameObject("Cacos");
        objeto.SetActive(false);
        objeto.transform.SetParent(transform, false);
        objeto.transform.localPosition = lugarDoBulbo;
        var sistema = objeto.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule geral = sistema.main;
        geral.playOnAwake = false;
        geral.loop = false;
        geral.duration = 1f;
        geral.startLifetime = 12f;
        geral.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 4f);
        geral.startSize3D = true;
        geral.startSizeX = new ParticleSystem.MinMaxCurve(0.01f, 0.035f);
        geral.startSizeY = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
        geral.startSizeZ = 0.002f;
        geral.startRotation3D = true;
        geral.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.gravityModifier = 1f;
        geral.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emissao = sistema.emission;
        emissao.rateOverTime = 0f;
        emissao.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)quantosCacos) });

        ParticleSystem.ShapeModule forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.03f;
        Quicar(sistema, 0.25f);

        var molde = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var desenho = objeto.GetComponent<ParticleSystemRenderer>();
        desenho.renderMode = ParticleSystemRenderMode.Mesh;
        desenho.mesh = molde.GetComponent<MeshFilter>().sharedMesh;
        desenho.alignment = ParticleSystemRenderSpace.World;
        desenho.sharedMaterial = vidro;
        desenho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        molde.SetActive(false);
        Destroy(molde);

        objeto.SetActive(true);
        return sistema;
    }

    /// <summary>Faz as partículas baterem no piso e nas paredes.</summary>
    private static void Quicar(ParticleSystem sistema, float salto)
    {
        ParticleSystem.CollisionModule colisao = sistema.collision;
        colisao.enabled = true;
        colisao.type = ParticleSystemCollisionType.World;
        colisao.mode = ParticleSystemCollisionMode.Collision3D;
        colisao.bounce = salto;
        colisao.dampen = 0.45f;
    }
}

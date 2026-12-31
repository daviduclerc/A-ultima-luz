using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Garrafas vazias espalhadas pela casa. O jogador leva uma por vez e joga com um botão só.
/// Ela quebra no primeiro lugar em que bate, e a entidade vai ver o que foi.
/// As garrafas voltam, em outros lugares, a cada dia. O HudJogador coloca este componente no Jogador.
/// </summary>
[RequireComponent(typeof(JogadorPrimeiraPessoa))]
public class Arremesso : MonoBehaviour
{
    [Header("Arremesso")]
    [SerializeField] private float velocidade = 11f;
    [Tooltip("Quanto a garrafa sai para cima, em metros por segundo.")]
    [SerializeField] private float impulsoParaCima = 2f;
    [SerializeField] private float gravidade = 12f;
    [Tooltip("Até onde a entidade ouve a garrafa quebrar, em metros. Atravessa paredes.")]
    [SerializeField] private float raioDoBarulho = 20f;

    [Header("Avisos")]
    [SerializeField] private string avisoDePegar = "E: pegar a garrafa";
    [SerializeField] private string aviso = "Botão esquerdo: jogar a garrafa";
    [Tooltip("O aviso some depois deste tempo com a garrafa na mão.")]
    [SerializeField] private float segundosDoAviso = 6f;

    [Header("Lugares")]
    [Tooltip("Até que distância de cada ponto da ronda uma garrafa pode ficar, em metros.")]
    [SerializeField] private float distanciaDoPonto = 5f;

    private const float RaioDaGarrafa = 0.05f;

    private readonly List<GameObject> garrafas = new List<GameObject>();
    private JogadorPrimeiraPessoa jogador;
    private FimDeJogo fim;
    private Entidade entidade;
    private RotaDaEntidade rota;
    private Transform olhos;
    private CharacterController corpo;
    private bool corpoLigado;
    private InteracaoJogador interacao;
    private Vector3 lugarDoQuarto;
    private Mesh formato;
    private Material vidro;
    private AudioClip somDePegar;
    private AudioClip[] sonsDeQuebrar;
    private GameObject naMao;
    private float tempoNaMao;
    private bool podiaAntes;

    /// <summary>Verdadeiro com uma garrafa na mão. O botão de toque do celular aparece com isto.</summary>
    public bool TemObjeto { get; private set; }

    /// <summary>Verdadeiro quando dá para jogar agora: com garrafa, no controle do corpo e fora do armário e do cofre.</summary>
    public bool PodeJogar => TemObjeto && NoControle;

    /// <summary>Texto para a tela. Mirando uma garrafa, como pegar; com ela na mão, como jogar.</summary>
    public string Aviso
    {
        get
        {
            if (TemObjeto) return PodeJogar && tempoNaMao < segundosDoAviso ? aviso : "";
            return interacao.AlvoNaMira is ObjetoDeJogar ? avisoDePegar : "";
        }
    }

    private bool NoControle => Time.deltaTime > 0f && jogador.enabled && jogador.MousePreso && !jogador.Ocupado
                               && jogador.ArmarioAtual == null && !fim.JogadorPausado;

    private void Awake()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        fim = GetComponent<FimDeJogo>();
        corpo = GetComponent<CharacterController>();
        interacao = GetComponent<InteracaoJogador>();
        olhos = GetComponentInChildren<Camera>().transform;
        lugarDoQuarto = transform.position;
        formato = CriarFormato();
        vidro = Resources.Load<Material>("Arremesso/VidroDaGarrafa");
        somDePegar = Resources.Load<AudioClip>("Arremesso/GarrafaPega");
        sonsDeQuebrar = new[]
        {
            Resources.Load<AudioClip>("Arremesso/GarrafaQuebra1"),
            Resources.Load<AudioClip>("Arremesso/GarrafaQuebra2")
        };
        fim.Acordou += ComecarOutroDia;
    }

    private void OnDestroy()
    {
        if (fim != null) fim.Acordou -= ComecarOutroDia;
        Destroy(formato);
    }

    private IEnumerator Start()
    {
        entidade = FindAnyObjectByType<Entidade>();
        rota = FindAnyObjectByType<RotaDaEntidade>();
        yield return null; // a entidade monta a navegação no Start dela
        // Com a Entidade desligada na cena, para rever a casa, ninguém montou.
        if (entidade == null) NavegacaoDaCasa.Montar(0.3f, 2f);
        Espalhar();
    }

    private void Update()
    {
        // O Unity esquece o que o corpo deve ignorar quando ele é desligado, como dentro do armário.
        if (corpo.enabled && !corpoLigado) garrafas.ForEach(NaoAtrapalhar);
        corpoLigado = corpo.enabled;

        bool pode = PodeJogar;
        if (naMao != null) naMao.SetActive(pode);
        if (pode) tempoNaMao += Time.deltaTime;
        // Exigir o quadro anterior evita jogar com o clique que fecha uma tela ou prende o mouse.
        if (pode && podiaAntes && ApertouJogar()) Jogar();
        podiaAntes = pode;
    }

    /// <summary>O único lugar que lê o botão. No celular, quem chama Jogar é o botão de toque.</summary>
    private static bool ApertouJogar() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

    /// <summary>Guarda uma garrafa na mão. Devolve falso se já havia uma.</summary>
    public bool Pegar()
    {
        if (TemObjeto)
        {
            GetComponent<HudJogador>().MostrarMensagem("Você já tem uma garrafa na mão");
            return false;
        }
        TemObjeto = true;
        tempoNaMao = 0f;
        naMao = CriarGarrafa("Garrafa na mao");
        naMao.transform.SetParent(olhos, false);
        naMao.transform.localPosition = new Vector3(-0.27f, -0.33f, 0.5f);
        naMao.transform.localRotation = Quaternion.Euler(12f, 0f, -14f);
        naMao.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        TocarEm(somDePegar, olhos.position, 0.5f, 1f, 8f);
        return true;
    }

    /// <summary>Joga a garrafa para onde o jogador olha. Não faz nada se ele não puder jogar.</summary>
    public void Jogar()
    {
        if (!PodeJogar) return;
        Largar();
        StartCoroutine(Voar());
    }

    private void Largar()
    {
        TemObjeto = false;
        if (naMao != null) Destroy(naMao);
        naMao = null;
    }

    private IEnumerator Voar()
    {
        GameObject garrafa = CriarGarrafa("Garrafa no ar");
        // Entra na lista para sumir também se o dia acabar no meio do voo.
        garrafas.Add(garrafa);
        // Sai de dentro do corpo do jogador, que a esfera ignora, e assim não atravessa uma parede colada nele.
        Vector3 lugar = olhos.position;
        Vector3 passo = olhos.forward * velocidade + Vector3.up * impulsoParaCima;
        for (float t = 0f; t < 6f && garrafa != null; t += Time.deltaTime)
        {
            passo += Vector3.down * (gravidade * Time.deltaTime);
            float distancia = passo.magnitude * Time.deltaTime;
            if (distancia > 0f && Bateu(lugar, passo.normalized, distancia, out RaycastHit batida))
            {
                garrafas.Remove(garrafa);
                Destroy(garrafa);
                Quebrar(batida.point + batida.normal * 0.06f, batida.normal);
                yield break;
            }
            lugar += passo * Time.deltaTime;
            garrafa.transform.SetPositionAndRotation(lugar, Quaternion.Euler(t * 620f, olhos.eulerAngles.y, 0f));
            yield return null;
        }
        garrafas.Remove(garrafa);
        if (garrafa != null) Destroy(garrafa);
    }

    /// <summary>A primeira coisa no caminho que não seja o próprio jogador.</summary>
    private bool Bateu(Vector3 lugar, Vector3 direcao, float distancia, out RaycastHit batida)
    {
        batida = default;
        float menor = float.MaxValue;
        foreach (RaycastHit alvo in Physics.SphereCastAll(lugar, RaioDaGarrafa, direcao, distancia,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            // Distância zero: já começou encostada, e o ponto da batida não é válido.
            if (alvo.collider.transform.IsChildOf(transform) || alvo.distance >= menor) continue;
            menor = alvo.distance;
            batida = alvo;
            if (alvo.distance <= 0f) { batida.point = lugar; batida.normal = -direcao; }
        }
        return menor < float.MaxValue;
    }

    private void Quebrar(Vector3 lugar, Vector3 normal)
    {
        TocarEm(sonsDeQuebrar[Random.Range(0, sonsDeQuebrar.Length)], lugar, 1f, 4f, 45f);
        SoltarCacos(lugar, normal);
        bool foi = entidade != null && entidade.OuvirBarulho(lugar, raioDoBarulho);
        Debug.Log("Garrafa quebrou em " + lugar + (foi ? ": a entidade foi ver." : ": a entidade não foi."));
    }

    private static void TocarEm(AudioClip som, Vector3 lugar, float volume, float perto, float longe)
    {
        if (som == null) return;
        var objeto = new GameObject("Som da garrafa");
        objeto.transform.position = lugar;
        var fonte = objeto.AddComponent<AudioSource>();
        fonte.clip = som;
        fonte.volume = volume;
        fonte.spatialBlend = 1f;
        fonte.rolloffMode = AudioRolloffMode.Linear;
        fonte.minDistance = perto;
        fonte.maxDistance = longe;
        fonte.dopplerLevel = 0f;
        fonte.pitch = Random.Range(0.94f, 1.06f);
        fonte.Play();
        Destroy(objeto, som.length * 1.2f + 0.2f);
    }

    private void SoltarCacos(Vector3 lugar, Vector3 normal)
    {
        var objeto = new GameObject("Cacos da garrafa");
        objeto.SetActive(false); // o sistema só pode ser configurado parado
        objeto.transform.SetPositionAndRotation(lugar, Quaternion.LookRotation(normal));
        var sistema = objeto.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule geral = sistema.main;
        geral.loop = false;
        geral.duration = 1f;
        geral.startLifetime = 15f;
        geral.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 3.5f);
        geral.startSize3D = true;
        geral.startSizeX = new ParticleSystem.MinMaxCurve(0.012f, 0.045f);
        geral.startSizeY = new ParticleSystem.MinMaxCurve(0.01f, 0.035f);
        geral.startSizeZ = 0.004f;
        geral.startRotation3D = true;
        geral.startRotationX = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.startRotationY = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        geral.gravityModifier = 1f;
        geral.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emissao = sistema.emission;
        emissao.rateOverTime = 0f;
        emissao.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)35) });

        ParticleSystem.ShapeModule forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Hemisphere;
        forma.radius = 0.04f;

        ParticleSystem.CollisionModule colisao = sistema.collision;
        colisao.enabled = true;
        colisao.type = ParticleSystemCollisionType.World;
        colisao.mode = ParticleSystemCollisionMode.Collision3D;
        colisao.bounce = 0.25f;
        colisao.dampen = 0.45f;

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
        sistema.Play();
        Destroy(objeto, 16f);
    }

    private void ComecarOutroDia()
    {
        Largar();
        Espalhar();
    }

    /// <summary>Uma garrafa no quarto, para conhecer, e uma perto de cada ponto da ronda, sempre encostada em algo.</summary>
    private void Espalhar()
    {
        foreach (GameObject garrafa in garrafas)
        {
            if (garrafa != null) Destroy(garrafa);
        }
        garrafas.Clear();

        ColocarPertoDe(lugarDoQuarto);
        for (int i = 0; rota != null && i < rota.Quantidade; i++) ColocarPertoDe(rota.Ponto(i));
        Debug.Log("Garrafas espalhadas pela casa: " + garrafas.Count);
    }

    private void ColocarPertoDe(Vector3 ponto)
    {
        if (!NavMesh.SamplePosition(ponto, out NavMeshHit inicio, 1.5f, NavMesh.AllAreas)) return;
        for (int tentativa = 0; tentativa < 24; tentativa++)
        {
            Vector3 direcao = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            // A borda do caminho fica ao lado de uma parede ou de um móvel, e dá para chegar andando até ela.
            if (!NavMesh.Raycast(inicio.position, inicio.position + direcao * distanciaDoPonto, out NavMeshHit borda, NavMesh.AllAreas)) continue;
            if (borda.distance < 0.6f || PertoDeUmaPorta(borda.position)) continue;
            Vector3 lugar = borda.position + direcao * 0.08f;
            if (!Physics.Raycast(lugar + Vector3.up * 0.5f, Vector3.down, out RaycastHit chao, 1f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (Mathf.Abs(chao.point.y - ponto.y) > 0.15f) continue; // caiu em cima de um móvel
            if (Physics.CheckSphere(chao.point + Vector3.up * 0.16f, 0.09f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            Colocar(chao.point);
            return;
        }
    }

    private static bool PertoDeUmaPorta(Vector3 lugar)
    {
        foreach (Porta porta in Porta.Todas)
        {
            if (Vector3.ProjectOnPlane(porta.transform.position - lugar, Vector3.up).magnitude < 1.4f) return true;
        }
        return false;
    }

    private void Colocar(Vector3 chao)
    {
        GameObject garrafa = CriarGarrafa("Garrafa");
        garrafa.transform.SetPositionAndRotation(chao, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        garrafa.AddComponent<ObjetoDeJogar>();
        // Maior que a garrafa, para não exigir pontaria.
        var colisor = garrafa.AddComponent<BoxCollider>();
        colisor.center = new Vector3(0f, 0.16f, 0f);
        colisor.size = new Vector3(0.26f, 0.32f, 0.26f);
        NaoAtrapalhar(garrafa);
        garrafas.Add(garrafa);
    }

    /// <summary>Quem anda passa pela garrafa sem tropeçar.</summary>
    private void NaoAtrapalhar(GameObject garrafa)
    {
        if (garrafa != null && corpo.enabled && garrafa.TryGetComponent(out BoxCollider colisor)) Physics.IgnoreCollision(colisor, corpo);
    }

    private GameObject CriarGarrafa(string nome)
    {
        var garrafa = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
        garrafa.GetComponent<MeshFilter>().sharedMesh = formato;
        garrafa.GetComponent<MeshRenderer>().sharedMaterial = vidro;
        return garrafa;
    }

    /// <summary>Gira o perfil de uma garrafa de vinho em volta do eixo. A base fica na origem.</summary>
    private static Mesh CriarFormato()
    {
        // Raio e altura de cada anel, em metros, de baixo para cima.
        Vector2[] perfil =
        {
            new Vector2(0f, 0.004f), new Vector2(0.034f, 0f), new Vector2(0.038f, 0.006f), new Vector2(0.038f, 0.17f),
            new Vector2(0.034f, 0.195f), new Vector2(0.021f, 0.218f), new Vector2(0.0145f, 0.235f), new Vector2(0.0135f, 0.285f),
            new Vector2(0.0165f, 0.288f), new Vector2(0.0165f, 0.3f), new Vector2(0.01f, 0.301f), new Vector2(0f, 0.29f)
        };
        const int lados = 18;
        var pontos = new List<Vector3>();
        var faces = new List<int>();
        foreach (Vector2 anel in perfil)
        {
            for (int i = 0; i <= lados; i++)
            {
                float angulo = i * 2f * Mathf.PI / lados;
                pontos.Add(new Vector3(Mathf.Cos(angulo) * anel.x, anel.y, Mathf.Sin(angulo) * anel.x));
            }
        }
        for (int a = 0; a < perfil.Length - 1; a++)
        {
            for (int i = 0; i < lados; i++)
            {
                int baixo = a * (lados + 1) + i;
                int cima = baixo + lados + 1;
                faces.AddRange(new[] { baixo, cima, baixo + 1, baixo + 1, cima, cima + 1 });
            }
        }
        var malha = new Mesh { name = "Garrafa" };
        malha.SetVertices(pontos);
        malha.SetTriangles(faces, 0);
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        return malha;
    }
}

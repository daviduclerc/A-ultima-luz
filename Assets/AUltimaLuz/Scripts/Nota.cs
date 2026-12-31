using System.Collections.Generic;
using UnityEngine;

/// <summary>Papel que o jogador lê com a tecla E. O texto é editado aqui, no Inspector de cada nota da cena.</summary>
public class Nota : MonoBehaviour, IInteragivel
{
    [Tooltip("Cabem mais ou menos 14 linhas na folha.")]
    [SerializeField, TextArea(6, 16)] private string texto = "Escreva a nota aqui.";

    /// <summary>O que está escrito na folha. O SorteioDaPartida troca a pista a cada sorteio, e a folha volta a brilhar.</summary>
    public string Texto
    {
        get => texto;
        set
        {
            if (texto != value) Acender();
            texto = value;
        }
    }

    [Header("Brilho no escuro")]
    [Tooltip("Luz própria do papel, para achar a folha no escuro. Preto desliga.")]
    [SerializeField] private Color corDoBrilho = new Color(0.5f, 0.39f, 0.2f);
    [Tooltip("Clarão fraco em volta da folha. Zero desliga.")]
    [SerializeField] private float forcaDoClarao = 0.06f;
    [Tooltip("Tempo de cada pulsação do brilho.")]
    [SerializeField] private float segundosDaPulsacao = 3.5f;
    [Tooltip("Pontinhos de luz que sobem da folha, por segundo. Zero desliga.")]
    [SerializeField] private float particulasPorSegundo = 5f;
    [Tooltip("Quanto o brilho demora para sumir depois da leitura.")]
    [SerializeField] private float segundosParaApagar = 1.5f;

    private Material papel; // uma cópia só desta folha
    private Light clarao;
    private Material poeira;
    private ParticleSystem particulas;
    private bool apagada; // já foi lida com o texto de agora
    private float aceso = 1f;
    private static readonly int IdDoBrilho = Shader.PropertyToID("_EmissionColor");

    private static readonly HashSet<Nota> lidas = new HashSet<Nota>();

    /// <summary>Quantas folhas diferentes já foram lidas nesta partida. Reler a mesma não conta.</summary>
    public static int Lidas => lidas.Count;

    /// <summary>Verdadeiro se já foi lida alguma folha cujo objeto na cena não começa com este nome.</summary>
    public static bool LeuOutraAlemDe(string comecoDoNome)
    {
        foreach (Nota nota in lidas)
        {
            if (!nota.name.StartsWith(comecoDoNome, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Zerar() => lidas.Clear();

    private void Awake()
    {
        var modelo = Resources.Load<Material>("Papeis/PapelQueBrilha");
        if (modelo == null) return;
        papel = new Material(modelo);
        foreach (MeshRenderer parte in GetComponentsInChildren<MeshRenderer>(true)) parte.sharedMaterial = papel;

        var objeto = new GameObject("Clarao da folha");
        objeto.transform.SetParent(transform, false);
        objeto.transform.localPosition = Vector3.up * 0.35f;
        clarao = objeto.AddComponent<Light>();
        clarao.type = LightType.Point;
        clarao.color = new Color(1f, 0.8f, 0.45f);
        clarao.range = 1.3f;
        clarao.shadows = LightShadows.None;

        poeira = new Material(modelo);
        poeira.SetColor(IdDoBrilho, new Color(1.7f, 1.2f, 0.55f));
        particulas = CriarParticulas();
    }

    private void Update()
    {
        if (papel == null) return;
        float onda = 0.5f + 0.5f * Mathf.Sin(Time.time * 2f * Mathf.PI / Mathf.Max(0.1f, segundosDaPulsacao));
        aceso = Mathf.MoveTowards(aceso, apagada ? 0f : 1f, Time.deltaTime / Mathf.Max(0.01f, segundosParaApagar));
        float forca = Mathf.Lerp(0.5f, 1f, onda) * aceso;
        papel.SetColor(IdDoBrilho, corDoBrilho * forca);
        clarao.intensity = forcaDoClarao * forca;
        clarao.enabled = forca > 0f;
    }

    private void Apagar()
    {
        apagada = true;
        if (particulas != null) particulas.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    private void Acender()
    {
        apagada = false;
        if (particulas != null && !particulas.isEmitting) particulas.Play();
    }

    /// <summary>Poucos pontinhos, que sobem devagar e encolhem até sumir.</summary>
    private ParticleSystem CriarParticulas()
    {
        var objeto = new GameObject("Particulas da folha");
        objeto.SetActive(false); // o sistema só pode ser configurado parado
        objeto.transform.SetParent(transform, false);
        objeto.transform.localPosition = Vector3.up * 0.02f;
        var sistema = objeto.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule geral = sistema.main;
        geral.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        geral.startSpeed = 0f;
        geral.startSize = new ParticleSystem.MinMaxCurve(0.004f, 0.01f);
        geral.maxParticles = 24;
        geral.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emissao = sistema.emission;
        emissao.rateOverTime = particulasPorSegundo;

        ParticleSystem.ShapeModule forma = sistema.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(0.26f, 0.01f, 0.34f);

        ParticleSystem.VelocityOverLifetimeModule subida = sistema.velocityOverLifetime;
        subida.enabled = true;
        subida.space = ParticleSystemSimulationSpace.World;
        subida.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
        subida.y = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        subida.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);

        ParticleSystem.SizeOverLifetimeModule tamanho = sistema.sizeOverLifetime;
        tamanho.enabled = true;
        tamanho.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(1f, 0f)));

        var desenho = objeto.GetComponent<ParticleSystemRenderer>();
        desenho.sharedMaterial = poeira;
        desenho.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        desenho.receiveShadows = false;

        objeto.SetActive(true);
        return sistema;
    }

    private void OnDestroy()
    {
        lidas.Remove(this); // a cena recarrega em uma partida nova
        if (papel != null) Destroy(papel);
        if (poeira != null) Destroy(poeira);
    }

    public void Interagir(GameObject jogador)
    {
        lidas.Add(this);
        Apagar();
        FindAnyObjectByType<Telas>().MostrarNota(texto);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Porta que gira na dobradiça. Pode pedir uma chave ou só abrir por um dos lados.</summary>
public class Porta : MonoBehaviour, IInteragivel
{
    [SerializeField] private Transform dobradica;
    [SerializeField] private bool trancada = true;
    [Tooltip("Precisa ser igual ao campo Nome Da Chave da chave.")]
    [SerializeField] private string nomeDaChave = "Porta";
    [Tooltip("Ligado: só abre pelo lado de dentro (o lado da seta azul da peça). Serve para criar um atalho.")]
    [SerializeField] private bool trancaPorDentro;
    [SerializeField] private float anguloAberta = -100f;
    [SerializeField] private float grausPorSegundo = 120f;

    [Header("Som")]
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
    [Tooltip("Até onde dá para ouvir a porta, em metros.")]
    [SerializeField] private float alcanceDoSom = 18f;
    [Tooltip("Depois de girar a chave, a porta espera este tempo para abrir.")]
    [SerializeField] private float segundosDaChave = 1.3f;

    private bool aberta;
    private float angulo;
    private bool batendo;
    private float esperaParaAbrir;
    private AudioSource fonte;
    private NavMeshObstacle barreira;

    /// <summary>Verdadeiro enquanto precisa de chave ou só abre pelo outro lado. A entidade não passa.</summary>
    public bool Trancada => trancada || trancaPorDentro;

    public bool Aberta => aberta;

    /// <summary>No começo, a porta do quarto fica presa para o jogador até a visita acabar. A entidade abre.</summary>
    public bool Presa { get; set; }

    /// <summary>Avisa que o jogador tentou abrir a porta presa.</summary>
    public event System.Action TentouAbrirPresa;

    /// <summary>Verdadeiro quando já abriu o bastante para alguém atravessar.</summary>
    public bool DaParaPassar => aberta && Mathf.Abs(angulo) > Mathf.Abs(anguloAberta) * 0.6f;

    /// <summary>Todas as portas ligadas na cena.</summary>
    public static readonly List<Porta> Todas = new List<Porta>();

    /// <summary>Verdadeiro se quem vai de um ponto ao outro precisa cruzar esta porta, a até tantos metros dela.</summary>
    public bool FicaEntre(Vector3 origem, Vector3 destino, float distancia)
    {
        Vector3 a = transform.InverseTransformPoint(origem);
        Vector3 b = transform.InverseTransformPoint(destino);
        a.y = b.y = 0f;
        if (a.magnitude > distancia || a.z * b.z >= 0f) return false;
        float cruzamento = Mathf.Lerp(a.x, b.x, a.z / (a.z - b.z));
        return Mathf.Abs(cruzamento) < 0.7f;
    }

    /// <summary>A entidade empurra a porta. Não faz nada se estiver trancada.</summary>
    public void AbrirPelaEntidade()
    {
        if (!Trancada) Mover(true);
    }

    /// <summary>Fecha com violência. Se já estava fechada, dá um tranco no batente.</summary>
    public void Bater()
    {
        if (!aberta) angulo = anguloAberta * 0.12f;
        aberta = false;
        batendo = true;
    }

    /// <summary>A entidade fecha a porta ao ir embora.</summary>
    public void FecharPelaEntidade() => Mover(false);

    private void OnEnable() => Todas.Add(this);
    private void OnDisable() => Todas.Remove(this);

    private void Awake()
    {
        fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 1f;
        fonte.rolloffMode = AudioRolloffMode.Linear;
        fonte.minDistance = 1.5f;
        fonte.maxDistance = alcanceDoSom;
        fonte.dopplerLevel = 0f;
        if (!Trancada) return;
        // Fecha o caminho da entidade até o jogador destrancar.
        barreira = gameObject.AddComponent<NavMeshObstacle>();
        barreira.center = new Vector3(0f, 1f, 0f);
        barreira.size = new Vector3(1.4f, 2f, 0.3f);
        barreira.carving = true;
    }

    public void Interagir(GameObject jogador)
    {
        if (Presa)
        {
            Tocar("PortaTrancada", 2);
            TentouAbrirPresa?.Invoke();
            return;
        }
        var hud = jogador.GetComponent<HudJogador>();
        if (trancaPorDentro)
        {
            bool estaDentro = transform.InverseTransformPoint(jogador.transform.position).z > 0f;
            if (!estaDentro)
            {
                Tocar("PortaTrancada", 2);
                hud.MostrarMensagem("Está trancada pelo outro lado.");
                return;
            }
            trancaPorDentro = false;
            esperaParaAbrir = 0.35f;
            Tocar("PortaTranca", 1);
            hud.MostrarMensagem("Você abriu a tranca");
        }
        if (trancada)
        {
            if (!jogador.GetComponent<Inventario>().TemChave(nomeDaChave))
            {
                Tocar("PortaTrancada", 2);
                hud.MostrarMensagem("Está trancada. Deve haver uma chave na casa.");
                return;
            }
            trancada = false;
            esperaParaAbrir = segundosDaChave;
            Tocar("PortaDestranca", 1);
            hud.MostrarMensagem("Você destrancou a porta");
        }
        if (barreira != null) barreira.enabled = false;
        Mover(!aberta);
    }

    private void Mover(bool abrir)
    {
        if (aberta == abrir) return;
        aberta = abrir;
        // Recém-destrancada, o som de abrir vem junto com o movimento.
        if (esperaParaAbrir <= 0f) Tocar(abrir ? "PortaAbre" : "PortaFecha", 2);
    }

    /// <summary>Toca uma das gravações com esse nome, em Resources/Portas, com o tom um pouco diferente a cada vez.</summary>
    private void Tocar(string nome, int variacoes)
    {
        var som = Resources.Load<AudioClip>("Portas/" + nome + (variacoes > 1 ? Random.Range(1, variacoes + 1).ToString() : ""));
        if (som == null) return;
        fonte.Stop();
        fonte.pitch = Random.Range(0.94f, 1.06f);
        fonte.PlayOneShot(som, volume);
    }

    private void Update()
    {
        if (esperaParaAbrir > 0f)
        {
            esperaParaAbrir -= Time.deltaTime;
            if (esperaParaAbrir > 0f) return;
            if (aberta) Tocar("PortaAbre", 2);
        }
        angulo = Mathf.MoveTowards(angulo, aberta ? anguloAberta : 0f, (batendo ? 900f : grausPorSegundo) * Time.deltaTime);
        if (aberta || angulo == 0f) batendo = false;
        dobradica.localRotation = Quaternion.Euler(0f, angulo, 0f);
    }
}

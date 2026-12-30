using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Sustos ensaiados. Cada um acontece uma vez por partida e nenhum deles pega o jogador.
/// 1) Depois da primeira folha lida, a porta mais próxima bate sozinha.
/// 2) Assim que o jogador sai do quarto, a lâmpada do corredor estoura, a lanterna falha e a câmera vira para a entidade.
/// 3) Ao abrir o cofre (outro script chama AbrirCofre), as velas se apagam, ela grita ao longe e começa a caçada.
/// Também solta a entidade para a ronda: quando ele lê qualquer folha que não seja a do quarto, e de preferência depois do susto do corredor.
/// Os sons ficam em Resources/Sustos.
/// </summary>
[RequireComponent(typeof(JogadorPrimeiraPessoa))]
public class Sustos : MonoBehaviour
{
    [Header("1. A porta")]
    [SerializeField] private float segundosDepoisDaFolha = 0.8f;
    [SerializeField] private float distanciaMaximaDaPorta = 9f;

    [Header("2. O corredor")]
    [Tooltip("Começo e fim do corredor: X mínimo, Z mínimo, X máximo, Z máximo.")]
    [SerializeField] private Vector4 corredor = new Vector4(1f, 8.2f, 27f, 11.8f);
    [Tooltip("Nome, na cena, da luminária que fica acesa e estoura.")]
    [SerializeField] private string luminaria = "Luminaria do corredor 1";
    [Tooltip("O susto começa quando o Z do jogador passa deste valor. A porta do quarto fica em Z = 8.")]
    [SerializeField] private float saidaDoQuarto = 8.6f;
    [Tooltip("Segundos entre a lâmpada começar a piscar e estourar.")]
    [SerializeField] private float segundosPiscando = 0.6f;
    [Tooltip("Rapidez com que a câmera vira para a entidade.")]
    [SerializeField] private float rapidezDaMira = 8f;
    [Tooltip("A que distância do jogador a entidade aparece, em metros. Tenta a máxima primeiro.")]
    [SerializeField] private float distanciaMinima = 3.5f;
    [SerializeField] private float distanciaMaxima = 4.5f;
    [SerializeField] private float segundosNoEscuro = 1.9f;
    [Tooltip("Zoom leve quando a entidade aparece: 1 não muda nada, 0,75 aproxima um quarto.")]
    [SerializeField, Range(0.5f, 1f)] private float zoom = 0.78f;

    [Header("Começo da ronda")]
    [Tooltip("Começo do nome, na cena, da folha do quarto: é a única que não solta a entidade.")]
    [SerializeField] private string folhaDoQuarto = "Folha 1 ";
    [Tooltip("Se o susto do corredor ainda não aconteceu, a ronda espera por ele no máximo este tempo.")]
    [SerializeField] private float esperaMaximaPeloSusto = 150f;

    [Header("Volumes")]
    [SerializeField, Range(0f, 1f)] private float volumeDaPorta = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeDoGolpe = 0.6f;
    [SerializeField, Range(0f, 1f)] private float volumeDoEstouro = 1f;
    [SerializeField, Range(0f, 1f)] private float volumeDoGrito = 0.8f;

    private JogadorPrimeiraPessoa jogador;
    private Transform olhos;
    private Camera visao;
    private float aberturaNormal;
    private float zoomAlvo = 1f;
    private float zoomAtual = 1f;
    private Lanterna lanterna;
    private Telas telas;
    private Musica musica;
    private Entidade entidade;
    private AudioSource fonteDaPorta;
    private AudioSource fonteGeral;
    private AudioClip batida;
    private AudioClip golpe;
    private AudioClip estouro;
    private AudioClip chiado;
    private LampadaQueEstoura lampada;
    private AudioClip gritoAoLonge;
    private bool estavaLendo;
    private bool portaBateu;
    private bool corredorFeito;
    private bool cofreFeito;
    private bool ocupado;
    private float esperaDaRonda;

    /// <summary>Verdadeiro durante um susto. Os avisos do tutorial somem para não atrapalhar.</summary>
    public bool Ocupado => ocupado;

    private void Start()
    {
        jogador = GetComponent<JogadorPrimeiraPessoa>();
        visao = GetComponentInChildren<Camera>();
        aberturaNormal = visao.fieldOfView;
        olhos = visao.transform;
        lanterna = GetComponentInChildren<Lanterna>();
        telas = FindAnyObjectByType<Telas>();
        musica = FindAnyObjectByType<Musica>();
        entidade = FindAnyObjectByType<Entidade>();
        batida = Resources.Load<AudioClip>("Sustos/PortaBate");
        golpe = Resources.Load<AudioClip>("Sustos/Golpe");
        estouro = Resources.Load<AudioClip>("Sustos/LampadaEstoura");
        chiado = Resources.Load<AudioClip>("Sustos/ChiadoEletrico");
        gritoAoLonge = Resources.Load<AudioClip>("Sustos/GritoAoLonge");

        fonteGeral = gameObject.AddComponent<AudioSource>();
        fonteGeral.playOnAwake = false;
        fonteGeral.spatialBlend = 0f;
        var ponto = new GameObject("Som da porta");
        fonteDaPorta = ponto.AddComponent<AudioSource>();
        fonteDaPorta.playOnAwake = false;
        fonteDaPorta.spatialBlend = 1f;
        fonteDaPorta.rolloffMode = AudioRolloffMode.Linear;
        fonteDaPorta.minDistance = 3f;
        fonteDaPorta.maxDistance = 25f;
        fonteDaPorta.dopplerLevel = 0f;
        AcenderLampada();
    }

    private void Update()
    {
        bool lendo = telas != null && telas.LendoNota;
        if (estavaLendo && !lendo && !portaBateu)
        {
            portaBateu = true;
            StartCoroutine(BaterPorta());
        }
        estavaLendo = lendo;

        if (ocupado || entidade == null || Time.deltaTime <= 0f || !jogador.enabled) return;
        if (entidade.Aguardando && Nota.LeuOutraAlemDe(folhaDoQuarto)) SoltarParaARonda();
        if (corredorFeito) return;
        if (lampada == null || jogador.ArmarioAtual != null || entidade.EstaPerseguindo) return;
        if (NoCorredor(transform.position) && transform.position.z > saidaDoQuarto) StartCoroutine(AparecerNoCorredor());
    }

    private void LateUpdate()
    {
        if (zoomAtual == zoomAlvo) return;
        // Aproxima de uma vez, com o susto, e volta devagar.
        float porSegundo = zoomAlvo < zoomAtual ? 1.6f : 0.5f;
        zoomAtual = Mathf.MoveTowards(zoomAtual, zoomAlvo, porSegundo * Time.deltaTime);
        visao.fieldOfView = aberturaNormal * zoomAtual;
    }

    /// <summary>Vira a câmera para a entidade, como se Yuri olhasse por instinto.</summary>
    private void VirarPara(Vector3 lugar)
    {
        float quanto = 1f - Mathf.Exp(-rapidezDaMira * Time.deltaTime);
        float giro = Vector3.SignedAngle(transform.forward, Vector3.ProjectOnPlane(lugar - transform.position, Vector3.up), Vector3.up);
        transform.Rotate(0f, giro * quanto, 0f);
        jogador.EndireitarCabeca(quanto);
    }

    private void SoltarParaARonda()
    {
        esperaDaRonda += Time.deltaTime;
        if (corredorFeito || lampada == null || esperaDaRonda >= esperaMaximaPeloSusto) entidade.ComecarRonda();
    }

    private void AcenderLampada()
    {
        GameObject objeto = GameObject.Find(luminaria);
        var brilho = Resources.Load<Material>("Sustos/BrilhoDaLampada");
        if (objeto == null || brilho == null)
        {
            Debug.LogWarning("Susto do corredor desligado. Luminária: " + (objeto != null) + ", material: " + (brilho != null));
            return;
        }
        lampada = objeto.AddComponent<LampadaQueEstoura>();
        lampada.Montar(brilho);
        Debug.Log("Susto do corredor: lâmpada acesa em " + objeto.transform.position);
    }

    private IEnumerator BaterPorta()
    {
        yield return new WaitForSeconds(segundosDepoisDaFolha);
        Porta porta = null;
        // No vão da porta ela atravessaria o jogador: espera ele sair de perto.
        while (porta == null || (porta.Aberta && DistanciaNoChao(porta.transform.position) < 1.5f))
        {
            porta = PortaMaisProxima();
            yield return null; // longe de todas, espera chegar perto de alguma
        }
        while (ocupado) yield return null;
        Debug.Log("Susto da porta: " + porta.name);
        ocupado = true;
        if (musica != null) musica.Calada = true;
        // Aberta, ela se fecha com violência. Já fechada, alguém a esmurra do outro lado.
        int batidas = porta.Aberta ? 1 : 3;
        for (int i = 0; i < batidas; i++)
        {
            Esmurrar(porta, 1f);
            // O mesmo som sem distância, por cima do que vem da porta, para assustar mesmo de longe.
            if (batida != null) fonteGeral.PlayOneShot(batida, volumeDaPorta * 0.8f);
            if (i == 0) Golpear(1f);
            yield return new WaitForSeconds(0.4f);
        }
        ocupado = false; // o susto do corredor pode vir logo em seguida
        yield return new WaitForSeconds(3f);
        if (musica != null && !ocupado) musica.Calada = false;
    }

    /// <summary>A porta dá um tranco, ou se fecha de uma vez, com o som da batida.</summary>
    public void Esmurrar(Porta porta, float forca)
    {
        porta.Bater();
        fonteDaPorta.transform.position = porta.transform.position + Vector3.up;
        if (batida != null) fonteDaPorta.PlayOneShot(batida, volumeDaPorta * forca);
    }

    private Porta PortaMaisProxima()
    {
        Porta escolhida = null;
        float menor = distanciaMaximaDaPorta;
        foreach (Porta porta in Porta.Todas)
        {
            float distancia = DistanciaNoChao(porta.transform.position);
            if (porta.Trancada || distancia > menor) continue;
            menor = distancia;
            escolhida = porta;
        }
        return escolhida;
    }

    private IEnumerator AparecerNoCorredor()
    {
        Debug.Log("Susto do corredor: a lâmpada vai estourar.");
        ocupado = true;
        corredorFeito = true;
        if (musica != null) musica.Calada = true; // o silêncio avisa que algo vai acontecer
        lampada.Piscando = true;
        lanterna.Piscando = true;
        if (chiado != null) fonteGeral.PlayOneShot(chiado, 0.4f);
        yield return new WaitForSeconds(segundosPiscando);

        lampada.Estourar();
        lanterna.Falhou = true;
        if (estouro != null) fonteGeral.PlayOneShot(estouro, volumeDoEstouro);
        fonteDaPorta.transform.position = lampada.Bulbo;
        if (estouro != null) fonteDaPorta.PlayOneShot(estouro, volumeDoEstouro); // o mesmo som vindo da lâmpada, para somar força
        if (golpe != null) fonteGeral.PlayOneShot(golpe, 1f);
        yield return new WaitForSeconds(0.2f); // o clarão passa antes de ela surgir
        // Prefere o lado para onde o jogador olha. Se não couber em nenhum, tenta mais um pouco.
        Vector3 lugar = Vector3.zero;
        bool apareceu = false;
        for (float t = 0f; t < 1f && !apareceu; t += Time.deltaTime)
        {
            apareceu = entidade.PodeAparecer && (AcharLugar(out lugar) || AcharLugar(out lugar, 180f));
            if (!apareceu) yield return null;
        }
        Debug.Log("Susto do corredor: a entidade " + (apareceu ? "apareceu em " + lugar : "não teve lugar para aparecer."));
        if (apareceu)
        {
            entidade.Aparecer(lugar, transform.position);
            zoomAlvo = zoom;
            // Por um instante o jogador fica parado, e a câmera mira nela.
            bool prender = jogador.ArmarioAtual == null;
            if (prender) jogador.Ocupado = true;
            for (float t = 0f; t < segundosNoEscuro; t += Time.deltaTime)
            {
                if (prender) VirarPara(lugar);
                // A lanterna volta aos trancos e mostra quem está ali.
                if (t > 0.35f) lanterna.Falhou = false;
                yield return null;
            }
            lanterna.Falhou = true; // apaga de novo para ela sumir no escuro
            yield return new WaitForSeconds(0.15f);
            entidade.Desaparecer();
            zoomAlvo = 1f;
            if (prender) jogador.Ocupado = false;
            yield return new WaitForSeconds(0.2f);
        }
        lanterna.Falhou = false;
        yield return new WaitForSeconds(0.5f);
        lanterna.Piscando = false;
        yield return new WaitForSeconds(3f);
        if (musica != null) musica.Calada = false;
        ocupado = false;
    }

    /// <summary>Procura um ponto do corredor sem nada na frente, até este ângulo de onde o jogador olha.</summary>
    private bool AcharLugar(out Vector3 lugar, float anguloMaximo = 40f)
    {
        float frente = Mathf.Sign(olhos.forward.x);
        return AcharLugarPara(frente, anguloMaximo, out lugar) || AcharLugarPara(-frente, anguloMaximo, out lugar);
    }

    private bool AcharLugarPara(float sentido, float anguloMaximo, out Vector3 lugar)
    {
        float meio = (corredor.y + corredor.w) * 0.5f;
        for (float d = distanciaMaxima; d >= distanciaMinima; d -= 0.25f)
        {
            lugar = new Vector3(transform.position.x + sentido * d, 0f, meio);
            if (!NoCorredor(lugar)) continue;
            Vector3 rosto = lugar + Vector3.up * 1.8f;
            Vector3 olhar = Vector3.ProjectOnPlane(olhos.forward, Vector3.up);
            if (Vector3.Angle(olhar, lugar - transform.position) > anguloMaximo) continue;
            if (!NavMesh.SamplePosition(lugar, out NavMeshHit chao, 0.4f, NavMesh.AllAreas)) continue;
            // A linha começa à frente, para não bater no próprio corpo do jogador.
            Vector3 inicio = olhos.position + (rosto - olhos.position).normalized * 0.6f;
            if (Physics.Linecast(inicio, rosto, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            lugar = chao.position;
            return true;
        }
        lugar = Vector3.zero;
        return false;
    }

    private bool NoCorredor(Vector3 ponto)
    {
        return ponto.x > corredor.x && ponto.x < corredor.z && ponto.z > corredor.y && ponto.z < corredor.w;
    }

    /// <summary>O susto do cofre. Quem abre o cofre chama esta função uma vez.</summary>
    public void AbrirCofre()
    {
        if (cofreFeito) return;
        cofreFeito = true;
        StartCoroutine(ApagarACasa());
    }

    private IEnumerator ApagarACasa()
    {
        while (ocupado) yield return null;
        ocupado = true;
        corredorFeito = true; // com ela à caça, o outro susto não faz mais sentido
        if (musica != null) musica.Calada = true;
        lanterna.Piscando = true;
        yield return new WaitForSeconds(1.2f);
        if (lampada != null) lampada.Estourar();
        foreach (LuzTremula vela in LuzTremula.Todas.ToArray()) vela.Apagar();
        Golpear(0.8f);
        yield return new WaitForSeconds(1.2f);
        if (gritoAoLonge != null) fonteGeral.PlayOneShot(gritoAoLonge, volumeDoGrito);
        yield return new WaitForSeconds(1.5f);
        lanterna.Piscando = false;
        if (entidade != null) entidade.Cacar();
        if (musica != null) musica.Calada = false;
        ocupado = false;
    }

    private void Golpear(float forca)
    {
        if (golpe != null) fonteGeral.PlayOneShot(golpe, volumeDoGolpe * forca);
    }

    private float DistanciaNoChao(Vector3 ponto) => Vector3.ProjectOnPlane(transform.position - ponto, Vector3.up).magnitude;
}

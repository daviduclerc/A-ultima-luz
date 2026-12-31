using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// IA da entidade: patrulha a rota, desconfia do que vê e ouve, persegue o jogador e o procura quando o perde.
/// A lanterna acesa faz o jogador ser visto de bem mais longe.
/// Dentro de um armário ele some, a menos que ela o tenha visto entrar ou o ouça respirar de perto.
/// </summary>
[RequireComponent(typeof(EntidadeAnimacao))]
public class Entidade : MonoBehaviour
{
    private enum Estado { Patrulhando, Investigando, Perseguindo, Procurando }

    [Header("Movimento (metros por segundo)")]
    [Tooltip("O jogador anda a 3 e corre a 5,5.")]
    [SerializeField] private float velocidadePatrulha = 1.9f;
    [SerializeField] private float velocidadeInvestigando = 2.6f;
    [SerializeField] private float velocidadePerseguindo = 4.2f;
    [SerializeField] private float raioDoCorpo = 0.3f;
    [SerializeField] private float segundosParadaEmCadaPonto = 2f;
    [Tooltip("Ligado: sorteia o próximo ponto da rota. Desligado: segue sempre a mesma ordem.")]
    [SerializeField] private bool variarRota = true;
    [Tooltip("Depois de passar por um ponto, ela só volta a escolhê-lo após este tempo.")]
    [SerializeField] private float segundosSemRepetir = 45f;
    [Tooltip("Quando desiste de procurar, ela sai de perto: evita os pontos a menos desta distância de lá, em metros.")]
    [SerializeField] private float distanciaAoDesistir = 9f;
    [Tooltip("Por quanto tempo ela evita o lugar onde desistiu de procurar.")]
    [SerializeField] private float segundosLongeDeLa = 40f;

    [Header("Visão")]
    [SerializeField] private float alcanceComLanternaAcesa = 16f;
    [SerializeField] private float alcanceNoEscuro = 5f;
    [SerializeField, Range(30f, 180f)] private float anguloDeVisao = 110f;
    [Tooltip("Tempo para reconhecer o jogador no limite da visão. De perto é bem mais rápido.")]
    [SerializeField] private float segundosParaReconhecer = 1.5f;

    [Header("Audição")]
    [Tooltip("Parte do ruído do jogador que atravessa as paredes.")]
    [SerializeField, Range(0f, 1f)] private float ruidoAtravesDaParede = 0.6f;
    [Tooltip("Quanto tempo ela procura no lugar de um barulho, como o de uma garrafa quebrando.")]
    [SerializeField] private float segundosProcurandoBarulho = 12f;

    [Header("Perseguição")]
    [SerializeField] private float segundosAtePerder = 3f;
    [SerializeField] private float segundosProcurando = 8f;
    [SerializeField] private float distanciaParaPegar = 1.1f;
    [SerializeField] private float segundosParaAbrirPorta = 0.8f;
    [Tooltip("Ela só sabe em qual armário o jogador entrou se estiver perseguindo e vendo, até esta distância, em metros.")]
    [SerializeField] private float distanciaParaNotarArmario = 5f;
    [Tooltip("Distância até a frente do armário para tirar o jogador de lá.")]
    [SerializeField] private float distanciaParaTirarDoArmario = 0.6f;
    [Tooltip("A que distância do armário ela ouve a respiração, em metros.")]
    [SerializeField] private float alcanceDaRespiracao = 2.5f;
    [Tooltip("Quanto tempo ela precisa ouvir a respiração para achar o jogador. É a chance de reagir.")]
    [SerializeField] private float segundosOuvindoRespiracao = 2.5f;
    [Tooltip("Quanto tempo ela procura com o jogador no armário. Deve ser menor que a barra de respiração.")]
    [SerializeField] private float segundosProcurandoArmario = 3.5f;

    private EntidadeAnimacao animacao;
    private NavMeshAgent agente;
    private RotaDaEntidade rota;
    private JogadorPrimeiraPessoa jogador;
    private Lanterna lanterna;
    private Transform olhosDoJogador;
    private CharacterController corpoDoJogador;
    private Estado estado;
    private Vector3 ultimaPosicaoVista;
    private float[] ultimaVisita;
    private Vector3 lugarEvitado;
    private float evitarAte;
    private bool foiPeloBarulho;
    private int pontoAtual;
    private float tempoDeParada;
    private float espera;
    private float esperaDaPorta;
    private float suspeita;
    private float semVer;
    private float tempoProcurando;
    private float cegaAte;
    private bool escondido;
    private bool viuEsconder;
    private float ouvindoRespiracao;
    private Respiracao respiracao;
    private bool aparicao;
    private Vector3 lugarAntesDaAparicao;
    private float esperaDaCacada;

    // Tempo entre uma pista e outra durante a caçada.
    private const float SegundosEntrePistas = 5f;

    // Fica sobre o corpo, e não na cabeça animada, que se inclina e poderia atravessar uma parede.
    private Vector3 Olhos => transform.position + Vector3.up * 1.85f;

    public bool EstaPerseguindo => estado == Estado.Perseguindo;

    /// <summary>Fora do jogo: invisível, muda, sem ver nem ouvir, até ComecarRonda. Só aparece na visita e nos sustos.</summary>
    public bool Aguardando { get; set; }

    /// <summary>Verdadeiro quando ela está mesmo na casa e pode ser vista e ouvida.</summary>
    public bool Presente { get; private set; } = true;

    /// <summary>Depois do cofre: de tempos em tempos ela sabe onde o jogador está, até alcançá-lo.</summary>
    public bool Cacando { get; private set; }

    /// <summary>Verdadeiro quando um susto pode usá-la sem o jogador perceber a troca de lugar.</summary>
    public bool PodeAparecer => enabled && !aparicao && !Visitando
                                && (Aguardando || (estado == Estado.Patrulhando
                                    && DistanciaDoJogador(transform.position) > 5f && !CaminhoLivre()));

    /// <summary>Verdadeiro durante a visita ao quarto, no tutorial.</summary>
    public bool Visitando { get; private set; }

    /// <summary>Avisa quando começa uma perseguição.</summary>
    public event System.Action ComecouAPerseguir;

    /// <summary>Avisa quando alcança o jogador.</summary>
    public event System.Action Alcancou;

    private void Start()
    {
        animacao = GetComponent<EntidadeAnimacao>();
        rota = FindAnyObjectByType<RotaDaEntidade>();
        jogador = FindAnyObjectByType<JogadorPrimeiraPessoa>();
        if (rota == null || rota.Quantidade == 0 || jogador == null)
        {
            Debug.LogError("A entidade precisa de um jogador e de uma RotaDaEntidade com pontos na cena.", this);
            enabled = false;
            return;
        }
        lanterna = jogador.GetComponentInChildren<Lanterna>();
        olhosDoJogador = jogador.GetComponentInChildren<Camera>().transform;
        respiracao = jogador.GetComponent<Respiracao>();
        corpoDoJogador = jogador.GetComponent<CharacterController>();

        ultimaVisita = new float[rota.Quantidade];
        for (int i = 0; i < ultimaVisita.Length; i++) ultimaVisita[i] = -segundosSemRepetir - Random.Range(0f, 30f);

        NavegacaoDaCasa.Montar(raioDoCorpo, 2f);
        agente = gameObject.AddComponent<NavMeshAgent>();
        agente.radius = raioDoCorpo;
        agente.height = 2f;
        agente.angularSpeed = 300f;
        agente.acceleration = 14f;
        agente.stoppingDistance = 0.2f;
        MudarPara(Estado.Patrulhando);
    }

    private void Update()
    {
        if (Aguardando || aparicao)
        {
            if (!Visitando) agente.isStopped = true; // CuidarDasPortas solta de novo quando a ronda começa
            return;
        }
        AnotarVisitas();
        bool vendo = Time.time > cegaAte && ConsegueVer();
        AtualizarEsconderijo(vendo);
        EscutarRespiracao();
        if (escondido) vendo = viuEsconder;
        AtualizarSuspeita(vendo);

        switch (estado)
        {
            case Estado.Patrulhando: Patrulhar(); break;
            case Estado.Investigando: Investigar(); break;
            case Estado.Perseguindo: Perseguir(vendo); break;
            case Estado.Procurando: Procurar(); break;
        }

        if (Cacando) SeguirPistas();
        CuidarDasPortas();
        if (Time.time > cegaAte && PodePegar()) Alcancou?.Invoke();
    }

    // Depois das corrotinas dos sustos, para ela surgir e sumir no mesmo quadro.
    private void LateUpdate()
    {
        bool presente = !Aguardando || aparicao || Visitando;
        if (presente == Presente) return;
        Presente = presente;
        foreach (Renderer parte in GetComponentsInChildren<Renderer>(true)) parte.enabled = presente;
        foreach (Collider parte in GetComponentsInChildren<Collider>(true)) parte.enabled = presente;
        foreach (AudioSource fonte in GetComponentsInChildren<AudioSource>(true)) fonte.mute = !presente;
    }

    /// <summary>Entra no jogo: começa a ronda longe do jogador e fora da vista dele.</summary>
    public void ComecarRonda()
    {
        if (!Aguardando || Visitando) return;
        Aguardando = false;
        Debug.Log("A entidade começou a ronda.");
        pontoAtual = PontoMaisLonge(true);
        agente.Warp(rota.Ponto(pontoAtual));
        MudarPara(Estado.Patrulhando);
    }

    /// <summary>O ponto da rota mais distante do jogador. Se pedido, prefere os que ele não consegue ver.</summary>
    private int PontoMaisLonge(bool foraDaVista)
    {
        int escolhido = 0;
        float maior = -1f;
        for (int i = 0; i < rota.Quantidade; i++)
        {
            Vector3 ponto = rota.Ponto(i);
            float distancia = DistanciaDoJogador(ponto);
            if (foraDaVista && LivreAte(ponto + Vector3.up * 1.85f)) distancia *= 0.01f;
            if (distancia <= maior) continue;
            maior = distancia;
            escolhido = i;
        }
        return escolhido;
    }

    /// <summary>No momento em que o jogador entra em um armário, decide se ela percebeu.</summary>
    private void AtualizarEsconderijo(bool vendo)
    {
        bool estava = escondido;
        escondido = jogador.ArmarioAtual != null;
        if (escondido == estava) return;

        bool notou = vendo && estado == Estado.Perseguindo
                     && DistanciaDoJogador(transform.position) <= distanciaParaNotarArmario;
        viuEsconder = escondido && notou;
        ouvindoRespiracao = 0f;
        if (viuEsconder) Avisar("Ele viu você entrar.");
        else if (escondido) suspeita = 0f;
    }

    /// <summary>Perto do armário, quem respira é descoberto. Prender o ar faz ela perder a pista aos poucos.</summary>
    private void EscutarRespiracao()
    {
        if (!escondido || viuEsconder || Time.time <= cegaAte) return;

        if (!OuveRespiracao())
        {
            ouvindoRespiracao = Mathf.Max(0f, ouvindoRespiracao - Time.deltaTime * 0.5f);
            return;
        }
        // Quem ficou sem ar respira alto e é achado na metade do tempo.
        ouvindoRespiracao += Time.deltaTime * (respiracao.Ofegante ? 2f : 1f);
        if (ouvindoRespiracao < segundosOuvindoRespiracao) return;

        viuEsconder = true;
        Avisar("Ele ouviu você respirar.");
        if (estado != Estado.Perseguindo) MudarPara(Estado.Perseguindo);
    }

    /// <summary>Conta ao jogador por que o esconderijo falhou.</summary>
    private void Avisar(string texto)
    {
        Debug.Log("Armário: " + texto);
        jogador.GetComponent<HudJogador>().MostrarMensagem(texto);
    }

    private bool OuveRespiracao()
    {
        if (respiracao.Prendendo) return false;
        Vector3 portas = jogador.ArmarioAtual.Frente + Vector3.up * 1.5f;
        if (Vector3.ProjectOnPlane(portas - transform.position, Vector3.up).magnitude > alcanceDaRespiracao) return false;
        // Do outro lado de uma parede ela não ouve.
        return !Physics.Linecast(Olhos, portas, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    /// <summary>Aonde ir para alcançar o jogador: a frente do armário, se ele está em um.</summary>
    private Vector3 LugarDoJogador() => escondido ? jogador.ArmarioAtual.Frente : jogador.transform.position;

    /// <summary>Volta para o ponto da rota mais distante do jogador e o ignora por alguns segundos.</summary>
    public void Recomecar(float segundosSemPerceber)
    {
        pontoAtual = PontoMaisLonge(false);
        transform.position = rota.Ponto(pontoAtual);
        agente.enabled = true;
        suspeita = 0f;
        escondido = false;
        viuEsconder = false;
        Cacando = false;
        cegaAte = Time.time + segundosSemPerceber;
        MudarPara(Estado.Patrulhando);
    }

    /// <summary>Surge parada em um lugar, de frente para o jogador, sem ver nem pegar ninguém.</summary>
    public void Aparecer(Vector3 lugar, Vector3 olharPara)
    {
        aparicao = true;
        lugarAntesDaAparicao = transform.position;
        agente.Warp(lugar);
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(olharPara - lugar, Vector3.up));
    }

    /// <summary>Volta para onde estava antes de Aparecer e retoma a ronda.</summary>
    public void Desaparecer()
    {
        agente.Warp(lugarAntesDaAparicao);
        aparicao = false;
        MudarPara(Estado.Patrulhando);
    }

    /// <summary>Começa a caçada: ela vem atrás do jogador. Esconder-se ainda funciona. Acaba quando ela o alcança.</summary>
    public void Cacar()
    {
        ComecarRonda();
        Cacando = true;
        esperaDaCacada = 0f;
    }

    private void SeguirPistas()
    {
        if (escondido || estado == Estado.Perseguindo) return;
        esperaDaCacada -= Time.deltaTime;
        if (esperaDaCacada > 0f) return;
        esperaDaCacada = SegundosEntrePistas;
        foiPeloBarulho = false;
        ultimaPosicaoVista = jogador.transform.position;
        MudarPara(Estado.Investigando);
    }

    /// <summary>
    /// Só para o tutorial: entra no quarto, para diante do armário onde o jogador está e vai embora. Não pega ninguém.
    /// </summary>
    public void Visitar(Vector3 entrada, Armario armario, float segundosDiante)
    {
        if (!Visitando) StartCoroutine(FazerVisita(entrada, armario, segundosDiante));
    }

    private IEnumerator FazerVisita(Vector3 entrada, Armario armario, float segundosDiante)
    {
        Visitando = true;
        Debug.Log("A entidade veio visitar o quarto.");
        Vector3 lugarDeEspera = transform.position;
        agente.speed = velocidadePatrulha;
        agente.Warp(entrada);
        yield return IrAte(armario.Frente + armario.transform.forward * 0.5f);

        Quaternion paraOArmario = Quaternion.LookRotation(-armario.transform.forward);
        agente.isStopped = true;
        for (float t = 0f; t < segundosDiante; t += Time.deltaTime)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, paraOArmario, 200f * Time.deltaTime);
            yield return null;
        }

        yield return IrAte(entrada);
        foreach (Porta porta in Porta.Todas)
        {
            if (Vector3.Distance(porta.transform.position, entrada) < 3f) porta.FecharPelaEntidade();
        }
        yield return new WaitForSeconds(0.8f); // some só depois que a porta fechou
        agente.Warp(lugarDeEspera);
        MudarPara(Estado.Patrulhando);
        Visitando = false;
    }

    private IEnumerator IrAte(Vector3 destino)
    {
        agente.isStopped = false;
        agente.SetDestination(destino);
        // O limite de tempo evita prender o jogador se algo barrar o caminho.
        for (float t = 0f; t < 8f && !Chegou(); t += Time.deltaTime)
        {
            CuidarDasPortas();
            yield return null;
        }
    }

    /// <summary>Para no lugar. Usado durante o susto.</summary>
    public void Parar()
    {
        agente.enabled = false; // solta o corpo, para o susto poder movê-lo
        enabled = false;
    }

    private void MudarPara(Estado novo)
    {
        bool comecou = novo == Estado.Perseguindo && estado != Estado.Perseguindo;
        estado = novo;
        if (novo == Estado.Patrulhando || novo == Estado.Perseguindo) foiPeloBarulho = false;
        animacao.Perseguindo = novo == Estado.Perseguindo;
        semVer = 0f;
        espera = 0f;

        switch (novo)
        {
            case Estado.Patrulhando:
                agente.speed = velocidadePatrulha;
                SortearParada();
                agente.SetDestination(rota.Ponto(pontoAtual));
                break;
            case Estado.Investigando:
                agente.speed = velocidadeInvestigando;
                agente.SetDestination(ultimaPosicaoVista);
                break;
            case Estado.Perseguindo:
                agente.speed = velocidadePerseguindo;
                break;
            case Estado.Procurando:
                agente.speed = velocidadeInvestigando;
                tempoProcurando = 0f;
                break;
        }
        if (comecou) ComecouAPerseguir?.Invoke();
    }

    private void Patrulhar()
    {
        if (!Chegou()) return;
        espera += Time.deltaTime;
        if (espera < tempoDeParada) return;

        espera = 0f;
        pontoAtual = ProximoPonto();
        SortearParada();
        agente.SetDestination(rota.Ponto(pontoAtual));
    }

    private void SortearParada()
    {
        tempoDeParada = segundosParadaEmCadaPonto * (variarRota ? Random.Range(0.4f, 1.6f) : 1f);
    }

    /// <summary>Onde ela passou perto conta como visitado, mesmo sem ser o destino.</summary>
    private void AnotarVisitas()
    {
        for (int i = 0; i < ultimaVisita.Length; i++)
        {
            if (Vector3.Distance(transform.position, rota.Ponto(i)) < 3f) ultimaVisita[i] = Time.time;
        }
    }

    /// <summary>Sorteia um ponto que ela não visitou há pouco. Os esquecidos há mais tempo têm mais chance.</summary>
    private int ProximoPonto()
    {
        int quantidade = rota.Quantidade;
        if (!variarRota || quantidade < 3) return (pontoAtual + 1) % quantidade;

        float total = 0f;
        for (int i = 0; i < quantidade; i++) total += ChanceDoPonto(i);
        float sorteio = Random.Range(0f, total);
        int escolhido = PontoMaisEsquecido(); // vale quando nenhum ponto pode entrar no sorteio
        for (int i = 0; i < quantidade; i++)
        {
            float chance = ChanceDoPonto(i);
            if (chance <= 0f) continue;
            escolhido = i;
            sorteio -= chance;
            if (sorteio <= 0f) break;
        }
        return escolhido;
    }

    private float ChanceDoPonto(int indice)
    {
        float semVisita = Time.time - ultimaVisita[indice];
        if (indice == pontoAtual || semVisita < segundosSemRepetir) return 0f;
        if (Time.time < evitarAte && Vector3.Distance(lugarEvitado, rota.Ponto(indice)) < distanciaAoDesistir) return 0f;
        return semVisita * semVisita / (10f + Vector3.Distance(transform.position, rota.Ponto(indice)));
    }

    private int PontoMaisEsquecido()
    {
        int escolhido = pontoAtual == 0 ? 1 : 0;
        for (int i = 0; i < ultimaVisita.Length; i++)
        {
            if (i != pontoAtual && ultimaVisita[i] < ultimaVisita[escolhido]) escolhido = i;
        }
        return escolhido;
    }

    /// <summary>
    /// Algo quebrou em um lugar da casa: ela vai ver o que foi, mesmo durante a caçada.
    /// Não adianta enquanto ela está vendo o jogador, nem de mais longe do que o raio, em metros.
    /// </summary>
    public bool OuvirBarulho(Vector3 lugar, float raio)
    {
        if (!enabled || Aguardando || aparicao || Visitando || Time.time <= cegaAte) return false;
        if (Vector3.ProjectOnPlane(lugar - transform.position, Vector3.up).magnitude > raio) return false;
        // Na perseguição, só depois de perdê-lo de vista por um instante.
        if (viuEsconder || (estado == Estado.Perseguindo && semVer < 0.7f)) return false;
        if (NavMesh.SamplePosition(new Vector3(lugar.x, 0f, lugar.z), out NavMeshHit chao, 2f, NavMesh.AllAreas)) lugar = chao.position;

        ultimaPosicaoVista = lugar;
        suspeita = 0f;
        esperaDaCacada = segundosProcurandoBarulho + 6f; // na caçada, a próxima pista espera ela olhar o barulho
        MudarPara(Estado.Investigando);
        foiPeloBarulho = true;
        return true;
    }

    private void Investigar()
    {
        if (Chegou()) MudarPara(Estado.Procurando);
    }

    private void Perseguir(bool vendo)
    {
        semVer = vendo ? 0f : semVer + Time.deltaTime;
        // Por alguns segundos ela ainda sabe para onde o jogador correu.
        if (vendo || (semVer < segundosAtePerder && !escondido)) ultimaPosicaoVista = LugarDoJogador();
        agente.SetDestination(ultimaPosicaoVista);

        // Sem saber do armário, ela procura assim que chega: a procura tem de caber em um fôlego preso.
        bool perdeu = semVer >= segundosAtePerder || (escondido && !viuEsconder);
        if (perdeu && Chegou()) MudarPara(Estado.Procurando);
    }

    private void Procurar()
    {
        tempoProcurando += Time.deltaTime;
        float limite = foiPeloBarulho ? segundosProcurandoBarulho : escondido ? segundosProcurandoArmario : segundosProcurando;
        if (tempoProcurando >= limite)
        {
            // Vai para longe em vez de retomar o ponto de antes, que pode ser aqui do lado.
            lugarEvitado = ultimaPosicaoVista;
            evitarAte = Time.time + segundosLongeDeLa;
            pontoAtual = ProximoPonto();
            MudarPara(Estado.Patrulhando);
            return;
        }
        if (!Chegou()) return;

        espera += Time.deltaTime;
        if (espera < 1f) return;
        espera = 0f;
        Vector2 sorteio = Random.insideUnitCircle * 3f;
        Vector3 perto = ultimaPosicaoVista + new Vector3(sorteio.x, 0f, sorteio.y);
        if (NavMesh.SamplePosition(perto, out NavMeshHit chao, 1f, NavMesh.AllAreas)) agente.SetDestination(chao.position);
    }

    private void AtualizarSuspeita(bool vendo)
    {
        if (estado == Estado.Perseguindo || Time.time <= cegaAte) return;

        if (vendo)
        {
            float perto = 1f - Mathf.Clamp01(DistanciaDoJogador(transform.position) / AlcanceAtual());
            // Já desconfiada, ela reconhece na metade do tempo: quem é visto ouve o grito, e não só os passos chegando.
            float demora = estado == Estado.Patrulhando ? segundosParaReconhecer : segundosParaReconhecer * 0.5f;
            suspeita += Time.deltaTime / Mathf.Lerp(demora, 0.2f, perto);
            ultimaPosicaoVista = jogador.transform.position;
            if (suspeita >= 1f)
            {
                suspeita = 0f;
                MudarPara(Estado.Perseguindo);
                return;
            }
        }
        else suspeita = Mathf.Max(0f, suspeita - Time.deltaTime * 0.4f);

        if (vendo ? suspeita > 0.35f : ConsegueOuvir())
        {
            ultimaPosicaoVista = jogador.transform.position;
            foiPeloBarulho = false;
            if (estado != Estado.Investigando) MudarPara(Estado.Investigando);
            else agente.SetDestination(ultimaPosicaoVista);
        }
    }

    private float AlcanceAtual() => lanterna.EstaAcesa ? alcanceComLanternaAcesa : alcanceNoEscuro;

    private bool ConsegueVer()
    {
        Vector3 ateOJogador = olhosDoJogador.position - Olhos;
        float distancia = ateOJogador.magnitude;
        if (distancia > (estado == Estado.Perseguindo ? alcanceComLanternaAcesa : AlcanceAtual())) return false;

        Vector3 noChao = Vector3.ProjectOnPlane(ateOJogador, Vector3.up);
        bool naFrente = Vector3.Angle(transform.forward, noChao) <= anguloDeVisao * 0.5f;
        return (naFrente || distancia < 1.5f) && CaminhoLivre();
    }

    private bool ConsegueOuvir()
    {
        float ruido = jogador.RaioDeRuido;
        if (ruido <= 0f) return false;
        float distancia = DistanciaDoJogador(transform.position);
        if (distancia > ruido) return false;
        return distancia <= ruido * ruidoAtravesDaParede || CaminhoLivre();
    }

    /// <summary>Verdadeiro quando não há parede, porta ou móvel alto entre ela e os olhos do jogador.</summary>
    private bool CaminhoLivre()
    {
        return LivreAte(Olhos);
    }

    private bool LivreAte(Vector3 ponto)
    {
        return !Physics.Linecast(ponto, olhosDoJogador.position, out RaycastHit alvo,
                   Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
               || alvo.collider == corpoDoJogador;
    }

    private bool PodePegar()
    {
        if (!escondido) return DistanciaDoJogador(transform.position) <= distanciaParaPegar && CaminhoLivre();
        float ateAsPortas = Vector3.ProjectOnPlane(LugarDoJogador() - transform.position, Vector3.up).magnitude;
        return viuEsconder && ateAsPortas <= distanciaParaTirarDoArmario;
    }

    private float DistanciaDoJogador(Vector3 ponto)
    {
        return Vector3.ProjectOnPlane(jogador.transform.position - ponto, Vector3.up).magnitude;
    }

    private bool Chegou() => !agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.15f;

    /// <summary>Para diante de uma porta fechada, abre e só então passa.</summary>
    private void CuidarDasPortas()
    {
        Porta fechada = null;
        foreach (Porta porta in Porta.Todas)
        {
            if (porta.Trancada || porta.DaParaPassar) continue;
            if (porta.FicaEntre(transform.position, agente.steeringTarget, 1.3f)) fechada = porta;
        }

        agente.isStopped = fechada != null;
        if (fechada == null)
        {
            esperaDaPorta = 0f;
            return;
        }
        esperaDaPorta += Time.deltaTime;
        if (esperaDaPorta >= segundosParaAbrirPorta) fechada.AbrirPelaEntidade();
    }
}

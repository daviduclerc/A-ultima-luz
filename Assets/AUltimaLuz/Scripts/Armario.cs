using System.Collections;
using UnityEngine;

/// <summary>
/// Esconderijo: o jogador entra e sai com a tecla E e vê a sala pela abertura entre as duas portas.
/// A frente do móvel é o lado +Z, e precisa ter cerca de um metro livre.
/// </summary>
public class Armario : MonoBehaviour, IInteragivel
{
    [SerializeField] private Transform portaEsquerda;
    [SerializeField] private Transform portaDireita;
    [SerializeField] private float anguloAberta = 105f;
    [Tooltip("Tempo para entrar ou sair. A entidade pode pegar o jogador nesse intervalo.")]
    [SerializeField] private float segundosParaEntrar = 0.9f;
    [Tooltip("Onde ficam os pés do jogador lá dentro. Os olhos ficam 1,6 m acima, rente à abertura.")]
    [SerializeField] private Vector3 lugarDentro = new Vector3(0f, -0.1f, 0.46f);
    [SerializeField] private Vector3 lugarNaFrente = new Vector3(0f, 0.05f, 1.1f);

    /// <summary>Verdadeiro enquanto o jogador está entrando ou saindo.</summary>
    public bool EmMovimento { get; private set; }

    /// <summary>Ponto do chão diante das portas.</summary>
    public Vector3 Frente => transform.TransformPoint(lugarNaFrente);

    public void Interagir(GameObject quem)
    {
        if (EmMovimento) return;
        var jogador = quem.GetComponent<JogadorPrimeiraPessoa>();
        StartCoroutine(jogador.ArmarioAtual == this ? Sair(jogador) : Entrar(jogador));
    }

    /// <summary>A entidade achou o jogador: as portas se abrem de uma vez.</summary>
    public void Escancarar()
    {
        StopAllCoroutines();
        EmMovimento = false;
        GirarPortas(1f);
    }

    public void Fechar()
    {
        StopAllCoroutines();
        EmMovimento = false;
        GirarPortas(0f);
    }

    private IEnumerator Entrar(JogadorPrimeiraPessoa jogador)
    {
        jogador.EntrarNoArmario(this);
        yield return Mover(jogador, jogador.transform.position, transform.TransformPoint(lugarDentro));
    }

    private IEnumerator Sair(JogadorPrimeiraPessoa jogador)
    {
        yield return Mover(jogador, jogador.transform.position, Frente);
        jogador.SairDoArmario();
    }

    /// <summary>Abre as portas, leva o jogador, sempre olhando para fora no final, e fecha as portas.</summary>
    private IEnumerator Mover(JogadorPrimeiraPessoa jogador, Vector3 origem, Vector3 destino)
    {
        EmMovimento = true;
        Quaternion giroInicial = jogador.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / segundosParaEntrar)
        {
            float passo = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, t));
            jogador.transform.SetPositionAndRotation(
                Vector3.Lerp(origem, destino, passo),
                Quaternion.Slerp(giroInicial, transform.rotation, passo));
            jogador.EndireitarCabeca(passo);
            GirarPortas(Mathf.Min(Mathf.InverseLerp(0f, 0.25f, t), Mathf.InverseLerp(1f, 0.7f, t)));
            yield return null;
        }
        jogador.transform.SetPositionAndRotation(destino, transform.rotation);
        jogador.EndireitarCabeca(1f);
        GirarPortas(0f);
        EmMovimento = false;
    }

    private void GirarPortas(float abertura)
    {
        portaEsquerda.localRotation = Quaternion.Euler(0f, -anguloAberta * abertura, 0f);
        portaDireita.localRotation = Quaternion.Euler(0f, anguloAberta * abertura, 0f);
    }
}

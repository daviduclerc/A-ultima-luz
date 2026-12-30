using System.Collections;
using UnityEngine;

/// <summary>O susto: vira a câmera para o rosto da entidade, gasta um dia e devolve o jogador ao quarto.</summary>
[RequireComponent(typeof(Entidade), typeof(EntidadeAnimacao), typeof(EntidadeSom))]
public class Captura : MonoBehaviour
{
    [Tooltip("Luz fraca que ilumina o rosto durante o susto.")]
    [SerializeField] private Light luzDoRosto;
    [SerializeField] private float segundosDoSusto = 1.3f;
    [Tooltip("Distância entre a câmera e o rosto, em metros.")]
    [SerializeField] private float distanciaDoRosto = 0.6f;
    [SerializeField] private float segundosDeFolgaAoVoltar = 5f;

    private Entidade entidade;
    private EntidadeAnimacao animacao;
    private EntidadeSom som;
    private FimDeJogo fim;
    private Transform cabecaDoJogador;
    private bool capturando;

    private void Start()
    {
        entidade = GetComponent<Entidade>();
        animacao = GetComponent<EntidadeAnimacao>();
        som = GetComponent<EntidadeSom>();
        fim = FindAnyObjectByType<FimDeJogo>();
        cabecaDoJogador = fim.GetComponentInChildren<Camera>().transform;
        luzDoRosto.enabled = false;
        entidade.Alcancou += Pegar;
    }

    private void Pegar()
    {
        if (capturando || fim.Terminou) return;
        StartCoroutine(Assustar());
    }

    private IEnumerator Assustar()
    {
        capturando = true;
        fim.PausarJogador(true);
        entidade.Parar();
        Armario armario = fim.GetComponent<JogadorPrimeiraPessoa>().ArmarioAtual;
        if (armario != null) armario.Escancarar();
        animacao.Perseguindo = true;
        som.GritarNoSusto();
        luzDoRosto.enabled = true;

        Vector3 lado = Vector3.ProjectOnPlane(transform.position - cabecaDoJogador.position, Vector3.up).normalized;
        if (lado == Vector3.zero) lado = cabecaDoJogador.forward;
        transform.rotation = Quaternion.LookRotation(-lado);

        for (float t = 0f; t < segundosDoSusto; t += Time.deltaTime)
        {
            // Depois da animação do quadro, para usar a posição final da cabeça.
            yield return new WaitForEndOfFrame();
            Vector3 rosto = animacao.Cabeca.position;
            Vector3 alvo = cabecaDoJogador.position + lado * distanciaDoRosto;
            Vector3 passo = Vector3.ProjectOnPlane(alvo - rosto, Vector3.up);
            transform.position += Vector3.ClampMagnitude(passo, 6f * Time.deltaTime);

            Vector3 tremor = Random.insideUnitSphere * 0.03f;
            Quaternion olhar = Quaternion.LookRotation(rosto + tremor - cabecaDoJogador.position);
            cabecaDoJogador.rotation = Quaternion.Slerp(cabecaDoJogador.rotation, olhar, Time.deltaTime * 18f);
        }

        luzDoRosto.enabled = false;
        fim.PerderUmDia(Voltar);
    }

    private void Voltar()
    {
        som.VoltarAoNormal();
        entidade.enabled = true;
        entidade.Recomecar(segundosDeFolgaAoVoltar);
        capturando = false;
    }
}

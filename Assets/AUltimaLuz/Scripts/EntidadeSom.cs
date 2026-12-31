using UnityEngine;

/// <summary>Sons da entidade: respiração e passos que avisam onde ela está, e o grito da perseguição.</summary>
[RequireComponent(typeof(Entidade), typeof(EntidadeAnimacao))]
public class EntidadeSom : MonoBehaviour
{
    [SerializeField] private AudioClip respiracao;
    [SerializeField] private AudioClip passo;
    [SerializeField] private AudioClip grito;
    [Tooltip("Até onde dá para ouvir os passos e a respiração, em metros.")]
    [SerializeField] private float alcance = 15f;

    [Header("Grito ao ver o jogador")]
    [Tooltip("Até esta distância, em metros, o grito toca no volume cheio.")]
    [SerializeField] private float gritoCheioAte = 14f;
    [Tooltip("Até onde dá para ouvir o grito, em metros. A casa tem uns 40 de ponta a ponta.")]
    [SerializeField] private float alcanceDoGrito = 70f;

    private Entidade entidade;
    private EntidadeAnimacao animacao;
    private VozDaRespiracao voz;
    private AudioSource fonteEfeitos;
    private AudioSource fonteGrito;
    private float raiva;

    private void Awake()
    {
        entidade = GetComponent<Entidade>();
        animacao = GetComponent<EntidadeAnimacao>();
        voz = new VozDaRespiracao(CriarFonte(alcance));
        fonteEfeitos = CriarFonte(alcance * 1.5f);
        fonteGrito = CriarFonte(alcanceDoGrito);
        fonteGrito.minDistance = gritoCheioAte;
        fonteGrito.priority = 0; // nunca é cortado quando há muitos sons ao mesmo tempo
        animacao.Pisou += TocarPasso;
        entidade.ComecouAPerseguir += Gritar;
    }

    private void Gritar()
    {
        fonteGrito.Stop();
        fonteGrito.PlayOneShot(grito, 1f);
        Debug.Log("A entidade viu o jogador e gritou.");
    }

    /// <summary>Grito do susto, no volume máximo e sem depender da distância.</summary>
    public void GritarNoSusto()
    {
        fonteGrito.Stop();
        fonteEfeitos.Stop();
        fonteEfeitos.spatialBlend = 0f;
        fonteEfeitos.pitch = 1.15f;
        fonteEfeitos.PlayOneShot(grito, 1f);
    }

    public void VoltarAoNormal()
    {
        fonteEfeitos.Stop();
        fonteEfeitos.spatialBlend = 1f;
        fonteEfeitos.pitch = 1f;
    }

    private void Update()
    {
        // O som segue o mesmo ciclo que move o peito, os ombros e a cabeça.
        // Volume e tom passam aos poucos da ronda para a perseguição, e de volta.
        raiva = Mathf.MoveTowards(raiva, entidade.EstaPerseguindo ? 1f : 0f, Time.deltaTime * (entidade.EstaPerseguindo ? 2f : 0.4f));
        voz.Tocar(animacao.Respiracao, respiracao, Mathf.Lerp(0.8f, 1f, raiva), Mathf.Lerp(1f, 1.15f, raiva));
    }

    private void TocarPasso() => fonteEfeitos.PlayOneShot(passo, Random.Range(0.45f, 0.7f));

    private AudioSource CriarFonte(float distancia)
    {
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.playOnAwake = false;
        fonte.spatialBlend = 1f;
        fonte.rolloffMode = AudioRolloffMode.Linear;
        fonte.minDistance = 1f;
        fonte.maxDistance = distancia;
        fonte.dopplerLevel = 0f;
        return fonte;
    }
}

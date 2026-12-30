using UnityEngine;

/// <summary>Som de fundo da casa e rangidos de madeira que vêm de lugares diferentes, de tempos em tempos.</summary>
public class SonsDaCasa : MonoBehaviour
{
    [Header("Fundo")]
    [SerializeField] private AudioClip fundo;
    [SerializeField, Range(0f, 1f)] private float volumeDoFundo = 0.25f;

    [Header("Rangidos")]
    [SerializeField] private AudioClip[] rangidos;
    [SerializeField, Range(0f, 1f)] private float volumeDosRangidos = 0.55f;
    [SerializeField] private float intervaloMinimo = 12f;
    [SerializeField] private float intervaloMaximo = 30f;
    [Tooltip("Distância do jogador, em metros, de onde vem o rangido.")]
    [SerializeField] private float distanciaMinima = 4f;
    [SerializeField] private float distanciaMaxima = 10f;

    private Transform ouvinte;
    private AudioSource fonteDosRangidos;
    private float faltam;

    private void Start()
    {
        ouvinte = FindAnyObjectByType<AudioListener>().transform;

        AudioSource fonteDoFundo = gameObject.AddComponent<AudioSource>();
        fonteDoFundo.clip = fundo;
        fonteDoFundo.loop = true;
        fonteDoFundo.spatialBlend = 0f;
        fonteDoFundo.volume = volumeDoFundo;
        fonteDoFundo.Play();

        var ponto = new GameObject("Rangido");
        ponto.transform.SetParent(transform, false);
        fonteDosRangidos = ponto.AddComponent<AudioSource>();
        fonteDosRangidos.playOnAwake = false;
        fonteDosRangidos.spatialBlend = 1f;
        fonteDosRangidos.rolloffMode = AudioRolloffMode.Linear;
        fonteDosRangidos.minDistance = 2f;
        fonteDosRangidos.maxDistance = 18f;
        fonteDosRangidos.dopplerLevel = 0f;
        faltam = Random.Range(intervaloMinimo, intervaloMaximo);
    }

    private void Update()
    {
        faltam -= Time.deltaTime;
        if (faltam > 0f) return;

        faltam = Random.Range(intervaloMinimo, intervaloMaximo);
        float angulo = Random.Range(0f, Mathf.PI * 2f);
        float distancia = Random.Range(distanciaMinima, distanciaMaxima);
        fonteDosRangidos.transform.position = ouvinte.position + new Vector3(Mathf.Cos(angulo), 0.4f, Mathf.Sin(angulo)) * distancia;
        fonteDosRangidos.pitch = Random.Range(0.85f, 1.1f);
        fonteDosRangidos.PlayOneShot(rangidos[Random.Range(0, rangidos.Length)], volumeDosRangidos);
    }
}

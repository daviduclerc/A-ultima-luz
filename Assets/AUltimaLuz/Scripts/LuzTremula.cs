using System.Collections.Generic;
using UnityEngine;

/// <summary>Faz a luz de uma vela variar de leve, de forma irregular.</summary>
[RequireComponent(typeof(Light))]
public class LuzTremula : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float variacao = 0.25f;
    [SerializeField] private float velocidade = 3f;

    private Light luz;
    private float intensidadeNormal;
    private float semente;

    /// <summary>Todas as velas acesas na cena.</summary>
    public static readonly List<LuzTremula> Todas = new List<LuzTremula>();

    private void OnEnable() => Todas.Add(this);
    private void OnDisable() => Todas.Remove(this);

    private void Awake()
    {
        luz = GetComponent<Light>();
        intensidadeNormal = luz.intensity;
        // Cada vela começa num ponto diferente, para não piscarem juntas.
        semente = Random.value * 100f;
    }

    /// <summary>A vela se apaga de vez, com a chama do modelo.</summary>
    public void Apagar()
    {
        // A chama é a última parte do modelo: sem o material dela, ela deixa de ser desenhada.
        var modelo = transform.parent != null ? transform.parent.GetComponentInChildren<MeshRenderer>() : null;
        if (modelo != null)
        {
            Material[] partes = modelo.sharedMaterials;
            if (partes.Length > 1 && partes[partes.Length - 1].name.Contains("Chama"))
            {
                System.Array.Resize(ref partes, partes.Length - 1);
                modelo.sharedMaterials = partes;
            }
        }
        gameObject.SetActive(false);
    }

    private void Update()
    {
        float ruido = Mathf.PerlinNoise(semente, Time.time * velocidade);
        luz.intensity = intensidadeNormal * (1f - variacao * ruido);
    }
}

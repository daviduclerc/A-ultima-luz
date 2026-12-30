using UnityEngine;

/// <summary>
/// Repete a textura de acordo com o tamanho do objeto, para ela não esticar quando a parede ou o piso é redimensionado.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshRenderer))]
public class Revestimento : MonoBehaviour
{
    private static readonly int EscalaDaTextura = Shader.PropertyToID("_BaseMap_ST");

    [Tooltip("Quantos metros a textura cobre antes de repetir.")]
    [SerializeField, Min(0.1f)] private float metrosPorRepeticao = 2f;
    [Tooltip("Ligado para piso e teto, desligado para parede.")]
    [SerializeField] private bool horizontal;

    private void OnEnable() => Aplicar();
    private void OnValidate() => Aplicar();

    private void Update()
    {
        // Só no editor: acompanha a parede enquanto ela é movida ou esticada.
        if (Application.isPlaying || !transform.hasChanged) return;
        transform.hasChanged = false;
        Aplicar();
    }

    private void Aplicar()
    {
        Vector3 tamanho = transform.lossyScale;
        float altura = horizontal ? tamanho.z : tamanho.y;
        float inicio = horizontal ? 0f : transform.position.y - altura / 2f;

        var propriedades = new MaterialPropertyBlock();
        var escala = new Vector4(tamanho.x, altura, 0f, inicio) / metrosPorRepeticao;
        propriedades.SetVector(EscalaDaTextura, escala);
        GetComponent<MeshRenderer>().SetPropertyBlock(propriedades);
    }
}

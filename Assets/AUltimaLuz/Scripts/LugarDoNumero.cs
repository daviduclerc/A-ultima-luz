using UnityEngine;

/// <summary>
/// Um lugar da casa onde o SorteioDaPartida pode pintar um número. Posição, giro e tamanho são os deste objeto.
/// A pista é a frase que vai para a folha quando o lugar é sorteado.
/// </summary>
public class LugarDoNumero : MonoBehaviour
{
    [Tooltip("Escreva {número} onde entra primeiro, segundo, terceiro ou quarto.")]
    [SerializeField, TextArea(2, 5)] private string pista = "O {número} número está aqui.";

    private static readonly string[] Ordinais = { "primeiro", "segundo", "terceiro", "quarto" };

    /// <summary>A pista pronta para a folha. A ordem vai de 1 a 4.</summary>
    public string Pista(int ordem) => pista.Replace("{número}", Ordinais[ordem - 1]);

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.5f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, 1f, 0f));
    }
}

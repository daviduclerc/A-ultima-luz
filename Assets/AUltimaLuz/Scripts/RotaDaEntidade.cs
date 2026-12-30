using UnityEngine;

/// <summary>
/// Lugares da patrulha: a entidade visita os filhos deste objeto. Na Entidade, "Variar Rota" escolhe
/// se ela sorteia o próximo ou segue a ordem. Para mudar, mova, duplique ou apague os pontos na cena.
/// </summary>
public class RotaDaEntidade : MonoBehaviour
{
    public int Quantidade => transform.childCount;

    public Vector3 Ponto(int indice) => transform.GetChild(indice % transform.childCount).position;

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.1f);
        for (int i = 0; i < Quantidade; i++)
        {
            Gizmos.DrawSphere(Ponto(i) + Vector3.up * 0.2f, 0.2f);
            Gizmos.DrawLine(Ponto(i) + Vector3.up * 0.2f, Ponto(i + 1) + Vector3.up * 0.2f);
        }
    }
}

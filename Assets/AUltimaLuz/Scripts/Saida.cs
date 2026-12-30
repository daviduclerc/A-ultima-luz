using UnityEngine;

/// <summary>Área que termina o jogo com vitória quando o jogador entra nela.</summary>
public class Saida : MonoBehaviour
{
    private void OnTriggerEnter(Collider outro)
    {
        if (outro.TryGetComponent(out FimDeJogo fim)) fim.Vencer();
    }
}

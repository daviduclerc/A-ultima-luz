using UnityEngine;

/// <summary>Pilha que recarrega parte da bateria da lanterna.</summary>
public class Pilha : MonoBehaviour, IInteragivel
{
    [Tooltip("Quanto recarrega: 0.5 é metade da bateria.")]
    [SerializeField, Range(0.05f, 1f)] private float recarga = 0.5f;

    public void Interagir(GameObject jogador)
    {
        jogador.GetComponentInChildren<Lanterna>().Recarregar(recarga);
        jogador.GetComponent<HudJogador>().MostrarMensagem("Lanterna recarregada");
        gameObject.SetActive(false); // o SorteioDaPartida pode trazer de volta em outro dia
    }
}

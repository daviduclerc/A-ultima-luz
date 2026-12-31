using UnityEngine;

/// <summary>Garrafa vazia no chão. O jogador pega com a tecla E e joga com o Arremesso.</summary>
public class ObjetoDeJogar : MonoBehaviour, IInteragivel
{
    public void Interagir(GameObject jogador)
    {
        if (jogador.GetComponent<Arremesso>().Pegar()) Destroy(gameObject);
    }
}

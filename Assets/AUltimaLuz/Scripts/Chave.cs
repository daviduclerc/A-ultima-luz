using UnityEngine;

/// <summary>Chave que o jogador pega. Abre as portas que pedem o mesmo nome.</summary>
public class Chave : MonoBehaviour, IInteragivel
{
    [Tooltip("Precisa ser igual ao campo Nome Da Chave da porta.")]
    [SerializeField] private string nomeDaChave = "Porta";

    public void Interagir(GameObject jogador)
    {
        jogador.GetComponent<Inventario>().GuardarChave(nomeDaChave);
        jogador.GetComponent<HudJogador>().MostrarMensagem("Você pegou uma chave");
        Destroy(gameObject);
    }
}

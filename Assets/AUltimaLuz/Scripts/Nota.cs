using System.Collections.Generic;
using UnityEngine;

/// <summary>Papel que o jogador lê com a tecla E. O texto é editado aqui, no Inspector de cada nota da cena.</summary>
public class Nota : MonoBehaviour, IInteragivel
{
    [Tooltip("Cabem mais ou menos 14 linhas na folha.")]
    [SerializeField, TextArea(6, 16)] private string texto = "Escreva a nota aqui.";

    /// <summary>O que está escrito na folha. O SorteioDaPartida troca a pista a cada sorteio.</summary>
    public string Texto { get => texto; set => texto = value; }

    private static readonly HashSet<Nota> lidas = new HashSet<Nota>();

    /// <summary>Quantas folhas diferentes já foram lidas nesta partida. Reler a mesma não conta.</summary>
    public static int Lidas => lidas.Count;

    /// <summary>Verdadeiro se já foi lida alguma folha cujo objeto na cena não começa com este nome.</summary>
    public static bool LeuOutraAlemDe(string comecoDoNome)
    {
        foreach (Nota nota in lidas)
        {
            if (!nota.name.StartsWith(comecoDoNome, System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Zerar() => lidas.Clear();

    private void OnDestroy() => lidas.Remove(this); // a cena recarrega em uma partida nova

    public void Interagir(GameObject jogador)
    {
        lidas.Add(this);
        FindAnyObjectByType<Telas>().MostrarNota(texto);
    }
}

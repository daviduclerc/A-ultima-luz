using System.Collections.Generic;
using UnityEngine;

/// <summary>Guarda as chaves que o jogador já pegou.</summary>
public class Inventario : MonoBehaviour
{
    private readonly HashSet<string> chaves = new HashSet<string>();

    public void GuardarChave(string nome) => chaves.Add(nome);
    public bool TemChave(string nome) => chaves.Contains(nome);
}

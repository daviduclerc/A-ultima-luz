using System;
using UnityEngine;

/// <summary>
/// Decide quando a partida acaba.
/// Cada vez que é pego, o jogador perde um dia e acorda no quarto, mantendo a chave e as portas já abertas.
/// Se for pego no último dia, é a derrota.
/// </summary>
public class FimDeJogo : MonoBehaviour
{
    [SerializeField] private HudJogador hud;
    [SerializeField] private Telas telas;
    [Tooltip("O que para de funcionar quando o jogador perde o controle.")]
    [SerializeField] private Behaviour[] desligarNoFim;
    [Tooltip("Quantas vezes o jogador pode ser pego: no último dia, é a derrota.")]
    [SerializeField, Min(1)] private int diasParaFugir = 4;
    [Tooltip("Carga mínima da lanterna ao acordar, de 0 a 1.")]
    [SerializeField, Range(0f, 1f)] private float cargaMinimaAoAcordar = 0.4f;

    private Vector3 posicaoDoQuarto;
    private Quaternion rotacaoDoQuarto;

    /// <summary>Avisa quando o jogador acorda no quarto, em um novo dia.</summary>
    public event Action Acordou;

    /// <summary>Dias que ainda restam, contando o atual.</summary>
    public int DiasRestantes { get; private set; }

    /// <summary>Verdadeiro na tela de vitória, de desmaio ou de derrota.</summary>
    public bool Terminou { get; private set; }

    /// <summary>Verdadeiro enquanto o jogador está sem controle: em uma tela ou no susto.</summary>
    public bool JogadorPausado { get; private set; }

    private void Awake()
    {
        posicaoDoQuarto = transform.position;
        rotacaoDoQuarto = transform.rotation;
        DiasRestantes = diasParaFugir;
    }

    /// <summary>Tira ou devolve o controle do jogador.</summary>
    public void PausarJogador(bool pausar)
    {
        JogadorPausado = pausar;
        foreach (Behaviour componente in desligarNoFim) componente.enabled = !pausar;
    }

    /// <summary>O jogador saiu da casa.</summary>
    public void Vencer()
    {
        // Quem já foi pego não escapa no meio do susto.
        if (Terminou || JogadorPausado) return;
        Terminou = true;
        telas.MostrarVitoria();
    }

    /// <summary>O jogador foi pego. Se ainda houver dias, ele acorda no quarto e a função recebida é chamada.</summary>
    public void PerderUmDia(Action depoisDeAcordar)
    {
        if (Terminou) return;
        Terminou = true;
        DiasRestantes--;

        if (DiasRestantes <= 0) telas.MostrarDerrota(diasParaFugir);
        else telas.MostrarDesmaio(DiasRestantes, () => Acordar(depoisDeAcordar));
    }

    private void Acordar(Action depoisDeAcordar)
    {
        Terminou = false;
        GetComponent<JogadorPrimeiraPessoa>().Teletransportar(posicaoDoQuarto, rotacaoDoQuarto);
        GetComponentInChildren<Lanterna>().GarantirCarga(cargaMinimaAoAcordar);
        hud.MostrarMensagem(DiasRestantes == 1 ? "Último dia" : "Faltam " + DiasRestantes + " dias");
        depoisDeAcordar();
        Acordou?.Invoke();
    }
}

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sorteia o código do cofre e os lugares da casa onde os números estão pintados, e escreve as pistas nas folhas.
/// A cada vez que o jogador desmaia, sorteia tudo de novo e espalha as folhas e as pilhas.
/// No primeiro dia, folhas e pilhas ficam onde foram colocadas na cena.
/// Os lugares possíveis são objetos vazios que podem ser movidos na cena: Lugares > cômodo > ponto.
/// Cada cômodo recebe no máximo uma folha, uma pilha e um número.
/// </summary>
public class SorteioDaPartida : MonoBehaviour
{
    [SerializeField] private Cofre cofre;
    [SerializeField] private FimDeJogo fim;
    [Tooltip("Os quatro números que brilham no escuro.")]
    [SerializeField] private MarcaNoEscuro[] marcas;
    [Tooltip("Lugares dos números: Lugares > cômodo > ponto com LugarDoNumero.")]
    [SerializeField] private Transform lugaresDosNumeros;

    [Header("Mudam de lugar a cada desmaio")]
    [Tooltip("Na ordem dos números: a primeira folha fala do primeiro número. A pista entra onde o texto tem {pista}.")]
    [SerializeField] private Transform[] folhas;
    [SerializeField] private Transform lugaresDasFolhas;
    [SerializeField] private Transform[] pilhas;
    [SerializeField] private Transform lugaresDasPilhas;

    // Dois lugares mais perto do que isto contam como o mesmo.
    private const float MesmoLugar = 0.4f;

    private readonly int[] codigo = new int[4];
    private readonly LugarDoNumero[] lugares = new LugarDoNumero[4];
    private string[] textos;

    private void Start()
    {
        fim.Acordou += ComecarOutroDia;
        textos = new string[folhas.Length];
        for (int i = 0; i < folhas.Length; i++) textos[i] = folhas[i].GetComponent<Nota>().Texto;
        SortearNumeros();
    }

    private void OnDestroy()
    {
        if (fim != null) fim.Acordou -= ComecarOutroDia;
    }

    private void ComecarOutroDia()
    {
        // Com o cofre aberto, o código não serve para mais nada.
        if (!cofre.Aberto) SortearNumeros();
        Espalhar(folhas, lugaresDasFolhas);
        Espalhar(pilhas, lugaresDasPilhas);
    }

    private void SortearNumeros()
    {
        SortearCodigo();
        SortearLugares();
        for (int i = 0; i < folhas.Length; i++)
            folhas[i].GetComponent<Nota>().Texto = textos[i].Replace("{pista}", lugares[i].Pista(i + 1));
    }

    /// <summary>Cada número vai para um cômodo diferente, e nenhum fica onde estava.</summary>
    private void SortearLugares()
    {
        var comodos = new List<Transform>();
        foreach (Transform comodo in lugaresDosNumeros) comodos.Add(comodo);

        foreach (MarcaNoEscuro marca in marcas)
        {
            int numero = marca.Ordem - 1;
            LugarDoNumero antes = lugares[numero];
            var livres = new List<LugarDoNumero>();
            foreach (Transform comodo in comodos)
            {
                var pontos = new List<LugarDoNumero>(comodo.GetComponentsInChildren<LugarDoNumero>());
                pontos.Remove(antes);
                // Um por cômodo na urna: ter mais pontos não dá mais chance ao cômodo.
                if (pontos.Count > 0) livres.Add(pontos[Random.Range(0, pontos.Count)]);
            }
            LugarDoNumero novo = livres[Random.Range(0, livres.Count)];
            lugares[numero] = novo;
            comodos.Remove(novo.transform.parent);
            marca.transform.SetPositionAndRotation(novo.transform.position, novo.transform.rotation);
            marca.transform.localScale = novo.transform.localScale;
        }
    }

    /// <summary>Todos os números mudam. O zero fica de fora, porque é onde os rolos começam.</summary>
    private void SortearCodigo()
    {
        for (int i = 0; i < codigo.Length; i++)
        {
            int novo = Random.Range(1, 10);
            if (novo == codigo[i]) novo = novo % 9 + 1;
            codigo[i] = novo;
        }
        cofre.TrocarCodigo(codigo);
        foreach (MarcaNoEscuro marca in marcas) marca.Escrever(codigo[marca.Ordem - 1]);
    }

    private static void Espalhar(Transform[] itens, Transform lugares)
    {
        var comodos = new List<Transform>();
        foreach (Transform comodo in lugares)
        {
            if (comodo.childCount > 0) comodos.Add(comodo);
        }

        foreach (Transform item in itens)
        {
            if (item == null || comodos.Count == 0) continue;
            int sorteado = Random.Range(0, comodos.Count);
            Transform ponto = SortearPonto(comodos[sorteado], item.position);
            if (ponto == null)
            {
                // O único lugar deste cômodo é onde o item já estava: vale o cômodo seguinte.
                sorteado = (sorteado + 1) % comodos.Count;
                ponto = SortearPonto(comodos[sorteado], item.position);
                if (ponto == null) continue;
            }
            comodos.RemoveAt(sorteado);
            item.SetPositionAndRotation(ponto.position, ponto.rotation);
            item.gameObject.SetActive(true); // as pilhas usadas voltam
        }
    }

    /// <summary>Um ponto do cômodo, diferente de onde o item está. Nulo quando não há outro.</summary>
    private static Transform SortearPonto(Transform comodo, Vector3 lugarAtual)
    {
        int primeiro = Random.Range(0, comodo.childCount);
        for (int i = 0; i < comodo.childCount; i++)
        {
            Transform ponto = comodo.GetChild((primeiro + i) % comodo.childCount);
            if (Vector3.Distance(ponto.position, lugarAtual) > MesmoLugar) return ponto;
        }
        return null;
    }

    private void OnDrawGizmos()
    {
        Desenhar(lugaresDasFolhas, new Color(1f, 0.9f, 0.5f));
        Desenhar(lugaresDasPilhas, new Color(0.3f, 0.9f, 0.4f));
    }

    private static void Desenhar(Transform lugares, Color cor)
    {
        if (lugares == null) return;
        Gizmos.color = cor;
        foreach (Transform comodo in lugares)
            foreach (Transform ponto in comodo)
                Gizmos.DrawWireSphere(ponto.position, 0.15f);
    }
}

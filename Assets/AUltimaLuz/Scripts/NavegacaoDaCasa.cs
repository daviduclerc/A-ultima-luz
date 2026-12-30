using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Calcula por onde a entidade pode andar quando o jogo começa, a partir dos colisores da casa.
/// Assim, mudar paredes e móveis na cena já muda o caminho dela, sem precisar fazer Bake.
/// </summary>
public static class NavegacaoDaCasa
{
    private static NavMeshDataInstance atual;

    public static void Montar(float raio, float altura)
    {
        if (atual.valid) atual.Remove();

        var area = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(200f, 3f, 200f));
        var fontes = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(area, ~0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), fontes);
        fontes.RemoveAll(DeveIgnorar);

        Bounds casa = CalcularLimites(fontes);
        NavMeshBuildSettings ajustes = NavMesh.GetSettingsByID(0);
        ajustes.agentRadius = raio;
        ajustes.agentHeight = altura;
        ajustes.agentClimb = 0.2f;
        ajustes.overrideVoxelSize = true; // detalhe fino, para os vãos das portas não sumirem
        ajustes.voxelSize = 0.05f;
        atual = NavMesh.AddNavMeshData(NavMeshBuilder.BuildNavMeshData(ajustes, fontes, casa, Vector3.zero, Quaternion.identity));
    }

    /// <summary>Portas, itens e o jogador não fazem parte do chão nem das paredes. O armário é um móvel e conta.</summary>
    private static bool DeveIgnorar(NavMeshBuildSource fonte)
    {
        if (!(fonte.component is Collider colisor)) return false;
        if (colisor.isTrigger || colisor is CharacterController) return true;
        IInteragivel peca = colisor.GetComponentInParent<IInteragivel>();
        return peca != null && !(peca is Armario);
    }

    private static Bounds CalcularLimites(List<NavMeshBuildSource> fontes)
    {
        var limites = new Bounds();
        bool primeiro = true;
        foreach (NavMeshBuildSource fonte in fontes)
        {
            if (!(fonte.component is Collider colisor)) continue;
            if (primeiro) limites = colisor.bounds;
            else limites.Encapsulate(colisor.bounds);
            primeiro = false;
        }
        limites.Expand(1f);
        return limites;
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Fotografa os cômodos com a visão do jogador e anota peças quebradas, sem mudar a cena.
/// As fotos vão para a pasta Logs/Casa do projeto. Roda uma vez quando a casa nova abre e pelo menu.
/// </summary>
[InitializeOnLoad]
public static class FotografarCasa
{
    private const string Cena = "Assets/AUltimaLuz/Casa.unity";
    private const string Chave = "AUltimaLuz.FotosDaCasa9";
    private const string Pasta = "Logs/Casa";
    private static double quando;

    private static readonly (string nome, Vector3 lugar, float giro, float inclinacao)[] Fotos =
    {
        ("corredor", new Vector3(1.2f, 1.65f, 10.2f), 88f, 3f),
        ("sala", new Vector3(15.9f, 1.65f, 19.9f), 222f, 9f),
        ("cozinha", new Vector3(6.6f, 1.65f, 14f), 318f, 9f),
        ("quarto", new Vector3(5.6f, 1.65f, 6.4f), 222f, 8f),
        ("porta", new Vector3(24.6f, 1.65f, 9.4f), 80f, 3f),
        ("banheiro", new Vector3(9.2f, 1.65f, 7.4f), 183f, 12f),
        ("escritorio", new Vector3(21.6f, 1.65f, 14.2f), 35f, 6f),
        ("sofa", new Vector3(13.6f, 1.6f, 18.3f), 183f, 22f),
        ("chave", new Vector3(26.45f, 1.15f, 20.1f), 0f, 50f),
        ("janela-quarto", new Vector3(1.83f, 1.55f, 3.85f), 261.9f, 1f),
        ("janela-banheiro", new Vector3(10.45f, 1.55f, 1.83f), 188.1f, 1f),
        ("janela-deposito", new Vector3(15.75f, 1.55f, 1.83f), 171.9f, 1f),
        ("janela-hospedes", new Vector3(24.85f, 1.55f, 1.83f), 188.1f, 1f),
        ("janela-corredor", new Vector3(1.83f, 1.55f, 10.25f), 261.9f, 1f),
        ("janela-cozinha", new Vector3(1.83f, 1.55f, 18.55f), 278.1f, 1f),
        ("janela-sala1", new Vector3(16.85f, 1.55f, 19.17f), -8.1f, 1f),
        ("janela-sala2", new Vector3(9.95f, 1.55f, 19.17f), 8.1f, 1f),
        ("janela-escritorio", new Vector3(24.25f, 1.55f, 19.17f), -8.1f, 1f),
        ("cofre", new Vector3(26.2f, 1.6f, 18.75f), 26f, 21f),
        ("geladeira", new Vector3(1.75f, 1.65f, 18.5f), 346f, 9f),
        // As que começam com "escuro" são tiradas com a lanterna apagada, para ver os números que brilham.
        ("escuro-geladeira", new Vector3(1.75f, 1.65f, 18.5f), 346f, 9f),
        ("escuro-quarto", new Vector3(2.6f, 1.65f, 3.6f), 201f, 0f),
        ("escuro-hospedes", new Vector3(25.4f, 1.6f, 2f), 90f, 0f),
        ("escuro-sala", new Vector3(13.5f, 1.6f, 18.3f), 0f, 18f),
        // De perto, do lugar em que o jogador se abaixa e com a luz do cofre acesa.
        ("escuro-cofre", Vector3.zero, 0f, 0f),
        ("cama", new Vector3(2.6f, 1.55f, 1.9f), 222f, 30f),
        ("hall", new Vector3(29f, 1.65f, 10f), 90f, 2f),
    };

    static FotografarCasa()
    {
        quando = EditorApplication.timeSinceStartup + 6.0;
        EditorApplication.update += Checar;
    }

    private static void Checar()
    {
        if (EditorApplication.timeSinceStartup < quando) return;
        quando = EditorApplication.timeSinceStartup + 3.0;
        if (SessionState.GetBool(Chave, false)) { EditorApplication.update -= Checar; return; }
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (SceneManager.GetActiveScene().path != Cena || GameObject.Find("Acabamentos (rodapes, sancas e vigas)") == null) return;
        SessionState.SetBool(Chave, true);
        Fotografar();
    }

    [MenuItem("A Última Luz/Fotografar os cômodos")]
    private static void Fotografar()
    {
        Directory.CreateDirectory(Pasta);
        File.WriteAllText(Pasta + "/relatorio.txt", Conferir());

        var objeto = new GameObject("Foto") { hideFlags = HideFlags.HideAndDontSave };
        var foco = new GameObject("Foco") { hideFlags = HideFlags.HideAndDontSave };
        var tela = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var imagem = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            var camera = objeto.AddComponent<Camera>();
            camera.fieldOfView = 65f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.targetTexture = tela;
            camera.enabled = false;
            objeto.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;

            foco.transform.SetParent(objeto.transform);
            foco.transform.localPosition = new Vector3(0.2f, -0.2f, 0.1f);
            var luz = foco.AddComponent<Light>();
            Light lanterna = AcharLanterna();
            if (lanterna != null) EditorUtility.CopySerialized(lanterna, luz);
            luz.enabled = true;
            bool acesa = lanterna != null && lanterna.enabled;
            if (acesa) lanterna.enabled = false;

            foreach (var foto in Fotos)
            {
                objeto.transform.SetPositionAndRotation(foto.lugar, Quaternion.Euler(foto.inclinacao, foto.giro, 0f));
                luz.enabled = !foto.nome.StartsWith("escuro");
                Light luzDoCofre = null;
                if (foto.nome == "escuro-cofre")
                {
                    var cofre = Object.FindAnyObjectByType<Cofre>();
                    if (cofre == null) continue;
                    Transform olhar = cofre.transform.Find("Olhar");
                    objeto.transform.SetPositionAndRotation(olhar.position, olhar.rotation);
                    luzDoCofre = cofre.transform.Find("Luz de uso").GetComponent<Light>();
                    luzDoCofre.enabled = true;
                }
                camera.Render();
                camera.Render(); // a primeira passada prepara os shaders e as sombras
                if (luzDoCofre != null) luzDoCofre.enabled = false;
                RenderTexture.active = tela;
                imagem.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                imagem.Apply();
                File.WriteAllBytes($"{Pasta}/{foto.nome}.png", imagem.EncodeToPNG());
            }
            if (acesa) lanterna.enabled = true;
        }
        finally
        {
            RenderTexture.active = null;
            Object.DestroyImmediate(foco);
            Object.DestroyImmediate(objeto);
            Object.DestroyImmediate(tela);
            Object.DestroyImmediate(imagem);
        }
        Debug.Log("Fotos dos cômodos salvas em " + Pasta);
    }

    private static Light AcharLanterna()
    {
        foreach (GameObject raiz in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var lanterna = raiz.GetComponentInChildren<Lanterna>(true);
            if (lanterna == null) continue;
            foreach (Light luz in raiz.GetComponentsInChildren<Light>(true))
                if (luz.type == LightType.Spot) return luz;
        }
        return null;
    }

    private static string Conferir()
    {
        var texto = new StringBuilder();
        int malhas = 0, triangulos = 0;
        var problemas = new HashSet<string>();
        foreach (GameObject raiz in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (MeshFilter filtro in raiz.GetComponentsInChildren<MeshFilter>(true))
            {
                string nome = raiz.name + "/" + filtro.name;
                if (filtro.sharedMesh == null) { problemas.Add("sem malha: " + nome); continue; }
                malhas++;
                for (int i = 0; i < filtro.sharedMesh.subMeshCount; i++) triangulos += (int)filtro.sharedMesh.GetIndexCount(i) / 3;
                var desenho = filtro.GetComponent<MeshRenderer>();
                if (desenho == null) continue;
                if (desenho.sharedMaterials.Length != filtro.sharedMesh.subMeshCount) problemas.Add($"materiais {desenho.sharedMaterials.Length} x partes {filtro.sharedMesh.subMeshCount}: {nome}");
                foreach (Material material in desenho.sharedMaterials)
                    if (material == null || material.shader == null || material.shader.name.Contains("Error")) problemas.Add("sem material: " + nome);
            }
        }
        Object[] modelos = AssetDatabase.LoadAllAssetsAtPath("Assets/AUltimaLuz/Cenario/Moveis.fbx");
        foreach (Object parte in modelos)
        {
            var malha = parte as Mesh;
            if (malha != null) texto.AppendLine($"{malha.name} centro {malha.bounds.center} tamanho {malha.bounds.size}");
        }
        string lista = string.Join("\n", problemas);
        texto.Insert(0, $"malhas {malhas}, triangulos {triangulos}, problemas {problemas.Count}\n{lista}\n\n");
        return texto.ToString();
    }
}

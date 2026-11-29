#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class LocalVolumetricFogMenu
{
    const string Folder  = "Assets/LocalVolumetricFog";
    const string MatPath = Folder + "/LocalVolumetricFog.mat";

    [InitializeOnLoadMethod]
    static void Loaded()
    {
        Debug.Log("[Neblina] Menu carregado: use Tools > Neblina.");
    }

    [MenuItem("Tools/Neblina/Criar Neblina Local")]
    static void CreateFromTools() => Create(new MenuCommand(null));

    [MenuItem("Tools/Neblina/Criar Torus no Selecionado")]
    static void CreateTorusOnSelected()
    {
        var parent = Selection.activeGameObject;
        if (parent == null)
        {
            EditorUtility.DisplayDialog("Neblina", "Selecione o personagem na Hierarchy primeiro.", "OK");
            return;
        }

        Create(new MenuCommand(parent));
        var fog = Selection.activeGameObject;
        if (fog == null || fog == parent) return;

        fog.name = "Neblina Torus";
        fog.transform.localPosition = Vector3.zero;
        Undo.AddComponent<FogTorus>(fog);
    }

    [MenuItem("GameObject/Effects/Neblina Volumetrica Local", false, 10)]
    static void Create(MenuCommand cmd)
    {
        var mat = GetOrCreateMaterial();
        if (mat == null) return;

        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Neblina Local";
        Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        go.transform.localScale = new Vector3(10f, 3f, 10f);

        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;

        GameObjectUtility.SetParentAndAlign(go, cmd.context as GameObject);
        if (cmd.context == null && SceneView.lastActiveSceneView != null)
            go.transform.position = SceneView.lastActiveSceneView.pivot;

        Undo.RegisterCreatedObjectUndo(go, "Criar Neblina Local");
        Selection.activeObject = go;
    }

    static Material GetOrCreateMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat != null) return mat;

        var shader = Shader.Find("Custom/LocalVolumetricFog");
        if (shader == null)
        {
            Debug.LogError("Shader 'Custom/LocalVolumetricFog' não encontrado. Importe o LocalVolumetricFog.shader no projeto.");
            return null;
        }

        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder("Assets", "LocalVolumetricFog");
            AssetDatabase.Refresh();
        }

        // Caminho sempre com extensão .mat
        string path = System.IO.Path.ChangeExtension(MatPath, ".mat").Replace('\\', '/');
        path = AssetDatabase.GenerateUniqueAssetPath(path);

        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        AssetDatabase.SaveAssets();
        Debug.Log("Material da neblina criado em: " + path, mat);
        return mat;
    }
}
#endif

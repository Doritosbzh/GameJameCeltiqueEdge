using UnityEngine;

/// <summary>
/// Les Gizmos n'existent que dans l'éditeur : ce petit utilitaire crée de vrais LineRenderer
/// (visibles dans un build) avec un shader toujours inclus dans le build ("Sprites/Default").
/// </summary>
public static class RuntimeLines
{
    private static Material material;

    public static Material Material
    {
        get
        {
            if (material == null)
            {
                Shader shader = Shader.Find("Sprites/Default");   // dans "Always Included Shaders" : jamais retiré du build
                material = new Material(shader) { name = "RuntimeLines" };
            }
            return material;
        }
    }

    /// <summary>Crée un LineRenderer en coordonnées monde, sans ombre, couleur unie.</summary>
    public static LineRenderer Create(Transform parent, string name)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.sharedMaterial = Material;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;
        lr.textureMode = LineTextureMode.Stretch;
        return lr;
    }

    public static void SetColor(LineRenderer lr, Color c)
    {
        lr.startColor = c;
        lr.endColor = c;
    }
}

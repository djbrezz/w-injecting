using UnityEngine;

namespace WInjecting.Core;

internal static class Gfx
{
    private static Shader? shader;
    private static Shader? depthShader;
    private static bool depthLogged;

    public static Material Material(Color c)
    {

        if (shader == null) shader = Shader.Find("GUI/Text Shader");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");

        Material m = new Material(shader);
        m.color = c;
        return m;
    }

    public static Material? DepthMaterial(Color c)
    {
        if (depthShader == null) depthShader = Shader.Find("Sprites/Default");
        if (depthShader == null) depthShader = Shader.Find("UI/Default");
        if (depthShader == null) depthShader = Shader.Find("Universal Render Pipeline/Unlit");

        if (!depthLogged)
        {
            depthLogged = true;
            Debug.Log("[w injecting] depth shader: " + (depthShader != null ? depthShader.name : "none found"));
        }
        if (depthShader == null) return null;

        Material m = new Material(depthShader);
        m.color = c;
        return m;
    }
}

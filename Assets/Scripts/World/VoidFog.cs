using UnityEngine;

// 2026-12-05 — névoa do The Void: um retângulo que acompanha a câmera com o material do shader
// MonsterLLC/Weather/VoidFog (Assets/Shaders/Weather/VoidFog.shader). Toda a forma/animação vem do shader (presa ao
// mundo, pixelada); este componente só cobre a tela. Usa o material COMPARTILHADO: mexer no material
// (Assets/Shaders/Weather/VoidFog.mat) durante o Play muda a névoa na hora. Criado em runtime pelo WeatherEffects.
public class VoidFog : MonoBehaviour
{
    private SpriteRenderer quad;
    private Texture2D texture;
    private Sprite sprite;

    public static VoidFog Create(Transform parent, Material material, string sortingLayer, int sortingOrder)
    {
        var go = new GameObject("Void_Fog");
        go.transform.SetParent(parent, false);
        var fog = go.AddComponent<VoidFog>();
        fog.texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        fog.texture.SetPixel(0, 0, Color.white);
        fog.texture.Apply();
        fog.sprite = Sprite.Create(fog.texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        fog.quad = go.AddComponent<SpriteRenderer>();
        fog.quad.sprite = fog.sprite;
        fog.quad.sharedMaterial = material;
        fog.quad.sortingLayerName = sortingLayer;
        fog.quad.sortingOrder = sortingOrder;
        return fog;
    }

    public void Tick(Camera cam)
    {
        if (cam == null) return;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
        transform.localScale = new Vector3(halfW * 2f + 2f, halfH * 2f + 2f, 1f);
    }

    private void OnDestroy()
    {
        Release(sprite);
        Release(texture);
    }

    private static void Release(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }
}

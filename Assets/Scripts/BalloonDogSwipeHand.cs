using UnityEngine;
using UnityEngine.UI;

// A small white glove drawn in the same canvas as the tutorial.
public sealed class BalloonDogSwipeHand : MaskableGraphic
{
    private static readonly Color32 Ink = new Color32(5, 57, 124, 255);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        DrawGlove(mesh, 4f, Ink);
        DrawGlove(mesh, 0f, Color.white);
        Capsule(mesh, 0, 8, 0, 0, 1.6f, Ink);
        Capsule(mesh, 16, 4, 16, -3, 1.6f, Ink);
        Capsule(mesh, 31, -1, 31, -6, 1.6f, Ink);
        Capsule(mesh, -5, -40, 26, -40, 11, Ink);
        Capsule(mesh, -5, -40, 26, -40, 7, new Color32(69, 226, 255, 255));
    }

    private void DrawGlove(VertexHelper mesh, float border, Color tint)
    {
        Capsule(mesh, -10, 40, -10, -13, 9 + border, tint);
        Capsule(mesh, 8, 10, 8, -14, 9 + border, tint);
        Capsule(mesh, 24, 6, 24, -14, 8 + border, tint);
        Capsule(mesh, 38, 0, 37, -13, 7 + border, tint);
        Capsule(mesh, -34, -3, -7, -27, 9 + border, tint);
        Capsule(mesh, 1, -15, 22, -15, 21 + border, tint);
    }

    private void Capsule(VertexHelper mesh, float x1, float y1, float x2, float y2, float radius, Color tint)
    {
        Vector2 a = new Vector2(x1, y1);
        Vector2 b = new Vector2(x2, y2);
        float angle = Mathf.Atan2(y2 - y1, x2 - x1) + Mathf.PI * .5f;
        float scale = rectTransform.rect.height / 108f;
        int center = mesh.currentVertCount;
        mesh.AddVert((a + b) * (.5f * scale), tint, Vector2.zero);
        const int segments = 12;
        for (int i = 0; i < 2 * (segments + 1); i++)
        {
            float theta = angle + (i - i / (segments + 1)) * Mathf.PI / segments;
            Vector2 end = i <= segments ? a : b;
            Vector2 point = end + radius * new Vector2(Mathf.Cos(theta), Mathf.Sin(theta));
            mesh.AddVert(point * scale, tint, Vector2.zero);
            if (i > 0) mesh.AddTriangle(center, center + i + 1, center + i);
        }
        mesh.AddTriangle(center, center + 1, mesh.currentVertCount - 1);
    }
}

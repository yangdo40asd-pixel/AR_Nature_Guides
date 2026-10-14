using UnityEngine;
using UnityEngine.UI;

/// <summary>텍스처 생성 없이 점, 별, 음성 파동을 그리는 재사용 UI 도형.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CharacterEffectGraphic : MaskableGraphic
{
    public enum Shape { Dot, Star, Wave }
    public Shape Symbol { get; set; }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 center = rectTransform.rect.center;
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
        if (Symbol == Shape.Wave)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = center.x + (i - 1) * radius * 0.7f;
                float halfHeight = radius * (i == 1 ? 1f : 0.55f);
                int first = vh.currentVertCount;
                vh.AddVert(new Vector3(x - radius * 0.12f, center.y - halfHeight), color, Vector2.zero);
                vh.AddVert(new Vector3(x - radius * 0.12f, center.y + halfHeight), color, Vector2.zero);
                vh.AddVert(new Vector3(x + radius * 0.12f, center.y + halfHeight), color, Vector2.zero);
                vh.AddVert(new Vector3(x + radius * 0.12f, center.y - halfHeight), color, Vector2.zero);
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }
            return;
        }
        int sides = Symbol == Shape.Star ? 8 : 20;
        vh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            float r = radius * (Symbol == Shape.Star && i % 2 != 0 ? 0.25f : 1f);
            vh.AddVert(center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * r, color, Vector2.zero);
            if (i > 0)
                vh.AddTriangle(0, i, i + 1);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>텍스처 없이 캐릭터 상태를 나타내는 도형을 그린다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CharacterEffectGraphic : MaskableGraphic
{
    public enum Shape { Dot, Star, Wave, Question, Leaf }
    private static readonly Vector2[] QuestionPath = CreateQuestionPath();
    public Shape Symbol { get; set; }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 center = rectTransform.rect.center;
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
        if (Symbol == Shape.Question)
        {
            var outline = new Color(.29f, .15f, .075f, color.a);
            Vector2 dot = center + new Vector2(-.025f, -.69f) * radius;
            DrawQuestionStroke(vh, center, radius, .18f, outline);
            Disc(vh, dot, radius * .19f, outline);
            DrawQuestionStroke(vh, center, radius, .10f, color);
            Disc(vh, dot, radius * .115f, color);
            return;
        }
        if(Symbol==Shape.Leaf)
        {
            vh.AddVert(center,color,Vector2.zero);
            for(int i=0;i<=20;i++)
            {
                float a=i*Mathf.PI*2/20;
                Vector2 p=center+new Vector2(Mathf.Sin(a)*Mathf.Abs(Mathf.Sin(a))*radius*.65f,Mathf.Cos(a)*radius);
                vh.AddVert(p,color,Vector2.zero);if(i>0)vh.AddTriangle(0,i,i+1);
            }
            return;
        }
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
    private static void Disc(VertexHelper vh, Vector2 center, float radius, Color tint)
    {
        const int sides = 24;
        int first = vh.currentVertCount;
        vh.AddVert(center, tint, Vector2.zero);
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * Mathf.PI * 2f / sides;
            vh.AddVert(center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius, tint, Vector2.zero);
            if (i > 0) vh.AddTriangle(first, first + i, first + i + 1);
        }
    }

    private static Vector2[] CreateQuestionPath()
    {
        const int segments = 12;
        var path = new Vector2[segments * 2 + 1];
        var turn = new Vector2(.49f, .51f);
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            path[i] = Cubic(new Vector2(-.46f, .43f), new Vector2(-.36f, .86f), new Vector2(.38f, .94f), turn, t);
            path[i + segments] = Cubic(turn, new Vector2(.60f, .08f), new Vector2(-.025f, .16f), new Vector2(-.025f, -.28f), t);
        }
        return path;
    }

    private static Vector2 Cubic(Vector2 start, Vector2 firstControl, Vector2 secondControl, Vector2 end, float t)
    {
        float u = 1f - t;
        return start * (u * u * u) + firstControl * (3f * u * u * t) +
            secondControl * (3f * u * t * t) + end * (t * t * t);
    }

    private static void DrawQuestionStroke(VertexHelper vh, Vector2 center, float radius, float width, Color tint)
    {
        float halfWidth = width * radius;
        int first = vh.currentVertCount;
        int last = QuestionPath.Length - 1;
        for (int i = 0; i <= last; i++)
        {
            Vector2 tangent = QuestionPath[Mathf.Min(i + 1, last)] - QuestionPath[Mathf.Max(i - 1, 0)];
            Vector2 normal = new Vector2(-tangent.y, tangent.x).normalized * halfWidth;
            Vector2 point = center + QuestionPath[i] * radius;
            vh.AddVert(point - normal, tint, Vector2.zero);
            vh.AddVert(point + normal, tint, Vector2.zero);
            if (i == 0) continue;
            int left = first + 2 * (i - 1);
            vh.AddTriangle(left, left + 1, left + 3);
            vh.AddTriangle(left, left + 3, left + 2);
        }
        Disc(vh, center + QuestionPath[0] * radius, halfWidth, tint);
        Disc(vh, center + QuestionPath[last] * radius, halfWidth, tint);
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>텍스처 생성 없이 점, 별, 음성 파동을 그리는 재사용 UI 도형.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CharacterEffectGraphic : MaskableGraphic
{
    public enum Shape { Dot, Star, Wave, Question, Leaf }
    public Shape Symbol { get; set; }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Vector2 center = rectTransform.rect.center;
        float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
        if(Symbol==Shape.Question)
        {
            // A thick curved hook and a round dot; no font/texture dependency.
            for(int i=0;i<12;i++)
            {
                float a=Mathf.Lerp(-.3f,Mathf.PI*1.25f,i/12f),b=Mathf.Lerp(-.3f,Mathf.PI*1.25f,(i+1)/12f);
                Vector2 p=center+new Vector2(Mathf.Cos(a)*radius*.65f,Mathf.Sin(a)*radius*.65f+radius*.3f);
                Vector2 q=center+new Vector2(Mathf.Cos(b)*radius*.65f,Mathf.Sin(b)*radius*.65f+radius*.3f);
                Quad(vh,p,q,radius*.16f);
            }
            Quad(vh,center+new Vector2(-radius*.45f,-radius*.15f),center+new Vector2(0,-radius*.5f),radius*.16f);
            Quad(vh,center+new Vector2(0,-radius*.85f),center+new Vector2(0,-radius*.75f),radius*.19f);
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
    private void Quad(VertexHelper vh,Vector2 p,Vector2 q,float halfWidth)
    {
        Vector2 d=q-p;Vector2 n=new Vector2(-d.y,d.x).normalized*halfWidth;int first=vh.currentVertCount;
        vh.AddVert(p-n,color,Vector2.zero);vh.AddVert(p+n,color,Vector2.zero);vh.AddVert(q+n,color,Vector2.zero);vh.AddVert(q-n,color,Vector2.zero);
        vh.AddTriangle(first,first+1,first+2);vh.AddTriangle(first,first+2,first+3);
    }
}

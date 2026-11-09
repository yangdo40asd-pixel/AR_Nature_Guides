using UnityEngine;
using YOLOParsing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class DetectionChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new InvalidOperationException("FAIL detection: " + label); count++; }
        BoundingBoxPrediction P(float x, float y, float w, float h, float score = .9f, int type = 0) =>
            new BoundingBoxPrediction { rect = new Rect(x,y,w,h), confidence = score, classIndex = type, maskWeights = new[] { score } };
        var first = P(10, 10, 100, 100);
        var duplicate = P(12, 12, 100, 100, .8f);
        var secondFlower = P(250, 250, 100, 100, .7f);
        var selected = NatureDetectionPolicy.Suppress(new[] { duplicate, secondFlower, first });
        Check(selected.Count == 2 && selected[0].confidence == first.confidence && selected[1].rect.x == 250,
            "same flower proposals suppressed; separate flower retained; scores sorted");
        Check(ReferenceEquals(selected[0].maskWeights, first.maskWeights), "original coefficients and prediction stay connected");
        Check(NatureDetectionPolicy.Suppress(new[] { first, P(10,10,100,100,.8f,1) }).Count == 2, "different classes remain distinct");
        var equal = P(10,10,100,100);
        Check(ReferenceEquals(NatureDetectionPolicy.Suppress(new[] { first, equal })[0].maskWeights, first.maskWeights),
            "score ties resolve deterministically by source order");
        Check(NatureDetectionPolicy.IntersectionOverUnion(first.rect,first.rect) == 1 &&
            NatureDetectionPolicy.IntersectionOverUnion(first.rect,secondFlower.rect) == 0, "IoU identical and disjoint boundaries");
        Check(NatureDetectionPolicy.Suppress(new[] { first, equal },1).Count == 2 &&
            NatureDetectionPolicy.Suppress(new[] { first, duplicate },float.NaN).Count == 1, "IoU strict threshold and invalid setting fallback");
        Check(NatureDetectionPolicy.Suppress(null).Count == 0 && NatureDetectionPolicy.Suppress(Array.Empty<BoundingBoxPrediction>()).Count == 0 &&
            NatureDetectionPolicy.Suppress(new[] { first },maximum:0).Count == 0, "null empty and zero-cap safe");
        var invalid = new[] { P(0,0,0,20), P(0,0,-1,20), P(float.NaN,0,10,10), P(0,float.PositiveInfinity,10,10),
            P(0,0,10,10,float.NaN), P(0,0,10,10,float.PositiveInfinity), P(0,0,10,10,-.5f), P(0,0,10,10,1.1f), P(0,0,10,10,.9f,-1) };
        Check(NatureDetectionPolicy.Suppress(invalid).Count == 0, "invalid rectangles classes and confidence rejected");
        var many = Enumerable.Range(0,30).Select(i=>P(i*21,0,20,20)).ToList();
        Check(NatureDetectionPolicy.Suppress(many).Count == NatureDetectionPolicy.MaximumDetections,
            "dense results bounded without changing confidence threshold");
        foreach (var photo in new[] { new Rect(0,0,1080,1920),new Rect(0,336,1080,1440),
            new Rect(300,0,400,1920),new Rect(0,600,1080,540),new Rect(0,0,1536,2048) })
        {
            Check(NatureDetectionPolicy.TryProject(new Rect(0,0,640,640),photo,out var full) &&
                full.x==photo.x && full.y==photo.y && full.width==photo.width && full.height==photo.height,
                "whole model maps exactly to actual photo rectangle");
            Check(NatureDetectionPolicy.TryProject(new Rect(0,0,320,320),photo,out var quarter) &&
                quarter.x==photo.x && quarter.y==photo.y+photo.height/2 && quarter.width==photo.width/2,
                "model top-left quarter flips vertical origin correctly");
            Check(NatureDetectionPolicy.TryProject(new Rect(-100,-100,200,200),photo,out var clipped) &&
                clipped.x==photo.x && clipped.y+clipped.height<=photo.y+photo.height+.001f && clipped.width<=photo.width,
                "off-image proposal clips instead of shifting geometry");
            foreach (float scale in new[] { .3f,1f,2f })
            foreach (var box in new[] { new Rect(photo.x,photo.y,50,50),new Rect(photo.x+photo.width-20,photo.y+photo.height-20,20,20) })
                Check(NatureDetectionPolicy.TryBadge(box,photo,scale,out var badge) && badge.x>=photo.x && badge.y>=photo.y &&
                    badge.x+badge.width<=photo.x+photo.width+.001f && badge.y+badge.height<=photo.y+photo.height+.001f,
                    "badge fits photo at both edges under canvas scaling");
        }
        Check(!NatureDetectionPolicy.TryProject(new Rect(641,0,10,10),new Rect(0,0,1080,1920),out _) &&
            !NatureDetectionPolicy.TryProject(first.rect,new Rect(0,0,0,100),out _), "off-image and unavailable photo do not draw");
        Check(!NatureDetectionPolicy.TryBadge(first.rect,new Rect(0,0,20,20),1,out _) &&
            !NatureDetectionPolicy.TryBadge(first.rect,first.rect,0,out _), "insufficient label space omitted safely");
        string Method(string file,string name) => CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root,"Assets/script",file+".cs")))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m=>m.Identifier.ValueText==name).ToString();
        Check(Method("YOLOOutputParser","ParseOutputs").Contains("NatureDetectionPolicy.Suppress(predictions)"), "NMS on shared inference return path");
        Check(Method("YOLOVisualizer","TryGetPhotoBounds").Contains("TryGetPreviewScreenRect") &&
            Method("YOLOVisualizer","Spawn2DScreenBox").Contains("NatureDetectionPolicy.TryProject") &&
            Method("YOLOVisualizer","Spawn2DScreenBox").Contains("NatureDetectionPolicy.TryBadge"), "rendering calls tested shared geometry");
        Check(!Method("YOLOVisualizer","Spawn2DScreenBox").Contains("🌼") &&
            Method("YOLOVisualizer","Update").Contains("lastBoxScreenSize") &&
            Method("YOLOVisualizer","ClearActiveUI").Contains("displayedPredictions = null"), "emoji removed resize refresh and ownership cleanup wired");
        string gallery = Method("GalleryManager","DisplayImagePreview");
        Check(gallery.Contains("Gallery_Letterbox_Background") && gallery.Contains("raycastTarget = false") &&
            gallery.Contains("SetAsLastSibling"), "gallery margins opaque and image above noninteractive backdrop");
        Console.WriteLine($"DETECTION RESULT: {count} production numeric/source checks passed. No Unity rendering or device execution.");
    }
}

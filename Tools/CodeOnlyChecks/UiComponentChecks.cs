using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class UiComponentChecks
{
    public static void Run(string root)
    {
        int passed = 0;
        var failures = new List<string>();
        void Check(bool condition, string message)
        {
            if (condition) { passed++; Console.WriteLine("PASS [UI-source] " + message); }
            else { failures.Add(message); Console.WriteLine("FAIL [UI-source] " + message); }
        }
        CompilationUnitSyntax Read(string path) => CSharpSyntaxTree.ParseText(SourceFiles.ReadAllText(path)).GetCompilationUnitRoot();
        var folder = Path.Combine(root, "Assets", "Scripts");
        var custom = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .SelectMany(p => Read(p).DescendantNodes().OfType<ClassDeclarationSyntax>())
            .Where(c => c.BaseList?.Types.Any(b => b.Type.ToString() is "Graphic" or "MaskableGraphic") == true).ToArray();
        Check(custom.Length > 0, "custom Graphic inventory is non-empty");
        foreach (var type in custom)
        {
            bool required = type.AttributeLists.SelectMany(a => a.Attributes).Any(a =>
                a.Name.ToString() is "RequireComponent" or "RequireComponentAttribute" &&
                a.ArgumentList?.Arguments.Any(arg => arg.Expression is TypeOfExpressionSyntax t && t.Type.ToString() == "CanvasRenderer") == true);
            Check(required, type.Identifier.ValueText + " declares CanvasRenderer as required, not lazy-created");
        }
        var theme = Read(Path.Combine(folder, "NatureUiTheme.cs"));
        string panel = theme.DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == "Panel").ToString();
        int renderer = panel.IndexOf("AddComponent<CanvasRenderer>()", StringComparison.Ordinal);
        int graphic = panel.IndexOf("AddComponent<NatureRoundedPanel>()", StringComparison.Ordinal);
        Check(renderer >= 0 && renderer < graphic, "panel factory adds renderer before rounded Graphic lifecycle");
        var fx = Read(Path.Combine(folder, "CharacterEmotionEffectController.cs"));
        var creation = fx.DescendantNodes().OfType<ObjectCreationExpressionSyntax>().Single(n =>
            n.Type.ToString() == "GameObject" && n.ToString().Contains("typeof(CharacterEffectGraphic)"));
        var args = creation.ArgumentList.Arguments.Select(a => a.Expression.ToString()).ToList();
        Check(args.IndexOf("typeof(CanvasRenderer)") >= 0 && args.IndexOf("typeof(CanvasRenderer)") < args.IndexOf("typeof(CharacterEffectGraphic)"),
            "effect factory creates renderer before custom Graphic lifecycle");
        Console.WriteLine($"UI COMPONENT RESULT: {passed}/{custom.Length + 3} source checks passed. Unity lifecycle NOT executed.");
        if (failures.Count > 0) throw new InvalidOperationException(string.Join("; ", failures));
    }
}

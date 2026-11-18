using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;

/// <summary>Find production sources independently of their feature folder.</summary>
internal static class SourceFiles
{
    private static readonly Dictionary<string, Dictionary<string, string>> inventories = new();

    public static string Read(string root, string name) => ReadAllText(Find(root, name.EndsWith(".cs") ? name : name + ".cs"));

    public static string PackageCache(string root) => Environment.GetEnvironmentVariable("NATURE_UNITY_PACKAGE_CACHE")
        ?? Path.Combine(root, "Library/PackageCache");

    public static string Find(string root, string name)
    {
        root = Path.GetFullPath(root);
        if (!inventories.TryGetValue(root, out var files))
        {
            files = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string folder in new[] { "Scripts", "Editor" })
                foreach (string file in Directory.EnumerateFiles(Path.Combine(root, "Assets", folder), "*.cs", SearchOption.AllDirectories))
                    if (!files.TryAdd(Path.GetFileName(file), file))
                        throw new InvalidOperationException("Ambiguous production filename: " + file);
            inventories[root] = files;
        }
        if (!files.TryGetValue(Path.GetFileName(name), out var path))
            throw new FileNotFoundException("Production source not found", name);
        return path;
    }

    public static string ReadAllText(string path)
    {
        string full = Path.GetFullPath(path).Replace('\\', '/');
        int marker = full.IndexOf("/Assets/", StringComparison.OrdinalIgnoreCase);
        bool production = marker >= 0 && path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) &&
            (full.Contains("/Assets/script/", StringComparison.OrdinalIgnoreCase) ||
             full.Contains("/Assets/Scripts/", StringComparison.OrdinalIgnoreCase) ||
             full.Contains("/Assets/Editor/", StringComparison.OrdinalIgnoreCase));
        if (!production) return File.ReadAllText(path);

        string root = full[..marker];
        string name = Path.GetFileName(full);
        string groupsPath = Path.Combine(root, "docs/refactoring/source-groups.json");
        var groups = File.Exists(groupsPath)
            ? JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(groupsPath))
            : null;
        if (groups == null || !groups.TryGetValue(name, out var parts))
            return File.ReadAllText(Find(root, name));

        // Static contracts can follow a responsibility extracted from its former owner.
        // Parse the real current sources and merge compilation-unit imports only.
        var units = parts.Select(part => CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, part)))
            .GetCompilationUnitRoot()).ToArray();
        return string.Join("\n", units.SelectMany(unit => unit.Usings).Select(u => u.ToFullString()).Distinct()) + "\n" +
            string.Join("\n", units.SelectMany(unit => unit.Members).Select(m => m.ToFullString()));
    }
}

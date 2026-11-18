using System;
using System.IO;
using System.Linq;

/// <summary>Bounded cache of reproducible detail material, independent of the discovery database.</summary>
public sealed class PlantDetailCache
{
    public const int MaximumFileBytes = 2 * 1024 * 1024;
    public const int MaximumTotalBytes = 24 * 1024 * 1024;
    private readonly string directory;

    public PlantDetailCache(string root)
    {
        directory = Path.Combine(root, "plant_detail_v1");
    }

    private string FilePath(string key) => Path.Combine(directory, PlantDetailIdentity.Hash(key) + ".cache");

    public byte[] Read(string key)
    {
        string path = FilePath(key);
        try
        {
            if (!File.Exists(path)) return null;
            long size = new FileInfo(path).Length;
            if (size <= 0 || size > MaximumFileBytes) { File.Delete(path); return null; }
            byte[] bytes = File.ReadAllBytes(path);
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            return bytes;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    public void Remove(string key)
    {
        try { File.Delete(FilePath(key)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public bool Write(string key, byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0 || bytes.Length > MaximumFileBytes) return false;
        string path = FilePath(key);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            File.WriteAllBytes(temporary, bytes);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            Prune();
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (NotSupportedException) { return false; }
        finally
        {
            try { if (File.Exists(temporary)) File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private void Prune()
    {
        var files = new DirectoryInfo(directory).GetFiles("*.cache").OrderByDescending(f => f.LastWriteTimeUtc);
        long total = 0;
        int count = 0;
        foreach (var file in files)
        {
            total += file.Length;
            if (++count > 40 || total > MaximumTotalBytes) file.Delete();
        }
    }
}

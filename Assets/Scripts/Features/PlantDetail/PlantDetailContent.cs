using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

public enum PlantPhotoPart { MyPhoto, Flower, Leaf, Whole }
public enum PlantDetailLoadState { Loading, Ready, Partial, Empty, Failed }

/// <summary>Detailed content uses its own identity; the YOLO label list does not limit valid plant names.</summary>
public static class PlantDetailIdentity
{
    public const int ContentVersion = 1;
    private static readonly Dictionary<string, string> KnownKeys = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        { "데이지", "v1:daisy" }, { "민들레", "v1:dandelion" }, { "장미", "v1:rose" },
        { "해바라기", "v1:sunflower" }, { "튤립", "v1:tulip" }
    };

    public static string Key(string plantName, string scientificName = null)
    {
        string name = Normalize(plantName);
        if (!ValidName(name)) return null;
        if (KnownKeys.TryGetValue(name, out string key)) return key;
        return "v1:other:" + Hash(name.ToLowerInvariant() + "|" + CleanScientificName(scientificName).ToLowerInvariant());
    }

    public static string CleanScientificName(string value)
    {
        string name = Normalize(value);
        int paren = name.IndexOfAny(new[] { '(', '（' });
        if (paren >= 0) name = name.Substring(0, paren).Trim();
        return ValidName(name) ? name : "";
    }

    public static string Hash(string value)
    {
        using (var sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? ""));
            var result = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) result.Append(b.ToString("x2"));
            return result.ToString();
        }
    }

    private static bool ValidName(string value) => value.Length > 0 && value.Length <= 160 && value != "-" &&
        !value.StartsWith("알 수 없는", StringComparison.Ordinal) && !value.StartsWith("정보를 불러오지", StringComparison.Ordinal) &&
        !value.StartsWith("아직 준비된", StringComparison.Ordinal) && !value.Contains("미발견") &&
        !value.Equals("unknown", StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string value) => string.Join(" ", (value ?? "").Trim().Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
}

[Serializable]
public sealed class PlantReferencePhoto
{
    public string Id, PlantKey, FileTitle, SourcePage, Creator, License, LicenseUrl, ThumbUrl, ImageUrl;
    public PlantPhotoPart Part;
    public bool Reviewed;

    public string CacheKey => PlantDetailIdentity.Hash(PlantDetailIdentity.ContentVersion + "|" + PlantKey + "|" + Part + "|" + Id + "|" + ImageUrl);

    public bool IsValid(string expectedKey)
    {
        if (!Reviewed || string.IsNullOrEmpty(expectedKey) || PlantKey != expectedKey ||
            string.IsNullOrWhiteSpace(Id) || Id.Length > 120 ||
            Part < PlantPhotoPart.Flower || Part > PlantPhotoPart.Whole ||
            string.IsNullOrWhiteSpace(FileTitle) || !FileTitle.StartsWith("File:", StringComparison.Ordinal) ||
            FileTitle.Length > 512 || string.IsNullOrWhiteSpace(Creator) || string.IsNullOrWhiteSpace(License)) return false;
        if (!Https(SourcePage, "commons.wikimedia.org") || !MediaUrl(ThumbUrl) || !MediaUrl(ImageUrl) ||
            !(Https(LicenseUrl, "creativecommons.org") || Https(LicenseUrl, "commons.wikimedia.org"))) return false;
        var path = Uri.UnescapeDataString(new Uri(SourcePage).AbsolutePath).Replace('_', ' ');
        return path == "/wiki/" + FileTitle.Replace('_', ' ');
    }

    private static bool MediaUrl(string value) => Https(value, "upload.wikimedia.org") || Https(value, "thumb.wikimedia.org");

    private static bool Https(string value, string host) => value != null && value.Length <= 4096 &&
        Uri.TryCreate(value, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host.Equals(host, StringComparison.OrdinalIgnoreCase) && uri.Port == 443 && string.IsNullOrEmpty(uri.UserInfo);
}

/// <summary>Selection belongs to a detail-view owner. It never changes the stored observation photograph.</summary>
public sealed class PlantDetailGallerySelection
{
    private int owner;
    private string key;
    public PlantPhotoPart SelectedPart { get; private set; } = PlantPhotoPart.MyPhoto;
    public string SelectedId { get; private set; } = "";

    public void Bind(int nextOwner, string nextKey)
    {
        owner = nextOwner; key = nextKey;
        SelectedPart = PlantPhotoPart.MyPhoto; SelectedId = "";
    }

    public bool Accepts(int sourceOwner, string sourceKey) => sourceOwner == owner && key != null && key == sourceKey;

    public bool Select(int sourceOwner, string sourceKey, PlantPhotoPart part, string id, bool available)
    {
        if (!Accepts(sourceOwner, sourceKey) || !available || part < PlantPhotoPart.MyPhoto || part > PlantPhotoPart.Whole ||
            (part != PlantPhotoPart.MyPhoto && string.IsNullOrWhiteSpace(id))) return false;
        SelectedPart = part;
        SelectedId = part == PlantPhotoPart.MyPhoto ? "" : id;
        return true;
    }
}

public readonly struct PlantDetailPhotoLayout
{
    public readonly float Width, Height;
    private PlantDetailPhotoLayout(float width, float height) { Width = width; Height = height; }

    public static PlantDetailPhotoLayout Measure(float availableWidth, float availableHeight, float aspect)
    {
        if (!Finite(availableWidth) || !Finite(availableHeight) || availableWidth <= 0 || availableHeight <= 0)
            return new PlantDetailPhotoLayout(0, 0);
        if (!Finite(aspect) || aspect <= 0) aspect = 1;
        float width = availableWidth * .78f;
        float maxHeight = Math.Min(640f, availableHeight * .45f);
        float height = width / aspect;
        if (height > maxHeight) { height = maxHeight; width = height * aspect; }
        return new PlantDetailPhotoLayout(width, height);
    }

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}

/// <summary>Centered square UVs for thumbnail presentation. The source photograph remains unchanged.</summary>
public readonly struct PlantDetailSquareCrop
{
    public readonly float X, Y, Width, Height;
    private PlantDetailSquareCrop(float x, float y, float width, float height)
    {
        X = x; Y = y; Width = width; Height = height;
    }

    public static PlantDetailSquareCrop Measure(float width, float height)
    {
        if (float.IsNaN(width) || float.IsInfinity(width) || float.IsNaN(height) || float.IsInfinity(height) ||
            width <= 0 || height <= 0) return new PlantDetailSquareCrop(0, 0, 1, 1);
        float side = Math.Min(width, height);
        float cropWidth = side / width;
        float cropHeight = side / height;
        return new PlantDetailSquareCrop((1f - cropWidth) / 2f, (1f - cropHeight) / 2f, cropWidth, cropHeight);
    }
}

public static class PlantDetailObservationLayout
{
    public static int Columns(float availableWidth, int count)
    {
        if (float.IsNaN(availableWidth) || float.IsInfinity(availableWidth)) return 1;
        if (count >= 3 && availableWidth >= 820) return 3;
        if (count == 2 && availableWidth >= 620) return 2;
        return 1;
    }
}

[Serializable]
public sealed class ObservationPoint
{
    public string Title, Text;
    public ObservationPoint() { }
    public ObservationPoint(string title, string text) { Title = title; Text = text; }
}

public static class PlantObservationPolicy
{
    private static readonly Dictionary<string, ObservationPoint[]> Points = new Dictionary<string, ObservationPoint[]>(StringComparer.Ordinal)
    {
        { "데이지", new[] { new ObservationPoint("꽃의 가운데", "가운데와 둘레의 색 비교"), new ObservationPoint("꽃 모양", "가느다란 꽃잎이 둘러선 모습"), new ObservationPoint("잎 모양", "잎의 길이와 가장자리") } },
        { "민들레", new[] { new ObservationPoint("꽃 모양", "작은 꽃들이 모인 모습"), new ObservationPoint("잎 모양", "땅 가까운 잎의 가장자리"), new ObservationPoint("씨앗", "보이는 솜털 씨앗과 꽃 비교") } },
        { "장미", new[] { new ObservationPoint("꽃잎", "겹겹이 핀 모양"), new ObservationPoint("잎", "가장자리의 톱니"), new ObservationPoint("줄기", "가시를 눈으로 관찰") } },
        { "해바라기", new[] { new ObservationPoint("꽃의 가운데", "가운데와 둘레의 무늬 비교"), new ObservationPoint("잎 모양", "넓은 잎의 끝과 가장자리"), new ObservationPoint("줄기", "꽃을 받치는 줄기의 모습") } },
        { "튤립", new[] { new ObservationPoint("꽃 모양", "꽃잎이 모여 만든 모양"), new ObservationPoint("잎 모양", "길쭉한 잎이 뻗은 모습"), new ObservationPoint("줄기", "꽃 아래 줄기가 뻗은 모습") } }
    };

    public static ObservationPoint[] Known(string name) => Points.TryGetValue((name ?? "").Trim(), out var points) ? Copy(points) : null;
    public static ObservationPoint[] Fallback => new[]
    {
        new ObservationPoint("색", "식물에서 보이는 색"),
        new ObservationPoint("모양", "꽃이나 잎의 모양 비교")
    };

    public static bool IsValid(ObservationPoint[] points)
    {
        if (points == null || points.Length < 2 || points.Length > 3) return false;
        var titles = new HashSet<string>(StringComparer.Ordinal);
        foreach (var point in points)
        {
            if (point == null || string.IsNullOrWhiteSpace(point.Title) || point.Title.Length > 12 ||
                string.IsNullOrWhiteSpace(point.Text) || point.Text.Length > 65 || !titles.Add(point.Title.Trim()) ||
                point.Title.IndexOfAny(new[] { '<', '>', '\r', '\n' }) >= 0 || point.Text.IndexOfAny(new[] { '<', '>', '\r', '\n' }) >= 0)
                return false;
        }
        return true;
    }

    private static ObservationPoint[] Copy(ObservationPoint[] points)
    {
        var result = new ObservationPoint[points.Length];
        for (int i = 0; i < points.Length; i++) result[i] = new ObservationPoint(points[i].Title, points[i].Text);
        return result;
    }
}

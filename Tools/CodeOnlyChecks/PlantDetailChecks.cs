using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

internal static class PlantDetailChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool passed, string label)
        {
            if (!passed) throw new InvalidOperationException("FAIL plant detail: " + label);
            count++;
        }

        string rose = PlantDetailIdentity.Key(" 장미 ", "Rosa hybrida (장미과)");
        Check(rose == "v1:rose" && PlantDetailIdentity.Key("장미", "Tulipa gesneriana") == rose,
            "reviewed Korean group identity does not inherit a mismatched legacy scientific field");
        string hibiscus = PlantDetailIdentity.Key("무궁화", " Hibiscus   syriacus (아욱과)");
        Check(hibiscus != null && hibiscus == PlantDetailIdentity.Key("무궁화", "Hibiscus syriacus") && hibiscus != rose,
            "unsupported but valid detail plant has stable independent identity");
        Check(PlantDetailIdentity.Key("찔레장미") != rose && PlantDetailIdentity.Key("장미과") != rose,
            "substring aliases cannot select reviewed rose material");
        foreach (string invalid in new[] { "", " ", "-", "알 수 없는 식물", "정보를 불러오지 못했어요", "미발견", "unknown" })
            Check(PlantDetailIdentity.Key(invalid) == null, "placeholder cannot own a material cache");
        Check(PlantDetailIdentity.CleanScientificName(" Hibiscus   syriacus（아욱과）") == "Hibiscus syriacus",
            "family label stripped consistently for lookup");

        foreach (float width in new[] { 320f, 720f, 1080f, 1600f })
        foreach (float height in new[] { 480f, 900f, 1920f })
        foreach (float aspect in new[] { .1f, .75f, 1f, 1.78f, 10f })
        {
            var measured = PlantDetailPhotoLayout.Measure(width, height, aspect);
            Check(measured.Width > 0 && measured.Height > 0 && measured.Width <= width * .78f + .01f &&
                measured.Height <= Math.Min(640, height * .45f) + .01f && Math.Abs(measured.Width / measured.Height - aspect) < .0001f,
                "photo keeps aspect inside responsive width/height envelope");
        }
        Check(PlantDetailPhotoLayout.Measure(float.NaN, 800, 1).Width == 0 &&
            PlantDetailPhotoLayout.Measure(500, -1, 1).Height == 0 &&
            PlantDetailPhotoLayout.Measure(500, 800, float.NaN).Width > 0,
            "invalid viewport is rejected and missing aspect gets safe placeholder shape");

        var photo = new PlantReferencePhoto
        {
            Id = "rose-flower", PlantKey = rose, Part = PlantPhotoPart.Flower, FileTitle = "File:Rose Flower.jpg",
            SourcePage = "https://commons.wikimedia.org/wiki/File:Rose_Flower.jpg", Creator = "Contributor",
            License = "CC BY-SA 4.0", LicenseUrl = "https://creativecommons.org/licenses/by-sa/4.0/",
            ThumbUrl = "https://thumb.wikimedia.org/wikipedia/commons/thumb/a/a1/Rose.jpg/800px-Rose.jpg",
            ImageUrl = "https://upload.wikimedia.org/wikipedia/commons/a/a1/Rose.jpg", Reviewed = true
        };
        Check(photo.IsValid(rose) && !photo.IsValid(hibiscus), "reviewed material is scoped to expected plant");
        string initialCache = photo.CacheKey;
        photo.Id = "rose-leaf";
        Check(initialCache != photo.CacheKey, "cache identity distinguishes actual selected material");
        photo.Id = "rose-flower";
        foreach (string invalid in new[] { "http://upload.wikimedia.org/rose.jpg", "https://upload.wikimedia.org.evil.test/rose.jpg", "https://user@upload.wikimedia.org/rose.jpg", "https://upload.wikimedia.org:444/rose.jpg" })
        {
            string saved = photo.ImageUrl; photo.ImageUrl = invalid;
            Check(!photo.IsValid(rose), "insecure or spoofed image host rejected"); photo.ImageUrl = saved;
        }
        photo.SourcePage = "https://commons.wikimedia.org/wiki/File:Other.jpg";
        Check(!photo.IsValid(rose), "source page must identify the reviewed file");
        photo.SourcePage = "https://commons.wikimedia.org/wiki/File:Rose_Flower.jpg";
        photo.Reviewed = false; Check(!photo.IsValid(rose), "unreviewed search candidate is unavailable"); photo.Reviewed = true;
        photo.Part = PlantPhotoPart.MyPhoto; Check(!photo.IsValid(rose), "external image cannot pose as observation photo");

        var observation = new PlantSaveEntry { plantName = "장미", capturedPhotoBase64 = "unchanged", discoveryCount = 4 };
        var selection = new PlantDetailGallerySelection(); selection.Bind(1, rose);
        Check(selection.SelectedPart == PlantPhotoPart.MyPhoto && selection.SelectedId == "", "detail starts at observation image");
        Check(selection.Select(1, rose, PlantPhotoPart.Flower, "rose-flower", true) &&
            !selection.Select(1, rose, PlantPhotoPart.Leaf, "rose-leaf", false) && selection.SelectedId == "rose-flower",
            "unavailable selection does not displace the visible photograph");
        selection.Bind(2, hibiscus);
        Check(!selection.Select(1, rose, PlantPhotoPart.Flower, "late-rose", true) &&
            selection.SelectedPart == PlantPhotoPart.MyPhoto && selection.SelectedId == "" &&
            observation.capturedPhotoBase64 == "unchanged" && observation.discoveryCount == 4,
            "new detail rejects late material and selection leaves source record intact");
        Check(selection.Select(2, hibiscus, PlantPhotoPart.MyPhoto, "ignored", true) && selection.SelectedId == "",
            "return to own photo clears external identity");

        foreach (string name in PlantCatalog.Labels)
        {
            var points = PlantObservationPolicy.Known(name);
            Check(PlantObservationPolicy.IsValid(points), "supported plant has short structured observation guidance");
            points[0].Text = "changed";
            Check(PlantObservationPolicy.Known(name)[0].Text != "changed", "view cannot mutate reviewed shared copy");
        }
        Check(PlantObservationPolicy.Known("无") == null && PlantObservationPolicy.Known("무궁화") == null &&
            PlantObservationPolicy.IsValid(PlantObservationPolicy.Fallback), "new valid names use separate generation or common guidance");
        Check(!PlantObservationPolicy.IsValid(null) && !PlantObservationPolicy.IsValid(Array.Empty<ObservationPoint>()) &&
            !PlantObservationPolicy.IsValid(new[] { new ObservationPoint("잎", "안내"), new ObservationPoint("잎", "중복") }),
            "missing and duplicated observation points rejected");

        byte[] jpeg = File.ReadAllBytes(Path.Combine(root, "Assets/Art/UI/ar.jpg"));
        byte[] png = File.ReadAllBytes(Path.Combine(root, "Assets/Art/UI/Icon.png"));
        Check(PlantImageHeader.TrySize(jpeg, out int jpegWidth, out int jpegHeight) && jpegWidth == 360 && jpegHeight == 360 &&
            PlantImageHeader.TrySize(png, out int pngWidth, out int pngHeight) && pngWidth == 11 && pngHeight == 16,
            "real JPEG and PNG dimensions read before texture allocation");
        foreach (var invalid in new byte[][] { null, Array.Empty<byte>(), new byte[23], new byte[64],
            png.Take(20).ToArray(), jpeg.Take(12).ToArray(), new byte[PlantDetailCache.MaximumFileBytes + 1] })
            Check(!PlantImageHeader.TrySize(invalid, out _, out _), "missing truncated unknown and oversized encodings rejected");
        byte[] brokenPng = png.ToArray();
        Array.Clear(brokenPng, 16, 4);
        Check(!PlantImageHeader.TrySize(brokenPng, out _, out _), "zero-width PNG rejected");
        brokenPng[16] = 255;
        Check(!PlantImageHeader.TrySize(brokenPng, out _, out _), "PNG dimensions larger than signed integer rejected");
        byte[] brokenJpeg = jpeg.ToArray();
        brokenJpeg[4] = 255; brokenJpeg[5] = 255;
        Check(!PlantImageHeader.TrySize(brokenJpeg, out _, out _), "JPEG segment extending past buffer rejected");

        string temporary = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "AR_Nature_DetailChecks_" + Guid.NewGuid().ToString("N")));
        string cacheDirectory = Path.Combine(temporary, "plant_detail_v1");
        try
        {
            var cache = new PlantDetailCache(temporary);
            Check(cache.Read("absent") == null && !cache.Write("bad", null) && !cache.Write("bad", Array.Empty<byte>()) &&
                !cache.Write("bad", new byte[PlantDetailCache.MaximumFileBytes + 1]), "missing and invalid cache writes do not create entries");
            Check(cache.Write("photo", jpeg) && cache.Read("photo").SequenceEqual(jpeg), "image cache round-trip keeps complete encoded file");
            Check(cache.Write("photo", png) && cache.Read("photo").SequenceEqual(png) &&
                !Directory.EnumerateFiles(cacheDirectory, "*.tmp").Any(), "cache replacement is complete and temporary file is removed");
            Check(cache.Write("../../escape", png) && Directory.EnumerateFiles(temporary, "*", SearchOption.AllDirectories)
                .All(p => Path.GetDirectoryName(p) == cacheDirectory && Regex.IsMatch(Path.GetFileName(p), "^[0-9a-f]{64}\\.cache$")) &&
                !File.Exists(Path.Combine(temporary, "escape")), "arbitrary cache keys remain hashed inside the owned directory");
            string corruptPath = Path.Combine(cacheDirectory, PlantDetailIdentity.Hash("corrupt") + ".cache");
            File.WriteAllBytes(corruptPath, Array.Empty<byte>());
            Check(cache.Read("corrupt") == null && !File.Exists(corruptPath), "empty cache entry is discarded for retry");
            File.WriteAllBytes(corruptPath, new byte[PlantDetailCache.MaximumFileBytes + 1]);
            Check(cache.Read("corrupt") == null && !File.Exists(corruptPath), "oversized cached file discarded before reading payload");
            cache.Remove("photo"); Check(cache.Read("photo") == null, "failed decoding can remove cached source for re-download");

            for (int i = 0; i < 43; i++)
                Check(cache.Write("small-" + i, png), "bounded entry-count cache accepts completed image");
            Check(Directory.GetFiles(cacheDirectory, "*.cache").Length <= 40, "cache entry count remains bounded");
            var large = new byte[PlantDetailCache.MaximumFileBytes];
            for (int i = 0; i < 14; i++)
                Check(cache.Write("large-" + i, large), "bounded byte-size cache accepts complete file");
            Check(new DirectoryInfo(cacheDirectory).GetFiles("*.cache").Sum(file => file.Length) <= PlantDetailCache.MaximumTotalBytes,
                "cache pruning enforces total byte budget");
        }
        finally
        {
            string resolvedTemp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!temporary.StartsWith(resolvedTemp, StringComparison.OrdinalIgnoreCase) ||
                !Path.GetFileName(temporary).StartsWith("AR_Nature_DetailChecks_", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected cache-test cleanup target.");
            if (Directory.Exists(temporary)) Directory.Delete(temporary, true);
        }

        string Method(string file, string name) => CSharpSyntaxTree.ParseText(SourceFiles.Read(root, file))
            .GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(method => method.Identifier.ValueText == name).ToString();
        string goBack = Method("AppScreenFlow", "GoBack");
        Check(goBack.IndexOf("TryCloseDetailOverlay()", StringComparison.Ordinal) < goBack.IndexOf("navigation.Back()", StringComparison.Ordinal),
            "expanded photograph closes before leaving detail navigation");
        string detail = Method("NatureScreens", "BuildDetail");
        Check(detail.Contains("PlantDetailGalleryView.Create") && !detail.Contains("NatureUiTheme.Photo(content"),
            "normal detail entry uses dedicated responsive photograph view");
        string gallery = SourceFiles.Read(root, "PlantDetailGalleryView");
        Check(gallery.Contains("PlantDetailPhotoLayout.Measure") && gallery.Contains("preserveAspect = true") &&
            gallery.Contains("AddComponent<Mask>()") && gallery.Contains("OnDisable()") && gallery.Contains("TryCloseOverlay()"),
            "photo view connects responsive containment rounded clipping and overlay cleanup");
        Check(!gallery.Contains("PlayerPrefs") && !gallery.Contains("LocalDBManager") && !gallery.Contains("PlantContext.") &&
            !gallery.Contains("capturedPhotoBase64 ="), "gallery selection does not write observation store or conversation context");
        var catalog = JObject.Parse(SourceFiles.ReadAllText(Path.Combine(root, "Assets/Resources/PlantDetail/reference_photos.json")));
        var references = catalog["photos"].ToObject<List<PlantReferencePhoto>>();
        Check((int)catalog["version"] == PlantDetailIdentity.ContentVersion && references.Count == 15 &&
            references.Select(reference => reference.Id).Distinct(StringComparer.Ordinal).Count() == 15,
            "reviewed reference catalogue has versioned stable unique photograph identities");
        foreach (string name in PlantCatalog.Labels)
        {
            string expectedKey = PlantDetailIdentity.Key(name);
            var group = references.Where(reference => reference.PlantKey == expectedKey).ToArray();
            Check(group.Length == 3 && group.Select(reference => reference.Part).OrderBy(part => part).SequenceEqual(new[]
                { PlantPhotoPart.Flower, PlantPhotoPart.Leaf, PlantPhotoPart.Whole }) && group.All(reference => reference.IsValid(expectedKey)),
                "each supported group has one reviewed flower leaf and whole reference with matching source metadata");
        }
        Check(references.All(reference => reference.PlantKey != hibiscus), "unreviewed new plant does not silently inherit supported reference photos");
        string service = SourceFiles.Read(root, "PlantReferencePhotoService");
        string decode = Method("PlantReferencePhotoService", "Decode");
        Check(decode.IndexOf("PlantImageHeader.TrySize", StringComparison.Ordinal) < decode.IndexOf("new Texture2D", StringComparison.Ordinal) &&
            decode.Contains("width > 2048") && decode.Contains("height > 2048"), "reference image dimensions bounded before Unity allocation");
        Check(service.Contains("cache.Remove(photo.CacheKey)") && service.Contains("Current(owner)") &&
            service.Contains("++generation") && service.Contains("Abort()") && service.Contains("StopCoroutine") && service.Contains("Release(sprite)"),
            "broken cache and late or canceled downloads have retry and cleanup paths");

        var unknownEntry = new PlantSaveEntry
        {
            plantName = "무궁화", scientificName = "Hibiscus syriacus (아욱과)", description = new string('가', 900)
        };
        var observationRequest = JObject.Parse(PlantObservationProtocol.CreateRequest(unknownEntry));
        var requestData = JObject.Parse((string)observationRequest["contents"][0]["parts"][0]["text"]);
        Check((string)requestData["plantName"] == "무궁화" && (string)requestData["scientificName"] == "Hibiscus syriacus" &&
            ((string)requestData["description"]).Length == 600 &&
            (string)observationRequest["generationConfig"]["responseMimeType"] == "application/json",
            "unknown plant request keeps bounded identity and requests structured observation copy");
        unknownEntry.plantName = "무궁화 \"인용\"";
        Check((string)JObject.Parse((string)JObject.Parse(PlantObservationProtocol.CreateRequest(unknownEntry))["contents"][0]["parts"][0]["text"])["plantName"] == unknownEntry.plantName,
            "quoted input remains data through request serialization");
        bool invalidRequest = false;
        try { PlantObservationProtocol.CreateRequest(new PlantSaveEntry { plantName = "알 수 없는 식물" }); }
        catch (ArgumentException) { invalidRequest = true; }
        Check(invalidRequest, "invalid identity cannot start observation synthesis");
        JArray PointArray(params ObservationPoint[] points) => new JArray(points.Select(point =>
            new JObject { ["title"] = point.Title, ["text"] = point.Text }));
        var goodPoints = new[] { new ObservationPoint("꽃의 색", "꽃잎과 가운데 색을 비교해 봐요."), new ObservationPoint("잎 모양", "잎의 끝과 가장자리를 살펴봐요.") };
        JObject Response(JToken points) => new JObject
        {
            ["candidates"] = new JArray(new JObject
            {
                ["finishReason"] = "STOP", ["content"] = new JObject
                {
                    ["parts"] = new JArray(new JObject { ["thought"] = true, ["text"] = "internal reasoning" },
                        new JObject { ["text"] = new JObject { ["points"] = points }.ToString(Formatting.None) })
                }
            })
        };
        string goodResponse = Response(PointArray(goodPoints)).ToString(Formatting.None);
        Check(PlantObservationProtocol.TryReadResponse(goodResponse, out var generatedPoints) &&
            generatedPoints.Length == 2 && generatedPoints[0].Text == goodPoints[0].Text,
            "only final first-candidate answer becomes valid observation points");
        var alternateCandidate = Response(new JArray());
        ((JArray)alternateCandidate["candidates"]).Add(Response(PointArray(goodPoints))["candidates"][0]);
        Check(!PlantObservationProtocol.TryReadResponse(alternateCandidate.ToString(), out _),
            "invalid first candidate cannot be replaced by unrelated later candidate");
        var truncated = Response(PointArray(goodPoints)); truncated["candidates"][0]["finishReason"] = "MAX_TOKENS";
        Check(!PlantObservationProtocol.TryReadResponse(truncated.ToString(), out _), "truncated model output does not become cached guidance");
        foreach (string unsafeText in new[] { "꽃잎을 먹어 봐요.", "잎을 만져 봐요.", "꽃을 꺾어 봐요.", "냄새를 맡아 봐요.", "줄기 맛봐요.", "꽃을 따서 비교해요." })
            Check(!PlantObservationProtocol.TryReadResponse(Response(PointArray(new ObservationPoint("특징", unsafeText), goodPoints[1])).ToString(), out _),
                "unsafe observation actions are rejected before display and caching");
        foreach (JToken invalidPoints in new JToken[]
        {
            JValue.CreateNull(), new JObject(), new JArray(), new JArray(new JObject { ["title"] = 1, ["text"] = "안내" }),
            PointArray(new ObservationPoint("색", "같은 안내"), new ObservationPoint("모양", "같은 안내")),
            PointArray(new ObservationPoint("<b>꽃</b>", "안내"), goodPoints[1]),
            PointArray(new ObservationPoint("색", "잘린\n문장"), goodPoints[1]),
            PointArray(new ObservationPoint(new string('가', 13), "안내"), goodPoints[1]),
            PointArray(new ObservationPoint("색", new string('가', 66)), goodPoints[1])
        })
            Check(!PlantObservationProtocol.TryReadResponse(Response(invalidPoints).ToString(), out _),
                "wrong types counts duplicate text markup controls and excessive length are rejected");
        foreach (string malformed in new[] { "", "[]", "{", "null", "{}", "{\"candidates\": [1]}",
            "{\"candidates\": [{\"finishReason\":\"STOP\",\"content\":3}]}",
            new string('x', PlantObservationProtocol.MaximumResponseBytes + 1) })
            Check(!PlantObservationProtocol.TryReadResponse(malformed, out _), "malformed response safely keeps fallback guidance");

        var now = new DateTimeOffset(2026, 11, 13, 0, 0, 0, TimeSpan.Zero);
        string pointCache = PlantObservationProtocol.SerializeCache(hibiscus, goodPoints, now);
        Check(PlantObservationProtocol.TryReadCache(pointCache, hibiscus, now.AddDays(1), out generatedPoints) &&
            generatedPoints[0].Title == goodPoints[0].Title, "valid structured observation cache survives round-trip");
        Check(!PlantObservationProtocol.TryReadCache(pointCache, rose, now, out _) &&
            !PlantObservationProtocol.TryReadCache(pointCache, hibiscus, now.AddDays(8), out _) &&
            !PlantObservationProtocol.TryReadCache(pointCache, hibiscus, now.AddMinutes(-1), out _),
            "wrong plant stale and future observation cache entries are rejected");
        var cacheRecord = JObject.Parse(pointCache); cacheRecord["version"] = 2;
        Check(!PlantObservationProtocol.TryReadCache(cacheRecord.ToString(), hibiscus, now, out _), "old schema cannot serve an incompatible observation record");
        cacheRecord = JObject.Parse(pointCache); cacheRecord["createdUtc"] = "bad date";
        Check(!PlantObservationProtocol.TryReadCache(cacheRecord.ToString(), hibiscus, now, out _) &&
            !PlantObservationProtocol.TryReadCache(new string('x', PlantObservationProtocol.MaximumCacheBytes + 1), hibiscus, now, out _),
            "malformed or excessive cached guidance is discarded");
        string observationService = SourceFiles.Read(root, "PlantObservationContentService");
        string observationLoad = Method("PlantObservationContentService", "Load");
        Check(observationLoad.IndexOf("PlantObservationPolicy.Known", StringComparison.Ordinal) < observationLoad.IndexOf("StartCoroutine", StringComparison.Ordinal) &&
            observationLoad.Contains("PlantObservationProtocol.TryReadCache") && observationLoad.Contains("PlantObservationPolicy.Fallback"),
            "known guidance and valid cache precede one optional generated replacement for fallback");
        Check(observationService.Contains("++generation") && observationService.Contains("Current(owner)") &&
            observationService.Contains("Abort()") && observationService.Contains("StopCoroutine") &&
            !observationService.Contains("PlayerPrefs") && !observationService.Contains("TTSManager") && !observationService.Contains("AppendLine"),
            "observation request is cancelable and isolated from discovery chat and speech state");
        foreach (var size in new[] { (1200f, 400f), (400f, 1200f), (640f, 640f), (10f, 4000f), (4000f, 10f) })
        {
            var crop = PlantDetailSquareCrop.Measure(size.Item1, size.Item2);
            Check(crop.X >= 0 && crop.Y >= 0 && crop.Width > 0 && crop.Height > 0 &&
                crop.X + crop.Width <= 1.00001 && crop.Y + crop.Height <= 1.00001 &&
                Math.Abs(crop.Width * size.Item1 - crop.Height * size.Item2) < .001 &&
                Math.Abs(crop.X * 2 + crop.Width - 1) < .00001 && Math.Abs(crop.Y * 2 + crop.Height - 1) < .00001,
                "portrait and landscape thumbnails use centered square crops within their original texture");
        }
        Check(PlantDetailObservationLayout.Columns(1000, 3) == 3 &&
            PlantDetailObservationLayout.Columns(819, 3) == 1 &&
            PlantDetailObservationLayout.Columns(620, 2) == 2 && PlantDetailObservationLayout.Columns(619, 2) == 1,
            "observation points share a compact row on the intended phone width and stack when narrow");
        string thumbnailRender = Method("PlantDetailGalleryView", "RefreshThumbnail");
        Check(thumbnailRender.Contains("PlantDetailSquareCrop.Measure") && thumbnailRender.Contains("uvRect") &&
            Method("PlantDetailGalleryView", "BuildReferenceStrip").Contains("Reference_Badge") &&
            Method("PlantDetailGalleryView", "RefreshObservations").Contains("PlantDetailObservationLayout.Columns"),
            "normal UI uses the tested square crop and responsive observation layout");
        Console.WriteLine($"PLANT DETAIL RESULT: {count} production identity/layout/metadata/selection/observation/cache/header and source checks passed. No Unity/device/API execution.");
    }
}

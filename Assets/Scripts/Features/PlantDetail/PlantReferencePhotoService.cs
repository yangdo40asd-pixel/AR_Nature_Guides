using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Only reviewed reference records are displayed. A view owns its requests and decoded assets.</summary>
public sealed class PlantReferencePhotoService : MonoBehaviour
{
    private readonly Dictionary<PlantPhotoPart, Sprite> sprites = new Dictionary<PlantPhotoPart, Sprite>();
    private UnityWebRequest request;
    private Coroutine loading;
    private int generation;
    private PlantDetailCache cache;

    public void Load(PlantSaveEntry entry, Action<PlantPhotoPart, PlantReferencePhoto, Sprite, PlantDetailLoadState> changed)
    {
        Cancel();
        if (!isActiveAndEnabled) return;
        cache = new PlantDetailCache(Application.persistentDataPath);
        string key = PlantDetailIdentity.Key(entry?.plantName, entry?.scientificName);
        loading = StartCoroutine(LoadPhotos(key, generation, changed));
    }

    private IEnumerator LoadPhotos(string key, int owner,
        Action<PlantPhotoPart, PlantReferencePhoto, Sprite, PlantDetailLoadState> changed)
    {
        yield return null;
        var catalog = ReadCatalog();
        foreach (var part in new[] { PlantPhotoPart.Flower, PlantPhotoPart.Leaf, PlantPhotoPart.Whole })
        {
            if (!Current(owner)) yield break;
            var photo = catalog.Find(p => p != null && p.Part == part && p.IsValid(key));
            if (photo == null) { changed?.Invoke(part, null, null, PlantDetailLoadState.Empty); continue; }
            changed?.Invoke(part, photo, null, PlantDetailLoadState.Loading);
            if (!Current(owner)) yield break;
            byte[] bytes = cache.Read(photo.CacheKey);
            Sprite sprite = Decode(bytes);
            if (bytes != null && sprite == null) cache.Remove(photo.CacheKey);
            if (sprite == null)
            {
                if (!TryBeginRequest(photo.ImageUrl, out var pending, out var operation))
                { changed?.Invoke(part, photo, null, PlantDetailLoadState.Failed); continue; }
                while (!operation.isDone && pending.downloadedBytes <= PlantDetailCache.MaximumFileBytes)
                {
                    yield return null;
                    if (!Current(owner)) yield break;
                }
                bool success = operation.isDone && pending.result == UnityWebRequest.Result.Success &&
                    pending.downloadedBytes <= PlantDetailCache.MaximumFileBytes;
                bytes = success ? pending.downloadHandler.data : null;
                request = null;
                if (!operation.isDone) pending.Abort();
                pending.Dispose();
                sprite = Decode(bytes);
                if (sprite != null) cache.Write(photo.CacheKey, bytes);
            }
            if (!Current(owner)) { Release(sprite); yield break; }
            if (sprite == null) { changed?.Invoke(part, photo, null, PlantDetailLoadState.Failed); continue; }
            sprites.Add(part, sprite);
            changed?.Invoke(part, photo, sprite, PlantDetailLoadState.Ready);
        }
        if (Current(owner)) loading = null;
    }

    private static List<PlantReferencePhoto> ReadCatalog()
    {
        var resource = Resources.Load<TextAsset>("PlantDetail/reference_photos");
        if (resource == null || resource.text.Length > 256 * 1024) return new List<PlantReferencePhoto>();
        try
        {
            var catalog = JObject.Parse(resource.text);
            if (catalog["version"]?.Type != JTokenType.Integer ||
                (int)catalog["version"] != PlantDetailIdentity.ContentVersion ||
                !(catalog["photos"] is JArray photos)) return new List<PlantReferencePhoto>();
            var result = new List<PlantReferencePhoto>();
            foreach (var item in photos)
            {
                try
                {
                    if (item is JObject) result.Add(item.ToObject<PlantReferencePhoto>());
                }
                catch (JsonException) { }
            }
            return result;
        }
        catch (Exception ex) when (ex is JsonException || ex is ArgumentException || ex is InvalidCastException ||
            ex is FormatException || ex is OverflowException || ex is InvalidOperationException)
        { return new List<PlantReferencePhoto>(); }
    }

    private bool Current(int owner) => owner == generation && isActiveAndEnabled;

    private bool TryBeginRequest(string url, out UnityWebRequest pending, out UnityWebRequestAsyncOperation operation)
    {
        pending = null; operation = null;
        try
        {
            pending = UnityWebRequest.Get(url);
            pending.timeout = 15;
            pending.redirectLimit = 0;
            pending.SetRequestHeader("User-Agent", "AR-Nature-Guides/1.0 (educational plant reference viewer)");
            request = pending;
            operation = pending.SendWebRequest();
            return true;
        }
        catch (Exception)
        {
            pending?.Dispose(); request = null;
            return false;
        }
    }

    private static Sprite Decode(byte[] bytes)
    {
        if (!PlantImageHeader.TrySize(bytes, out int width, out int height) || width > 2048 || height > 2048) return null;
        Texture2D texture = null;
        try
        {
            texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!texture.LoadImage(bytes, true)) { Destroy(texture); return null; }
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
        }
        catch (Exception) { if (texture != null) Destroy(texture); return null; }
    }

    private static void Release(Sprite sprite)
    {
        if (sprite == null) return;
        Destroy(sprite.texture); Destroy(sprite);
    }

    public void Cancel()
    {
        ++generation;
        if (request != null)
        {
            var previous = request; request = null;
            try { previous.Abort(); } catch (Exception) { }
            try { previous.Dispose(); } catch (Exception) { }
        }
        if (loading != null) { StopCoroutine(loading); loading = null; }
        foreach (var sprite in sprites.Values) Release(sprite);
        sprites.Clear();
    }

    private void OnDisable() { Cancel(); }
    private void OnDestroy() { Cancel(); }
}

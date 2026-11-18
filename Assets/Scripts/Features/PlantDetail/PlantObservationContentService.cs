using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>View-owned observation copy. Known plants use reviewed copy, other valid identities may request short questions.</summary>
public sealed class PlantObservationContentService : MonoBehaviour
{
    private int generation;
    private UnityWebRequest request;
    private Coroutine loading;

    public void Load(PlantSaveEntry entry, Action<ObservationPoint[]> changed)
    {
        Cancel();
        if (!isActiveAndEnabled) return;
        int owner = generation;
        var known = PlantObservationPolicy.Known(entry?.plantName);
        if (known != null) { changed?.Invoke(known); return; }
        string key = PlantDetailIdentity.Key(entry?.plantName, entry?.scientificName);
        if (key == null) { changed?.Invoke(PlantObservationPolicy.Fallback); return; }
        var cache = new PlantDetailCache(Application.persistentDataPath);
        string cacheKey = "observation|" + key;
        byte[] bytes = cache.Read(cacheKey);
        if (bytes != null)
        {
            if (bytes.Length <= PlantObservationProtocol.MaximumCacheBytes &&
                PlantObservationProtocol.TryReadCache(Encoding.UTF8.GetString(bytes), key, DateTimeOffset.UtcNow, out var points))
            { changed?.Invoke(points); return; }
            cache.Remove(cacheKey);
        }
        // Capture immutable request text before the entry may be replaced by another detail screen.
        string body = PlantObservationProtocol.CreateRequest(entry);
        changed?.Invoke(PlantObservationPolicy.Fallback);
        if (!Current(owner)) return;
        loading = StartCoroutine(Generate(body, key, cacheKey, cache, owner, changed));
    }

    private IEnumerator Generate(string body, string key, string cacheKey, PlantDetailCache cache, int owner,
        Action<ObservationPoint[]> changed)
    {
        yield return null;
        if (!Current(owner)) yield break;
        if (!TryBegin(body, out var pending, out var operation)) { loading = null; yield break; }
        while (!operation.isDone && pending.downloadedBytes <= PlantObservationProtocol.MaximumResponseBytes)
        {
            yield return null;
            if (!Current(owner)) yield break;
        }
        if (!Current(owner)) yield break;
        bool success = operation.isDone && pending.result == UnityWebRequest.Result.Success &&
            pending.downloadedBytes <= PlantObservationProtocol.MaximumResponseBytes;
        string response = success ? pending.downloadHandler.text : null;
        request = null;
        if (!operation.isDone) pending.Abort();
        pending.Dispose();
        loading = null;
        if (!success || !PlantObservationProtocol.TryReadResponse(response, out var points) || !Current(owner)) yield break;
        cache.Write(cacheKey, Encoding.UTF8.GetBytes(PlantObservationProtocol.SerializeCache(key, points, DateTimeOffset.UtcNow)));
        if (Current(owner)) changed?.Invoke(points);
    }

    private bool TryBegin(string body, out UnityWebRequest pending, out UnityWebRequestAsyncOperation operation)
    {
        pending = null; operation = null;
        try
        {
            string key = GeminiManager.Instance != null ? GeminiManager.Instance.ActiveApiKey : null;
            if (string.IsNullOrWhiteSpace(key)) return false;
            pending = new UnityWebRequest(GeminiManager.TextGenerationUrl, UnityWebRequest.kHttpVerbPOST);
            pending.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            pending.downloadHandler = new DownloadHandlerBuffer();
            pending.SetRequestHeader("Content-Type", "application/json");
            pending.SetRequestHeader("x-goog-api-key", key);
            pending.timeout = PlantObservationProtocol.TimeoutSeconds;
            pending.redirectLimit = 0;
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

    private bool Current(int owner) => owner == generation && isActiveAndEnabled;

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
    }

    private void OnDisable() => Cancel();
    private void OnDestroy() => Cancel();
}

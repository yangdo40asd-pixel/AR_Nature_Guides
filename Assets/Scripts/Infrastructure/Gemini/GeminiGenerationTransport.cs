using System.Text;
using UnityEngine.Networking;

/// <summary>Creates JSON POST requests; coroutine lifetime, timeout and acceptance stay with the caller.</summary>
internal static class GeminiGenerationTransport
{
    public static UnityWebRequest Create(string url, string json)
    {
        var request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        return request;
    }
}

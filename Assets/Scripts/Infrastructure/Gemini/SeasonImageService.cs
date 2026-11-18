using System;

using System.Collections;

using System.Collections.Generic;

using System.Text;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.Networking;

using TMPro;


/// <summary>Owns seasonal download generations and the textures they create.</summary>
internal sealed class SeasonImageService : IDisposable
{
    private readonly MonoBehaviour host;
    private readonly Func<string, Image> resolveImage;
    private readonly Func<string, Sprite> placeholder;
    private readonly Dictionary<string, Sprite> ownedSeasonSprites = new Dictionary<string, Sprite>();
    private int seasonImageGeneration;
    private Sprite springPlaceholder => placeholder("Spring_Slot");
    private Sprite summerPlaceholder => placeholder("Summer_Slot");
    private Sprite autumnPlaceholder => placeholder("Autumn_Slot");
    private Sprite winterPlaceholder => placeholder("Winter_Slot");
    public SeasonImageService(MonoBehaviour host, Func<string, Image> resolveImage, Func<string, Sprite> placeholder)
    { this.host = host; this.resolveImage = resolveImage; this.placeholder = placeholder; }
    public void Dispose()
    {
        ++seasonImageGeneration;
        foreach (Sprite sprite in ownedSeasonSprites.Values)
        {
            if (sprite == null) continue;
            UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }
        ownedSeasonSprites.Clear();
    }


    public void Load(string scientificName)
    {
        Reset();

        if (string.IsNullOrEmpty(scientificName) || scientificName.Contains("미발견"))
            return;

        string cleanName = scientificName;
        int parenIndex = cleanName.IndexOf('(');
        if (parenIndex >= 0)
            cleanName = cleanName.Substring(0, parenIndex).Trim();

        host.StartCoroutine(SearchAndLoadSeasonImage("Spring_Slot", cleanName + " spring", springPlaceholder));
        host.StartCoroutine(SearchAndLoadSeasonImage("Summer_Slot", cleanName + " summer", summerPlaceholder));
        host.StartCoroutine(SearchAndLoadSeasonImage("Autumn_Slot", cleanName + " autumn", autumnPlaceholder));
        host.StartCoroutine(SearchAndLoadSeasonImage("Winter_Slot", cleanName + " winter", winterPlaceholder));
    }

    public void Reset()
    {
        ++seasonImageGeneration;
        ApplyPlaceholder("Spring_Slot", springPlaceholder);
        ApplyPlaceholder("Summer_Slot", summerPlaceholder);
        ApplyPlaceholder("Autumn_Slot", autumnPlaceholder);
        ApplyPlaceholder("Winter_Slot", winterPlaceholder);
        foreach (Sprite sprite in ownedSeasonSprites.Values)
        {
            if (sprite == null) continue;
            UnityEngine.Object.Destroy(sprite.texture);
            UnityEngine.Object.Destroy(sprite);
        }
        ownedSeasonSprites.Clear();
    }

    private void ApplyPlaceholder(string slotName, Sprite placeholder)
    {
        Image img = resolveImage(slotName);
        if (img == null) return;
        img.sprite = placeholder;
    }

    private IEnumerator SearchAndLoadSeasonImage(string slotName, string query, Sprite fallbackSprite)
    {
        int generation = seasonImageGeneration;
        string searchQuery = query + " filetype:jpg OR filetype:png";
        string searchUrl = "https://commons.wikimedia.org/w/api.php?action=query&list=search" +
                           "&srnamespace=6&format=json&utf8=1&srsearch=" + Uri.EscapeDataString(searchQuery);

        using (UnityWebRequest searchReq = UnityWebRequest.Get(searchUrl))
        {
            searchReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
            searchReq.timeout = 15;
            yield return searchReq.SendWebRequest();
            if (generation != seasonImageGeneration) yield break;

            if (searchReq.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning($"[WikiSearch] 검색 API 실패 → 플레이스홀더 표시: {searchReq.error}");
                ApplyPlaceholder(slotName, fallbackSprite);
                yield break;
            }

            string fileTitle = ExtractFileTitleFromJson(searchReq.downloadHandler.text);
            if (string.IsNullOrEmpty(fileTitle))
            {
                Debug.LogWarning($"[WikiSearch] '{query}' 검색 결과 없음 → 플레이스홀더 표시");
                ApplyPlaceholder(slotName, fallbackSprite);
                yield break;
            }

            string infoUrl = "https://commons.wikimedia.org/w/api.php?action=query&prop=imageinfo" +
                             "&iiprop=url&format=json&titles=" + Uri.EscapeDataString(fileTitle);

            using (UnityWebRequest infoReq = UnityWebRequest.Get(infoUrl))
            {
                infoReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
                infoReq.timeout = 15;
                yield return infoReq.SendWebRequest();
                if (generation != seasonImageGeneration) yield break;

                if (infoReq.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning($"[WikiSearch] 이미지 정보 API 실패 → 플레이스홀더 표시");
                    ApplyPlaceholder(slotName, fallbackSprite);
                    yield break;
                }

                string imageUrl = ExtractImageUrlFromJson(infoReq.downloadHandler.text);
                if (string.IsNullOrEmpty(imageUrl))
                {
                    Debug.LogWarning($"[WikiSearch] URL 추출 실패 → 플레이스홀더 표시");
                    ApplyPlaceholder(slotName, fallbackSprite);
                    yield break;
                }

                string urlLower = imageUrl.ToLower();
                bool isValidImage = urlLower.EndsWith(".jpg") || urlLower.EndsWith(".jpeg") ||
                                    urlLower.EndsWith(".png") || urlLower.EndsWith(".webp");
                if (!isValidImage)
                {
                    Debug.LogWarning($"[WikiSearch] '{fileTitle}'은 이미지 파일이 아님 ({System.IO.Path.GetExtension(imageUrl)}) → 플레이스홀더 표시");
                    ApplyPlaceholder(slotName, fallbackSprite);
                    yield break;
                }

                using (UnityWebRequest imgReq = UnityWebRequestTexture.GetTexture(imageUrl))
                {
                    imgReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
                    imgReq.timeout = 15;
                    yield return imgReq.SendWebRequest();

                    if (imgReq.result == UnityWebRequest.Result.Success)
                    {
                        Texture2D texture = DownloadHandlerTexture.GetContent(imgReq);
                        if (generation != seasonImageGeneration)
                        {
                            UnityEngine.Object.Destroy(texture);
                            yield break;
                        }
                        Image targetImg = resolveImage(slotName);
                        if (targetImg != null)
                        {
                            targetImg.sprite = Sprite.Create(
                                texture,
                                new Rect(0, 0, texture.width, texture.height),
                                new Vector2(0.5f, 0.5f));
                            ownedSeasonSprites[slotName] = targetImg.sprite;
                            Debug.Log($"[WikiSearch] '{slotName}' 실제 이미지 로드 완료: {query}");
                        }
                        else UnityEngine.Object.Destroy(texture);
                    }
                    else
                    {
                        Debug.LogWarning($"[WikiSearch] 텍스처 다운로드 실패 → 플레이스홀더 표시: {imgReq.error}");
                        if (generation == seasonImageGeneration) ApplyPlaceholder(slotName, fallbackSprite);
                    }
                }
            }
        }
    }

    private string ExtractFileTitleFromJson(string json)
    {
        int titleIdx = json.IndexOf("\"title\":\"");
        if (titleIdx >= 0)
        {
            int start = titleIdx + 9;
            int end = json.IndexOf("\"", start);
            if (end > start)
                return json.Substring(start, end - start);
        }
        titleIdx = json.IndexOf("\"title\": \"");
        if (titleIdx >= 0)
        {
            int start = titleIdx + 10;
            int end = json.IndexOf("\"", start);
            if (end > start)
                return json.Substring(start, end - start);
        }
        return null;
    }

    private string ExtractImageUrlFromJson(string json)
    {
        int urlIdx = json.IndexOf("\"url\":\"");
        if (urlIdx >= 0)
        {
            int start = urlIdx + 7;
            int end = json.IndexOf("\"", start);
            if (end > start)
                return json.Substring(start, end - start);
        }
        urlIdx = json.IndexOf("\"url\": \"");
        if (urlIdx >= 0)
        {
            int start = urlIdx + 8;
            int end = json.IndexOf("\"", start);
            if (end > start)
                return json.Substring(start, end - start);
        }
        return null;
    }

}

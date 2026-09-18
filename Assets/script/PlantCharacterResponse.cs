using System;
using UnityEngine;

public enum GeminiRequestType
{
    Recognition,
    Question,
    Detail,
    Teacher
}

public enum CharacterEmotion
{
    Neutral,
    Happy,
    Curious,
    Surprised,
    Sad,
    Thinking
}

public enum CharacterAnimation
{
    Idle,
    Wave,
    Nod,
    Think,
    Celebrate,
    Encourage
}

/// <summary>
/// Gemini 식물 정보와 캐릭터 표현을 함께 전달하는 Week 4 응답 규격.
/// 필드명은 Gemini JSON 스키마와 일치해야 한다.
/// </summary>
[Serializable]
public class PlantCharacterResponse
{
    public string plantName;
    public string scientificName;
    public string bloomSeason;
    public string primarySeason;
    public string description;
    public string ecologyInfo;
    public string springInfo;
    public string summerInfo;
    public string autumnInfo;
    public string winterInfo;
    public string dialogue;
    public string emotion;
    public string animation;

    public CharacterEmotion Emotion { get; private set; } = CharacterEmotion.Neutral;
    public CharacterAnimation Animation { get; private set; } = CharacterAnimation.Idle;

    public void ApplySafeDefaults(string fallbackPlantName)
    {
        if (string.IsNullOrWhiteSpace(plantName))
            plantName = string.IsNullOrWhiteSpace(fallbackPlantName) ? "알 수 없는 식물" : fallbackPlantName;

        if (string.IsNullOrWhiteSpace(dialogue))
        {
            dialogue = plantName == "알 수 없는 식물"
                ? "아직 어떤 식물인지 잘 모르겠어. 조금 더 가까이에서 다시 보여줄래?"
                : $"우와, {plantName}구나! 우리 같이 특징을 알아보자!";
        }

        Emotion = ParseEmotion(emotion);
        Animation = ParseAnimation(animation);
        emotion = Emotion.ToString().ToLowerInvariant();
        animation = Animation.ToString().ToLowerInvariant();
    }

    public static PlantCharacterResponse CreateNetworkFallback(string plantName)
    {
        PlantCharacterResponse fallback = new PlantCharacterResponse
        {
            plantName = string.IsNullOrWhiteSpace(plantName) ? "알 수 없는 식물" : plantName,
            scientificName = "정보를 불러오지 못했어요",
            bloomSeason = "-",
            primarySeason = "봄",
            description = "지금은 식물 정보를 불러오지 못했어요.",
            ecologyInfo = "인터넷 연결을 확인하고 다시 시도해 주세요.",
            springInfo = "-",
            summerInfo = "-",
            autumnInfo = "-",
            winterInfo = "-",
            dialogue = "앗, 지금은 답을 가져오지 못했어. 인터넷을 확인하고 다시 해볼래?",
            emotion = "sad",
            animation = "encourage"
        };
        fallback.ApplySafeDefaults(plantName);
        return fallback;
    }

    private static CharacterEmotion ParseEmotion(string value)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "happy": return CharacterEmotion.Happy;
            case "curious": return CharacterEmotion.Curious;
            case "surprised": return CharacterEmotion.Surprised;
            case "sad": return CharacterEmotion.Sad;
            case "thinking": return CharacterEmotion.Thinking;
            default: return CharacterEmotion.Neutral;
        }
    }

    private static CharacterAnimation ParseAnimation(string value)
    {
        switch ((value ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "wave": return CharacterAnimation.Wave;
            case "nod": return CharacterAnimation.Nod;
            case "think": return CharacterAnimation.Think;
            case "celebrate": return CharacterAnimation.Celebrate;
            case "encourage": return CharacterAnimation.Encourage;
            default: return CharacterAnimation.Idle;
        }
    }
}

public static class GeminiCharacterResponseParser
{
    public static bool TryParse(
        string rawText,
        string fallbackPlantName,
        out PlantCharacterResponse response,
        out string error)
    {
        response = null;
        error = null;

        if (string.IsNullOrWhiteSpace(rawText))
        {
            error = "응답이 비어 있습니다.";
            return false;
        }

        string cleaned = rawText.Trim();
        int firstBrace = cleaned.IndexOf('{');
        int lastBrace = cleaned.LastIndexOf('}');
        if (firstBrace < 0 || lastBrace <= firstBrace)
        {
            error = "JSON 객체를 찾을 수 없습니다.";
            return false;
        }

        cleaned = cleaned.Substring(firstBrace, lastBrace - firstBrace + 1);
        try
        {
            response = JsonUtility.FromJson<PlantCharacterResponse>(cleaned);
            if (response == null)
            {
                error = "JSON을 캐릭터 응답으로 변환하지 못했습니다.";
                return false;
            }

            response.ApplySafeDefaults(fallbackPlantName);
            return true;
        }
        catch (Exception ex)
        {
            response = null;
            error = ex.Message;
            return false;
        }
    }
}

public static class GeminiRequestPolicy
{
    public static bool ShouldShowDetailCard(GeminiRequestType requestType)
    {
        return requestType == GeminiRequestType.Detail;
    }

    public static bool ShouldSaveToDictionary(
        GeminiRequestType requestType,
        bool isFallback,
        string resolvedPlantName)
    {
        return !isFallback &&
               PlantCatalog.Normalize(resolvedPlantName) != null &&
               (requestType == GeminiRequestType.Recognition ||
                requestType == GeminiRequestType.Detail);
    }
}

public sealed class RecognitionRequestGate
{
    private string lastPlant = string.Empty;
    private float lastRequestTime = -999f;

    public bool TryAcquire(string plantName, float currentTime, float cooldownSeconds)
    {
        bool recentlyRequested = plantName == lastPlant &&
                                 currentTime - lastRequestTime < cooldownSeconds;
        if (recentlyRequested)
            return false;

        lastPlant = plantName;
        lastRequestTime = currentTime;
        return true;
    }

    public void Reset()
    {
        lastPlant = string.Empty;
        lastRequestTime = -999f;
    }
}

#if UNITY_EDITOR
[UnityEditor.InitializeOnLoad]
public static class Week4CharacterPipelineSelfTest
{
    private const string TestVersion = "Week4CharacterPipelineSelfTest_v1";

    static Week4CharacterPipelineSelfTest()
    {
        UnityEditor.EditorApplication.delayCall += RunAfterCompile;
    }

    [UnityEditor.MenuItem("AR Nature Guides/Run Week 4 Self Tests")]
    public static void RunFromMenu()
    {
        Run(logSuccess: true);
    }

    private static void RunAfterCompile()
    {
        if (UnityEditor.SessionState.GetBool(TestVersion, false))
            return;

        UnityEditor.SessionState.SetBool(TestVersion, true);
        Run(logSuccess: true);
    }

    public static bool Run(bool logSuccess)
    {
        try
        {
            TestNormalJson();
            TestMissingDialogue();
            TestInvalidEmotionAndAnimation();
            TestCodeFence();
            TestMalformedJson();
            TestRequestPolicy();
            TestRecognitionGate();
            TestFallback();

            if (logSuccess)
                Debug.Log("[Week4SelfTest] PASS 8/8 — JSON, fallback, 요청 정책, 중복 호출 방지");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Week4SelfTest] FAIL — {ex.Message}");
            return false;
        }
    }

    private static void TestNormalJson()
    {
        string json = "{\"plantName\":\"민들레\",\"scientificName\":\"Taraxacum officinale\",\"bloomSeason\":\"3월~5월\",\"primarySeason\":\"봄\",\"description\":\"특징\",\"ecologyInfo\":\"생태\",\"springInfo\":\"봄\",\"summerInfo\":\"여름\",\"autumnInfo\":\"가을\",\"winterInfo\":\"겨울\",\"dialogue\":\"민들레를 찾았구나!\",\"emotion\":\"happy\",\"animation\":\"wave\"}";
        Require(GeminiCharacterResponseParser.TryParse(json, "민들레", out PlantCharacterResponse parsed, out _), "정상 JSON 파싱 실패");
        Require(parsed.scientificName == "Taraxacum officinale", "식물 정보 필드 손실");
        Require(parsed.Emotion == CharacterEmotion.Happy && parsed.Animation == CharacterAnimation.Wave, "캐릭터 필드 파싱 실패");
    }

    private static void TestMissingDialogue()
    {
        Require(GeminiCharacterResponseParser.TryParse("{\"plantName\":\"튤립\"}", "튤립", out PlantCharacterResponse parsed, out _), "dialogue 누락 JSON 파싱 실패");
        Require(!string.IsNullOrWhiteSpace(parsed.dialogue), "dialogue 기본값 미적용");
    }

    private static void TestInvalidEmotionAndAnimation()
    {
        string json = "{\"plantName\":\"장미\",\"dialogue\":\"안녕!\",\"emotion\":\"excited_typo\",\"animation\":\"jump_typo\"}";
        Require(GeminiCharacterResponseParser.TryParse(json, "장미", out PlantCharacterResponse parsed, out _), "오타 JSON 파싱 실패");
        Require(parsed.Emotion == CharacterEmotion.Neutral, "잘못된 emotion 기본값 실패");
        Require(parsed.Animation == CharacterAnimation.Idle, "잘못된 animation 기본값 실패");
    }

    private static void TestCodeFence()
    {
        string fenced = "```json\n{\"plantName\":\"데이지\",\"dialogue\":\"반가워!\",\"emotion\":\"curious\",\"animation\":\"nod\"}\n```";
        Require(GeminiCharacterResponseParser.TryParse(fenced, "데이지", out PlantCharacterResponse parsed, out _), "코드 블록 JSON 처리 실패");
        Require(parsed.plantName == "데이지", "코드 블록 데이터 손실");
    }

    private static void TestMalformedJson()
    {
        Require(!GeminiCharacterResponseParser.TryParse("{\"plantName\":", "튤립", out _, out _), "잘못된 JSON을 성공으로 처리함");
    }

    private static void TestRequestPolicy()
    {
        Require(!GeminiRequestPolicy.ShouldShowDetailCard(GeminiRequestType.Recognition), "인식 응답이 상세 카드를 열도록 설정됨");
        Require(GeminiRequestPolicy.ShouldShowDetailCard(GeminiRequestType.Detail), "상세 요청 카드 정책 실패");
        Require(GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Recognition, false, "튤립"), "최초 인식 저장 정책 실패");
        Require(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Question, false, "튤립"), "질문 응답 중복 저장 정책 실패");
        Require(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Recognition, true, "튤립"), "fallback 저장 방지 실패");
    }

    private static void TestRecognitionGate()
    {
        RecognitionRequestGate gate = new RecognitionRequestGate();
        Require(gate.TryAcquire("튤립", 10f, 8f), "첫 인식 차단");
        Require(!gate.TryAcquire("튤립", 12f, 8f), "동일 식물 연속 인식 허용");
        Require(gate.TryAcquire("장미", 13f, 8f), "다른 식물 인식 차단");
        Require(gate.TryAcquire("장미", 22f, 8f), "쿨다운 이후 인식 차단");
    }

    private static void TestFallback()
    {
        PlantCharacterResponse fallback = PlantCharacterResponse.CreateNetworkFallback("해바라기");
        Require(fallback.Emotion == CharacterEmotion.Sad, "fallback 감정 실패");
        Require(fallback.Animation == CharacterAnimation.Encourage, "fallback 동작 실패");
        Require(!string.IsNullOrWhiteSpace(fallback.dialogue), "fallback 대사 누락");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
#endif

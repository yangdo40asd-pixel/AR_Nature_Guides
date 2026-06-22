using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class GeminiManager : MonoBehaviour
{
    private static GeminiManager _instance;
    public static GeminiManager Instance => _instance;

    [Header("API Settings")]
    [SerializeField] private string apiKey = "AQ.Ab8RN6J0b2p2bzo-jnQO6DVCvOVK1qHt40P2ifXBCo0DvIcYcg";
    private const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

    [Header("YOLO 신뢰도 임계값")]
    [Tooltip("이 값 이상이면 YOLO 결과를 Gemini 프롬프트에 강한 힌트로 전달. 최종 식물명은 이미지 분석 결과를 우선.")]
    [Range(0f, 1f)]
    [SerializeField] private float yoloConfidenceThreshold = 0.75f;

    private static readonly string[] AllowedPlants = { "데이지", "민들레", "장미", "해바라기", "튤립" };
    private const string AllowedPlantsLabel = "데이지, 민들레, 장미, 해바라기, 튤립";

    [Header("피그마 상세 정보 UI 컴포넌트 레퍼런스")]
    [SerializeField] private GameObject plantInfoCardPanel;
    [SerializeField] private GameObject plantDictionaryPanel; // [추가] 뒷배경 도감 패널 전체 레퍼런스
    [SerializeField] private GameObject statusFeedbackPanel;
    [SerializeField] private GameObject voiceSearchPanel;
    [SerializeField] private GameObject bottomNavigationPanel;

    [Space(10)]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI scientificNameText; // 피그마 학명 칸
    [SerializeField] private TextMeshProUGUI bloomSeasonText;    // 피그마 개화시기 칸
    [SerializeField] private TextMeshProUGUI descriptionText;    // 피그마 특징 칸
    [SerializeField] private TextMeshProUGUI ecologyInfoText;    // 피그마 생태 정보 칸
    [SerializeField] private TextMeshProUGUI categoryTagText;    // Img_CategoryTag (예: 봄의 정령)

    [Header("정적 계절 정보 UI 컴포넌트 레퍼런스 (노란색 슬롯 4개)")]
    [SerializeField] private TextMeshProUGUI springText;
    [SerializeField] private TextMeshProUGUI summerText;
    [SerializeField] private TextMeshProUGUI autumnText;
    [SerializeField] private TextMeshProUGUI winterText;

    // 계절별 대체 이미지 (Inspector 또는 Resources 자동 로드)
    [Header("계절별 대체 이미지 (로드 실패 시 표시)")]
    [SerializeField] private Sprite springPlaceholder;
    [SerializeField] private Sprite summerPlaceholder;
    [SerializeField] private Sprite autumnPlaceholder;
    [SerializeField] private Sprite winterPlaceholder;

    private string lastSpokenText = ""; // 스피커 버튼 클릭 시 재생할 텍스트 저장용

    private static readonly Dictionary<string, string> KnownPlantSeasonMap = new Dictionary<string, string>
    {
        { "튤립", "봄" },
        { "데이지", "봄" },
        { "민들레", "봄" },
        { "장미", "여름" },
        { "해바라기", "여름" },
    };

    private static void RefreshOverlayUiState()
    {
        AppScreenFlow.RefreshOverlayUi();
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);

        // Inspector에 연결되지 않은 경우 Resources 폴더에서 자동 로드 시도
        if (springPlaceholder == null)
            springPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Spring_Placeholder");
        if (summerPlaceholder == null)
            summerPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Summer_Placeholder");
        if (autumnPlaceholder == null)
            autumnPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Autumn_Placeholder");
        if (winterPlaceholder == null)
            winterPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Winter_Placeholder");

        if (springPlaceholder == null)
            Debug.LogWarning("[GeminiManager] 봄 플레이스홀더 로드 실패. Inspector에서 직접 연결하거나 Resources/SeasonPlaceholders/ 폴더를 확인하세요.");
        else
            Debug.Log("[GeminiManager] 계절 플레이스홀더 4종 로드 완료.");

        if (categoryTagText == null)
            categoryTagText = FindCategoryTagText();
    }

    private TextMeshProUGUI FindCategoryTagText()
    {
        if (plantInfoCardPanel == null) return null;

        foreach (Transform child in plantInfoCardPanel.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "Img_CategoryTag") continue;

            TextMeshProUGUI tmp = child.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                Debug.Log("[GeminiManager] Img_CategoryTag 텍스트 자동 연결 완료.");
                return tmp;
            }
        }

        Debug.LogWarning("[GeminiManager] Img_CategoryTag 텍스트를 찾지 못했습니다.");
        return null;
    }

    private void UpdateCategoryTag(string plantName, string primarySeason, string bloomSeason)
    {
        if (categoryTagText == null) return;

        string season = ResolvePrimarySeason(plantName, primarySeason, bloomSeason);
        categoryTagText.text = $"{season}의 정령";
        Debug.Log($"[GeminiManager] 계절 태그 갱신: {categoryTagText.text} (식물: {plantName})");
    }

    private string ResolvePrimarySeason(string plantName, string primarySeason, string bloomSeason)
    {
        string normalized = NormalizeSeasonLabel(primarySeason);
        if (!string.IsNullOrEmpty(normalized))
            return normalized;

        normalized = ExtractSeasonFromText(bloomSeason);
        if (!string.IsNullOrEmpty(normalized))
            return normalized;

        if (!string.IsNullOrEmpty(plantName))
        {
            foreach (KeyValuePair<string, string> pair in KnownPlantSeasonMap)
            {
                if (plantName.Contains(pair.Key))
                    return pair.Value;
            }
        }

        return "사계";
    }

    private static string NormalizeSeasonLabel(string season)
    {
        if (string.IsNullOrWhiteSpace(season)) return null;

        string trimmed = season.Trim();
        if (trimmed.Contains("봄") || trimmed.Equals("spring", StringComparison.OrdinalIgnoreCase)) return "봄";
        if (trimmed.Contains("여름") || trimmed.Equals("summer", StringComparison.OrdinalIgnoreCase)) return "여름";
        if (trimmed.Contains("가을") || trimmed.Equals("autumn", StringComparison.OrdinalIgnoreCase) || trimmed.Equals("fall", StringComparison.OrdinalIgnoreCase)) return "가을";
        if (trimmed.Contains("겨울") || trimmed.Equals("winter", StringComparison.OrdinalIgnoreCase)) return "겨울";

        return null;
    }

    private static string ExtractSeasonFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        if (text.Contains("봄")) return "봄";
        if (text.Contains("여름")) return "여름";
        if (text.Contains("가을")) return "가을";
        if (text.Contains("겨울")) return "겨울";

        return null;
    }

    // 로컬 DB에 저장된 데이터를 기반으로 상세 정보 카드를 즉시 활성화하는 함수
    public void DisplayCachedPlantInfo(PlantSaveEntry entry)
    {
        if (entry == null) return;

        // [교정] 상세 정보 패널 활성화 시 도감 본체 숨김
        if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
        if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(false);
        RefreshOverlayUiState();

        // 데이터가 비어있는 미발견 카드(Dummy) 대응 삼항 연산자 예외 처리
        if (plantNameText != null)
            plantNameText.text = entry.plantName;

        if (scientificNameText != null)
            scientificNameText.text = string.IsNullOrEmpty(entry.scientificName) ? "미발견 고유 학명" : entry.scientificName;

        if (bloomSeasonText != null)
            bloomSeasonText.text = string.IsNullOrEmpty(entry.bloomSeason) ? "개화 시기 정보 미해금" : entry.bloomSeason;

        if (descriptionText != null)
            descriptionText.text = string.IsNullOrEmpty(entry.description) ? "카메라 탐험을 통해 이 식물의 도장을 깨보세요!" : entry.description;

        if (ecologyInfoText != null)
            ecologyInfoText.text = string.IsNullOrEmpty(entry.ecologyInfo) ? "생태 정보 미해금 상태" : entry.ecologyInfo;

        // [계절 데이터 캐시 매핑] 장부에 데이터가 없으면 미해금 상태로 출력
        if (springText != null) springText.text = string.IsNullOrEmpty(entry.springInfo) ? "미해금" : entry.springInfo;
        if (summerText != null) summerText.text = string.IsNullOrEmpty(entry.summerInfo) ? "미해금" : entry.summerInfo;
        if (autumnText != null) autumnText.text = string.IsNullOrEmpty(entry.autumnInfo) ? "미해금" : entry.autumnInfo;
        if (winterText != null) winterText.text = string.IsNullOrEmpty(entry.winterInfo) ? "미해금" : entry.winterInfo;

        UpdateCategoryTag(entry.plantName, entry.primarySeason, entry.bloomSeason);

        // 계절별 이미지 검색 및 다운로드 로딩 개시
        LoadSeasonalImages(entry.scientificName);

        Debug.Log($"[GeminiManager] 도감 기록으로부터 {entry.plantName} 상세 정보 카드를 갱신했습니다.");
    }

    // 상세 정보 카드 패널을 닫을 때 호출할 함수 (닫기 버튼에 연결)
    public void ClosePlantInfoPanel()
    {
        AppScreenFlow.ClosePlantInfoCard();
    }

    /// <summary>
    /// STT 없이 버튼 한 번으로 식물에 대해 Gemini에 질문한다.
    /// </summary>
    public void AskPlantQuick(string plantName, string userQuestion = null)
    {
        if (string.IsNullOrWhiteSpace(plantName))
            return;

        PlantContext.UpdateResolvedPlantName(plantName, 1f);

        if (UIManager.Instance != null)
            UIManager.Instance.SetUIState(UIManager.AppState.Processing);

        if (TTSManager.Instance != null)
            TTSManager.Instance.Speak($"{plantName}에 대해 알아볼게!");

        string question = string.IsNullOrWhiteSpace(userQuestion)
            ? $"{plantName}에 대해 쉽게 알려줘"
            : userQuestion;

        RequestPlantInfoWithConfidence(plantName, question, 1f, includeImage: false, loadSeasonImages: false);
    }

    public void RequestPlantInfo(string plantName, string userQuestion)
    {
        // PlantContext의 현재 신뢰도를 기반으로 YOLO 확정 여부 결정
        float confidence = PlantContext.LastConfidence;
        RequestPlantInfoWithConfidence(plantName, userQuestion, confidence);
    }

    /// <summary>
    /// 선생님 프로필 화면 — 음성 질문에 대한 대화형 답변 (식물 카드 열지 않음).
    /// </summary>
    public void RequestTeacherConversation(string userQuestion)
    {
        if (string.IsNullOrWhiteSpace(userQuestion))
            return;

        if (string.IsNullOrEmpty(apiKey) || apiKey.StartsWith("YOUR_"))
        {
            TeacherProfilePanelManager.Instance?.OnTeacherError("API 키가 설정되지 않았어요.");
            return;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            TeacherProfilePanelManager.Instance?.OnTeacherError("인터넷에 연결되어 있지 않아요. 연결 후 다시 말해줄래?");
            return;
        }

        StartCoroutine(SendTeacherConversationPost(userQuestion));
    }

    private IEnumerator SendTeacherConversationPost(string userQuestion)
    {
        string plantHint = PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물"
            ? $"현재 아이가 보고 있는 식물: {PlantContext.CurrentPlantName}."
            : "현재 특정 식물이 인식되지 않았을 수 있어.";

        string systemInstruction =
            "너는 초등학생에게 자연과 식물을 가르치는 친근한 선생님이야. " +
            "아이가 음성으로 한 질문에 2~4문장으로 쉽게 답해. " +
            "반드시 아래 JSON만 출력해. 마크다운이나 다른 설명은 금지.\n" +
            "{\n  \"answer\": \"아이에게 들려줄 답변 문장\"\n}";

        string fullPrompt = $"{systemInstruction}\n\n{plantHint}\n[아이의 질문]: {userQuestion}";
        string escapedPrompt = fullPrompt.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");
        string jsonBody = $"{{\"generationConfig\":{{\"temperature\":0.7,\"topP\":0.9}},\"contents\":[{{\"parts\":[{{\"text\":\"{escapedPrompt}\"}}]}}]}}";
        string requestUrl = $"{ApiUrl}?key={apiKey}";

        using (UnityWebRequest request = new UnityWebRequest(requestUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                ParseTeacherConversationResponse(request.downloadHandler.text);
            }
            else
            {
                string errorMsg = request.error;
                if (!string.IsNullOrEmpty(request.downloadHandler.text))
                    errorMsg += $" ({request.downloadHandler.text})";

                Debug.LogError($"[Gemini] 선생님 대화 API 실패: {errorMsg}");
                TeacherProfilePanelManager.Instance?.OnTeacherError("잠시 답을 못 들었어요. 다시 말해줄래?");
            }
        }
    }

    private void ParseTeacherConversationResponse(string jsonResponse)
    {
        try
        {
            GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);
            if (response.candidates == null || response.candidates.Length == 0)
            {
                TeacherProfilePanelManager.Instance?.OnTeacherError("답을 이해하지 못했어요. 다시 말해줄래?");
                return;
            }

            string aiJsonText = CleanGeminiJsonText(response.candidates[0].content.parts[0].text);
            TeacherAnswerData parsed = JsonUtility.FromJson<TeacherAnswerData>(aiJsonText);
            string answer = string.IsNullOrWhiteSpace(parsed.answer) ? aiJsonText : parsed.answer;

            if (string.IsNullOrWhiteSpace(answer))
            {
                TeacherProfilePanelManager.Instance?.OnTeacherError("답을 만들지 못했어요. 다시 말해줄래?");
                return;
            }

            lastSpokenText = StripForTts(answer);
            TeacherProfilePanelManager.Instance?.OnTeacherAnswerReceived(answer);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Gemini] 선생님 대화 파싱 실패: {ex.Message}");
            TeacherProfilePanelManager.Instance?.OnTeacherError("답을 정리하지 못했어요. 다시 말해줄래?");
        }
    }

    private static string StripForTts(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        string clean = text.Replace("*", "").Replace("#", "").Replace("\n", " ");
        return System.Text.RegularExpressions.Regex.Replace(clean, "<.*?>", string.Empty);
    }

    public void RequestPlantInfoWithConfidence(
        string plantName,
        string userQuestion,
        float confidence,
        bool includeImage = true,
        bool loadSeasonImages = true)
    {
        if (string.IsNullOrEmpty(apiKey) || apiKey.StartsWith("YOUR_"))
        {
            Debug.LogError("Gemini API Key가 올바르게 설정되지 않았습니다.");
            return;
        }

        // 식물이 인식되지 않은 상태에서 질문이 왔을 때 안내
        if (plantName == "알 수 없는 식물" || string.IsNullOrEmpty(plantName))
        {
            Debug.LogWarning("[Gemini] 현재 인식된 식물이 없습니다. 음성 질문 전에 카메라로 식물을 인식시켜 주세요.");
            plantName = "이 식물";
            confidence = 0f; // 미인식 상태이므로 신뢰도 0으로 강제
        }

        if (confidence >= yoloConfidenceThreshold)
        {
            Debug.Log($"[GeminiManager] YOLO 신뢰도 {confidence * 100f:F0}% → '{plantName}' 강한 힌트. 최종 판별은 크롭 이미지 분석 우선.");
        }
        else
        {
            Debug.Log($"[GeminiManager] YOLO 신뢰도 {confidence * 100f:F0}% → 이미지 기반 재판별 모드.");
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.LogWarning("[네트워크 경고] 기기가 인터넷에 연결되어 있지 않습니다. 로컬 더미 모드로 전환합니다.");

            if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            TriggerOfflineFallback(plantName);
            return;
        }

        if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
        if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);

        StartCoroutine(SendGeminiPost(plantName, userQuestion, confidence, includeImage, loadSeasonImages));
    }

    private IEnumerator SendGeminiPost(
        string plantName,
        string userQuestion,
        float yoloConfidence,
        bool includeImage = true,
        bool loadSeasonImages = true)
    {
        string yoloHint;
        if (string.IsNullOrEmpty(plantName) || plantName == "알 수 없는 식물" || plantName == "이 식물")
        {
            yoloHint = "YOLO 1차 탐지: 없음 (이미지에서 직접 판별 필요)";
        }
        else
        {
            yoloHint = $"YOLO 1차 탐지: '{plantName}' (신뢰도 {yoloConfidence * 100f:F0}%)";
        }

        string nameInstruction =
            "[중요 식별 규칙]\n" +
            $"1. 이 앱은 오직 다음 5가지 꽃만 인식합니다: {AllowedPlantsLabel}\n" +
            "2. 첨부된 이미지는 꽃 부분만 잘라낸(crop) 사진입니다. 반드시 이미지를 직접 보고 판별하세요.\n" +
            $"3. {yoloHint}\n" +
            "4. plantName은 위 5가지 중 정확히 하나만 입력하세요. 해당 없으면 '알 수 없는 식물'.\n" +
            "5. YOLO 결과와 이미지가 다르면 반드시 이미지 분석 결과를 우선하세요.\n" +
            "6. plantName에 맞는 학명/설명/계절정보만 작성하세요. 다른 꽃의 정보를 섞지 마세요.";

        string systemInstruction = "너는 초등학교 선생님이야. 아이들에게 식물을 친근하게 설명하고 있어. " +
                                   "아이가 음성으로 물어본 질문이 있다면 그 질문에 맞춰서 답변을 구성해줘. " +
                                   "반드시 아래의 지정된 JSON 구조로만 답변해야 해. 마크다운 기호(```json)나 다른 부연 설명은 절대 포함하지 말고 순수 JSON 문자열만 출력해.\n\n" +
                                   "{\n" +
                                   $"  \"plantName\": \"반드시 {AllowedPlantsLabel} 중 하나 또는 알 수 없는 식물\",\n" +
                                   "  \"scientificName\": \"학명과 과명 입력 (예: Tulipa gesneriana (백합과))\",\n" +
                                   "  \"bloomSeason\": \"개화 시기 입력 (예: 4월 ~ 5월 (봄철))\",\n" +
                                   "  \"primarySeason\": \"이 식물의 대표 개화/관상 계절. 반드시 봄, 여름, 가을, 겨울 중 하나만 입력\",\n" +
                                   "  \"description\": \"식물의 특징 설명 (2줄 이내, 경어체). 아이 질문에 답하는 내용을 포함해.\",\n" +
                                   "  \"ecologyInfo\": \"원산지 및 생태 정보 설명 (2줄 이내, 경어체)\",\n" +
                                   "  \"springInfo\": \"봄철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"summerInfo\": \"여름철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"autumnInfo\": \"가을철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"winterInfo\": \"겨울철 변화나 상태 설명 (1줄 이내, 경어체)\"\n" +
                                   "}";

        string questionPart = "";
        if (!string.IsNullOrWhiteSpace(userQuestion))
        {
            questionPart = $"\n\n[아이의 질문]: {userQuestion}\n" +
                           "위 질문에 우선적으로 답변해 주고, 그 답변을 description 필드에 자연스럽게 포함시켜. " +
                           "질문과 관련된 계절 정보도 springInfo~winterInfo에 최대한 맞춰서 채워.";
        }

        string fullPrompt = $"{systemInstruction}\n\n[식물 정보]: {nameInstruction}{questionPart}";

        string jsonBody;
        string escapedPrompt = fullPrompt.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r");

        // Gemini 호출 직전 최신 크롭 이미지로 갱신 (빠른 질문 버튼은 텍스트 전용)
        if (includeImage && PlantContext.LastTextureReference != null)
            PlantContext.CaptureCurrentFrame();

        if (includeImage && PlantContext.LastCapturedJpgBytes != null)
        {
            string base64Image = Convert.ToBase64String(PlantContext.LastCapturedJpgBytes);
            jsonBody = $"{{\"generationConfig\":{{\"temperature\":0.2,\"topP\":0.85}},\"contents\":[{{\"parts\":[" +
                       $"{{\"text\":\"{escapedPrompt}\"}}," +
                       $"{{\"inlineData\":{{\"mimeType\":\"image/jpeg\",\"data\":\"{base64Image}\"}}}}" +
                       $"]}}]}}";
            Debug.Log("[GeminiManager] 멀티모달(크롭 이미지+텍스트) 분석 요청을 생성했습니다.");
        }
        else
        {
            jsonBody = $"{{\"generationConfig\":{{\"temperature\":0.2,\"topP\":0.85}},\"contents\":[{{\"parts\":[" +
                       $"{{\"text\":\"{escapedPrompt}\"}}" +
                       $"]}}]}}";
            Debug.LogWarning("[GeminiManager] 이미지 없이 텍스트 전용 분석 요청을 생성했습니다.");
        }

        string requestUrl = $"{ApiUrl}?key={apiKey}";

        using (UnityWebRequest request = new UnityWebRequest(requestUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("Gemini API 서버로 분석 요청 전송 중...");
            yield return request.SendWebRequest();

            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                ParseAndDisplayResponse(plantName, request.downloadHandler.text, userQuestion, yoloConfidence, loadSeasonImages);
            }
            else
            {
                string errorMsg = $"{request.error}";
                if (!string.IsNullOrEmpty(request.downloadHandler.text))
                {
                    errorMsg += $" ({request.downloadHandler.text})";
                }
                Debug.LogError($"Gemini API 통신 실패: {errorMsg}");
                TriggerOfflineFallback(plantName, $"API 서버 연결 실패: {errorMsg}");
            }
        }
    }

    private void TriggerOfflineFallback(string plantName, string errorMessage = "네트워크 연결 또는 API 응답 오류")
    {
        string safeError = errorMessage.Replace("\"", "'").Replace("\n", " ").Replace("\r", "");
        
        // 제미나이 에러 발생 시 TTS로 즉시 피드백
        if (TTSManager.Instance != null)
        {
            TTSManager.Instance.Speak("죄송해요, 인식이 안 됐어요.");
            Debug.Log("[GeminiManager] 제미나이 통신 실패로 인한 TTS 안내 음성 송출");
        }

        string dummyJsonData = "{\n" +
                               "  \"scientificName\": \"<color=#FF0000>AI 시스템 오류 발생</color>\",\n" +
                               "  \"bloomSeason\": \"오류 원인 확인 필요\",\n" +
                               "  \"primarySeason\": \"봄\",\n" +
                               $"  \"description\": \"제미나이 서버 응답을 받지 못했습니다.\\n에러 내용: {safeError}\",\n" +
                               "  \"ecologyInfo\": \"API 키, 인터넷 연결, 혹은 서버 상태를 확인해 주세요.\",\n" +
                               "  \"springInfo\": \"-\",\n" +
                               "  \"summerInfo\": \"-\",\n" +
                               "  \"autumnInfo\": \"-\",\n" +
                               "  \"winterInfo\": \"-\"\n" +
                               "}";

        string dummyResponseJson = $"{{\"candidates\":[{{\"content\":{{\"parts\":[{{\"text\":\"{dummyJsonData.Replace("\"", "\\\"").Replace("\n", "")}\"}}]}}}}]}}";

        ParseAndDisplayResponse(plantName, dummyResponseJson, "", PlantContext.LastConfidence, loadSeasonImages: true);
    }

    private string ResolvePlantName(string yoloName, string geminiName, float yoloConfidence)
    {
        string normalizedGemini = NormalizeToAllowedPlant(geminiName);
        string normalizedYolo = NormalizeToAllowedPlant(yoloName);

        bool hasGemini = !string.IsNullOrEmpty(normalizedGemini);
        bool hasYolo = !string.IsNullOrEmpty(normalizedYolo);

        if (hasGemini && hasYolo)
        {
            if (normalizedGemini == normalizedYolo)
                return normalizedGemini;

            Debug.LogWarning($"[GeminiManager] 식물명 불일치 → YOLO:{normalizedYolo}({yoloConfidence * 100f:F0}%) vs Gemini:{normalizedGemini}. 이미지 분석 결과 채택.");
            return normalizedGemini;
        }

        if (hasGemini)
            return normalizedGemini;

        if (hasYolo && yoloConfidence >= 0.5f)
            return normalizedYolo;

        return hasYolo ? normalizedYolo : "알 수 없는 식물";
    }

    private string NormalizeToAllowedPlant(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return null;

        string trimmed = name.Trim().Replace(" ", "");

        foreach (string allowed in AllowedPlants)
        {
            if (trimmed == allowed || trimmed.Contains(allowed))
                return allowed;
        }

        return null;
    }

    private string CleanGeminiJsonText(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return rawText;

        string cleaned = rawText.Trim();

        if (cleaned.StartsWith("```"))
        {
            int firstBrace = cleaned.IndexOf('{');
            int lastBrace = cleaned.LastIndexOf('}');
            if (firstBrace >= 0 && lastBrace > firstBrace)
                cleaned = cleaned.Substring(firstBrace, lastBrace - firstBrace + 1);
        }

        return cleaned;
    }

    private void ParseAndDisplayResponse(
        string plantName,
        string jsonResponse,
        string userQuestion = "",
        float yoloConfidence = 0f,
        bool loadSeasonImages = true)
    {
        try
        {
            GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);

            if (response.candidates != null && response.candidates.Length > 0)
            {
                string aiJsonText = CleanGeminiJsonText(response.candidates[0].content.parts[0].text);
                Debug.Log($"[Gemini 원본 데이터 수신]: {aiJsonText}");

                PlantParsedData parsedData = JsonUtility.FromJson<PlantParsedData>(aiJsonText);

                string resolvedPlantName = ResolvePlantName(plantName, parsedData.plantName, yoloConfidence);
                Debug.Log($"[GeminiManager] 최종 식물명 → '{resolvedPlantName}' (YOLO:{plantName}, Gemini:{parsedData.plantName})");

                PlantContext.UpdateResolvedPlantName(resolvedPlantName);

                // [교정] 런타임 실시간 API 분석 수신 시 도감 본체 숨김 처리 후 상세 카드 활성화
                if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
                if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(false);
                RefreshOverlayUiState();

                // UI 컴포넌트에 실시간 수신 데이터 매핑
                if (plantNameText != null) plantNameText.text = resolvedPlantName;

                // [예외 처리] 사용자가 모든 텍스트를 하나의 'Text_Content' 슬롯에 몰아서 연결했을 경우 (덮어쓰기 방지)
                if (descriptionText != null && descriptionText == ecologyInfoText)
                {
                    descriptionText.text = $"<color=#A0A0A0>학명: {parsedData.scientificName}</color>\n" +
                                           $"<color=#A0A0A0>개화 시기: {parsedData.bloomSeason}</color>\n\n" +
                                           $"{parsedData.description}\n\n" +
                                           $"[생태 정보]\n{parsedData.ecologyInfo}";
                }
                else
                {
                    // 정상적으로 각각의 텍스트 슬롯이 나뉘어 연결된 경우
                    if (scientificNameText != null) scientificNameText.text = parsedData.scientificName;
                    if (bloomSeasonText != null) bloomSeasonText.text = parsedData.bloomSeason;
                    if (descriptionText != null) descriptionText.text = parsedData.description;
                    if (ecologyInfoText != null) ecologyInfoText.text = parsedData.ecologyInfo;
                }

                // 계절 4개 카드 슬롯 텍스트 출력
                if (springText != null) springText.text = parsedData.springInfo;
                if (summerText != null) summerText.text = parsedData.summerInfo;
                if (autumnText != null) autumnText.text = parsedData.autumnInfo;
                if (winterText != null) winterText.text = parsedData.winterInfo;

                UpdateCategoryTag(resolvedPlantName, parsedData.primarySeason, parsedData.bloomSeason);

                if (LocalDBManager.Instance != null)
                {
                    PlantSaveEntry entry = BuildPlantSaveEntry(resolvedPlantName, parsedData);
                    bool saved = LocalDBManager.Instance.SaveExpandedPlant(entry);
                    if (!saved)
                    {
                        Debug.LogWarning("[GeminiManager] 도감 카드가 가득 차서 이번 식물은 저장되지 않았습니다.");
                    }
                    else
                    {
                        PlantDictionaryUI dictionaryUI = FindAnyObjectByType<PlantDictionaryUI>(FindObjectsInactive.Include);
                        if (dictionaryUI != null && dictionaryUI.isActiveAndEnabled)
                            dictionaryUI.RefreshDictionary();
                    }
                }
                else
                {
                    Debug.LogWarning("LocalDBManager 인스턴스를 찾을 수 없습니다.");
                }

                if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Idle);

                // [TTS 수동 재생용 텍스트 저장]
                lastSpokenText = CreateSpokenText(resolvedPlantName, parsedData, userQuestion);
                Debug.Log($"[Gemini] TTS 재생 준비 완료 (사용자가 스피커 버튼 누르면 재생): {lastSpokenText}");

                if (loadSeasonImages)
                    LoadSeasonalImages(parsedData.scientificName);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"피그마 프로토콜 파싱 에러: {ex.Message}\n원본 수신 데이터: {jsonResponse}");
            TriggerOfflineFallback(plantName, $"응답 데이터 해석 실패: {ex.Message}");
        }
    }

    // TTS 버튼 클릭 시 호출할 함수
    public void PlayTTS()
    {
        if (TTSManager.Instance != null && !string.IsNullOrEmpty(lastSpokenText))
        {
            TTSManager.Instance.Speak(lastSpokenText);
            Debug.Log($"[Gemini] 스피커 버튼 클릭 -> TTS 재생: {lastSpokenText}");
        }
    }

    private PlantSaveEntry BuildPlantSaveEntry(string plantName, PlantParsedData parsedData)
    {
        return new PlantSaveEntry
        {
            plantName = plantName,
            scientificName = parsedData.scientificName,
            bloomSeason = parsedData.bloomSeason,
            primarySeason = parsedData.primarySeason,
            description = parsedData.description,
            ecologyInfo = parsedData.ecologyInfo,
            discoveredDate = DateTime.Now.ToString("MM.dd"),
            capturedPhotoBase64 = GetCapturedPhotoBase64(),
            springInfo = parsedData.springInfo,
            summerInfo = parsedData.summerInfo,
            autumnInfo = parsedData.autumnInfo,
            winterInfo = parsedData.winterInfo
        };
    }

    private static string GetCapturedPhotoBase64()
    {
        if (PlantContext.LastCapturedJpgBytes == null || PlantContext.LastCapturedJpgBytes.Length == 0)
            return null;

        return Convert.ToBase64String(PlantContext.LastCapturedJpgBytes);
    }

    private string CreateSpokenText(string plantName, PlantParsedData data, string userQuestion)
    {
        // 사용자가 화면(Plant_Info_Card_Panel)에서 보는 정보 위주로 깔끔하게 구성
        string rawText = $"{plantName}에 대해 알려줄게. {data.description} {data.ecologyInfo}";

        // TTS 엔진이 특수기호나 마크다운(별표 등)을 그대로 읽지 않도록 필터링
        string cleanText = rawText.Replace("*", "").Replace("#", "").Replace("\n", " ");
        cleanText = System.Text.RegularExpressions.Regex.Replace(cleanText, "<.*?>", string.Empty); // HTML 태그 제거

        if (cleanText.Length > 200)
        {
            cleanText = cleanText.Substring(0, 197) + "...";
        }

        return cleanText;
    }

    #region 계절별 이미지 동적 로딩 (위키미디어 연동 + 계절 플레이스홀더 폴백)


    public void LoadSeasonalImages(string scientificName)
    {
        ResetSeasonalImages();

        if (string.IsNullOrEmpty(scientificName) || scientificName.Contains("미발견"))
            return;

        // 괄호 안의 과명 제거 (예: "Forsythia koreana (물푸레나무과)" -> "Forsythia koreana")
        string cleanName = scientificName;
        int parenIndex = cleanName.IndexOf('(');
        if (parenIndex >= 0)
            cleanName = cleanName.Substring(0, parenIndex).Trim();

        StartCoroutine(SearchAndLoadSeasonImage("Spring_Slot", cleanName + " spring",  springPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Summer_Slot", cleanName + " summer", summerPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Autumn_Slot", cleanName + " autumn", autumnPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Winter_Slot", cleanName + " winter", winterPlaceholder));
    }

    public void ResetSeasonalImages()
    {
        ApplyPlaceholder("Spring_Slot", springPlaceholder);
        ApplyPlaceholder("Summer_Slot", summerPlaceholder);
        ApplyPlaceholder("Autumn_Slot", autumnPlaceholder);
        ApplyPlaceholder("Winter_Slot", winterPlaceholder);
    }

    /// <summary>
    /// 슬롯에 계절 플레이스홀더를 적용. placeholder가 null이면 기존 sprite 유지.
    /// </summary>
    private void ApplyPlaceholder(string slotName, Sprite placeholder)
    {
        Image img = FindSeasonImage(slotName);
        if (img == null) return;
        if (placeholder != null)
            img.sprite = placeholder;
    }

    private Image FindSeasonImage(string slotName)
    {
        if (plantInfoCardPanel != null)
        {
            Transform[] allChildren = plantInfoCardPanel.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in allChildren)
            {
                if (child.name == slotName)
                {
                    // 1. 슬롯 오브젝트 자체에 Image 컴포넌트가 있으면 반환
                    Image selfImg = child.GetComponent<Image>();
                    if (selfImg != null) return selfImg;

                    // 2. 자식들 중에서 첫 번째 Image 컴포넌트를 찾아 반환
                    Image childImg = child.GetComponentInChildren<Image>(true);
                    if (childImg != null) return childImg;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// 위키미디어에서 계절 이미지를 검색해 로드. 실패하거나 이미지 파일이 아니면
    /// 해당 계절의 귀여운 플레이스홀더를 대신 표시.
    /// </summary>
    private IEnumerator SearchAndLoadSeasonImage(string slotName, string query, Sprite fallbackSprite)
    {
        // 1. 위키미디어 공용 검색 API (이미지 파일 네임스페이스 6, jpg/png 키워드 추가)
        string searchQuery = query + " filetype:jpg OR filetype:png";
        string searchUrl = "https://commons.wikimedia.org/w/api.php?action=query&list=search" +
                           "&srnamespace=6&format=json&utf8=1&srsearch=" + Uri.EscapeDataString(searchQuery);

        using (UnityWebRequest searchReq = UnityWebRequest.Get(searchUrl))
        {
            searchReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
            yield return searchReq.SendWebRequest();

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

            // 2. 이미지 정보 API로 실제 다운로드 URL 획득
            string infoUrl = "https://commons.wikimedia.org/w/api.php?action=query&prop=imageinfo" +
                             "&iiprop=url&format=json&titles=" + Uri.EscapeDataString(fileTitle);

            using (UnityWebRequest infoReq = UnityWebRequest.Get(infoUrl))
            {
                infoReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
                yield return infoReq.SendWebRequest();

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

                // 3. 이미지 파일 여부 검증 (PDF, SVG 등 비이미지 파일 필터링)
                string urlLower = imageUrl.ToLower();
                bool isValidImage = urlLower.EndsWith(".jpg") || urlLower.EndsWith(".jpeg") ||
                                    urlLower.EndsWith(".png") || urlLower.EndsWith(".webp");
                if (!isValidImage)
                {
                    Debug.LogWarning($"[WikiSearch] '{fileTitle}'은 이미지 파일이 아님 ({System.IO.Path.GetExtension(imageUrl)}) → 플레이스홀더 표시");
                    ApplyPlaceholder(slotName, fallbackSprite);
                    yield break;
                }

                // 4. 실제 이미지 텍스처 다운로드
                using (UnityWebRequest imgReq = UnityWebRequestTexture.GetTexture(imageUrl))
                {
                    imgReq.SetRequestHeader("User-Agent", "AR_Nature_Guides/1.0");
                    yield return imgReq.SendWebRequest();

                    if (imgReq.result == UnityWebRequest.Result.Success)
                    {
                        Texture2D texture = DownloadHandlerTexture.GetContent(imgReq);
                        Image targetImg = FindSeasonImage(slotName);
                        if (targetImg != null)
                        {
                            targetImg.sprite = Sprite.Create(
                                texture,
                                new Rect(0, 0, texture.width, texture.height),
                                new Vector2(0.5f, 0.5f));
                            Debug.Log($"[WikiSearch] '{slotName}' 실제 이미지 로드 완료: {query}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[WikiSearch] 텍스처 다운로드 실패 → 플레이스홀더 표시: {imgReq.error}");
                        ApplyPlaceholder(slotName, fallbackSprite);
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
            {
                return json.Substring(start, end - start);
            }
        }
        titleIdx = json.IndexOf("\"title\": \"");
        if (titleIdx >= 0)
        {
            int start = titleIdx + 10;
            int end = json.IndexOf("\"", start);
            if (end > start)
            {
                return json.Substring(start, end - start);
            }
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
            {
                return json.Substring(start, end - start);
            }
        }
        urlIdx = json.IndexOf("\"url\": \"");
        if (urlIdx >= 0)
        {
            int start = urlIdx + 8;
            int end = json.IndexOf("\"", start);
            if (end > start)
            {
                return json.Substring(start, end - start);
            }
        }
        return null;
    }
    #endregion

    #region 데이터 구조체 규격 정의
    [Serializable]
    private struct TeacherAnswerData
    {
        public string answer;
    }

    [Serializable]
    private struct PlantParsedData
    {
        public string plantName; // 제미나이가 이미지 기반 식별한 한글 일반 꽃 이름
        public string scientificName;
        public string bloomSeason;
        public string primarySeason;
        public string description;
        public string ecologyInfo;
        public string springInfo;
        public string summerInfo;
        public string autumnInfo;
        public string winterInfo;
    }

    [Serializable] private struct GeminiRequest { public Content[] contents; }
    [Serializable] private struct GeminiResponse { public Candidate[] candidates; }
    [Serializable] private struct Candidate { public Content content; }
    [Serializable] private struct Content { public Part[] parts; }
    [Serializable] private struct Part { public string text; }
    #endregion
}
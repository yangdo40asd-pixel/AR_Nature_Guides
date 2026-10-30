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
    [SerializeField] private string apiKey = ""; // Local gemini_config.json or GEMINI_API_KEY supplies the key.
    private const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

    [Header("YOLO 신뢰도 임계값")]
    [Tooltip("이 값 이상이면 YOLO 결과를 Gemini 프롬프트에 강한 힌트로 전달. 최종 식물명은 이미지 분석 결과를 우선.")]
    [Range(0f, 1f)]
    [SerializeField] private float yoloConfidenceThreshold = 0.75f;

    [Header("피그마 상세 정보 UI 컴포넌트 레퍼런스")]
    [SerializeField] private GameObject plantInfoCardPanel;
    [SerializeField] private GameObject plantDictionaryPanel;
    [SerializeField] private GameObject statusFeedbackPanel;
    [SerializeField] private GameObject voiceSearchPanel;
    [SerializeField] private GameObject bottomNavigationPanel;

    [Space(10)]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI scientificNameText;
    [SerializeField] private TextMeshProUGUI bloomSeasonText;
    [SerializeField] private TextMeshProUGUI descriptionText;
    [SerializeField] private TextMeshProUGUI ecologyInfoText;
    [SerializeField] private TextMeshProUGUI categoryTagText;

    [Header("정적 계절 정보 UI 컴포넌트 레퍼런스 (노란색 슬롯 4개)")]
    [SerializeField] private TextMeshProUGUI springText;
    [SerializeField] private TextMeshProUGUI summerText;
    [SerializeField] private TextMeshProUGUI autumnText;
    [SerializeField] private TextMeshProUGUI winterText;

    [Header("계절별 대체 이미지 (로드 실패 시 표시)")]
    [SerializeField] private Sprite springPlaceholder;
    [SerializeField] private Sprite summerPlaceholder;
    [SerializeField] private Sprite autumnPlaceholder;
    [SerializeField] private Sprite winterPlaceholder;

    private string lastSpokenText = "";
    private Coroutine recognitionRequestCoroutine;
    private Coroutine questionRequestCoroutine;
    private Coroutine teacherRequestCoroutine;
    private int screenRequestGeneration;
    private int seasonImageGeneration;
    private readonly System.Collections.Generic.Dictionary<string, Sprite> ownedSeasonSprites = new System.Collections.Generic.Dictionary<string, Sprite>();

    private bool IsCurrentScreenRequest(int generation, AppScreenFlow.Screen sourceScreen)
    {
        return generation == screenRequestGeneration; // Root transitions cancel; child screens share the same request owner.
    }

    public void CancelPendingConversationRequests()
    {
        ++screenRequestGeneration;
        CancelCharacterRecognition();
        if (questionRequestCoroutine != null)
            StopCoroutine(questionRequestCoroutine);
        if (teacherRequestCoroutine != null)
            StopCoroutine(teacherRequestCoroutine);
        questionRequestCoroutine = null;
        teacherRequestCoroutine = null;
        if (statusFeedbackPanel != null)
            statusFeedbackPanel.SetActive(false);
    }

    [Serializable]
    private class GeminiRuntimeConfig
    {
        public string apiKey;
    }

    public static string MaskApiKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "(empty)";
        if (key.Length <= 8)
            return "****";
        return key.Substring(0, 4) + "..." + key.Substring(key.Length - 4);
    }

    public string ActiveApiKey
    {
        get
        {
#if UNITY_EDITOR
            string environmentKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY");
            if (string.IsNullOrWhiteSpace(environmentKey))
                environmentKey = Environment.GetEnvironmentVariable(
                    "GEMINI_API_KEY",
                    EnvironmentVariableTarget.User);
            if (!string.IsNullOrWhiteSpace(environmentKey))
                return environmentKey.Trim();
#endif
            TextAsset configAsset = Resources.Load<TextAsset>("gemini_config");
            if (configAsset != null && !string.IsNullOrWhiteSpace(configAsset.text))
            {
                try
                {
                    GeminiRuntimeConfig config = JsonUtility.FromJson<GeminiRuntimeConfig>(configAsset.text);
                    if (config != null && !string.IsNullOrWhiteSpace(config.apiKey))
                        return config.apiKey.Trim();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GeminiManager] gemini_config.json 해석 실패: {ex.Message}");
                }
            }

            return apiKey;
        }
    }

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

        if (springPlaceholder == null)
            springPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Spring_Placeholder");
        if (summerPlaceholder == null)
            summerPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Summer_Placeholder");
        if (autumnPlaceholder == null)
            autumnPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Autumn_Placeholder");
        if (winterPlaceholder == null)
            winterPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Winter_Placeholder");

        if (categoryTagText == null)
            categoryTagText = FindCategoryTagText();

        ResolveSeasonTextReferences();
        Debug.Log($"[GeminiManager] API Key 준비 완료: {MaskApiKey(ActiveApiKey)}");
    }

    private void ResolveSeasonTextReferences()
    {
        if (springText == null) springText = FindSeasonText("Spring_Slot");
        if (summerText == null) summerText = FindSeasonText("Summer_Slot");
        if (autumnText == null) autumnText = FindSeasonText("Autumn_Slot");
        if (winterText == null) winterText = FindSeasonText("Winter_Slot");
    }

    private void OnDestroy()
    {
        ++seasonImageGeneration;
        foreach (Sprite sprite in ownedSeasonSprites.Values)
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
        ownedSeasonSprites.Clear();
        if (_instance == this) _instance = null;
    }

    private TextMeshProUGUI FindSeasonText(string slotName)
    {
        if (plantInfoCardPanel == null)
            return null;

        foreach (Transform child in plantInfoCardPanel.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == slotName)
                return child.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        return null;
    }

    private TextMeshProUGUI FindCategoryTagText()
    {
        if (plantInfoCardPanel == null) return null;

        foreach (Transform child in plantInfoCardPanel.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != "Img_CategoryTag") continue;

            TextMeshProUGUI tmp = child.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
                return tmp;
        }

        return null;
    }

    private void UpdateCategoryTag(string plantName, string primarySeason, string bloomSeason)
    {
        if (categoryTagText == null) return;

        string season = primarySeason;
        if (string.IsNullOrWhiteSpace(season))
        {
            if (!string.IsNullOrWhiteSpace(plantName) && KnownPlantSeasonMap.TryGetValue(plantName, out string knownSeason))
                season = knownSeason;
            else
                season = ExtractSeasonFromText(bloomSeason);
        }

        categoryTagText.text = $"{season ?? "사계절"}의 정령";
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

    public void DisplayCachedPlantInfo(PlantSaveEntry entry)
    {
        if (entry == null || !entry.isFilled) return;
        AppScreenFlow.OpenDetail(entry);
    }

    public void ClosePlantInfoPanel()
    {
        AppScreenFlow.ClosePlantInfoCard();
    }

    public void AskPlantQuick(string plantName, string userQuestion = null)
    {
        if (string.IsNullOrWhiteSpace(plantName))
            return;

        PlantContext.SelectNamedPlant(plantName);

        if (UIManager.Instance != null)
            UIManager.Instance.SetUIState(UIManager.AppState.Processing);

        string question = string.IsNullOrWhiteSpace(userQuestion)
            ? $"{plantName}에 대해 쉽게 알려줘"
            : userQuestion;

        CharacterDirector.Instance?.BeginQuestion();
        RequestPlantInfoWithConfidence(
            plantName,
            question,
            1f,
            includeImage: false,
            loadSeasonImages: false,
            requestType: GeminiRequestType.Question);
    }

    public void RequestPlantInfo(string plantName, string userQuestion)
    {
        float confidence = PlantContext.LastConfidence;
        CharacterDirector.Instance?.BeginQuestion();
        RequestPlantInfoWithConfidence(
            plantName,
            userQuestion,
            confidence,
            requestType: GeminiRequestType.Question);
    }

    public void RequestCharacterRecognition(string plantName, float confidence)
    {
        CancelCharacterRecognition();
        RequestPlantInfoWithConfidence(
            plantName,
            string.Empty,
            confidence,
            includeImage: true,
            loadSeasonImages: false,
            requestType: GeminiRequestType.Recognition);
    }

    public void CancelCharacterRecognition()
    {
        if (recognitionRequestCoroutine == null)
            return;

        StopCoroutine(recognitionRequestCoroutine);
        recognitionRequestCoroutine = null;
        if (statusFeedbackPanel != null)
            statusFeedbackPanel.SetActive(false);
    }

    public void RequestTeacherConversation(string userQuestion)
    {
        if (string.IsNullOrWhiteSpace(userQuestion))
            return;

        string activeApiKey = ActiveApiKey;
        if (string.IsNullOrEmpty(activeApiKey) || activeApiKey.StartsWith("YOUR_"))
        {
            CharacterDirector.Instance?.HandleLocalError("API 키가 설정되지 않았어요.");
            return;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            CharacterDirector.Instance?.HandleLocalError("인터넷에 연결되어 있지 않아요. 연결 후 다시 말해줄래?");
            return;
        }

        if (teacherRequestCoroutine != null)
            StopCoroutine(teacherRequestCoroutine);
        teacherRequestCoroutine = StartCoroutine(SendTeacherConversationPost(userQuestion, activeApiKey));
    }

    private IEnumerator SendTeacherConversationPost(string userQuestion, string activeApiKey)
    {
        int generation = screenRequestGeneration;
        AppScreenFlow.Screen sourceScreen = AppScreenFlow.CurrentScreen;
        string plantHint = PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물"
            ? $"현재 아이가 보고 있는 식물: {PlantContext.CurrentPlantName}."
            : "현재 특정 식물이 인식되지 않았을 수 있어.";

        string systemInstruction =
            "너는 초등학생에게 자연과 식물을 가르치는 친근한 선생님이야. " +
            NatureChatPolicy.Instructions(CharacterChatController.Instance?.Conversation, userQuestion) +
            "반드시 아래 JSON만 출력해. 마크다운이나 다른 설명은 금지.\n" +
            "{\n  \"answer\": \"아이에게 들려줄 답변 문장\"\n}";

        string fullPrompt = $"{systemInstruction}\n\n{plantHint}\n[아이의 질문]: {userQuestion}";
        string escapedPrompt = NatureChatPolicy.Escape(fullPrompt);
        string historyJson = BuildConversationHistoryJson(userQuestion);
        string jsonBody = $"{{\"generationConfig\":{{\"maxOutputTokens\":2048,\"responseMimeType\":\"application/json\",\"responseSchema\":{{\"type\":\"OBJECT\",\"properties\":{{\"answer\":{{\"type\":\"STRING\"}}}},\"required\":[\"answer\"]}}}},\"contents\":[{historyJson}{{\"role\":\"user\",\"parts\":[{{\"text\":\"{escapedPrompt}\"}}]}}]}}";
        string requestUrl = $"{ApiUrl}?key={activeApiKey}";

        using (UnityWebRequest request = new UnityWebRequest(requestUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            request.timeout = 20;
            yield return request.SendWebRequest();

            if (!IsCurrentScreenRequest(generation, sourceScreen))
                yield break;

            if (request.result == UnityWebRequest.Result.Success)
            {
                ParseTeacherConversationResponse(request.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"[Gemini] 선생님 대화 API 실패 (Key: {MaskApiKey(activeApiKey)}): HTTP {request.responseCode}, {request.error}");
                CharacterDirector.Instance?.HandleLocalError("잠시 답을 못 들었어요. 다시 말해줄래?");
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
                CharacterDirector.Instance?.HandleLocalError("답을 이해하지 못했어요. 다시 말해줄래?");
                return;
            }

            string aiJsonText = CleanGeminiJsonText(response.candidates[0].content.parts[0].text);
            TeacherAnswerData parsed = JsonUtility.FromJson<TeacherAnswerData>(aiJsonText);
            string answer = parsed.answer;

            if (string.IsNullOrWhiteSpace(answer))
            {
                CharacterDirector.Instance?.HandleLocalError("답을 만들지 못했어요. 다시 말해줄래?");
                return;
            }

            lastSpokenText = StripForTts(answer);
            CharacterDirector.Instance?.ApplyCharacterResponse(
                new PlantCharacterResponse { dialogue = answer, emotion = "happy", animation = "nod" },
                GeminiRequestType.Question);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Gemini] 선생님 대화 파싱 실패: {ex.Message}");
            CharacterDirector.Instance?.HandleLocalError("답을 정리하지 못했어요. 다시 말해줄래?");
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
        bool loadSeasonImages = true,
        GeminiRequestType requestType = GeminiRequestType.Detail)
    {
        string activeApiKey = ActiveApiKey;
        if (string.IsNullOrEmpty(activeApiKey) || activeApiKey.StartsWith("YOUR_"))
        {
            Debug.LogError("[GeminiManager] Gemini API Key가 올바르게 설정되지 않았습니다.");
            TriggerOfflineFallback(plantName, requestType, "API 키가 설정되지 않음", "API 인증 설정이 필요해. 개발팀 설정을 확인해 줘.");
            return;
        }

        if (plantName == "알 수 없는 식물" || string.IsNullOrEmpty(plantName))
        {
            plantName = "이 식물";
            confidence = 0f;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.LogWarning("[네트워크 경고] 기기가 인터넷에 연결되어 있지 않습니다.");
            if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            TriggerOfflineFallback(plantName, requestType, "네트워크 미연결", "인터넷 연결이 원활하지 않아. 와이파이나 모바일 데이터를 확인해 줄래?");
            return;
        }

        if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
        if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false); // Current screen owns pending feedback.

        if (requestType == GeminiRequestType.Question && questionRequestCoroutine != null)
            StopCoroutine(questionRequestCoroutine);

        Coroutine runner = StartCoroutine(SendGeminiPost(
            plantName,
            userQuestion,
            confidence,
            includeImage,
            loadSeasonImages,
            requestType,
            activeApiKey));

        if (requestType == GeminiRequestType.Recognition)
            recognitionRequestCoroutine = runner;
        else if (requestType == GeminiRequestType.Question)
            questionRequestCoroutine = runner;
    }

    private IEnumerator SendGeminiPost(
        string plantName,
        string userQuestion,
        float yoloConfidence,
        bool includeImage = true,
        bool loadSeasonImages = true,
        GeminiRequestType requestType = GeminiRequestType.Detail,
        string activeApiKey = null)
    {
        int generation = screenRequestGeneration;
        AppScreenFlow.Screen sourceScreen = AppScreenFlow.CurrentScreen;
        int observation = ObservationSession.Current.Id;
        int conversation = CharacterDirector.Instance != null ? CharacterDirector.Instance.ConversationId : -1;
        if (string.IsNullOrWhiteSpace(activeApiKey))
            activeApiKey = ActiveApiKey;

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
            $"1. 이 앱은 오직 다음 5가지 꽃만 인식합니다: {PlantCatalog.AllowedPlantsLabel}\n" +
            "2. 첨부된 이미지는 꽃 부분만 잘라낸(crop) 사진입니다. 반드시 이미지를 직접 보고 판별하세요.\n" +
            $"3. {yoloHint}\n" +
            "4. plantName은 위 5가지 중 정확히 하나만 입력하세요. 해당 없으면 '알 수 없는 식물'.\n" +
            "5. YOLO 결과와 이미지가 다르면 반드시 이미지 분석 결과를 우선하세요.\n" +
            "6. plantName에 맞는 학명/설명/계절정보만 작성하세요. 다른 꽃의 정보를 섞지 마세요.";

        string systemInstruction =
            "너는 자연과 식물을 사랑하고 꽃의 비밀을 잘 아는 다정하고 명랑한 작은 '새싹 요정'이야. " +
            "아이에게 반말이지만 따뜻하고 다정하게 말하고, 어려운 전문용어는 쉬운 말로 바로 풀어 설명해. " +
            (requestType == GeminiRequestType.Question
                ? NatureChatPolicy.Instructions(CharacterChatController.Instance?.Conversation, userQuestion)
                : "식물을 발견한 상황에 맞게 반갑고 신나게 대화해. 전체 대사는 2~4문장으로 제한해. ") +
            "확실하지 않은 사실은 추측하지 말고 모른다고 솔직히 말해. " +
            "상황에 맞는 emotion과 animation을 하나씩 골라. " +
            "반드시 아래의 지정된 JSON 구조로만 답변해야 해. 마크다운 기호(```json)나 다른 부연 설명은 절대 포함하지 말고 순수 JSON 문자열만 출력해.\n\n" +
            "{\n" +
            $"  \"plantName\": \"반드시 {PlantCatalog.AllowedPlantsLabel} 중 하나 또는 알 수 없는 식물\",\n" +
            "  \"scientificName\": \"학명과 과명 입력 (예: Tulipa gesneriana (백합과))\",\n" +
            "  \"bloomSeason\": \"개화 시기 입력 (예: 4월 ~ 5월 (봄철))\",\n" +
            "  \"primarySeason\": \"이 식물의 대표 개화/관상 계절. 반드시 봄, 여름, 가을, 겨울 중 하나만 입력\",\n" +
            "  \"description\": \"도감용 식물의 기본 특징 설명 (2줄 이내, 경어체).\",\n" +
            "  \"ecologyInfo\": \"원산지 및 생태 정보 설명 (2줄 이내, 경어체)\",\n" +
            "  \"springInfo\": \"봄철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
            "  \"summerInfo\": \"여름철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
            "  \"autumnInfo\": \"가을철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
            "  \"winterInfo\": \"겨울철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
            "  \"dialogue\": \"캐릭터가 아이에게 직접 말할 쉽고 친근한 대사. 질문에는 필요한 깊이의 짧은 문단으로 답하고 인식 안내는 짧게 작성\",\n" +
            "  \"emotion\": \"neutral, happy, curious, surprised, sad, thinking 중 하나\",\n" +
            "  \"animation\": \"idle, wave, nod, think, celebrate, encourage 중 하나\"\n" +
            "}";

        if (requestType == GeminiRequestType.Question && PlantCatalog.Normalize(plantName) != null)
        {
            nameInstruction = $"[질문 대상]: {plantName}\n" +
                "지금 선택된 식물에 대한 질문이야. 첨부 사진은 참고 자료이며 재인식하거나 질문 대상을 다른 식물로 바꾸지 마. " +
                "사진이 없으면 사진을 본 것처럼 말하지 말고, 지정된 식물 이름과 도감 기록으로 답해.";
        }

        string questionPart = "";
        if (!string.IsNullOrWhiteSpace(userQuestion))
        {
            questionPart = $"\n\n[아이의 질문]: {userQuestion}\n" +
                           (requestType == GeminiRequestType.Question
                               ? "질문의 답변은 반드시 dialogue 필드에 직접 작성해. dialogue는 인사나 재회 멘트 없이 질문에 대한 답부터 시작하고, 앞선 대화의 내용을 그대로 반복하지 마. description은 도감용 기본 설명으로 유지해. "
                               : "위 질문에 우선적으로 답변해 주고, 그 답변을 description 필드에도 자연스럽게 포함시켜. ") +
                           "질문과 관련된 계절 정보도 springInfo~winterInfo에 최대한 맞춰서 채워.";
        }

        // Week 5: 도감 DB 연동 요약 프롬프트 (W5-C)
        string dictionaryContext = "";
        if (LocalDBManager.Instance != null)
        {
            bool isAlreadySaved = !string.IsNullOrWhiteSpace(plantName) && LocalDBManager.Instance.ContainsPlant(plantName);
            List<string> savedSummaries = LocalDBManager.Instance.GetDiscoveredPlantSummaryList();
            int savedCount = savedSummaries.Count;
            string savedListStr = savedCount > 0 ? string.Join(", ", savedSummaries) : "없음";

            if (isAlreadySaved && requestType == GeminiRequestType.Recognition)
            {
                dictionaryContext = $"\n\n[저장된 도감 식물]: {savedListStr}\n" +
                                    $"[도감 기억 연동]: 이 식물('{plantName}')은 아이가 전에 이미 발견해서 도감에 저장해둔 식물이야! 대사(dialogue)에 '전에 도감에 저장했던 꽃이네!'처럼 자연스럽게 알아보고 반가워하는 뉘앙스를 담아줘. (단, 도감에 명시된 발견일 외의 허위 정보를 지어내지 말 것)";
            }
            else if (isAlreadySaved)
            {
                dictionaryContext = $"\n\n[저장된 도감 식물]: {savedListStr}\n" +
                                    "[질문 응답 규칙]: 이미 도감에 저장된 식물이지만, 이번에는 후속 질문이므로 저장 사실이나 재회 인사를 언급하지 말고 질문에 바로 답해.";
            }
            else if (savedCount > 0)
            {
                dictionaryContext = $"\n\n[저장된 도감 식물]: {savedListStr}\n" +
                                    $"[도감 상태]: 아이의 도감에는 현재 {savedCount}개의 식물이 저장되어 있어. 하지만 지금 식물('{plantName}')은 아직 저장되지 않았으니 저장했다고 거짓말하지 마.";
            }
            else
            {
                dictionaryContext = "\n\n[저장된 도감 식물]: 없음 (도감이 비어 있으므로 저장된 식물에 대해 언급하지 말 것)";
            }
        }

        string fullPrompt = $"{systemInstruction}\n\n[식물 정보]: {nameInstruction}{questionPart}{dictionaryContext}";

        string escapedPrompt = NatureChatPolicy.Escape(fullPrompt);
        string generationConfig =
            "\"generationConfig\":{" +
            "\"maxOutputTokens\":2048," +
            "\"responseMimeType\":\"application/json\"," +
            "\"responseSchema\":{" +
            "\"type\":\"OBJECT\"," +
            "\"properties\":{" +
            "\"plantName\":{\"type\":\"STRING\"}," +
            "\"scientificName\":{\"type\":\"STRING\"}," +
            "\"bloomSeason\":{\"type\":\"STRING\"}," +
            "\"primarySeason\":{\"type\":\"STRING\",\"enum\":[\"봄\",\"여름\",\"가을\",\"겨울\"]}," +
            "\"description\":{\"type\":\"STRING\"}," +
            "\"ecologyInfo\":{\"type\":\"STRING\"}," +
            "\"springInfo\":{\"type\":\"STRING\"}," +
            "\"summerInfo\":{\"type\":\"STRING\"}," +
            "\"autumnInfo\":{\"type\":\"STRING\"}," +
            "\"winterInfo\":{\"type\":\"STRING\"}," +
            "\"dialogue\":{\"type\":\"STRING\"}," +
            "\"emotion\":{\"type\":\"STRING\",\"enum\":[\"neutral\",\"happy\",\"curious\",\"surprised\",\"sad\",\"thinking\"]}," +
            "\"animation\":{\"type\":\"STRING\",\"enum\":[\"idle\",\"wave\",\"nod\",\"think\",\"celebrate\",\"encourage\"]}" +
            "}," +
            "\"required\":[\"plantName\",\"scientificName\",\"bloomSeason\",\"primarySeason\",\"description\",\"ecologyInfo\",\"springInfo\",\"summerInfo\",\"autumnInfo\",\"winterInfo\",\"dialogue\",\"emotion\",\"animation\"]" +
            "}}";

        if (includeImage && PlantContext.LastTextureReference != null)
            PlantContext.CaptureCurrentFrame();

        string historyJson = BuildConversationHistoryJson(userQuestion);
        string currentTextPart = $"{{\"text\":\"{escapedPrompt}\"}}";
        string currentParts = currentTextPart;
        if (includeImage && PlantContext.LastCapturedJpgBytes != null)
        {
            string base64Image = Convert.ToBase64String(PlantContext.LastCapturedJpgBytes);
            currentParts += $",{{\"inlineData\":{{\"mimeType\":\"image/jpeg\",\"data\":\"{base64Image}\"}}}}";
            Debug.Log("[GeminiManager] 멀티모달(크롭 이미지+텍스트) 분석 요청을 생성했습니다.");
        }
        else
        {
            Debug.LogWarning("[GeminiManager] 이미지 없이 텍스트 전용 분석 요청을 생성했습니다.");
        }
        string jsonBody = $"{{{generationConfig},\"contents\":[{historyJson}{{\"role\":\"user\",\"parts\":[{currentParts}]}}]}}";

        string requestUrl = $"{ApiUrl}?key={activeApiKey}";

        using (UnityWebRequest request = new UnityWebRequest(requestUrl, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            Debug.Log("Gemini API 서버로 분석 요청 전송 중...");
            request.timeout = 20;
            yield return request.SendWebRequest();

            if (!IsCurrentScreenRequest(generation, sourceScreen))
                yield break;
            if (observation != ObservationSession.Current.Id) yield break;
            if ((requestType == GeminiRequestType.Recognition || requestType == GeminiRequestType.Question) &&
                conversation >= 0 && CharacterDirector.Instance != null && !CharacterDirector.Instance.IsCurrentConversation(conversation))
                yield break;

            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                ParseAndDisplayResponse(
                    plantName,
                    request.downloadHandler.text,
                    userQuestion,
                    yoloConfidence,
                    loadSeasonImages,
                    requestType);
            }

            else
            {
                long code = request.responseCode;
                string errorCategory;
                string userDialogue;

                if (request.result == UnityWebRequest.Result.ConnectionError)
                {
                    errorCategory = "네트워크 연결 끊김";
                    userDialogue = "앗, 지금은 인터넷 연결이 불안정해. 와이파이나 모바일 데이터를 확인해 줄래?";
                }
                else if (code == 400 || code == 401 || code == 403)
                {
                    errorCategory = $"API 인증 오류(HTTP {code})";
                    userDialogue = "API 인증에 문제가 발생했어. 설정을 확인해 주세요.";
                }
                else if (code == 429)
                {
                    errorCategory = "요청 한도 초과(HTTP 429)";
                    userDialogue = "질문이 너무 많아서 잠시 쉬고 있어. 조금 이따가 다시 물어봐 줄래?";
                }
                else
                {
                    errorCategory = $"HTTP 오류({code})";
                    userDialogue = "서버에서 답을 가져오지 못했어. 잠시 후 다시 시도해 줘.";
                }

                Debug.LogError($"[GeminiManager] API 통신 실패 (Key: {MaskApiKey(activeApiKey)}): {errorCategory}, {request.error}");
                TriggerOfflineFallback(plantName, requestType, $"{errorCategory}: {request.error}", userDialogue);
            }
        }

        if (requestType == GeminiRequestType.Recognition)
            recognitionRequestCoroutine = null;
        else if (requestType == GeminiRequestType.Question)
            questionRequestCoroutine = null;
    }

    private static string EscapeJson(string value)
    {
        return NatureChatPolicy.Escape(value);
    }

    private string BuildConversationHistoryJson(string currentQuestion)
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Chat ||
            CharacterChatController.Instance == null)
            return string.Empty;

        List<GeminiChatMessage> history = CharacterChatController.Instance.GetGeminiHistory(8);
        return NatureChatPolicy.HistoryJson(history, currentQuestion);
    }

    private void TriggerOfflineFallback(
        string plantName,
        GeminiRequestType requestType,
        string errorMessage = "네트워크 연결 또는 API 응답 오류",
        string customDialogue = null)
    {
        PlantCharacterResponse fallback = PlantCharacterResponse.CreateNetworkFallback(plantName);
        if (!string.IsNullOrWhiteSpace(customDialogue))
            fallback.dialogue = customDialogue;

        Debug.LogWarning($"[GeminiManager] {requestType} fallback 적용: {errorMessage}");
        HandleParsedResponse(
            plantName,
            fallback,
            string.Empty,
            PlantContext.LastConfidence,
            loadSeasonImages: requestType == GeminiRequestType.Detail,
            requestType,
            isFallback: true);
    }

    private string ResolvePlantName(string yoloName, string geminiName, float yoloConfidence)
    {
        string normalizedGemini = PlantCatalog.Normalize(geminiName);
        string normalizedYolo = PlantCatalog.Normalize(yoloName);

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
        bool loadSeasonImages = true,
        GeminiRequestType requestType = GeminiRequestType.Detail)
    {
        try
        {
            GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);
            if (response.candidates == null || response.candidates.Length == 0 ||
                response.candidates[0].content.parts == null ||
                response.candidates[0].content.parts.Length == 0)
                throw new FormatException("Gemini 응답에 candidate text가 없습니다.");

            string aiJsonText = response.candidates[0].content.parts[0].text;
            if (!GeminiCharacterResponseParser.TryParse(
                    aiJsonText,
                    plantName,
                    out PlantCharacterResponse parsedData,
                    out string parseError))
                throw new FormatException(parseError);

            HandleParsedResponse(
                plantName,
                parsedData,
                userQuestion,
                yoloConfidence,
                loadSeasonImages,
                requestType,
                isFallback: false);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[GeminiManager] 캐릭터 JSON 파싱 실패: {ex.Message}");
            TriggerOfflineFallback(plantName, requestType, $"응답 데이터 해석 실패: {ex.Message}");
        }
    }

    private void HandleParsedResponse(
        string requestedPlantName,
        PlantCharacterResponse parsedData,
        string userQuestion,
        float yoloConfidence,
        bool loadSeasonImages,
        GeminiRequestType requestType,
        bool isFallback)
    {
        if (requestType == GeminiRequestType.Recognition && !isFallback &&
            PlantCatalog.Normalize(parsedData.plantName) == null)
        {
            ObservationSession.Current.Reject();
            PlantContext.UpdateResolvedPlantName("알 수 없는 식물");
            CharacterDirector.Instance?.OnDetectFail();
            return;
        }
        string resolvedPlantName = requestType == GeminiRequestType.Question && PlantCatalog.Normalize(requestedPlantName) != null
            ? requestedPlantName : ResolvePlantName(requestedPlantName, parsedData.plantName, yoloConfidence);
        parsedData.plantName = resolvedPlantName;
        if (requestType == GeminiRequestType.Recognition)
        {
            if (isFallback) ObservationSession.Current.Fail("설명을 가져오지 못했어요. 다시 연결해 볼까요?");
            else ObservationSession.Current.Resolve(ObservationSession.Current.Id, BuildPlantSaveEntry(resolvedPlantName, parsedData));
        }
        PlantContext.UpdateResolvedPlantName(resolvedPlantName);

        bool showDetailCard = GeminiRequestPolicy.ShouldShowDetailCard(requestType);
        bool saveToDictionary = GeminiRequestPolicy.ShouldSaveToDictionary(
            requestType,
            isFallback,
            resolvedPlantName);

        if (showDetailCard)
            ApplyDetailCard(resolvedPlantName, parsedData, loadSeasonImages);

        if (saveToDictionary)
            ObservationSession.Current.SetSaved(SaveToDictionary(resolvedPlantName, parsedData));

        lastSpokenText = StripForTts(string.IsNullOrWhiteSpace(parsedData.dialogue)
            ? CreateSpokenText(resolvedPlantName, parsedData, userQuestion)
            : parsedData.dialogue);

        if (requestType == GeminiRequestType.Recognition || requestType == GeminiRequestType.Question)
        {
            if (CharacterDirector.Instance != null)
                CharacterDirector.Instance.ApplyCharacterResponse(parsedData, requestType, isFallback);
            else if (TTSManager.Instance != null)
                TTSManager.Instance.Speak(lastSpokenText);
        }

        if (UIManager.Instance != null)
            UIManager.Instance.SetUIState(UIManager.AppState.Idle);

        Debug.Log($"[GeminiManager] {requestType} 응답 적용 완료: {resolvedPlantName}, {parsedData.emotion}/{parsedData.animation}");
    }

    private void ApplyDetailCard(string resolvedPlantName, PlantCharacterResponse parsedData, bool loadSeasonImages)
    {
        AppScreenFlow.OpenDetail(BuildPlantSaveEntry(resolvedPlantName, parsedData));
    }

    private ObservationSaveState SaveToDictionary(string resolvedPlantName, PlantCharacterResponse parsedData)
    {
        var db = LocalDBManager.Instance;
        var decision = NatureRecordPolicy.BeforeWrite(db != null, db != null && db.ContainsPlant(resolvedPlantName),
            db != null ? db.GetFilledSlotCount() : 0);
        if (decision != ObservationSaveState.None) return decision;
        try
        {
            return LocalDBManager.Instance.SaveExpandedPlant(BuildPlantSaveEntry(resolvedPlantName, parsedData))
                ? ObservationSaveState.Saved : ObservationSaveState.Failed;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Gemini] 기록 저장 실패: " + ex.GetType().Name);
            return ObservationSaveState.Failed;
        }
    }

    public void PlayTTS()
    {
        if ((CharacterDirector.Instance != null && CharacterDirector.Instance.IsAwaitingResponse) ||
            (STTManager.Instance != null && STTManager.Instance.isListening)) return;
        if (TTSManager.Instance != null && !string.IsNullOrEmpty(lastSpokenText))
        {
            TTSManager.Instance.Speak(lastSpokenText);
            Debug.Log($"[Gemini] 스피커 버튼 클릭 -> TTS 재생: {lastSpokenText}");
        }
    }

    private PlantSaveEntry BuildPlantSaveEntry(string plantName, PlantCharacterResponse parsedData)
    {
        return new PlantSaveEntry
        {
            isFilled = true,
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

    private string CreateSpokenText(string plantName, PlantCharacterResponse data, string userQuestion)
    {
        string rawText = $"{plantName}에 대해 알려줄게. {data.description} {data.ecologyInfo}";
        string cleanText = StripForTts(rawText);

        if (cleanText.Length > 200)
            cleanText = cleanText.Substring(0, 197) + "...";

        return cleanText;
    }

    #region 계절별 이미지 동적 로딩 (위키미디어 연동 + 계절 플레이스홀더 폴백)

    public void LoadSeasonalImages(string scientificName)
    {
        ResetSeasonalImages();

        if (string.IsNullOrEmpty(scientificName) || scientificName.Contains("미발견"))
            return;

        string cleanName = scientificName;
        int parenIndex = cleanName.IndexOf('(');
        if (parenIndex >= 0)
            cleanName = cleanName.Substring(0, parenIndex).Trim();

        StartCoroutine(SearchAndLoadSeasonImage("Spring_Slot", cleanName + " spring", springPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Summer_Slot", cleanName + " summer", summerPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Autumn_Slot", cleanName + " autumn", autumnPlaceholder));
        StartCoroutine(SearchAndLoadSeasonImage("Winter_Slot", cleanName + " winter", winterPlaceholder));
    }

    public void ResetSeasonalImages()
    {
        ++seasonImageGeneration;
        ApplyPlaceholder("Spring_Slot", springPlaceholder);
        ApplyPlaceholder("Summer_Slot", summerPlaceholder);
        ApplyPlaceholder("Autumn_Slot", autumnPlaceholder);
        ApplyPlaceholder("Winter_Slot", winterPlaceholder);
        foreach (Sprite sprite in ownedSeasonSprites.Values)
        {
            if (sprite == null) continue;
            Destroy(sprite.texture);
            Destroy(sprite);
        }
        ownedSeasonSprites.Clear();
    }

    private void ApplyPlaceholder(string slotName, Sprite placeholder)
    {
        Image img = FindSeasonImage(slotName);
        if (img == null) return;
        img.sprite = placeholder;
    }

    private Image FindSeasonImage(string slotName)
    {
        if (NatureScreens.Instance != null) return NatureScreens.Instance.FindSeasonImage(slotName);
        if (plantInfoCardPanel != null)
        {
            Transform[] allChildren = plantInfoCardPanel.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in allChildren)
            {
                if (child.name == slotName)
                {
                    Image selfImg = child.GetComponent<Image>();
                    if (selfImg != null) return selfImg;

                    Image childImg = child.GetComponentInChildren<Image>(true);
                    if (childImg != null) return childImg;
                }
            }
        }
        return null;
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
                            Destroy(texture);
                            yield break;
                        }
                        Image targetImg = FindSeasonImage(slotName);
                        if (targetImg != null)
                        {
                            targetImg.sprite = Sprite.Create(
                                texture,
                                new Rect(0, 0, texture.width, texture.height),
                                new Vector2(0.5f, 0.5f));
                            ownedSeasonSprites[slotName] = targetImg.sprite;
                            Debug.Log($"[WikiSearch] '{slotName}' 실제 이미지 로드 완료: {query}");
                        }
                        else Destroy(texture);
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
    #endregion

    #region 데이터 구조체 규격 정의
    [Serializable]
    private struct TeacherAnswerData
    {
        public string answer;
    }

    [Serializable] private struct GeminiRequest { public Content[] contents; }
    [Serializable] private struct GeminiResponse { public Candidate[] candidates; }
    [Serializable] private struct Candidate { public Content content; }
    [Serializable] private struct Content { public Part[] parts; }
    [Serializable] private struct Part { public string text; }
    #endregion
}

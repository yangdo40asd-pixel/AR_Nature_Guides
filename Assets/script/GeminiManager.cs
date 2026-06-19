using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class GeminiManager : MonoBehaviour
{
    private static GeminiManager _instance;
    public static GeminiManager Instance => _instance;

    [Header("Gemini API 설정")]
    [SerializeField] private string apiKey = "YOUR_GEMINI_API_KEY_HERE";
    private const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

    [Header("YOLO 신뢰도 임계값")]
    [Tooltip("이 값 이상이면 YOLO 식별 결과를 확정하고 Gemini는 설명만 생성. 미만이면 Gemini가 이미지로 직접 식별.")]
    [Range(0f, 1f)]
    [SerializeField] private float yoloConfidenceThreshold = 0.70f;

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

    [Header("정적 계절 정보 UI 컴포넌트 레퍼런스 (노란색 슬롯 4개)")]
    [SerializeField] private TextMeshProUGUI springText;
    [SerializeField] private TextMeshProUGUI summerText;
    [SerializeField] private TextMeshProUGUI autumnText;
    [SerializeField] private TextMeshProUGUI winterText;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);

        // Resources/SeasonPlaceholders 폴더에서 계절 대체 이미지 자동 로드
        // Inspector 드래그 없이 런타임에 자동 적용됨
        springPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Spring_Placeholder");
        summerPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Summer_Placeholder");
        autumnPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Autumn_Placeholder");
        winterPlaceholder = Resources.Load<Sprite>("SeasonPlaceholders/Season_Winter_Placeholder");

        if (springPlaceholder == null) Debug.LogWarning("[GeminiManager] 봄 플레이스홀더 로드 실패. Resources/SeasonPlaceholders/ 폴더를 확인하세요.");
        else Debug.Log("[GeminiManager] 계절 플레이스홀더 4종 자동 로드 완료.");
    }

    // 로컬 DB에 저장된 데이터를 기반으로 상세 정보 카드를 즉시 활성화하는 함수
    public void DisplayCachedPlantInfo(PlantSaveEntry entry)
    {
        if (entry == null) return;

        // [교정] 상세 정보 패널 활성화 시 도감 본체 및 하단 네비게이션 바 비활성화
        if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
        if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(false);
        if (bottomNavigationPanel != null) bottomNavigationPanel.SetActive(false);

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

        // 계절별 이미지 검색 및 다운로드 로딩 개시
        LoadSeasonalImages(entry.scientificName);

        Debug.Log($"[GeminiManager] 도감 기록으로부터 {entry.plantName} 상세 정보 카드를 갱신했습니다.");
    }

    // 상세 정보 카드 패널을 닫을 때 호출할 함수 (닫기 버튼에 연결)
    public void ClosePlantInfoPanel()
    {
        if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(false);
        if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(true);  // [교정] 도감 패널 본체 복원
        if (bottomNavigationPanel != null) bottomNavigationPanel.SetActive(true); // 네비게이션 바 재활성화

        // 정보 패널을 닫으면 현재 식물 컨텍스트 초기화 및 계절 이미지도 리셋함
        ResetSeasonalImages();
        PlantContext.Clear();
    }

    public void RequestPlantInfo(string plantName, string userQuestion)
    {
        // PlantContext의 현재 신뢰도를 기반으로 YOLO 확정 여부 결정
        float confidence = PlantContext.LastConfidence;
        RequestPlantInfoWithConfidence(plantName, userQuestion, confidence);
    }

    public void RequestPlantInfoWithConfidence(string plantName, string userQuestion, float confidence)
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

        // [핵심 로직] YOLO 신뢰도 기반 분기
        bool yoloConfirmed = confidence >= yoloConfidenceThreshold;
        if (yoloConfirmed)
        {
            Debug.Log($"[GeminiManager] YOLO 신뢰도 {confidence * 100f:F0}% >= 임계값 {yoloConfidenceThreshold * 100f:F0}% → '{plantName}' 확정. Gemini는 설명/계절정보만 생성.");
        }
        else
        {
            Debug.Log($"[GeminiManager] YOLO 신뢰도 {confidence * 100f:F0}% < 임계값 {yoloConfidenceThreshold * 100f:F0}% → Gemini가 이미지를 보고 직접 식물 이름 판별.");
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

        StartCoroutine(SendGeminiPost(plantName, userQuestion, yoloConfirmed));
    }

    private IEnumerator SendGeminiPost(string plantName, string userQuestion, bool yoloConfirmed = false)
    {
        // [핵심] YOLO 신뢰도에 따라 프롬프트 분기
        // yoloConfirmed=true : YOLO가 확정한 이름을 절대 바꾸지 말고 설명/계절정보만 생성
        // yoloConfirmed=false : 이미지를 보고 Gemini가 직접 식물 이름도 판별
        string nameInstruction;
        if (yoloConfirmed)
        {
            nameInstruction = $"이 식물은 '{plantName}'이야. plantName 필드에는 반드시 '{plantName}'을 그대로 넣어줘. " +
                              "이미지를 확인해도 식물 이름은 절대 바꾸지 말고, 나머지 설명/학명/계절정보만 채워줘.";
        }
        else
        {
            nameInstruction = $"1차 YOLO 탐지 후보는 '{plantName}'이지만 신뢰도가 낮아. " +
                              "첨부된 이미지를 직접 분석해서 실제 식물 이름을 정확히 판별하고 plantName 필드에 넣어줘. " +
                              "후보와 다르다면 이미지 기준으로 올바른 이름을 써줘.";
        }

        string systemInstruction = "너는 초등학교 선생님이야. 아이들에게 식물을 친근하게 설명하고 있어. " +
                                   "아이가 음성으로 물어본 질문이 있다면 그 질문에 맞춰서 답변을 구성해줘. " +
                                   "반드시 아래의 지정된 JSON 구조로만 답변해야 해. 마크다운 기호(```json)나 다른 부연 설명은 절대 포함하지 말고 순수 JSON 문자열만 출력해.\n\n" +
                                   "{\n" +
                                   "  \"plantName\": \"식물의 한글 일반 이름 (예: 튤립, 진달래, 데이지)\",\n" +
                                   "  \"scientificName\": \"학명과 과명 입력 (예: Tulipa gesneriana (백합과))\",\n" +
                                   "  \"bloomSeason\": \"개화 시기 입력 (예: 4월 ~ 5월 (봄철))\",\n" +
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
        if (PlantContext.LastCapturedJpgBytes != null)
        {
            string base64Image = Convert.ToBase64String(PlantContext.LastCapturedJpgBytes);
            // JSON 문자열 수동 조립 (Unity JsonUtility의 null 필드 강제 직렬화 버그 회피 및 멀티모달 데이터 전달)
            jsonBody = $"{{\"contents\":[{{\"parts\":[" +
                       $"{{\"text\":\"{fullPrompt.Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r")}\"}}," +
                       $"{{\"inlineData\":{{\"mimeType\":\"image/jpeg\",\"data\":\"{base64Image}\"}}}}" +
                       $"]}}]}}";
            Debug.Log("[GeminiManager] 멀티모달(이미지+텍스트) 분석 요청을 생성했습니다.");
        }
        else
        {
            jsonBody = $"{{\"contents\":[{{\"parts\":[" +
                       $"{{\"text\":\"{fullPrompt.Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r")}\"}}" +
                       $"]}}]}}";
            Debug.Log("[GeminiManager] 텍스트 전용 분석 요청을 생성했습니다.");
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
                ParseAndDisplayResponse(plantName, request.downloadHandler.text, userQuestion);
            }
            else
            {
                Debug.LogError($"Gemini API 통신 실패: {request.error}\n응답내용: {request.downloadHandler.text}");
                TriggerOfflineFallback(plantName);
            }
        }
    }

    private void TriggerOfflineFallback(string plantName)
    {
        string dummyJsonData = "{\n" +
                               "  \"scientificName\": \"오프라인 모드 (백합과 소속 식물)\",\n" +
                               "  \"bloomSeason\": \"정보 불비 (인터넷 연결이 필요합니다)\",\n" +
                               "  \"description\": \"현재 기기가 오프라인 상태입니다. 기기의 네트워크 설정을 확인해 주세요.\",\n" +
                               "  \"ecologyInfo\": \"인터넷에 연결되면 생성형 AI 선생님의 설명을 들을 수 있습니다.\",\n" +
                               "  \"springInfo\": \"연결 필요\",\n" +
                               "  \"summerInfo\": \"연결 필요\",\n" +
                               "  \"autumnInfo\": \"연결 필요\",\n" +
                               "  \"winterInfo\": \"연결 필요\"\n" +
                               "}";

        string dummyResponseJson = $"{{\"candidates\":[{{\"content\":{{\"parts\":[{{\"text\":\"{dummyJsonData.Replace("\"", "\\\"").Replace("\n", "")}\"}}]}}}}]}}";

        ParseAndDisplayResponse(plantName, dummyResponseJson, "");  // 오프라인은 질문 반영 어려움 (더미 데이터)
    }

    private void ParseAndDisplayResponse(string plantName, string jsonResponse, string userQuestion = "")
    {
        try
        {
            GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);

            if (response.candidates != null && response.candidates.Length > 0)
            {
                string aiJsonText = response.candidates[0].content.parts[0].text;
                Debug.Log($"[Gemini 원본 데이터 수신]: {aiJsonText}");

                PlantParsedData parsedData = JsonUtility.FromJson<PlantParsedData>(aiJsonText);

                // [신뢰도 분기] YOLO 확정 상태면 plantName을 절대 변경하지 않음
                // YOLO 미확정 상태면 Gemini 판별 이름 사용 (비어있으면 YOLO 폴백)
                string resolvedPlantName;
                bool wasYoloConfirmed = PlantContext.LastConfidence >= yoloConfidenceThreshold &&
                                        !string.IsNullOrEmpty(PlantContext.CurrentPlantName);
                if (wasYoloConfirmed)
                {
                    resolvedPlantName = plantName; // YOLO 결과 고수
                    Debug.Log($"[GeminiManager] YOLO 확정 → 식물명 '{plantName}' 유지 (Gemini 판별: '{parsedData.plantName}')");
                }
                else
                {
                    resolvedPlantName = string.IsNullOrEmpty(parsedData.plantName) ? plantName : parsedData.plantName;
                    Debug.Log($"[GeminiManager] Gemini 판별 결과 → '{resolvedPlantName}'");
                }

                // [교정] 런타임 실시간 API 분석 수신 시 도감 본체 숨김 처리 후 상세 카드 활성화
                // if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
                // if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(false);
                // if (bottomNavigationPanel != null) bottomNavigationPanel.SetActive(false);

                // UI 컴포넌트에 실시간 수신 데이터 매핑
                if (plantNameText != null) plantNameText.text = resolvedPlantName;
                if (scientificNameText != null) scientificNameText.text = parsedData.scientificName;
                if (bloomSeasonText != null) bloomSeasonText.text = parsedData.bloomSeason;
                if (descriptionText != null) descriptionText.text = parsedData.description;
                if (ecologyInfoText != null) ecologyInfoText.text = parsedData.ecologyInfo;

                // 계절 4개 카드 슬롯 텍스트 출력
                if (springText != null) springText.text = parsedData.springInfo;
                if (summerText != null) summerText.text = parsedData.summerInfo;
                if (autumnText != null) autumnText.text = parsedData.autumnInfo;
                if (winterText != null) winterText.text = parsedData.winterInfo;

                if (LocalDBManager.Instance != null)
                {
                    PlantSaveEntry entry = new PlantSaveEntry
                    {
                        plantName = resolvedPlantName,
                        scientificName = parsedData.scientificName,
                        bloomSeason = parsedData.bloomSeason,
                        description = parsedData.description,
                        ecologyInfo = parsedData.ecologyInfo,
                        discoveredDate = DateTime.Now.ToString("MM.dd"),

                        springInfo = parsedData.springInfo,
                        summerInfo = parsedData.summerInfo,
                        autumnInfo = parsedData.autumnInfo,
                        winterInfo = parsedData.winterInfo
                    };

                    LocalDBManager.Instance.SaveExpandedPlant(entry);
                }
                else
                {
                    Debug.LogWarning("LocalDBManager 인스턴스를 찾을 수 없습니다.");
                }

                if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Idle);

                // Gemini 응답이 성공적으로 왔으면 TTS로 읽어준다.
                // 질문 내용에 따라 더 적합한 설명을 우선으로 읽어준다.
                if (TTSManager.Instance != null)
                {
                    string spokenText = CreateSpokenText(resolvedPlantName, parsedData, userQuestion);

                    TTSManager.Instance.Speak(spokenText);
                    Debug.Log($"[Gemini] TTS 재생 요청: {spokenText}");
                }

                // 계절별 이미지 검색 및 다운로드 로딩 개시
                LoadSeasonalImages(parsedData.scientificName);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"피그마 프로토콜 파싱 에러: {ex.Message}\n원본 수신 데이터: {jsonResponse}");
        }
    }

    /// <summary>
    /// 사용자의 질문에 따라 자연스럽고 적절한 TTS 음성 문장을 만들어준다.
    /// </summary>
    private string CreateSpokenText(string plantName, PlantParsedData data, string userQuestion)
    {
        string question = userQuestion?.ToLower() ?? "";

        string baseIntro = $"{plantName}에 대해 알려줄게. ";

        if (question.Contains("피어") || question.Contains("언제") || question.Contains("계절"))
        {
            return baseIntro + data.bloomSeason + ". " + data.description;
        }
        else if (question.Contains("특징") || question.Contains("어때") || question.Contains("모양"))
        {
            return baseIntro + data.description + ". " + data.ecologyInfo;
        }
        else if (question.Contains("어디") || question.Contains("생태") || question.Contains("사는"))
        {
            return baseIntro + data.ecologyInfo + ". " + data.bloomSeason;
        }

        // 기본
        string spoken = baseIntro + data.description + " " + data.ecologyInfo;

        if (spoken.Length > 200)
            spoken = spoken.Substring(0, 197) + "...";

        return spoken;
    }

    #region 계절별 이미지 동적 로딩 (위키미디어 연동 + 계절 플레이스홀더 폴백)

    // Awake()에서 Resources.Load로 자동 로드됨 (Inspector 연결 불필요)
    private Sprite springPlaceholder;
    private Sprite summerPlaceholder;
    private Sprite autumnPlaceholder;
    private Sprite winterPlaceholder;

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
        GameObject slot = GameObject.Find(slotName);
        if (slot != null)
        {
            Image[] images = slot.GetComponentsInChildren<Image>(true);
            foreach (var img in images)
            {
                if (img.name.StartsWith("Img_PlantPhoto_Item"))
                    return img;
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
    private struct PlantParsedData
    {
        public string plantName; // 제미나이가 이미지 기반 식별한 한글 일반 꽃 이름
        public string scientificName;
        public string bloomSeason;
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
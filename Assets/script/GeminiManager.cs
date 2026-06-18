using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class GeminiManager : MonoBehaviour
{
    private static GeminiManager _instance;
    public static GeminiManager Instance => _instance;

    [Header("Gemini API 설정")]
    [SerializeField] private string apiKey = "YOUR_GEMINI_API_KEY_HERE";
    private const string ApiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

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

        Debug.Log($"[GeminiManager] 도감 기록으로부터 {entry.plantName} 상세 정보 카드를 갱신했습니다.");
    }

    // 상세 정보 카드 패널을 닫을 때 호출할 함수 (닫기 버튼에 연결)
    public void ClosePlantInfoPanel()
    {
        if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(false);
        if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(true);  // [교정] 도감 패널 본체 복원
        if (bottomNavigationPanel != null) bottomNavigationPanel.SetActive(true); // 네비게이션 바 재활성화

        // 정보 패널을 닫으면 현재 식물 컨텍스트도 초기화해서 다음에 새 식물을 인식하게 함
        PlantContext.Clear();
    }

    public void RequestPlantInfo(string plantName, string userQuestion)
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
            // 그래도 시도하되, plantName을 "식물"로 대체
            plantName = "이 식물";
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

        StartCoroutine(SendGeminiPost(plantName, userQuestion));
    }

    private IEnumerator SendGeminiPost(string plantName, string userQuestion)
    {
        // 프로토콜 확장을 통해 4대 계절 정보를 함께 요청하는 프롬프트 명령
        // [개선] 아이의 구체적인 질문에 답하도록 지시를 강화
        string systemInstruction = "너는 초등학교 선생님이야. 아이들에게 식물을 친근하게 설명하고 있어. " +
                                   "아이가 음성으로 물어본 질문을 잘 보고, 그 질문에 맞춰서 답변을 구성해줘. " +
                                   "반드시 아래의 지정된 JSON 구조로만 답변해야 해. 마크다운 기호(```json)나 다른 부연 설명은 절대 포함하지 말고 순수 JSON 문자열만 출력해.\n\n" +
                                   "{\n" +
                                   "  \"scientificName\": \"학명과 과명 입력 (예: Tulipa gesneriana (백합과))\",\n" +
                                   "  \"bloomSeason\": \"개화 시기 입력 (예: 4월 ~ 5월 (봄철))\",\n" +
                                   "  \"description\": \"식물의 특징 설명 (2줄 이내, 경어체). 아이 질문에 답하는 내용을 포함해.\",\n" +
                                   "  \"ecologyInfo\": \"원산지 및 생태 정보 설명 (2줄 이내, 경어체)\",\n" +
                                   "  \"springInfo\": \"봄철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"summerInfo\": \"여름철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"autumnInfo\": \"가을철 변화나 상태 설명 (1줄 이내, 경어체)\",\n" +
                                   "  \"winterInfo\": \"겨울철 변화나 상태 설명 (1줄 이내, 경어체)\"\n" +
                                   "}";

        // 사용자가 음성으로 한 질문을 프롬프트에 포함시킨다.
        // 아이의 질문에 먼저 답변하도록 지시를 강화
        string questionPart = "";
        if (!string.IsNullOrWhiteSpace(userQuestion))
        {
            questionPart = $"\n\n[아이의 질문]: {userQuestion}\n" +
                           "위 질문에 우선적으로 답변해 주고, 그 답변을 description 필드에 자연스럽게 포함시켜. " +
                           "질문과 관련된 계절 정보도 springInfo~winterInfo에 최대한 맞춰서 채워.";
        }

        string fullPrompt = $"{systemInstruction}\n\n[대상 식물]: {plantName}{questionPart}";

        GeminiRequest requestData = new GeminiRequest();
        requestData.contents = new Content[] {
            new Content {
                parts = new Part[] {
                    new Part { text = fullPrompt }
                }
            }
        };

        string jsonBody = JsonUtility.ToJson(requestData);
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

                // [교정] 런타임 실시간 API 분석 수신 시 도감 본체 숨김 처리 후 상세 카드 활성화
                if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
                if (plantDictionaryPanel != null) plantDictionaryPanel.SetActive(false);
                if (bottomNavigationPanel != null) bottomNavigationPanel.SetActive(false);

                // UI 컴포넌트에 실시간 수신 데이터 매핑
                if (plantNameText != null) plantNameText.text = plantName;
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
                        plantName = plantName,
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
                    string spokenText = CreateSpokenText(plantName, parsedData, userQuestion);

                    TTSManager.Instance.Speak(spokenText);
                    Debug.Log($"[Gemini] TTS 재생 요청: {spokenText}");
                }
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

    #region 데이터 구조체 규격 정의
    [Serializable]
    private struct PlantParsedData
    {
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
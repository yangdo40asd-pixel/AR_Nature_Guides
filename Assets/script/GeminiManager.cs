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
    [SerializeField] private GameObject statusFeedbackPanel;
    [SerializeField] private GameObject voiceSearchPanel;

    [Space(10)]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI scientificNameText; // 피그마 학명 칸
    [SerializeField] private TextMeshProUGUI bloomSeasonText;    // 피그마 개화시기 칸
    [SerializeField] private TextMeshProUGUI descriptionText;    // 피그마 특징 칸
    [SerializeField] private TextMeshProUGUI ecologyInfoText;    // 피그마 생태 정보 칸

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    public void RequestPlantInfo(string plantName, string userQuestion)
    {
        // [보안 및 키 검증]
        if (string.IsNullOrEmpty(apiKey) || apiKey.StartsWith("YOUR_"))
        {
            Debug.LogError("Gemini API Key가 올바르게 설정되지 않았습니다.");
            return;
        }

        // ★ [마일스톤 3.2] 네트워크 연결 상태 하드웨어 검사
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.LogWarning("[네트워크 경고] 기기가 인터넷에 연결되어 있지 않습니다. 로컬 더미 모드로 전환합니다.");

            if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            TriggerOfflineFallback(plantName);
            return;
        }

        // 인터넷이 정상 연결되어 있을 때만 로딩 창 활성화 및 통신 코루틴 가동
        if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
        if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);

        StartCoroutine(SendGeminiPost(plantName, userQuestion));
    }

    // ★ [누락되었던 핵심 통신 코루틴 복구 및 보완]
    private IEnumerator SendGeminiPost(string plantName, string userQuestion)
    {
        // 구글 서버가 데이터를 구조화된 JSON 포맷으로 출력하도록 강제하는 시스템 프롬프트
        string systemInstruction = "너는 초등학교 선생님이야. 아이들에게 식물을 설명하고 있어. " +
                                   "반드시 아래의 지정된 JSON 구조로만 답변해야 해. 마크다운 기호(```json)나 다른 부연 설명은 절대 포함하지 말고 순수 JSON 문자열만 출력해.\n\n" +
                                   "{\n" +
                                   "  \"scientificName\": \"학명과 과명 입력 (예: Tulipa gesneriana (백합과))\",\n" +
                                   "  \"bloomSeason\": \"개화 시기 입력 (예: 4월 ~ 5월 (봄철))\",\n" +
                                   "  \"description\": \"식물의 특징 설명 (2줄 이내, 경어체)\",\n" +
                                   "  \"ecologyInfo\": \"원산지 및 생태 정보 설명 (2줄 이내, 경어체)\"\n" +
                                   "}";

        string fullPrompt = $"{systemInstruction}\n\n[대상 식물]: {plantName}";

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

            // 서버 통신 완료 시 응답 결과에 상관없이 로딩 피드백 창 비활성화
            if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);

            if (request.result == UnityWebRequest.Result.Success)
            {
                ParseAndDisplayResponse(plantName, request.downloadHandler.text);
            }
            else
            {
                Debug.LogError($"Gemini API 통신 실패: {request.error}\n응답내용: {request.downloadHandler.text}");

                // 통신 실패(타임아웃, 서버 다운 등) 시에도 앱 크래시를 방지하기 위해 오프라인 샌드박스로 안전하게 우회
                TriggerOfflineFallback(plantName);
            }
        }
    }

    // ★ [마일스톤 3.2] 오프라인 환경 방어용 샌드박스 함수
    private void TriggerOfflineFallback(string plantName)
    {
        string dummyJsonData = "{\n" +
                               "  \"scientificName\": \"오프라인 모드 (백합과 소속 식물)\",\n" +
                               "  \"bloomSeason\": \"정보 불비 (인터넷 연결이 필요합니다)\",\n" +
                               "  \"description\": \"현재 기기가 오프라인 상태입니다. 기기의 네트워크 설정을 확인해 주세요.\",\n" +
                               "  \"ecologyInfo\": \"인터넷에 연결되면 생성형 AI 선생님의 맞춤형 생태 정보 설명을 들을 수 있습니다.\"\n" +
                               "}";

        string dummyResponseJson = $"{{\"candidates\":[{{\"content\":{{\"parts\":[{{\"text\":\"{dummyJsonData.Replace("\"", "\\\"").Replace("\n", "")}\"}}]}}}}]}}";

        // 파싱 엔진으로 안전하게 우회 바인딩하여 앱 튕김 방지
        ParseAndDisplayResponse(plantName, dummyResponseJson);
    }

    private void ParseAndDisplayResponse(string plantName, string jsonResponse)
    {
        try
        {
            GeminiResponse response = JsonUtility.FromJson<GeminiResponse>(jsonResponse);

            if (response.candidates != null && response.candidates.Length > 0)
            {
                string aiJsonText = response.candidates[0].content.parts[0].text;
                Debug.Log($"[Gemini 원본 데이터 수신]: {aiJsonText}");

                // 수신된 JSON 텍스트를 피그마용 데이터 구조체로 파싱
                PlantParsedData parsedData = JsonUtility.FromJson<PlantParsedData>(aiJsonText);

                // 유니티 uGUI 컴포넌트에 각각 조각내어 매핑
                if (plantInfoCardPanel != null) plantInfoCardPanel.SetActive(true);
                if (plantNameText != null) plantNameText.text = plantName;
                if (scientificNameText != null) scientificNameText.text = parsedData.scientificName;
                if (bloomSeasonText != null) bloomSeasonText.text = parsedData.bloomSeason;
                if (descriptionText != null) descriptionText.text = parsedData.description;
                if (ecologyInfoText != null) ecologyInfoText.text = parsedData.ecologyInfo;

                // 확장된 데이터 장부 규격에 맞춰 로컬 DB에 세이브 요청
                if (LocalDBManager.Instance != null)
                {
                    PlantSaveEntry entry = new PlantSaveEntry
                    {
                        plantName = plantName,
                        scientificName = parsedData.scientificName,
                        bloomSeason = parsedData.bloomSeason,
                        description = parsedData.description,
                        ecologyInfo = parsedData.ecologyInfo,
                        discoveredDate = DateTime.Now.ToString("MM.dd")
                    };

                    LocalDBManager.Instance.SaveExpandedPlant(entry);
                }
                else
                {
                    Debug.LogWarning("LocalDBManager 인스턴스를 찾을 수 없습니다.");
                }

                if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Idle);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"피그마 프로토콜 파싱 에러: {ex.Message}\n원본 수신 데이터: {jsonResponse}");
        }
    }

    #region 데이터 구조체 규격 정의
    [Serializable]
    private struct PlantParsedData
    {
        public string scientificName;
        public string bloomSeason;
        public string description;
        public string ecologyInfo;
    }

    [Serializable]
    private struct GeminiRequest
    {
        public Content[] contents;
    }

    [Serializable]
    private struct GeminiResponse
    {
        public Candidate[] candidates;
    }

    [Serializable]
    private struct Candidate
    {
        public Content content;
    }

    [Serializable]
    private struct Content
    {
        public Part[] parts;
    }

    [Serializable]
    private struct Part
    {
        public string text;
    }
    #endregion
}
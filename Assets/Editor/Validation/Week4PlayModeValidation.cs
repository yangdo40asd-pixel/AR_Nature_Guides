#if UNITY_EDITOR
using System;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Week 4 캐릭터 흐름을 실제 Play Mode에서 검증하는 배치 실행 도구.
/// 카메라, 마이크, 네트워크는 사용하지 않는다.
/// </summary>
[InitializeOnLoad]
public static class Week4PlayModeValidation
{
    private const string RequestedKey = "AR_Nature_Guides.Week4PlayMode.Requested";
    private const string ExitPendingKey = "AR_Nature_Guides.Week4PlayMode.ExitPending";
    private const string ExitCodeKey = "AR_Nature_Guides.Week4PlayMode.ExitCode";

    private static int phase;
    private static double phaseStartedAt;
    private static Vector2 speakingStartPosition;
    private static bool questionDelayStarted;

    static Week4PlayModeValidation()
    {
        EditorApplication.update -= Update;
        EditorApplication.update += Update;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
        SessionState.SetBool(RequestedKey, true);
        SessionState.SetBool(ExitPendingKey, false);
        SessionState.SetInt(ExitCodeKey, 1);
        phase = 0;
        questionDelayStarted = false;
        phaseStartedAt = EditorApplication.timeSinceStartup;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RequestedKey, false))
        {
            phase = 0;
            questionDelayStarted = false;
            phaseStartedAt = EditorApplication.timeSinceStartup;
        }

        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ExitPendingKey, false))
        {
            int exitCode = SessionState.GetInt(ExitCodeKey, 1);
            SessionState.EraseBool(RequestedKey);
            SessionState.EraseBool(ExitPendingKey);
            SessionState.EraseInt(ExitCodeKey);
            EditorApplication.Exit(exitCode);
        }
    }

    private static void Update()
    {
        if (!SessionState.GetBool(RequestedKey, false) || !EditorApplication.isPlaying)
            return;

        try
        {
            if (EditorApplication.timeSinceStartup - phaseStartedAt > 20d)
                throw new TimeoutException(
                    $"Play Mode 검증 시간 초과 (phase {phase}, " +
                    $"Director={CharacterDirector.Instance != null}, " +
                    $"Chat={CharacterChatController.Instance != null}, " +
                    $"TTS={TTSManager.Instance != null}, " +
                    $"Bubble={SpeechBubbleView.Instance != null})");

            switch (phase)
            {
                case 0:
                    WaitForRuntimeObjects();
                    break;
                case 1:
                    VerifySpeakingMotion();
                    break;
                case 2:
                    WaitForSpeechCompletion();
                    break;
                case 3:
                    VerifyFailureFlow();
                    break;
                case 4:
                    WaitForFailureSpeechCompletion();
                    break;
                case 5:
                    VerifyScreenNavigation();
                    break;
            }
        }
        catch (Exception ex)
        {
            Finish(false, ex.Message);
        }
    }

    private static void WaitForRuntimeObjects()
    {
        CharacterDirector director = CharacterDirector.Instance;
        CharacterChatController chat = CharacterChatController.Instance;
        TTSManager tts = TTSManager.Instance;
        SpeechBubbleView bubble = SpeechBubbleView.Instance;

        if (director == null || chat == null || tts == null || bubble == null)
            return;

        if (!questionDelayStarted)
        {
            director.BeginQuestion();
            questionDelayStarted = true;
            phaseStartedAt = EditorApplication.timeSinceStartup;
            return;
        }

        if (EditorApplication.timeSinceStartup - phaseStartedAt < 0.35d)
            return;

        Require(director.CurrentState == CharacterDirector.CharacterState.Thinking,
            "응답 대기 중 Thinking 상태가 유지되지 않음");

        director.TestCharacterResponse();

        Require(!string.IsNullOrWhiteSpace(director.LastDialogue), "가짜 응답 대사가 비어 있음");
        Require(tts.IsSpeaking, "가짜 TTS가 시작되지 않음");
        Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "Speaking 상태로 전환되지 않음");

        TextMeshProUGUI bubbleText = GetPrivateField<TextMeshProUGUI>(bubble, "bubbleText");
        TextMeshProUGUI chatText = GetPrivateField<TextMeshProUGUI>(chat, "chatText");
        Image portrait = GetPrivateField<Image>(chat, "thumbnailImage");
        RectTransform portraitRect = GetPrivateField<RectTransform>(chat, "thumbnailRect");

        Require(bubbleText != null && bubbleText.text == director.LastDialogue, "말풍선 대사가 응답과 다름");
        Require(chatText != null && chatText.text.Contains(director.LastDialogue), "채팅창에 응답 대사가 없음");
        Require(portrait != null && portrait.sprite != null && portrait.sprite.name.Contains("success"), "happy 감정 이미지가 적용되지 않음");
        Require(portraitRect != null, "캐릭터 초상화 RectTransform이 없음");

        GameObject detailCard = SceneObjectFinder.Find("Plant_Info_Card_Panel");
        Require(detailCard == null || !detailCard.activeSelf, "인식형 캐릭터 응답이 상세 카드를 강제로 열었음");

        speakingStartPosition = portraitRect.anchoredPosition;
        AdvanceTo(1);
    }

    private static void VerifySpeakingMotion()
    {
        if (EditorApplication.timeSinceStartup - phaseStartedAt < 0.35d)
            return;

        CharacterChatController chat = CharacterChatController.Instance;
        RectTransform portraitRect = GetPrivateField<RectTransform>(chat, "thumbnailRect");
        bool moved = Vector2.Distance(portraitRect.anchoredPosition, speakingStartPosition) > 0.01f ||
                     Vector3.Distance(portraitRect.localScale, Vector3.one) > 0.001f;
        Require(moved, "발화 중 캐릭터 모션이 실행되지 않음");

        CharacterDirector.Instance.ReplayLastDialogue();
        Require(TTSManager.Instance.IsSpeaking, "대사 재생 요청 후 TTS가 중단된 상태로 남음");
        Require(CharacterDirector.Instance.CurrentState == CharacterDirector.CharacterState.Speaking,
            "대사 재생 교체 중 캐릭터 상태가 Speaking을 유지하지 못함");
        AdvanceTo(2);
    }

    private static void WaitForSpeechCompletion()
    {
        if (TTSManager.Instance != null && TTSManager.Instance.IsSpeaking)
            return;

        Require(CharacterDirector.Instance.CurrentState == CharacterDirector.CharacterState.Idle,
            "TTS 완료 후 Idle 상태로 복귀하지 않음");
        AdvanceTo(3);
    }

    private static void VerifyFailureFlow()
    {
        CharacterDirector director = CharacterDirector.Instance;
        director.OnDetectFail();
        Require(!string.IsNullOrWhiteSpace(director.LastDialogue), "실패 안내 대사가 비어 있음");
        Require(TTSManager.Instance.IsSpeaking, "실패 안내 TTS가 시작되지 않음");

        TextMeshProUGUI bubbleText = GetPrivateField<TextMeshProUGUI>(SpeechBubbleView.Instance, "bubbleText");
        Require(bubbleText != null && bubbleText.text == director.LastDialogue, "실패 대사가 말풍선에 반영되지 않음");
        AdvanceTo(4);
    }

    private static void WaitForFailureSpeechCompletion()
    {
        if (TTSManager.Instance != null && TTSManager.Instance.IsSpeaking)
            return;

        Require(CharacterDirector.Instance.CurrentState == CharacterDirector.CharacterState.Idle,
            "실패 안내 발화 후 Idle 상태로 복귀하지 않음");
        AdvanceTo(5);
    }

    private static void VerifyScreenNavigation()
    {
        CharacterChatController chat = CharacterChatController.Instance;
        GameObject chatPanel = GetPrivateField<GameObject>(chat, "chatPanel");

        VerifyLocalDatabaseSlots();

        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary);
        Require(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Dictionary, "도감 화면 전환 실패");
        Require(chatPanel != null && chatPanel.activeSelf, "도감 화면에서 캐릭터 채팅창이 숨겨짐");
        VerifyCachedDetailCard();

        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.TeacherProfile);
        Require(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.TeacherProfile, "프로필 화면 전환 실패");
        Require(!chatPanel.activeSelf, "프로필 화면에서 캐릭터 채팅창이 계속 표시됨");
        VerifyTeacherConversation();
        TTSManager.Instance?.Stop();

        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
        Require(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore, "메인 화면 복귀 실패");
        Require(chatPanel.activeSelf, "메인 화면 복귀 후 캐릭터 채팅창이 표시되지 않음");

        Finish(true,
            "가짜 응답, 말풍선, 채팅, 감정, TTS, 말하기 모션, Idle 복귀, " +
            "실패 흐름, Thinking, DB 4칸, 저장 상세 카드, 선생님 대화, 화면 전환");
    }

    private static void VerifyLocalDatabaseSlots()
    {
        const string dbKey = "ArNature_Plant_DB";
        LocalDBManager manager = LocalDBManager.Instance;
        Require(manager != null, "LocalDBManager를 찾을 수 없음");

        bool hadOriginal = PlayerPrefs.HasKey(dbKey);
        string originalJson = hadOriginal ? PlayerPrefs.GetString(dbKey) : null;
        PlantDatabase originalDatabase = GetPrivateField<PlantDatabase>(manager, "database");

        try
        {
            SetPrivateField(manager, "database", new PlantDatabase());
            for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
            {
                bool saved = manager.SaveExpandedPlant(new PlantSaveEntry { plantName = $"자동검증식물{i + 1}" });
                Require(saved, $"도감 {i + 1}번 슬롯 저장 실패");
            }

            Require(manager.GetFilledSlotCount() == PlantDictionaryConfig.MaxCardSlots,
                "도감 슬롯 개수가 4칸으로 유지되지 않음");
            Require(manager.ContainsPlant("자동검증식물4"), "저장 식물 조회 실패");
            Require(!manager.SaveExpandedPlant(new PlantSaveEntry { plantName = "초과식물" }),
                "도감 4칸 초과 저장이 허용됨");
        }
        finally
        {
            SetPrivateField(manager, "database", originalDatabase ?? new PlantDatabase());
            if (hadOriginal)
                PlayerPrefs.SetString(dbKey, originalJson);
            else
                PlayerPrefs.DeleteKey(dbKey);
            PlayerPrefs.Save();
        }
    }

    private static void VerifyCachedDetailCard()
    {
        GeminiManager gemini = GeminiManager.Instance;
        Require(gemini != null, "GeminiManager를 찾을 수 없음");

        PlantSaveEntry entry = new PlantSaveEntry
        {
            isFilled = true,
            plantName = "자동검증 민들레",
            scientificName = string.Empty,
            bloomSeason = "3월~5월",
            primarySeason = "봄",
            description = "자동검증 특징",
            ecologyInfo = "자동검증 생태",
            springInfo = "봄 정보",
            summerInfo = "여름 정보",
            autumnInfo = "가을 정보",
            winterInfo = "겨울 정보"
        };

        gemini.DisplayCachedPlantInfo(entry);

        GameObject detailCard = GetPrivateField<GameObject>(gemini, "plantInfoCardPanel");
        Require(detailCard != null && detailCard.activeSelf, "저장 식물 상세 카드가 열리지 않음");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "plantNameText")?.text == entry.plantName,
            "상세 카드 식물명 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "scientificNameText")?.text == "미발견 고유 학명",
            "상세 카드 빈 학명 대체 문구 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "bloomSeasonText")?.text == entry.bloomSeason,
            "상세 카드 개화 시기 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "descriptionText")?.text == entry.description,
            "상세 카드 특징 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "ecologyInfoText")?.text == entry.ecologyInfo,
            "상세 카드 생태 정보 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "springText")?.text == entry.springInfo,
            "상세 카드 봄 정보 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "summerText")?.text == entry.summerInfo,
            "상세 카드 여름 정보 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "autumnText")?.text == entry.autumnInfo,
            "상세 카드 가을 정보 매핑 실패");
        Require(GetPrivateField<TextMeshProUGUI>(gemini, "winterText")?.text == entry.winterInfo,
            "상세 카드 겨울 정보 매핑 실패");

        AppScreenFlow.ClosePlantInfoCard();
        Require(!detailCard.activeSelf, "상세 카드 닫기 실패");
    }

    private static void VerifyTeacherConversation()
    {
        TeacherProfilePanelManager teacher = TeacherProfilePanelManager.Instance;
        Require(teacher != null && TeacherProfilePanelManager.IsVisible, "선생님 프로필 패널이 표시되지 않음");

        const string answer = "자동검증 선생님 답변";
        teacher.OnTeacherAnswerReceived(answer);

        RectTransform content = GetPrivateField<RectTransform>(teacher, "conversationContent");
        Require(content != null, "선생님 대화 영역을 찾을 수 없음");

        bool found = false;
        foreach (TextMeshProUGUI text in content.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text.text == answer)
            {
                found = true;
                break;
            }
        }

        Require(found, "선생님 가짜 답변이 대화 화면에 표시되지 않음");
        Require(TTSManager.Instance != null && TTSManager.Instance.IsSpeaking,
            "선생님 답변 TTS가 시작되지 않음");
    }

    private static void AdvanceTo(int nextPhase)
    {
        phase = nextPhase;
        phaseStartedAt = EditorApplication.timeSinceStartup;
    }

    private static T GetPrivateField<T>(object instance, string fieldName) where T : class
    {
        if (instance == null)
            return null;

        FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(instance) as T;
    }

    private static void SetPrivateField(object instance, string fieldName, object value)
    {
        FieldInfo field = instance?.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null)
            throw new MissingFieldException(instance?.GetType().Name, fieldName);
        field.SetValue(instance, value);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Finish(bool passed, string message)
    {
        if (passed)
            Debug.Log($"[Week4PlayMode] PASS — {message}");
        else
            Debug.LogError($"[Week4PlayMode] FAIL — {message}");

        SessionState.SetInt(ExitCodeKey, passed ? 0 : 1);
        SessionState.SetBool(ExitPendingKey, true);
        SessionState.SetBool(RequestedKey, false);
        EditorApplication.isPlaying = false;
    }
}
#endif

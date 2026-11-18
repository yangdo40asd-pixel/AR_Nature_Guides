#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 실제 Gemini 연결과 캐릭터 대사 적용을 텍스트 전용 질문 1회로 검증한다.
/// 도감 저장과 상세 카드 표시는 수행하지 않는다.
/// </summary>
[InitializeOnLoad]
public static class Week4LiveGeminiValidation
{
    private const string RequestedKey = "AR_Nature_Guides.Week4LiveGemini.Requested";
    private const string ExitPendingKey = "AR_Nature_Guides.Week4LiveGemini.ExitPending";
    private const string ExitCodeKey = "AR_Nature_Guides.Week4LiveGemini.ExitCode";

    private static bool requestStarted;
    private static string dialogueBeforeRequest;
    private static double startedAt;

    static Week4LiveGeminiValidation()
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
        requestStarted = false;
        startedAt = EditorApplication.timeSinceStartup;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(RequestedKey, false))
        {
            requestStarted = false;
            startedAt = EditorApplication.timeSinceStartup;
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
            if (EditorApplication.timeSinceStartup - startedAt > 60d)
                throw new TimeoutException("Gemini 응답 대기 시간이 60초를 초과함");

            if (!requestStarted)
            {
                if (GeminiManager.Instance == null || CharacterDirector.Instance == null || TTSManager.Instance == null)
                    return;

                dialogueBeforeRequest = CharacterDirector.Instance.LastDialogue;
                CharacterDirector.Instance.BeginQuestion();
                GeminiManager.Instance.RequestPlantInfoWithConfidence(
                    "튤립",
                    "튤립을 처음 발견한 초등학생에게 재미있는 특징 한 가지를 쉽게 알려줘.",
                    1f,
                    includeImage: false,
                    loadSeasonImages: false,
                    requestType: GeminiRequestType.Question);
                requestStarted = true;
                startedAt = EditorApplication.timeSinceStartup;
                return;
            }

            string dialogue = CharacterDirector.Instance.LastDialogue;
            if (string.IsNullOrWhiteSpace(dialogue) || dialogue == dialogueBeforeRequest)
                return;

            if (dialogue.Contains("답을 가져오지 못") || dialogue.Contains("인터넷을 확인"))
                throw new InvalidOperationException($"Gemini가 fallback 대사를 반환함: {dialogue}");

            if (TTSManager.Instance.IsSpeaking)
                return;

            if (CharacterDirector.Instance.CurrentState != CharacterDirector.CharacterState.Idle)
                throw new InvalidOperationException("Gemini 대사 발화 후 Idle 상태로 복귀하지 않음");

            Finish(true, dialogue);
        }
        catch (Exception ex)
        {
            Finish(false, ex.Message);
        }
    }

    private static void Finish(bool passed, string message)
    {
        if (passed)
            Debug.Log($"[Week4LiveGemini] PASS — 실제 캐릭터 대사: {message}");
        else
            Debug.LogError($"[Week4LiveGemini] FAIL — {message}");

        SessionState.SetInt(ExitCodeKey, passed ? 0 : 1);
        SessionState.SetBool(ExitPendingKey, true);
        SessionState.SetBool(RequestedKey, false);
        EditorApplication.isPlaying = false;
    }
}
#endif

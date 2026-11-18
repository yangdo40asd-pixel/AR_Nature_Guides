#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>빈 씬의 실제 프레임에서 실행하는 오프라인 통합 검사. 기기 AR 검사를 대신하지 않는다.</summary>
[InitializeOnLoad]
public static class Week7Validation
{
    private const string Key = "AR_Nature.Week7Validation.Requested";
    private static IEnumerator<object> checks;
    private static int passed;
    private static double deadline;

    static Week7Validation()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    [MenuItem("AR Nature/Week 7/Run Offline Play Mode Validation")]
    public static void Run()
    {
        if (!Application.isBatchMode && !Application.isPlaying)
        {
            Debug.LogWarning("[Week7] 씬을 Play Mode로 실행한 후 검사를 시작하세요.");
            return;
        }
        if (Application.isBatchMode)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = new GameObject("ValidationCamera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0.4f, -1f);
            EditorApplication.isPlaying = true;
        }
        SessionState.SetBool(Key, true);
        passed = 0;
        deadline = EditorApplication.timeSinceStartup + 70d;
    }

    private static void Tick()
    {
        if (!SessionState.GetBool(Key, false)) return;
        if (deadline <= 0d) deadline = EditorApplication.timeSinceStartup + 70d;
        if (EditorApplication.timeSinceStartup > deadline && deadline > 0d) { Finish(false, "검사 시간 초과"); return; }
        if (!Application.isPlaying || CharacterDirector.Instance == null || CharacterChatController.Instance == null) return;
        if (checks == null) checks = Verify();
        try
        {
            if (!checks.MoveNext()) Finish(true, "오프라인 Play Mode 검사 완료");
        }
        catch (Exception ex) { Finish(false, ex.ToString()); }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        passed++;
        Debug.Log("[Week7 PASS " + passed + "] " + message);
    }

    private static IEnumerator<object> Verify()
    {
        float ready = Time.realtimeSinceStartup + 0.2f;
        while (Time.realtimeSinceStartup < ready) yield return null;
        CharacterDirector director = CharacterDirector.Instance;
        CharacterARPresenter presenter = CharacterARPresenter.Instance;
        CharacterChatController chat = CharacterChatController.Instance;
        if (TTSManager.Instance == null) new GameObject("ValidationTTS").AddComponent<TTSManager>();
        yield return null;

        Check(!CharacterARPresenter.CanShowWorld(AppScreenFlow.Screen.Dictionary, false, true) &&
            !CharacterARPresenter.CanShowWorld(AppScreenFlow.Screen.TeacherProfile, false, true) &&
            !CharacterARPresenter.CanShowWorld(AppScreenFlow.Screen.MainExplore, true, true) &&
            !CharacterARPresenter.CanShowWorld(AppScreenFlow.Screen.MainExplore, false, false), "도감·선생님·갤러리·위치 없음은 공간 표시 금지");

        AppScreenFlow.OpenChat();
        PlantContext.SetCurrentPlant("민들레", 0.9f);
        PlantContext.SetARPlacementPose(new Pose(new Vector3(0f, 0f, 1f), Quaternion.identity), "민들레");
        PlantContext.ClearARPlacementPose();
        Check(!PlantContext.HasARPlacementPose && PlantContext.ARPlacementPlantName == null, "배치 위치 해제 시 식물 연결도 초기화");
        director.BeginQuestion();
        Check(!presenter.IsWorldVisible && chat.ActiveEffect == CharacterEffect.Thinking, "위치 미확보는 채팅창 분석 효과로 대체");

        director.StartListening();
        Check(director.CurrentState == CharacterDirector.CharacterState.Listening && chat.ActiveEffect == CharacterEffect.Listening, "STT 수신 상태와 파동 효과 연결");
        director.StopListening();
        Check(director.CurrentState == CharacterDirector.CharacterState.Idle && chat.ActiveEffect == CharacterEffect.None, "STT 중단 후 듣기 효과 정리");

        GameObject effectHost = new GameObject("EffectLifecycleTest", typeof(RectTransform), typeof(CharacterEmotionEffectController));
        CharacterEmotionEffectController fx = effectHost.GetComponent<CharacterEmotionEffectController>();
        fx.Initialize(effectHost.GetComponent<RectTransform>());
        fx.PlayOnce(CharacterEffect.Celebrate);
        float until = Time.realtimeSinceStartup + 1.1f;
        while (Time.realtimeSinceStartup < until) yield return null;
        Check(fx.ActiveEffect == CharacterEffect.None && fx.ElementCount == 5, "축하 효과 자동 종료와 고정 개수 재사용");
        fx.SetBaseEffect(CharacterEffect.Thinking);
        effectHost.SetActive(false);
        Check(fx.ActiveEffect == CharacterEffect.None, "효과 오브젝트 비활성화 시 잔여 효과 없음");
        UnityEngine.Object.Destroy(effectHost);

        // 6주차 일회성 반응의 실제 프레임 검증.
        GameObject motionHost = new GameObject("MotionLifecycleTest", typeof(RectTransform), typeof(CharacterMotionController));
        RectTransform motionRect = motionHost.GetComponent<RectTransform>();
        CharacterMotionController motion = motionHost.GetComponent<CharacterMotionController>();
        motion.Initialize(motionRect);
        foreach (CharacterReaction reaction in new[] { CharacterReaction.Appear, CharacterReaction.Wave, CharacterReaction.Nod,
            CharacterReaction.Celebrate, CharacterReaction.Encourage, CharacterReaction.FailShake })
        {
            motion.PlayReaction(reaction, 0.08f);
            until = Time.realtimeSinceStartup + 0.15f;
            while (Time.realtimeSinceStartup < until) yield return null;
            Check(motion.CurrentReaction == CharacterReaction.None, reaction + " 자동 종료");
        }
        motion.StopAllMotion();
        Check(motionRect.anchoredPosition == Vector2.zero && motionRect.localScale == Vector3.one, "모션 기준 위치·크기 복구");
        UnityEngine.Object.Destroy(motionHost);

        AppScreenFlow.ShowMainExplore();
        var observation = ObservationSession.Current;
        int capture = observation.Begin(ObservationSource.Camera);
        observation.Detect("민들레", .9f);
        PlantContext.SetCurrentPlant("민들레", .9f);
        Pose pose = new Pose(new Vector3(0, 0, 1), Quaternion.identity);
        observation.SetPlacement(true);
        Check(presenter.BeginObservation(capture, "민들레", pose, false), "테스트 Pose로 관찰 표시 초기화 (실제 평면 아님)");
        Check(presenter.WorldRole == CharacterDirector.CrewRole.Sprout, "인식 후보는 새싹 요정");
        director.BeginQuestion();
        int conversation = director.ConversationId;
        Check(presenter.AcceptsObservation(capture) && presenter.WorldRole == CharacterDirector.CrewRole.Sprout, "대화 요청과 관찰 소유권 분리");
        director.ApplyCharacterResponse(PlantCharacterResponse.CreateNetworkFallback("민들레"), GeminiRequestType.Question, true);
        Check(presenter.WorldRole == CharacterDirector.CrewRole.Sprout && observation.Active, "질문 통신 오류는 관찰 역할 유지");
        director.PauseSpeech();
        presenter.ScheduleDeparture(capture);
        until = Time.realtimeSinceStartup + 1.9f;
        while (Time.realtimeSinceStartup < until) yield return null;
        Check(observation.Active && presenter.IsWorldVisible, "활성 관찰은 음성 종료/퇴장 예약으로 사라지지 않음");
        AppScreenFlow.OpenChat();
        yield return null;
        Check(!presenter.IsWorldVisible && chat.IsChatbotOpen, "전용 Chat 화면에서는 월드 숨김");
        AppScreenFlow.GoBack();
        yield return null;
        Check(presenter.IsWorldVisible && !chat.IsChatbotOpen && presenter.AcceptsObservation(capture), "같은 관찰 복귀");
        director.OnDetectFail();
        presenter.SetWorldRole(CharacterDirector.CrewRole.Detective); // Test has no ARPlacementController plane.
        Check(observation.Role == "Detective" && observation.CanPlace, "미인식도 실제 평면이 있으면 배치 가능");
        AppScreenFlow.ShowDictionary();
        Check(!presenter.IsWorldVisible && !observation.Active, "루트 탭 이동은 관찰 종료");
        AppScreenFlow.ShowMainExplore();
        Check(director.CurrentState == CharacterDirector.CharacterState.Idle, "메인 복귀 Idle");
        Debug.Log("[Week7] 실제 AR 평면·마이크·API 호출 없는 검사. 실기기 검증은 별도 필요.");
    }

    private static void Finish(bool success, string message)
    {
        SessionState.EraseBool(Key);
        checks?.Dispose();
        checks = null;
        if (success) Debug.Log("[Week7] PASS " + passed + " — " + message);
        else Debug.LogError("[Week7] FAIL after " + passed + " — " + message);
        if (Application.isBatchMode) EditorApplication.Exit(success ? 0 : 1);
    }
}
#endif

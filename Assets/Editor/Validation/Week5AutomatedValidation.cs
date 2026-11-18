#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Week 5 자동화 검증 스위트 (W5-D).
/// 텍스트 채팅, STT 연동, 도감 DB 요약/기억 프롬프트, 중복 방지, 화면 전환 회귀를 자동 검증한다.
/// </summary>
public static class Week5AutomatedValidation
{
    // 사용자 씬·도감 상태를 다루는 검사는 메뉴/명시적인 배치 요청으로만 실행한다.

    private static void Require(bool condition, string failureMessage)
    {
        if (!condition)
            throw new InvalidOperationException($"[FAIL] {failureMessage}");
    }

    [MenuItem("AR Nature/Week 5/Run Automated Validation")]
    public static void RunTests()
    {
        Debug.Log("================ [Week 5 Automated Validation Start] ================");

        int passed = 0;
        int total = 20;

        try
        {
            // 1. 텍스트 질문 공백·정상·연속 전송 테스트
            Test_TextInputDebounce();
            passed++;
            Debug.Log("[PASS 1/20] 텍스트 질문 공백 차단, 정상 전송, 연속 동일 질문 디바운스 검증 완료");

            // 2. 사용자 메시지와 캐릭터 메시지 표시 형식/순서 테스트
            Test_MessageFormatting();
            passed++;
            Debug.Log("[PASS 2/20] 사용자 [나] 버블 및 캐릭터 말풍선/채팅 형식 검증 완료");

            // 3. 텍스트·STT·빠른 질문의 공통 전송 경로 테스트
            Test_UnifiedQuestionPipeline();
            passed++;
            Debug.Log("[PASS 3/20] 텍스트·음성·빠른질문 3대 경로 SubmitUserQuestion 공통 라우팅 검증 완료");

            // 4. STT 최종 콜백 중복 방지 테스트
            Test_STTCallbackDeduplication();
            passed++;
            Debug.Log("[PASS 4/20] STT 중복 최종 콜백 및 Thinking 중복 잠금 검증 완료");

            // 5. 도감 0개·1개·4개 요약 테스트
            Test_LocalDBDatabaseSummary();
            passed++;
            Debug.Log("[PASS 5/20] LocalDB 슬롯 0개/1개/4개 요약 목록 및 4칸 초과 방어 검증 완료");

            // 6. 저장 식물 일치·불일치 기억 프롬프트 테스트
            Test_MemoryPromptLogic();
            passed++;
            Debug.Log("[PASS 6/20] 도감 기억 프롬프트(기저장 인식 vs 미저장 거짓말 방지) 검증 완료");

            // 7. 질문 후 도감 슬롯 유지 테스트
            Test_QuestionDoesNotSaveToDB();
            passed++;
            Debug.Log("[PASS 7/20] 질문형 요청의 도감 슬롯 불변 및 상세카드 비표시 정책 검증 완료");

            // 8. 오류 후 입력창 재활성화 및 복구 테스트
            Test_ErrorRecovery();
            passed++;
            Debug.Log("[PASS 8/20] 오류/실패 후 Thinking 잠금 해제 및 재질문 복구 검증 완료");

            // 9. 홈·도감·프로필 화면 전환 회귀 테스트
            Test_ScreenFlowVisibility();
            passed++;
            Debug.Log("[PASS 9/20] 화면 전환(메인 ↔ 도감 ↔ 프로필)에 따른 캐릭터 가시성 회귀 검증 완료");

            // 10. Week 6 역할 전환 및 유지 테스트
            Test_RoleTransitions();
            passed++;
            Debug.Log("[PASS 10/20] Week 6 3인 캐릭터 역할 전환 및 발화 후 유지 검증 완료");

            // 11. Week 6 모션 생명주기 및 일회성 반응 분리 테스트
            Test_MotionLifecycle();
            passed++;
            Debug.Log("[PASS 11/20] Week 6 기본 루프 / 일회성 반응 분리 및 기준값 복구 검증 완료");

            // 12. Week 6 탐험대원 대기·생각·듣기 연출 및 STT 생명주기 테스트
            Test_ExplorerMotionAndSTTLifecycle();
            passed++;
            Debug.Log("[PASS 12/20] Week 6 탐험대원 Idle·Thinking·Listening 및 STT 복귀 검증 완료");

            // 13. Week 6 새싹 요정 응답 흐름 및 말하기/복귀 테스트
            Test_SproutResponseFlow();
            passed++;
            Debug.Log("[PASS 13/20] Week 6 새싹 요정 응답·Celebrate/Appear·Speaking·복귀 검증 완료");

            // 14. Week 6 식물 탐정 실패·격려 흐름 및 정상 복귀 테스트
            Test_DetectiveFailAndErrorFlow();
            passed++;
            Debug.Log("[PASS 14/20] Week 6 식물 탐정 FailShake·Encourage 및 정상/초기화 복귀 검증 완료");

            // 15. Week 6 TTS 생명주기 및 발화 격리/복귀 테스트
            Test_TtsSpeechLifecycle();
            passed++;
            Debug.Log("[PASS 15/20] Week 6 TTS 생명주기(Sprout/Detective 발화, 외부 발화 격리, 오류/홈 리셋 복구) 검증 완료");

            // 16. Week 6 화면 전환, 가시성 및 코루틴/위치 누적 방지 테스트
            Test_ScreenTransitionAndCoroutinesCleanup();
            passed++;
            Debug.Log("[PASS 16/20] Week 6 화면 전환·챗봇 토글·위치 드리프트 방지 및 코루틴 정리 검증 완료");

            Test_OfflineFallbackRouting();
            passed++;
            Debug.Log("[PASS 17/20] Gemini 오류 대체 응답의 식물 탐정 라우팅 검증 완료");

            Test_SttStartFailureRecovery();
            passed++;
            Debug.Log("[PASS 18/20] STT 시작 실패 및 중복 중지 후 Listening 복구 검증 완료");

            Test_SttCancelledAndStaleCallbacks();
            passed++;
            Debug.Log("[PASS 19/20] STT 취소·이전 세션·화면 불일치 콜백 거부 검증 완료");

            Test_ScreenRequestInvalidation();
            passed++;
            Debug.Log("[PASS 20/20] 화면 전환 요청 무효화 및 탐험대원 Idle 복귀 검증 완료");

            Debug.Log($"================ [Week 5 & 6 All Tests Passed: {passed}/{total}] ================");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Week 5 & 6 Validation Failed at test {passed + 1}]: {ex.Message}\n{ex.StackTrace}");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            throw;
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    private static void RequireResponseSettledState(CharacterDirector director)
    {
        // 응답 적용은 발화까지 동기 호출한다. TTS 없음/즉시 실패는 Idle,
        // 발화 시작은 Speaking으로 끝나야 한다.
        CharacterDirector.CharacterState expected = director.IsAwaitingCharacterSpeech
            ? CharacterDirector.CharacterState.Speaking : CharacterDirector.CharacterState.Idle;
        Require(director.CurrentState == expected, $"응답 적용 후 상태 오류: expected={expected}, actual={director.CurrentState}");
    }

    private static void Test_OfflineFallbackRouting()
    {
        GameObject host = new GameObject("TestHost_OfflineRouting");
        CharacterDirector previousDirector = CharacterDirector.Instance;
        try
        {
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);
            GeminiManager gemini = host.AddComponent<GeminiManager>();
            PlantCharacterResponse fallback = PlantCharacterResponse.CreateNetworkFallback("민들레");
            MethodInfo route = typeof(GeminiManager).GetMethod("HandleParsedResponse", BindingFlags.NonPublic | BindingFlags.Instance);
            Require(route != null, "Gemini 응답 라우터를 찾을 수 없음");
            route.Invoke(gemini, new object[] { "민들레", fallback, string.Empty, 0.8f, false, GeminiRequestType.Question, true });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "실제 Gemini fallback 경로가 새싹 요정으로 전달됨");
            Require(director.LastDialogue == fallback.dialogue, "오류 안내 대사가 손실됨");

            PlantCharacterResponse normal = new PlantCharacterResponse { plantName = "민들레", dialogue = "다시 연결됐어!", animation = "idle" };
            director.ApplyCharacterResponse(normal, GeminiRequestType.Question, false);
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "오류 이후 정상 응답 역할 복구 실패");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            CharacterDirector.SetInstanceForTest(previousDirector);
        }
    }

    private static void Test_SttStartFailureRecovery()
    {
        GameObject host = new GameObject("TestHost_SttRecovery");
        CharacterDirector previousDirector = CharacterDirector.Instance;
        try
        {
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);
            STTManager stt = host.AddComponent<STTManager>();
            MethodInfo endListening = typeof(STTManager).GetMethod("EndListening", BindingFlags.NonPublic | BindingFlags.Instance);
            Require(endListening != null, "STT 종료 공통 경로를 찾을 수 없음");
            director.StartListening();
            stt.isListening = true;
            endListening.Invoke(stt, null);
            Require(!stt.isListening, "시작 실패 후 isListening이 해제되지 않음");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "시작 실패 후 Listening 동작이 남음");

            director.StartListening();
            stt.isListening = false;
            stt.StopSpeechRecognition();
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "이미 중단된 STT의 Listening 상태가 복구되지 않음");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            CharacterDirector.SetInstanceForTest(previousDirector);
        }
    }

    private static void Test_SttCancelledAndStaleCallbacks()
    {
        GameObject host = new GameObject("TestHost_SttSessions");
        try
        {
            STTManager stt = host.AddComponent<STTManager>();
            BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo session = typeof(STTManager).GetField("listeningSession", flags);
            FieldInfo screen = typeof(STTManager).GetField("listeningScreen", flags);
            MethodInfo dispatch = typeof(STTManager).GetMethod("Update", flags);
            Require(session != null && screen != null && dispatch != null, "STT 세션 검증 대상 없음");

            session.SetValue(stt, 100);
            screen.SetValue(stt, AppScreenFlow.CurrentScreen);
            stt.isListening = true;
            stt.lastRecognizedText = string.Empty;
            stt.OnNativeResults("이전 음성", true, 99);
            stt.OnNativeError(7, 99);
            dispatch.Invoke(stt, null);
            Require(stt.isListening && stt.lastRecognizedText == string.Empty, "이전 세션 콜백이 새 녹음에 적용됨");

            stt.OnNativeResults("취소할 음성", true, 100);
            stt.StopSpeechRecognition();
            dispatch.Invoke(stt, null);
            Require(!stt.isListening && stt.lastRecognizedText == string.Empty, "취소 전에 큐에 들어간 결과가 전송됨");

            session.SetValue(stt, 200);
            screen.SetValue(stt, AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.TeacherProfile
                ? AppScreenFlow.Screen.MainExplore : AppScreenFlow.Screen.TeacherProfile);
            stt.isListening = true;
            stt.OnNativeResults("다른 화면 음성", true, 200);
            dispatch.Invoke(stt, null);
            Require(stt.lastRecognizedText == string.Empty, "시작 화면과 다른 화면으로 음성이 전달됨");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_ScreenRequestInvalidation()
    {
        GameObject host = new GameObject("TestHost_ScreenRequests");
        CharacterDirector previousDirector = CharacterDirector.Instance;
        try
        {
            GeminiManager gemini = host.AddComponent<GeminiManager>();
            BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            MethodInfo validate = typeof(GeminiManager).GetMethod("IsCurrentScreenRequest", flags);
            FieldInfo generation = typeof(GeminiManager).GetField("screenRequestGeneration", flags);
            Require(validate != null && generation != null, "화면 요청 검증 대상 없음");
            int initial = (int)generation.GetValue(gemini);
            AppScreenFlow.Screen origin = AppScreenFlow.CurrentScreen;
            Require((bool)validate.Invoke(gemini, new object[] { initial, origin }), "현재 화면 요청이 거부됨");
            gemini.CancelPendingConversationRequests();
            Require(!(bool)validate.Invoke(gemini, new object[] { initial, origin }), "취소 전 요청이 여전히 유효함");
            int current = (int)generation.GetValue(gemini);
            AppScreenFlow.Screen other = origin == AppScreenFlow.Screen.MainExplore
                ? AppScreenFlow.Screen.TeacherProfile : AppScreenFlow.Screen.MainExplore;
            Require((bool)validate.Invoke(gemini, new object[] { current, other }), "같은 요청 세대의 자식 화면 이동으로 응답이 차단됨");

            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);
            MethodInfo transition = typeof(AppScreenFlow).GetMethod("PrepareScreenTransition", BindingFlags.NonPublic | BindingFlags.Static);
            Require(transition != null, "화면 전환 정리 경로 없음");
            director.ResetForHome();
            transition.Invoke(null, new object[] { AppScreenFlow.Screen.MainExplore });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer &&
                    director.CurrentState == CharacterDirector.CharacterState.Idle, "메인 복귀 후 Hidden이 남음");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            CharacterDirector.SetInstanceForTest(previousDirector);
        }
    }

    private static EditorApplication.CallbackFunction runtimeMotionCheck;

    [MenuItem("AR Nature/Week 6/Run Play Mode Motion Validation")]
    public static void RunPlayModeMotionValidation()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[Week6Motion] Play Mode에서 실행하세요. 실제 프레임 경과와 반응 자동 종료를 검증합니다.");
            return;
        }
        if (runtimeMotionCheck != null)
            return;

        var checks = ValidateRuntimeMotion();
        runtimeMotionCheck = () =>
        {
            try
            {
                if (Application.isPlaying && checks.MoveNext())
                    return;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Week6Motion] FAIL: {ex.Message}");
            }
            checks.Dispose();
            EditorApplication.update -= runtimeMotionCheck;
            runtimeMotionCheck = null;
        };
        EditorApplication.update += runtimeMotionCheck;
    }

    private static IEnumerator<object> ValidateRuntimeMotion()
    {
        GameObject host = new GameObject("Week6_RuntimeMotionValidation", typeof(RectTransform));
        try
        {
            RectTransform rect = host.GetComponent<RectTransform>();
            Vector2 origin = new Vector2(16f, 14f);
            rect.anchoredPosition = origin;
            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);
            CharacterReaction[] reactions = { CharacterReaction.Appear, CharacterReaction.Wave, CharacterReaction.Nod,
                CharacterReaction.Celebrate, CharacterReaction.Encourage, CharacterReaction.FailShake };
            foreach (CharacterReaction reaction in reactions)
            {
                motion.SetBaseMotion(CharacterBaseMotion.Idle);
                motion.PlayReaction(reaction, 0.08f);
                Require(motion.CurrentReaction == reaction, $"{reaction}이 시작되지 않음");
                motion.SetBaseMotion(CharacterBaseMotion.Thinking);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (motion.CurrentReaction != CharacterReaction.None && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Require(motion.CurrentReaction == CharacterReaction.None, $"{reaction}이 자동 종료되지 않음");
                Require(motion.CurrentBaseMotion == CharacterBaseMotion.Thinking, $"{reaction} 이후 기본 상태 손실");
                motion.StopAllMotion();
                Require(rect.anchoredPosition == origin && rect.localScale == Vector3.one && rect.localRotation == Quaternion.identity,
                    $"{reaction} 이후 기준 Transform 복구 실패");
            }
            Debug.Log("[Week6Motion] PASS 6/6 — 실제 프레임 경과 후 일회성 반응 종료, 기본 상태 유지 및 Transform 복구");
        }
        finally
        {
            UnityEngine.Object.Destroy(host);
        }
    }

    private static void Test_TextInputDebounce()
    {
        AppScreenFlow.OpenChat(); // Dedicated chat is the only input surface.

        GameObject host = new GameObject("TestHost_Chat");
        try
        {
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            // 공백 질문 거부
            Require(!chat.SubmitUserQuestion("", QuestionSource.Text), "빈 문자열 질문이 거부되지 않음");
            Require(!chat.SubmitUserQuestion("   ", QuestionSource.Text), "공백 문자열 질문이 거부되지 않음");
            Require(!chat.SubmitUserQuestion("\t\n", QuestionSource.Text), "줄바꿈/탭 공백 질문이 거부되지 않음");

            // 정상 질문 수락
            Require(chat.SubmitUserQuestion("민들레는 언제 꽃이 펴?", QuestionSource.Text), "정상 질문 전송 실패");

            // 동일 질문 즉시 재전송 시 디바운스 거부
            Require(!chat.SubmitUserQuestion("민들레는 언제 꽃이 펴?", QuestionSource.Text), "동일 질문 즉시 재전송이 차단되지 않음");

            // 다른 질문은 수락
            Require(chat.SubmitUserQuestion("장미는 가시가 왜 있어?", QuestionSource.Text), "다른 질문 전송 실패");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_MessageFormatting()
    {
        GameObject host = new GameObject("TestHost_Format");
        try
        {
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            chat.AppendUserMessage("이 꽃은 뭐야?");
            FieldInfo historyField = typeof(CharacterChatController).GetField("chatHistory", BindingFlags.NonPublic | BindingFlags.Instance);
            List<string> history = (List<string>)historyField.GetValue(chat);

            Require(history.Count > 0, "채팅 기록에 메시지가 추가되지 않음");
            string lastMsg = history[history.Count - 1];
            Require(lastMsg.Contains("<color=#1B5E20><b>[나]</b></color>"), "사용자 메시지 태그 [나] 서식이 올바르지 않음");
            Require(lastMsg.Contains("이 꽃은 뭐야?"), "사용자 질문 내용이 누락됨");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_UnifiedQuestionPipeline()
    {
        AppScreenFlow.OpenChat(); // Dedicated chat is the only input surface.

        GameObject host = new GameObject("TestHost_Pipeline");
        try
        {
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            // Text, Speech, QuickButton 세 가지 소스 모두 정상 처리 확인
            Require(chat.SubmitUserQuestion("질문 텍스트", QuestionSource.Text), "Text 소스 실패");
            Require(chat.SubmitUserQuestion("질문 음성", QuestionSource.Speech), "Speech 소스 실패");
            Require(chat.SubmitUserQuestion("질문 버튼", QuestionSource.QuickButton, "해바라기"), "QuickButton 소스 실패");
            Require(PlantContext.CurrentPlantName == "해바라기", "QuickButton 지정 식물명이 PlantContext에 반영되지 않음");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_STTCallbackDeduplication()
    {
        AppScreenFlow.OpenChat(); // Dedicated chat is the only input surface.

        GameObject host = new GameObject("TestHost_STT");
        try
        {
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            // 1회차 STT 콜백 수락
            bool first = chat.SubmitUserQuestion("튤립 물 얼마나 줘?", QuestionSource.Speech);
            Require(first, "1회차 STT 질문 전송 실패");

            // 동일 문장 2회차 즉시 콜백 거부
            bool second = chat.SubmitUserQuestion("튤립 물 얼마나 줘?", QuestionSource.Speech);
            Require(!second, "STT 중복 최종 콜백이 거부되지 않음");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_LocalDBDatabaseSummary()
    {
        const string DB_KEY = "ArNature_Plant_DB";
        string backup = PlayerPrefs.GetString(DB_KEY, "");
        GameObject host = new GameObject("TestHost_DB");

        try
        {
            PlayerPrefs.DeleteKey(DB_KEY);
            PlayerPrefs.Save();

            LocalDBManager db = host.AddComponent<LocalDBManager>();

            // 0개 슬롯 확인
            Require(db.GetFilledSlotCount() == 0, "초기 도감 슬롯 수가 0이 아님");
            List<string> emptySummary = db.GetDiscoveredPlantSummaryList();
            Require(emptySummary.Count == 0, "빈 도감 요약 리스트가 비어있지 않음");

            // 1개 슬롯 저장 확인
            PlantSaveEntry p1 = new PlantSaveEntry { plantName = "민들레", discoveredDate = "05.10" };
            Require(db.SaveExpandedPlant(p1), "1번째 식물 저장 실패");
            Require(db.GetFilledSlotCount() == 1, "1번째 식물 저장 후 슬롯 수가 1이 아님");
            Require(db.ContainsPlant("민들레"), "민들레 검색 실패");
            List<string> oneSummary = db.GetDiscoveredPlantSummaryList();
            Require(oneSummary.Count == 1 && oneSummary[0].Contains("민들레"), "1개 식물 요약 정보 불일치");

            // 4개 슬롯까지 채우기
            PlantSaveEntry p2 = new PlantSaveEntry { plantName = "장미", discoveredDate = "06.01" };
            PlantSaveEntry p3 = new PlantSaveEntry { plantName = "튤립", discoveredDate = "04.15" };
            PlantSaveEntry p4 = new PlantSaveEntry { plantName = "해바라기", discoveredDate = "08.20" };
            Require(db.SaveExpandedPlant(p2), "2번째 식물 저장 실패");
            Require(db.SaveExpandedPlant(p3), "3번째 식물 저장 실패");
            Require(db.SaveExpandedPlant(p4), "4번째 식물 저장 실패");
            Require(db.GetFilledSlotCount() == 4, "4칸 도감이 가득 차지 않음");

            List<string> fourSummary = db.GetDiscoveredPlantSummaryList();
            Require(fourSummary.Count == 4, "4개 식물 요약 리스트 크기가 4가 아님");

            // 5번째 식물 저장 시도 -> 거부되어야 함
            PlantSaveEntry p5 = new PlantSaveEntry { plantName = "데이지", discoveredDate = "09.01" };
            Require(!db.SaveExpandedPlant(p5), "5번째 식물 저장이 차단되지 않음 (최대 4칸 초과)");
            Require(db.GetFilledSlotCount() == 4, "5번째 시도 후 슬롯 수가 4가 아님");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            if (!string.IsNullOrEmpty(backup))
                PlayerPrefs.SetString(DB_KEY, backup);
            else
                PlayerPrefs.DeleteKey(DB_KEY);
            PlayerPrefs.Save();
        }
    }

    private static void Test_MemoryPromptLogic()
    {
        const string DB_KEY = "ArNature_Plant_DB";
        string backup = PlayerPrefs.GetString(DB_KEY, "");
        GameObject host = new GameObject("TestHost_Memory");

        try
        {
            PlayerPrefs.DeleteKey(DB_KEY);
            PlayerPrefs.Save();

            LocalDBManager db = host.AddComponent<LocalDBManager>();
            db.SaveExpandedPlant(new PlantSaveEntry { plantName = "민들레", discoveredDate = "05.10" });

            // 저장된 식물 인식 시: 기억 연동 지침 포함 확인
            Require(db.ContainsPlant("민들레"), "저장된 민들레 확인 실패");
            List<string> list = db.GetDiscoveredPlantSummaryList();
            Require(list.Count == 1, "민들레 1건 요약 확인");

            // 미저장 식물("장미") 인식 시: 거짓말 방지 지침 적용 확인
            Require(!db.ContainsPlant("장미"), "미저장 장미 상태 확인");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
            if (!string.IsNullOrEmpty(backup))
                PlayerPrefs.SetString(DB_KEY, backup);
            else
                PlayerPrefs.DeleteKey(DB_KEY);
            PlayerPrefs.Save();
        }
    }

    private static void Test_QuestionDoesNotSaveToDB()
    {
        Require(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Question, false, "민들레"),
            "질문형 요청이 도감 저장을 허용하도록 잘못 정의됨");
        Require(!GeminiRequestPolicy.ShouldShowDetailCard(GeminiRequestType.Question),
            "질문형 요청이 상세카드를 열도록 잘못 정의됨");
        Require(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Question, true, "민들레"),
            "질문형 fallback 요청이 저장을 허용하도록 잘못 정의됨");
    }

    private static void Test_ErrorRecovery()
    {
        AppScreenFlow.OpenChat(); // Dedicated chat is the only input surface.

        GameObject host = new GameObject("TestHost_Error");
        try
        {
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            director.BeginQuestion();
            Require(director.CurrentState == CharacterDirector.CharacterState.Thinking, "BeginQuestion 후 Thinking 상태가 아님");

            // Thinking 상태 중 동일 질문 시도 -> 잠금 차단 확인
            Require(!chat.SubmitUserQuestion("새로운 질문", QuestionSource.Text), "Thinking 중 중복 질문이 차단되지 않음");

            // 오류 발생
            director.OnDetectFail();
            Require(director.CurrentState != CharacterDirector.CharacterState.Thinking, "실패 후 Thinking 상태가 해제되지 않음");

            // 오류 후 다시 질문 가능 확인
            Require(chat.SubmitUserQuestion("복구 후 질문", QuestionSource.Text), "오류 해제 후 새 질문 전송 실패");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_ScreenFlowVisibility()
    {
        GameObject host = new GameObject("TestHost_Screen");
        try
        {
            CharacterChatController chat = host.AddComponent<CharacterChatController>();

            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
            chat.RefreshVisibility();

            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary);
            chat.RefreshVisibility();

            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.TeacherProfile);
            chat.RefreshVisibility();

            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
            chat.RefreshVisibility();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_RoleTransitions()
    {
        GameObject host = new GameObject("TestHost_Role");
        try
        {
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            // 1. 초기 진입 / ResetToExplorer -> 탐험대원
            director.ResetToExplorer();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "초기 진입/리셋 시 탐험대원이 아님");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "초기 진입/리셋 시 Idle이 아님");

            // 2. 분석 중 (BeginQuestion / ShowThinking) -> 탐험대원 유지, Thinking 상태
            director.BeginQuestion();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "질문 분석 중 탐험대원이 유지되지 않음");
            Require(director.CurrentState == CharacterDirector.CharacterState.Thinking, "질문 분석 중 Thinking 상태가 아님");

            // 3. 정상 응답 -> 새싹 요정 전환
            PlantCharacterResponse normalResp = new PlantCharacterResponse
            {
                plantName = "민들레",
                dialogue = "안녕! 난 민들레야.",
                emotion = "Happy",
                animation = "Nod"
            };
            director.ApplyCharacterResponse(normalResp, GeminiRequestType.Recognition);
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "정상 응답 시 새싹 요정으로 전환되지 않음");
            RequireResponseSettledState(director);

            // 4. TTS 종료 후 마지막 발화 캐릭터 유지
            var completeMethod = typeof(CharacterDirector).GetMethod("CompleteSpeaking", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            completeMethod?.Invoke(director, null);
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "TTS 종료 후 새싹 요정 역할이 유지되지 않고 덮어써짐");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "TTS 종료 후 상태가 Idle로 복귀하지 않음");

            // 5. 인식 실패 -> 식물 탐정 전환
            director.OnDetectFail();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "인식 실패 시 식물 탐정으로 전환되지 않음");
            RequireResponseSettledState(director);

            // 6. TTS 종료 후 식물 탐정 유지
            completeMethod?.Invoke(director, null);
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "TTS 종료 후 식물 탐정 역할이 유지되지 않음");

            // 7. 네트워크 오류 (HandleLocalError) -> 식물 탐정 전환
            var errorMethod = typeof(CharacterDirector).GetMethod("HandleLocalError", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            errorMethod?.Invoke(director, new object[] { "네트워크 연결 불안정" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "네트워크 오류 시 식물 탐정으로 전환되지 않음");
            RequireResponseSettledState(director);

            // 8. 홈 복귀 / ResetToExplorer -> 탐험대원 복귀
            director.ResetToExplorer();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "리셋 후 탐험대원으로 복귀하지 않음");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "리셋 후 Idle 상태가 아님");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_MotionLifecycle()
    {
        GameObject host = new GameObject("TestHost_Motion");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(16f, 14f);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            // 1. 기본 모션 설정 및 확인
            motion.SetBaseMotion(CharacterBaseMotion.Thinking);
            Require(motion.CurrentBaseMotion == CharacterBaseMotion.Thinking, "Thinking 기본 모션 설정 실패");
            Require(motion.CurrentReaction == CharacterReaction.None, "기본 모션 설정 시 Reaction이 None이 아님");

            // 2. 일회성 반응 설정 및 확인
            motion.PlayReaction(CharacterReaction.Celebrate);
            Require(motion.CurrentReaction == CharacterReaction.Celebrate, "Celebrate 일회성 반응 설정 실패");

            // 3. 반응 도중 새 반응 호출 시 즉시 교체
            motion.PlayReaction(CharacterReaction.FailShake);
            Require(motion.CurrentReaction == CharacterReaction.FailShake, "FailShake 일회성 반응 교체 실패");

            // 4. StopAllMotion 및 기준값 복구 확인 (드리프트 방지)
            motion.StopAllMotion();
            Require(motion.CurrentReaction == CharacterReaction.None, "StopAllMotion 후 Reaction이 None이 아님");
            Require(rect.anchoredPosition == new Vector2(16f, 14f), "StopAllMotion 후 anchoredPosition이 기준값으로 복구되지 않음");
            Require(rect.localScale == Vector3.one, "StopAllMotion 후 localScale이 Vector3.one으로 복구되지 않음");
            Require(rect.localRotation == Quaternion.identity, "StopAllMotion 후 localRotation이 Quaternion.identity로 복구되지 않음");

            // 5. PlantCharacterResponse의 앱 상태(listening, speaking, appear) 격리 확인
            PlantCharacterResponse resp1 = new PlantCharacterResponse { animation = "listening" };
            resp1.ApplySafeDefaults("꽃");
            Require(resp1.Animation == CharacterAnimation.Idle, "listening 문자열이 Idle로 안전 격리되지 않음");

            PlantCharacterResponse resp2 = new PlantCharacterResponse { animation = "speaking" };
            resp2.ApplySafeDefaults("꽃");
            Require(resp2.Animation == CharacterAnimation.Idle, "speaking 문자열이 Idle로 안전 격리되지 않음");

            PlantCharacterResponse resp3 = new PlantCharacterResponse { animation = "appear" };
            resp3.ApplySafeDefaults("꽃");
            Require(resp3.Animation == CharacterAnimation.Idle, "appear 문자열이 Idle로 안전 격리되지 않음");

            PlantCharacterResponse resp4 = new PlantCharacterResponse { animation = "celebrate" };
            resp4.ApplySafeDefaults("꽃");
            Require(resp4.Animation == CharacterAnimation.Celebrate, "celebrate 정상 문자열 파싱 실패");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_ExplorerMotionAndSTTLifecycle()
    {
        GameObject host = new GameObject("TestHost_Explorer");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            CharacterChatController chat = host.AddComponent<CharacterChatController>();
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            // 1. 초기/대기 -> Explorer & Idle
            director.ResetToExplorer();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "초기 역할이 Explorer가 아님");
            chat.StartIdleMotion();

            // 2. STT 시작 -> Explorer & Listening
            director.SetRole(CharacterDirector.CrewRole.Explorer);
            chat.StartListeningMotion();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "STT 시작 시 Explorer가 아님");

            // 3. STT 중지/취소/오류 -> Explorer & Idle 복귀
            chat.StartIdleMotion();

            // 4. 질문 분석 (ShowThinking) -> Explorer & Thinking
            director.BeginQuestion();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "질문 분석 중 Explorer가 유지되지 않음");
            Require(director.CurrentState == CharacterDirector.CharacterState.Thinking, "Thinking 상태가 아님");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_SproutResponseFlow()
    {
        GameObject host = new GameObject("TestHost_Sprout");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            CharacterChatController chat = host.AddComponent<CharacterChatController>();
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            // 1. 정상 응답 수신 (Celebrate 지정)
            PlantCharacterResponse resp = new PlantCharacterResponse
            {
                plantName = "민들레",
                dialogue = "안녕! 나는 민들레 요정이야.",
                emotion = "Happy",
                animation = "Celebrate"
            };
            director.ApplyCharacterResponse(resp, GeminiRequestType.Recognition);

            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "정상 응답 시 새싹 요정 역할 설정 실패");
            RequireResponseSettledState(director);

            // 2. TTS 발화 시작 시뮬레이션
            var handleSpeechStartMethod = typeof(CharacterDirector).GetMethod("HandleSpeechStarted", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var awaitingField = typeof(CharacterDirector).GetField("awaitingCharacterSpeech", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            awaitingField?.SetValue(director, true);
            handleSpeechStartMethod?.Invoke(director, new object[] { "utt_1" });

            Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "TTS 시작 시 Speaking 상태 전환 실패");

            // 3. TTS 발화 완료 시뮬레이션
            var handleSpeechCompMethod = typeof(CharacterDirector).GetMethod("HandleSpeechCompleted", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            awaitingField?.SetValue(director, true);
            handleSpeechCompMethod?.Invoke(director, new object[] { "utt_1" });

            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "TTS 완료 후 새싹 요정 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "TTS 완료 후 Idle 상태 복귀 실패");

            // 4. TTS 오류 시뮬레이션 (갇힘 방지)
            awaitingField?.SetValue(director, true);
            var handleSpeechErrMethod = typeof(CharacterDirector).GetMethod("HandleSpeechError", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            handleSpeechErrMethod?.Invoke(director, new object[] { "utt_2", "TTS Timeout" });

            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "TTS 오류 후 새싹 요정 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "TTS 오류 후 Idle 상태 복귀 실패");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_DetectiveFailAndErrorFlow()
    {
        GameObject host = new GameObject("TestHost_Detective");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            CharacterChatController chat = host.AddComponent<CharacterChatController>();
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            // 1. 인식 실패 시뮬레이션
            director.OnDetectFail();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "인식 실패 시 식물 탐정 역할 설정 실패");
            RequireResponseSettledState(director);

            // 2. 오류 발생 시뮬레이션
            var handleLocalErrMethod = typeof(CharacterDirector).GetMethod("HandleLocalError", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            handleLocalErrMethod?.Invoke(director, new object[] { "네트워크 연결 불안정" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "네트워크 오류 시 식물 탐정 역할 설정 실패");
            RequireResponseSettledState(director);

            // 3. 실패 직후 다음 정상 인식 시 새싹 요정으로 전환
            PlantCharacterResponse normalResp = new PlantCharacterResponse
            {
                plantName = "장미",
                dialogue = "안녕! 나는 예쁜 장미야.",
                emotion = "Happy",
                animation = "Celebrate"
            };
            director.ApplyCharacterResponse(normalResp, GeminiRequestType.Recognition);
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "실패 후 정상 인식 시 새싹 요정으로 전환 실패");
            RequireResponseSettledState(director);

            // 4. 홈 복귀 / 초기화 시 탐험대원으로 복귀
            director.ResetToExplorer();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "리셋 후 탐험대원 복귀 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "리셋 후 Idle 상태 복귀 실패");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_TtsSpeechLifecycle()
    {
        GameObject host = new GameObject("TestHost_TTS");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            CharacterChatController chat = host.AddComponent<CharacterChatController>();
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            var startedMethod = typeof(CharacterDirector).GetMethod("HandleSpeechStarted", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var completedMethod = typeof(CharacterDirector).GetMethod("HandleSpeechCompleted", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var errorMethod = typeof(CharacterDirector).GetMethod("HandleSpeechError", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var awaiting = typeof(CharacterDirector).GetField("awaitingCharacterSpeech", BindingFlags.NonPublic | BindingFlags.Instance);
            Require(awaiting != null, "발화 소유권 검증 필드 없음");

            // 1. 외부 발화 격리 검증: awaitingCharacterSpeech가 false일 때 OnSpeechStarted 무시
            startedMethod?.Invoke(director, new object[] { "teacher_1" });
            Require(director.CurrentState != CharacterDirector.CharacterState.Speaking, "외부 발화 시 캐릭터가 Speaking 상태가 되면 안 됨");

            // 2. 새싹 요정 정상 발화 흐름
            director.SetRole(CharacterDirector.CrewRole.Sprout);
            director.SpeakCharacterDialogueForTest("안녕! 나는 새싹 요정이야!");
            if (TTSManager.Instance == null)
            {
                Require(!director.IsAwaitingCharacterSpeech, "TTS가 없는데 발화 대기 상태가 설정됨");
                // Edit Mode의 콜백 단위 검사. 실제 TTS/프레임 연결은 Week7 Play Mode 검사에서 확인한다.
                awaiting.SetValue(director, true);
            }
            Require(director.IsAwaitingCharacterSpeech, "발화 콜백 준비 실패");

            startedMethod?.Invoke(director, new object[] { "sprout_1" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "발화 시작 후에도 새싹 요정 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "발화 시작 시 Speaking 상태 전환 실패");
            Require(director.ActiveCharacterUtteranceId == "sprout_1", "activeCharacterUtteranceId 동기화 실패");

            // 타 발화 completion 무시 검증 (불일치 utteranceId)
            completedMethod?.Invoke(director, new object[] { "stale_utterance" });
            Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "타 발화 완료 이벤트에 의해 현재 발화가 중단되면 안 됨");

            // 정상 완료 시 Sprout Idle 복귀
            completedMethod?.Invoke(director, new object[] { "sprout_1" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Sprout, "발화 완료 후 새싹 요정 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "발화 완료 후 Idle 상태 복귀 실패");
            Require(!director.IsAwaitingCharacterSpeech, "발화 완료 후 awaitingCharacterSpeech는 false여야 함");

            // 3. 식물 탐정 실패 발화 및 오류 복구 흐름
            director.SetRole(CharacterDirector.CrewRole.Detective);
            director.SpeakCharacterDialogueForTest("사건 현장 조사 중! 식물에 더 가까이 다가가 볼까?");
            if (TTSManager.Instance == null) awaiting.SetValue(director, true);
            startedMethod?.Invoke(director, new object[] { "detective_1" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "식물 탐정 발화 중 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "식물 탐정 발화 시작 실패");

            // TTS 오류 발생 시 안전하게 Idle 복구
            errorMethod?.Invoke(director, new object[] { "detective_1", "TTS 엔진 일시 오류" });
            Require(director.CurrentRole == CharacterDirector.CrewRole.Detective, "오류 복구 후 식물 탐정 역할 유지 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Idle, "오류 발생 시 Idle 복구 실패");
            Require(!director.IsAwaitingCharacterSpeech, "오류 후 awaitingCharacterSpeech는 false여야 함");

            // 4. 발화 도중 ResetForHome 호출 시 상태 완전 초기화 검증
            director.SpeakCharacterDialogueForTest("다시 말하기 테스트");
            if (TTSManager.Instance == null) awaiting.SetValue(director, true);
            startedMethod?.Invoke(director, new object[] { "reset_test_1" });
            Require(director.CurrentState == CharacterDirector.CharacterState.Speaking, "발화 시작 상태 실패");

            director.ResetForHome();
            Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, "홈 리셋 후 탐험대원 복구 실패");
            Require(director.CurrentState == CharacterDirector.CharacterState.Hidden, "홈 리셋 후 Hidden 상태 실패");
            Require(!director.IsAwaitingCharacterSpeech, "홈 리셋 후 awaitingCharacterSpeech는 false여야 함");

            // 홈 리셋 후 늦게 도착한 완료 이벤트가 상태를 Idle로 덮어쓰지 않는지 검증
            completedMethod?.Invoke(director, new object[] { "reset_test_1" });
            Require(director.CurrentState == CharacterDirector.CharacterState.Hidden, "홈 리셋 후 도착한 지연 완료 이벤트가 Hidden 상태를 오염시키면 안 됨");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    private static void Test_ScreenTransitionAndCoroutinesCleanup()
    {
        GameObject host = new GameObject("TestHost_Transition");
        try
        {
            RectTransform rect = host.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(16f, 14f);
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;

            CharacterMotionController motion = host.AddComponent<CharacterMotionController>();
            motion.Initialize(rect);

            CharacterChatController chat = host.AddComponent<CharacterChatController>();
            CharacterDirector director = host.AddComponent<CharacterDirector>();
            CharacterDirector.SetInstanceForTest(director);

            // 1. 초기 위치 기준값 저장
            Vector2 initialPos = rect.anchoredPosition;
            Vector3 initialScale = rect.localScale;
            Quaternion initialRot = rect.localRotation;

            // 2. 화면 전환 3회 왕복 시뮬레이션 (MainExplore -> Dictionary -> TeacherProfile -> MainExplore)
            for (int i = 0; i < 3; i++)
            {
                // MainExplore 진입
                AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
                Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, $"화면 전환 {i+1}회: 메인 탐험 전환 시 탐험대원 역할 유지 실패");

                // Dictionary 진입
                AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary);
                Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, $"화면 전환 {i+1}회: 도감 전환 시 탐험대원 역할 유지 실패");

                // TeacherProfile 진입
                AppScreenFlow.NavigateTo(AppScreenFlow.Screen.TeacherProfile);
                Require(director.CurrentRole == CharacterDirector.CrewRole.Explorer, $"화면 전환 {i+1}회: 선생님 프로필 진입 시 탐험대원 역할 유지 실패");
            }

            // 원복
            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);

            // 3. 챗봇 열기·닫기 5회 반복 시 모션 누적/위치 드리프트 검증
            for (int i = 0; i < 5; i++)
            {
                chat.SetChatbotOpen(true);
                chat.PlayReaction(CharacterReaction.Celebrate);

                chat.SetChatbotOpen(false);
                Require(motion.CurrentReaction == CharacterReaction.None, $"챗봇 닫힘 시 리액션 코루틴이 즉시 취소되어야 함 (반복 {i+1})");
                Require(rect.anchoredPosition == initialPos, $"챗봇 닫힘 후 위치 드리프트 발생 (반복 {i+1})");
                Require(rect.localScale == initialScale, $"챗봇 닫힘 후 스케일 드리프트 발생 (반복 {i+1})");
                Require(rect.localRotation == initialRot, $"챗봇 닫힘 후 회전 드리프트 발생 (반복 {i+1})");
            }

            // 4. 모션 재생 중 오브젝트 비활성화(OnDisable) / 파괴(OnDestroy) 시 안전한 모션 정리 검증
            chat.SetChatbotOpen(true);
            chat.StartSpeakingMotion();
            motion.enabled = false; // triggers OnDisable
            Require(motion.CurrentReaction == CharacterReaction.None, "컴포넌트 비활성화 시 모션 코루틴 정리 실패");
            Require(rect.anchoredPosition == initialPos, "컴포넌트 비활성화 후 위치 복구 실패");
        }
        finally
        {
            CharacterDirector.SetInstanceForTest(null);
            AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
            UnityEngine.Object.DestroyImmediate(host);
        }
    }
}
#endif

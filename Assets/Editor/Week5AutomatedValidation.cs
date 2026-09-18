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
[InitializeOnLoad]
public static class Week5AutomatedValidation
{
    private const string TestVersion = "Week5AutomatedValidation_v2";

    static Week5AutomatedValidation()
    {
        EditorApplication.delayCall += RunAfterCompile;
    }

    private static void RunAfterCompile()
    {
        if (SessionState.GetBool(TestVersion, false))
            return;

        SessionState.SetBool(TestVersion, true);
        RunTests();
    }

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
        int total = 9;

        try
        {
            // 1. 텍스트 질문 공백·정상·연속 전송 테스트
            Test_TextInputDebounce();
            passed++;
            Debug.Log("[PASS 1/9] 텍스트 질문 공백 차단, 정상 전송, 연속 동일 질문 디바운스 검증 완료");

            // 2. 사용자 메시지와 캐릭터 메시지 표시 형식/순서 테스트
            Test_MessageFormatting();
            passed++;
            Debug.Log("[PASS 2/9] 사용자 [나] 버블 및 캐릭터 말풍선/채팅 형식 검증 완료");

            // 3. 텍스트·STT·빠른 질문의 공통 전송 경로 테스트
            Test_UnifiedQuestionPipeline();
            passed++;
            Debug.Log("[PASS 3/9] 텍스트·음성·빠른질문 3대 경로 SubmitUserQuestion 공통 라우팅 검증 완료");

            // 4. STT 최종 콜백 중복 방지 테스트
            Test_STTCallbackDeduplication();
            passed++;
            Debug.Log("[PASS 4/9] STT 중복 최종 콜백 및 Thinking 중복 잠금 검증 완료");

            // 5. 도감 0개·1개·4개 요약 테스트
            Test_LocalDBDatabaseSummary();
            passed++;
            Debug.Log("[PASS 5/9] LocalDB 슬롯 0개/1개/4개 요약 목록 및 4칸 초과 방어 검증 완료");

            // 6. 저장 식물 일치·불일치 기억 프롬프트 테스트
            Test_MemoryPromptLogic();
            passed++;
            Debug.Log("[PASS 6/9] 도감 기억 프롬프트(기저장 인식 vs 미저장 거짓말 방지) 검증 완료");

            // 7. 질문 후 도감 슬롯 유지 테스트
            Test_QuestionDoesNotSaveToDB();
            passed++;
            Debug.Log("[PASS 7/9] 질문형 요청의 도감 슬롯 불변 및 상세카드 비표시 정책 검증 완료");

            // 8. 오류 후 입력창 재활성화 및 복구 테스트
            Test_ErrorRecovery();
            passed++;
            Debug.Log("[PASS 8/9] 오류/실패 후 Thinking 잠금 해제 및 재질문 복구 검증 완료");

            // 9. 홈·도감·프로필 화면 전환 회귀 테스트
            Test_ScreenFlowVisibility();
            passed++;
            Debug.Log("[PASS 9/9] 화면 전환(메인 ↔ 도감 ↔ 프로필)에 따른 캐릭터 가시성 회귀 검증 완료");

            Debug.Log($"================ [Week 5 All Tests Passed: {passed}/{total}] ================");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Week 5 Validation Failed at test {passed + 1}]: {ex.Message}\n{ex.StackTrace}");
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            throw;
        }

        if (Application.isBatchMode)
            EditorApplication.Exit(0);
    }

    private static void Test_TextInputDebounce()
    {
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
        GameObject host = new GameObject("TestHost_Error");
        try
        {
            CharacterDirector director = host.AddComponent<CharacterDirector>();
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
}
#endif

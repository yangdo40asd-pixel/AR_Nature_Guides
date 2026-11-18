using System.Collections.Generic;

/// <summary>Builds unchanged prompts from a snapshot; no network or UI ownership.</summary>
public static class GeminiPromptBuilder
{
    public static string BuildPlantPrompt(string plantName, string userQuestion, float yoloConfidence, GeminiRequestType requestType, NatureChatSession conversation, List<string> savedSummaries, bool isAlreadySaved)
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
                ? NatureChatPolicy.Instructions(conversation, userQuestion)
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
        if (savedSummaries != null)
        {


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

        return $"{systemInstruction}\n\n[식물 정보]: {nameInstruction}{questionPart}{dictionaryContext}";

    }
}

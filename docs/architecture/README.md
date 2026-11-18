# 현재 시스템 아키텍처

```mermaid
flowchart LR
    Input[카메라·앨범 입력] --> Vision[기기 내 YOLO 후보 검출]
    Vision --> Session[관찰 세션·수명 관리]
    Session --> UI[화면·AR·캐릭터]
    Session --> Gemini[Gemini 설명·질문 요청]
    Gemini --> Session
    Session --> Record[PlayerPrefs JSON 도감]
    UI --> Detail[식물 이야기·참고 사진·관찰]
    UI --> Voice[Gemini TTS·Android STT/TTS]
```

## 책임과 실제 코드

| 책임 | 파일·폴더 |
| --- | --- |
| 시작·화면 이동·관찰 조정 | [App](../../Assets/Scripts/App/)·[ObservationSession](../../Assets/Scripts/Core/ObservationSession.cs) |
| 후보 검출·박스·좌표 정책 | [Recognition](../../Assets/Scripts/Features/Recognition/) |
| 실제 평면 배치 | [AR](../../Assets/Scripts/Features/AR/) |
| 캐릭터 반응·모션·효과 | [Characters](../../Assets/Scripts/Features/Characters/) |
| 대화 상태·입력 | [Chat](../../Assets/Scripts/Features/Chat/) |
| 메시지 목록·읽기 위치 | [ChatMessageListView](../../Assets/Scripts/Features/Chat/ChatMessageListView.cs) |
| 도감·상세·탐험가 화면 생성 | [DictionaryScreenView](../../Assets/Scripts/Features/Dictionary/DictionaryScreenView.cs)·[PlantDetailScreenView](../../Assets/Scripts/Features/PlantDetail/PlantDetailScreenView.cs)·[ExplorerProfileView](../../Assets/Scripts/Features/Voice/ExplorerProfileView.cs) |
| 외부 요청 조정·프롬프트·계절 사진 | [Gemini](../../Assets/Scripts/Infrastructure/Gemini/) |
| 파일 캐시·사진 출처·관찰 자료 | [PlantDetail](../../Assets/Scripts/Features/PlantDetail/) |

NatureScreens는 화면·관찰·상세 선택/복귀의 조정자입니다. View가 내용을 만들고 서비스가 비동기 자료를 소유합니다. GeminiManager가 요청 시점·취소·응답 반영을 유지하고, GeminiPromptBuilder는 문맥 스냅샷으로 문구를 생성하며 SeasonImageService가 계절 사진의 세대와 Sprite를 소유합니다.

폴더는 탐색을 위한 기능 구분이며 asmdef로 강제한 독립 계층이 아닙니다. 원래 MonoBehaviour 이름·저장 필드·GUID·공개 진입점·저장 키를 유지했습니다.

[상태·데이터·API 계약](contracts.md) · [설계 결정](decisions/001-preserve-observation-and-assets.md) · [보존한 에셋 판단](../refactoring/asset-decisions.md)

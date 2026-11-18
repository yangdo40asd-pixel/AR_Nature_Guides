# 기능 요구사항과 검증 연결

| ID | 요구사항 | 구현 근거 | 검증 근거 |
| --- | --- | --- | --- |
| R01 | 촬영·앨범에서 식물 후보를 찾고 입력 문맥을 구분 | ARFrameProvider, GalleryManager, SimpleYOLLOInference, NatureDetectionPolicy | 정책·DetectionChecks·Plan T01 |
| R02 | 유효한 평면에 캐릭터를 배치하고 앨범에는2D 표시 | ARPlacementController, CharacterARPresenter, NatureScreens | Plan T02·ExploreUiChecks |
| R03 | 식물 이야기에서 선택 사진·설명·관찰 포인트 제공 | PlantDetailScreenView 및 갤러리/서비스 | PlantDetailChecks·FlowChecks |
| R04 | 짧은 답변과 후속 질문으로 탐구 확장 | CharacterChatController, NatureChatPolicy, GeminiPromptBuilder | ChatChecks·PromptChecks·Plan T04 |
| R05 | 발견 기록 저장·중복/가득 참/이전 자료 복원 | LocalDBManager, NatureRecordPolicy, DictionaryScreenView | Plan T05·RefactorChecks |
| R06 | 음색 비교·설정·자동/수동 음성 구분 | TTSManager, GeminiSpeechPolicy, ExplorerPreferences | VoiceChecks·GeminiSpeechChecks |
| R07 | 새 촬영·화면 이동·취소 후 늦은 응답 차단 | ObservationSession, AppScreenFlow, 서비스 generation | Plan TC·IntegrationChecks·FlowChecks |
| R08 | 글자·버튼·썸네일·관찰 칸이 가용 영역에 맞음 | UI 정책·화면 View·PlantDetailGalleryView | 수치/소스 검사 + 실기기 미확인 |

위 자동 검증은 화면을 클릭한 통합 테스트가 아닙니다. 실제 기기의 촬영·AR·마이크·음성·키보드·네트워크 실패 확인은 별도입니다.

범위 밖: 모든 식물 판별, 실제 교사/아동 음성 재현, 클라우드 계정 동기화, 완성된 Flutter 연동, 학습 mAP 재측정, 상용 배포 보안 완성.

[사용 흐름](README.md) · [검증](../testing/README.md)

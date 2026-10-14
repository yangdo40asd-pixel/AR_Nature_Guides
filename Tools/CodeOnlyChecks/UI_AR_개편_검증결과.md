# UI·AR 개편 코드 검증 결과

검증일: 2026-10-14 (한국 시간)
프로젝트: C:/Users/admin_25/Documents/GitHub/AR_Nature_Guides

## 결론

7개 영역의 구현과 아래 코드 검사를 완료했다. **실제 앱 화면/카메라/AR 추적/권한/마이크/TTS/Gemini 호출은 실행하지 않았다.** 테스트 통과는 APK 배포 가능성이나 실기기 품질 보증이 아니다.

- 14개 운영 정책 + 20개 기존 정적 연결 + 24개 추가 순수 로직 + 54개 계획 ID 검사 = 총 112개 검사 통과. 일부 내용은 회귀 검사와 중복되며, 112개의 서로 다른 기능 또는 실제 UI 통합 테스트를 뜻하지 않는다.
- Editor 및 Android 조건부 코드 컴파일: 각각 오류 0개, 경고 25개. 경고는 해결 완료가 아니다.
- git diff --check: 통과.
- 실제 Unity 프로세스 실행/배치 실행/APK 생성/사용자 DB 접근/외부 API 호출: 하지 않음.

## 재실행

프로젝트 루트에서:

```powershell
dotnet run --project Tools/CodeOnlyChecks/CodeOnlyChecks.csproj -- .
dotnet build Assembly-CSharp-Editor.csproj --no-restore --verbosity quiet /clp:ErrorsOnly -t:Rebuild
dotnet build Assembly-CSharp.csproj --no-restore --verbosity quiet /clp:ErrorsOnly -t:Rebuild /p:DefineConstants=UNITY_ANDROID
```

.NET 10 및 현재 Unity 관리 DLL/생성된 프로젝트 참조가 필요하다. 신규 4개 운영 .cs 파일은 Assembly-CSharp.csproj에 포함했다. 다른 컴퓨터에서는 Unity 프로젝트 파일 재생성 또는 해당 참조 경로 조정이 필요할 수 있다.

## 검증 방식과 한계

- logic: 실제 운영 코드를 테스트 프로젝트에 링크하여 실행. 관찰/역할/저장 판정/복귀 스택/중복 질문/자동 음성/말풍선 좌표/이전 기록 변환 로직을 검사한다.
- source: Roslyn으로 실제 메서드의 연결·조건·자원 정리 경로를 확인. Unity 콜백이나 렌더러를 실제 실행한 검사가 아니다.
- logic+source: 순수 판정은 실행하고 네이티브/화면 경계의 호출 연결은 정적 검사한다.
- 시간 초과·TTS 콜백·비동기 계절 이미지·Texture 파괴·버튼 클릭은 전체 Unity 이벤트를 주입 실행한 것이 아니다. 해당 네이티브 경계는 정적 검사임을 명확히 구분했다.
- 기존 JSON 샘플은 테스트 안에서 System.Text.Json으로 읽은 뒤 운영 PlantDatabase.ImportLegacy를 실행했다. Unity JsonUtility와 실제 PlayerPrefs 디스크 저장 성공 여부는 확인하지 않았다.
- 사진 해제는 가짜 Unity 자원을 만들어 자기 검증하는 대신 실제 생성/실패/파괴 소유권 연결을 검사했다. 메모리 누수 측정은 하지 않았다.
- Assets/Editor/Week5AutomatedValidation.cs 및 Week7Validation.cs의 바뀐 화면/관찰/퇴장 가정은 소스를 갱신했다. 이 Unity 전용 검사들의 실제 실행 결과는 미실행이다.

## 계획 ID별 입력·기대 결과 및 실제 결과

아래 시나리오는 입력과 기대 결과를 함께 요약한다. 세부 입력/조건은 PlanChecks.cs의 같은 ID에 있다.

| ID | 방식 | 입력 → 기대 결과 | 실제 |
| --- | --- | --- | --- |
| T01-01 | logic | capture -> candidate -> detail -> saved | 통과 |
| T01-02 | logic+source | threshold, unsupported, null output and inference exceptions | 통과 |
| T01-03 | logic+source | failure/timeout clears pending without fake save | 통과 |
| T01-04 | logic+source | write policy and actual failure rollback | 통과 |
| T01-05 | logic+source | renamed response updates model and invalidates pose | 통과 |
| T01-06 | logic+source | child screens preserve; root ends photo owner | 통과 |
| T01-07 | logic+source | old response rejected after new capture and camera failure | 통과 |
| T01-08 | source | failure routes to result, never auto opens chat | 통과 |
| T02-01 | logic | two world roles independent of network failure | 통과 |
| T02-02 | source | chat thinking/listening never replace world role | 통과 |
| T02-03 | logic+source | finite pose and camera/tracking gates | 통과 |
| T02-04 | logic+source | bounded retry, moved camera and stale owner | 통과 |
| T02-05 | source | speech completion/error is not observation departure | 통과 |
| T02-06 | logic+source | return restores only matching valid observation | 통과 |
| T02-07 | source | real planes only; controls excluded from floor taps | 통과 |
| T03-01 | logic | short candidate/confirmed/not-found/network captions | 통과 |
| T03-02 | logic | bubble above/below and all screen edges | 통과 |
| T03-03 | logic | no legal bubble area produces hide result | 통과 |
| T03-04 | source | offscreen/no-world/child hides bubble; result has placement hint | 통과 |
| T03-05 | logic+source | new capture owns caption and no old caption timer | 통과 |
| T03-06 | source | world follow target and no duplicate speech/central bubble | 통과 |
| T04-01 | logic+source | camera/gallery/saved/general chat return paths | 통과 |
| T04-02 | source | general questions have no fabricated image payload | 통과 |
| T04-03 | logic+source | text, speech, suggestion use one question gateway | 통과 |
| T04-04 | logic | blank/pending/listening/duplicate and cooldown | 통과 |
| T04-05 | logic+source | cancel/moved-screen final speech callbacks rejected | 통과 |
| T04-06 | logic+source | same observation reply survives child return without auto navigation | 통과 |
| T04-07 | logic | questions never save discoveries | 통과 |
| T04-08 | source | chat exclusive visibility and explicit back/input bindings | 통과 |
| T05-01 | logic | 0/1/4 and sparse slot statistics | 통과 |
| T05-02 | logic+source | filled photo-less record remains a card | 통과 |
| T05-03 | logic+source | legacy fixture migration preserves name/date/photo and current data | 통과 |
| T05-04 | logic+source | shared progress and title boundaries | 통과 |
| T05-05 | source | selected card passes its own record; empty state opens camera | 통과 |
| T05-06 | source | card/photo cleanup ownership on rebuild and decode failure | 통과 |
| T05-07 | source | actual prefab GUID resolves, new cards use scroll not legacy fixtures | 통과 |
| T06-01 | logic | A/B/A field bundle and speech follow final selection | 통과 |
| T06-02 | logic | missing B fields/photo replace A, never stale | 통과 |
| T06-03 | source | all async image boundaries guarded and textures freed | 통과 |
| T06-04 | logic+source | manual speech is current detail, not last chat | 통과 |
| T06-05 | logic | camera and dictionary detail/chat back stack | 통과 |
| T06-06 | logic+source | read/detail/image refresh never writes discovery | 통과 |
| T06-07 | source | single full field view and no old academic-name label | 통과 |
| T07-01 | logic+source | profile count/title/next goal from shared progress | 통과 |
| T07-02 | logic+source | default voice, off persist, reconstructed settings | 통과 |
| T07-03 | logic | automatic off 0, manual 1, automatic on 1 | 통과 |
| T07-04 | logic+source | voice disabled/completed/error releases wait without ending AR | 통과 |
| T07-05 | source | profile has no teacher mic/greeting; general chat remains | 통과 |
| T07-06 | source | profile/nav/bootstrap share singleton screens | 통과 |
| TC-02 | logic | successful observation -> detail -> chat -> camera retains record/role | 통과 |
| TC-03 | logic | not found -> new capture -> success excludes old result | 통과 |
| TC-04 | logic | independent plane/network/gallery/full-record outcomes | 통과 |
| TC-05 | logic | 20 rounds of child navigation and fresh capture ownership | 통과 |
| TC-06 | source | scene input module/button references and non-destructive rebinding | 통과 |

TC-01은 실제 운영 파일의 테스트 링크와 Program → RefactorChecks → PlanChecks 연결로 확인했다.
TC-07은 위 두 조건부 컴파일로 확인했다.
TC-08은 기존 34개 회귀 검사 실행 및 Editor 검증 소스 점검으로 확인했다.
TC-09/TC-10은 이 보고서 및 계획서의 결과/인수인계 갱신으로 완료했다.

## 이번 재개에서 마무리한 사항

- 에디터의 Gemini 요청/가짜 JSON/실패 시험 버튼을 새 관찰 상태에 연결. 가짜 JSON은 DB에 쓰지 않으며 공간 위치를 꾸며내지 않는다. Gemini 요청 버튼은 실제 API를 호출할 수 있는 기존 수동 시험 기능이다.
- Chat의 현재 식물명·선택 사진 표시, 입력 제한, 공통 질문 경로, 명시적 뒤로 가기 연결.
- 짧은 AR 대사와 긴 오류 본문 분리, 최대 2줄·허용 영역 제약, 결과 카드 스크롤 적용.
- 실제 평면/앵커 배치, 제한된 자동 재시도, 사용자 평면 탭, UI 버튼/스크롤 터치 제외. 배경 그림만 있는 터치는 배치를 막지 않게 함.
- 카메라 준비 실패 후 옛 응답/식물 정보 차단, 갤러리에서 카메라 재촬영할 때 사진 출처 전환, 결과 표시 담당 누락 시 무한 분석 상태 방지.
- 저장 실패 시 메모리 슬롯 복구, 4슬롯/칭호 계산 공유, 기존 데이터 변환에서 빈 항목 방어.
- 신뢰도 판정의 Director/관찰/2D 박스 기준 통일. 파서 0.35, 최종 기본 0.4를 유지했으며 맨바닥 오탐률이 개선됐다고 주장하지 않는다.
- 예전 로딩 패널의 재활성화를 차단하여 새로운 화면/버튼 위에 겹치는 경로를 정리.

## 유지한 결정 및 인수인계

- 실제 사용 중이던 카드 프리팹은 Assets/Prefabs/Card_Plant_Item .prefab, GUID 77a4d3ef40e78a049ba127b0c85e2d17이다. Assets/Plant_Slot_Prefab.prefab은 다른 GUID다.
- 기존 씬/프리팹을 재작성하지 않고 NatureScreens가 새 화면을 만든다. 원본의 05.21 및 Tulipa 기본 문구는 비활성 레거시 화면에 보존되며 새 UI는 선택 기록에서 모든 필드를 다시 바인딩한다.
- 원본 씬에 Tulipa 기본 텍스트 두 경로가 있는 것을 확인했다. 사용자 저장 DB의 내용은 열지 않았으므로 특정 캡처 오류의 유일한 원인이라고 단정하지 않는다.
- 공통 글꼴은 Resources의 MaplestoryBoldSDF를 유지했다. Light SDF는 Resources 밖에 있어 별도 로딩/에셋 변경 없이 적용하지 않았다. 크기/간격/스크롤을 정리했으며 실제 가독성은 사용자 확인 대상이다.
- 구 TeacherProfile enum/API는 호환 목적으로 남지만 실제 유저 탭은 나의 탐험가다. 별명 편집/서버 계정은 도입하지 않았다.
- 다음 단계는 사용자의 실기기 확인이다. 특히 버튼 접근성/가로·세로 배치/키보드/AR 평면 추적/마이크·음성/실제 API 및 기기 저장은 아직 확인되지 않았다.
- 기존 사용자 수정은 보존했고 커밋·푸시는 하지 않았다. 2026-10-13 수정 전 백업: C:/Users/admin_25/.codex/tmp/AR_Nature_Guides_UI_AR_20261013_203914

## 2026-10-14 후속 수정 — CanvasRenderer 누락 예외

사용자 실행에서 Btn_자세히 보기/Btn_질문하기의 MissingComponentException이 보고됨. 앞선 112개 코드 검사 통과만으로 런타임 UI 수명주기까지 검증됐던 것은 아님.

- [x] 생성 경로 확인: NatureUiTheme.Button → Panel → NatureRoundedPanel(MaskableGraphic). RectTransform만 먼저 생성했고 CanvasRenderer 의존성을 선언하지 않았다.
- [x] 설치된 UGUI 소스 확인: Graphic/MaskableGraphic에는 CanvasRenderer 필수 선언이 없고, Graphic.canvasRenderer는 참조가 처음 요청될 때 지연 생성한다. Image는 RequireComponent(CanvasRenderer)를 명시한다. RectMask2D 비활성화 중 MaskableGraphic.SetClipRect가 renderer를 사용하는 사용자 스택과 연결된다. 종료 시 세부 파괴 순서는 Unity에서 재현하지 않았으므로 별도 검증 대상이다.
- [x] NatureRoundedPanel 및 같은 누락이 있던 CharacterEffectGraphic에 RequireComponent(typeof(CanvasRenderer)) 추가.
- [x] NatureUiTheme.Panel, CharacterEmotionEffectController.Initialize에서 커스텀 Graphic보다 CanvasRenderer를 먼저 생성하도록 변경.
- [x] UiComponentChecks.cs 추가: 전체 커스텀 Graphic 목록, 두 타입의 필수 선언, 두 생성 경로의 순서 검사. 수정 전 1/5 통과(4개 누락 검출), 수정 후 5/5 통과.
- [x] 기존 112개 + 신규 5개 = 현재 117개 코드 검사 통과. Editor/Android 조건부 컴파일 각각 오류 0, 경고 25. diff --check 통과.

Unity/실기기 재현은 미실행. 이미 만들어진 Play 모드 객체는 자동 복구를 가정하지 않는다. Play를 종료하고 컴파일 완료 후 다시 실행하여 새로 생성된 UI에서 확인해야 한다. 콘솔의 기존 로그와 재실행 후 신규 오류를 구별한다.

## 2026-10-14 후속 수정 — 결과 카드 겹침 및 닫기

### 잔존 테스트 채팅창 숨김 및 갤러리 성공 캐릭터

- [x] SampleScene의 Panel_Character_Chat이 활성 상태이며 Chat_Text에 '복구 후 질문' 테스트 문구가 저장된 것을 확인. 기존 패널을 비활성화했다.
- [x] CharacterChatController에서 기존 동명 패널을 초기 생성/화면 전환 시 숨김. 새 전용 채팅창만 Chat 화면에서 표시하며, 컨트롤러가 직접 생성한 패널은 컨트롤러 종료 시 정리하여 테스트 잔재를 방지한다.
- [x] NatureScreens에 사진 전용 새싹 요정 표시 추가. 갤러리 사진의 인식 후보/성공 상태에서 등장하고 첫 표시 때 축하 모션을 1회 재생한다. 설명 요청 오류로 인식 성공 자체를 지우지 않으며, 미검출/분석 중에는 성공 캐릭터를 표시하지 않는다.
- [x] GalleryManager가 실제 표시 중인 사진 영역을 제공. 캐릭터는 사진과 안전 영역 안에서 결과 카드/접힌 버튼 위쪽에 배치하고 가능한 경우 짧은 대사를 표시한다. 캐릭터 이미지는 터치를 가로채지 않는다.
- [x] 갤러리 캐릭터는 화면 위 2D 표시이며 AR 평면 위치를 만들지 않는다. 카메라의 기존 공간 캐릭터는 그대로 유지하고, 채팅/도감/사진 교체/초기화 시 사진 캐릭터를 숨긴다.
- [x] 기존 포함 총 149개 코드 검사 통과. Editor/Android 조건부 컴파일 각각 오류 0, 경고 27. Unity 실행 및 실기기 시각 검증은 수행하지 않았다.

### 하단 아이콘 간격 후속 보정

- [x] 5개 원본 PNG의 실제 그림 영역을 확인하고 NatureScreens.AlignActionIcon에서 투명 여백을 제외한 표시용 Sprite를 생성. 원본 이미지/임포트 설정은 유지하며 생성 Sprite는 화면 파괴 시 해제한다.
- [x] 그림의 실제 높이를 96 UI 단위로 맞추고 공통 중심에 정렬. 가로 비율과 안티앨리어싱 여백을 유지한다. 기존 136×136 버튼 터치 영역 및 이벤트는 유지한다.
- [x] 하단 글자는 동일한 크기·한 줄·공통 기준선으로 고정. 원본마다 다른 자동 축소로 간격이 달라지는 것을 방지한다.
- [x] 기존 코드 검사 통과, Editor/Android 조건부 컴파일 오류 0. Unity 화면 렌더링은 실행하지 않았다.

- [x] 원인 확인: 기존 버튼은 높이 기준 CanvasScaler/중앙 앵커, 결과 카드는 별도 Expand 캔버스/하단 고정값을 사용했다. 화면 비율이 달라질 때 같은 공간을 차지할 수 있었다.
- [x] NatureScreens.CreateActionDock: 사진 선택·탐험 기록·촬영·질문하기·다시 탐험의 기존 Button 객체를 같은 SafeArea 하단으로 이동하고 이름표를 추가. 기존 버튼 참조와 이벤트 연결을 유지한다. 씬 파일은 이번 수정에서 편집하지 않았다.
- [x] NatureExploreLayout: 버튼 영역 위에 일정 간격을 두고 결과 카드 배치. 화면 폭과 안전 영역을 반영하고 카드 폭/높이를 제한한다. 짧은 초기 안내는 내용에 맞춰 줄인다.
- [x] NatureScreens: 제목·X 닫기·결과 동작 버튼은 고정하고 설명 본문만 스크롤. 정보가 없는 초기 안내에는 비활성 '자세히 보기' 버튼과 빈 상태 줄을 만들지 않는다.
- [x] NatureResultVisibility: X/메인 화면 Escape로 접기, '결과 보기' 또는 '촬영 안내 보기'로 다시 열기. 같은 관찰의 늦은 응답·저장·AR 배치 갱신은 닫힌 카드를 다시 열지 않는다. 새 촬영/사진 선택은 새 결과를 표시한다. 닫기는 관찰 데이터와 AR 배치를 초기화하지 않는다.
- [x] AR 말풍선은 실제 카드 높이 또는 접힌 버튼 위쪽을 표시 가능 영역으로 사용한다.
- [x] QuickPlantAskManager: Start에서 버튼을 찾기 전에 숨김 요청이 도착하면 이후 같은 요청을 무시했던 조기 반환을 제거. MainScreenHudController에서도 레거시 빠른 질문 2개와 이전 갤러리 부모 패널을 숨긴다. 전용 채팅 화면의 질문 제안은 유지한다.
- [x] 기존 117개 + 신규 20개 = 137개 코드 검사 통과. 신규 검사는 해상도별 배치 계산 및 관찰별 닫기 상태를 실행하고, 버튼 초기화/이벤트 보존 경로를 정적으로 확인한다.
- [x] Editor 및 Android 조건부 컴파일 각각 오류 0, 경고 25. git diff --check 통과.

이번 검증도 Unity를 실행하지 않았다. 글꼴의 실제 표시, 이미지 대비 및 터치 반응은 코드 테스트만으로 확인하지 않았으며 Play를 종료하고 컴파일 후 재실행해야 새 UI 생성 경로가 적용된다.

## GitHub 업로드 준비

- [x] GeminiManager의 기본 키와 SampleScene/기존 복구 씬 5개의 직렬화 키 제거. 제외된 로컬 Resources/gemini_config.json의 키를 유지하며, 에디터에서는 GEMINI_API_KEY 환경 변수도 사용할 수 있다.
- [x] 로컬 키 파일과 빌드 캐시를 업로드 대상에서 제외하고 검증 프로젝트의 csproj 및 소스를 포함했다.
- [x] 전체 149개 코드 검사 통과. 이번 처리는 과거 커밋에 저장된 키 이력을 삭제하지 않는다.

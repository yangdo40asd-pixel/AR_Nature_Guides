# Unity 미실행 코드 검사

프로젝트 루트에서 실행:

```powershell
dotnet run --project Tools/CodeOnlyChecks/CodeOnlyChecks.csproj -- .
dotnet build Assembly-CSharp-Editor.csproj --no-restore --verbosity quiet /clp:ErrorsOnly -t:Rebuild
dotnet build Assembly-CSharp.csproj --no-restore --verbosity quiet /clp:ErrorsOnly -t:Rebuild /p:DefineConstants=UNITY_ANDROID
```

- .NET 10 SDK, Unity 6000.4.5f1의 관리 DLL, 기존 생성된 csproj/Library 참조가 필요하다. 다른 설치 위치에서는 `-p:UnityManaged="설치경로/Editor/Data/Managed/UnityEngine"`를 지정한다.
- **14개 정책 테스트**는 실제 소스 PlantCatalog/PlantCharacterResponse의 순수 로직을 연결해서 실행한다. Unity 네이티브 API와 JSON 역직렬화는 실행하지 않는다.
- **20개 정적 연결 검사**는 Roslyn으로 실제 메서드를 읽어 촬영/갤러리 분리, 선택 식물 문맥, 마이크 토글, 지연 콜백 차단, 정리 경로를 확인한다. UI 클릭이나 실행 통합 테스트가 아니다.
- **24개 추가 순수 로직 검사**는 ObservationSession 등의 운영 파일을 링크하며, **54개 계획 ID 검사**는 로직 실행/정적 검사/혼합을 구분한다. 합계 112개(일부 회귀 범위 중복). 상세 범위와 결과는 UI_AR_개편_검증결과.md 참고.
- Unity 프로세스, 카메라, 마이크, Gemini API, 사용자 도감 DB에 접근하지 않는다.
- **UI 의존성 검사 5개**는 UiComponentChecks.cs에서 커스텀 Graphic의 CanvasRenderer 필수 선언·생성 순서를 확인한다. 앞선 112개와 합쳐 현재 117개이며, 실제 Unity 생성/종료 수명주기를 실행하는 검사는 아니다.
- **탐험 화면 회귀 검사 32개**는 ExploreUiChecks.cs에서 7개 화면 크기의 카드/버튼 배치 계산, 긴 본문 높이 제한, AR 말풍선 경계, 닫기/재열기/지연 응답/새 촬영 상태, 사진 인식 성공 캐릭터의 표시 조건을 검사한다. 레거시 채팅창 비활성·수명 관리, 아이콘 복구, 빠른 질문 버튼 초기 숨김 및 기존 버튼 연결 보존은 정적 검사다. 전체 합계는 149개이며 실제 화면 렌더링·터치 검사는 포함하지 않는다.
- **시작 화면 검사 30개**는 TitleScreenChecks.cs에서 실제 TitleScreenPolicy/NatureNavigation을 실행하고 시작·중복·취소·권한 결과·로더 실패·복귀·배치 경계를 검사한다. Android Manifest 수정도 가상 XML에 실제 운영 함수를 적용해 중복 방지와 기존 Activity 보존을 확인한다. UI 연결·콜백 경로·AR 초기 비활성·에셋·글꼴은 소스/파일 검사다. 전체 합계 **179개**이며 `시작화면_구현결과.md`에 검증 범위를 기록한다.
- 컴파일/정적 검사 통과는 APK 빌드, AR 좌표 정합성, 기기 권한 및 음성 동작을 보증하지 않는다. 최종 실기기 확인은 별도로 수행한다.
- 후속 **시작 화면 BGM 검사 3개**(BGM01~03)를 포함한 보강 전 전체 합계는 **182개**다. 타이틀 전용 재생 조건, 전환/비활성화 시 정지, 백그라운드 일시정지 연결, 오디오 파일과 기존 리스너를 정적으로 확인하며 실제 재생·청취 검사는 하지 않는다.

## 2026-10-30 챗봇·목소리·탐험 UI·상황 효과 보강

기존 실행 명령에서 다음 검사를 함께 실행한다. 운영 정책은 `ObservationSession.cs`에서 직접 링크한다.

- `ExploreUiChecks`: 기존 32개에서 55개로 확장. 월드 표시 스케일/예약 영역·카드/도크 역할·버튼 최소 높이와 원본 연결 확인.
- `ChatChecks`: 42개. 진입/관찰 소유·이력 JSON·제어 문자·심화/관찰 질문·후속 추천·배치/스크롤 정책의 실행 또는 정적 연결 확인.
- `VoiceChecks`: 18개. 가상 엔진/목소리 목록과 실제 설정 저장 어댑터를 사용해 값 검증·선택 실패 복구·저장 복원·초기화 범위·미리 듣기 연결 확인.
- `EffectChecks`: 150개. 다수는 5종 효과×여러 시각 영역×고정 시간 입력 조합이다. 프레임 경계·불투명도·도형 수·상태 수명·중복 소유 정책 및 연결 확인.
- `IntegrationChecks`: 9개. 운영 정책을 순서대로 실행하는 관찰/대화/전환 흐름과 실제 호출 연결 확인. 앱을 조작하는 통합 테스트가 아니다.

현재 검사 사례 합계는 **424개**이며 정적 검사·순수 정책·시간/크기 조합 사례를 포함하고 일부 범위가 중복된다. 개수를 실제 UI 통합 테스트 개수로 표현하지 않는다.

Unity 렌더링/클릭, 네이티브 음성 목록·재생, 실제 Gemini API 호출, AR 하드웨어·실기기 성능은 실행하지 않는다. 자세한 변경/재개 기록은 루트의 `챗봇_사용성_보강계획_2026.10.30.md` 9절을 참고한다.

## 2026-11-04 실기기 피드백 후속 수정

기존 명령을 사용하며 아래 검사가 추가·갱신됐다. 위 424개는 10월 30일 당시 기록이다.

- `ChatChecks`: 일반/심화/쉬운 재설명 의도와 짧은 답변 지시, 쉬운 어휘+명시적 심화의 조합. 실제 모델의 답변 길이를 실행해 확인한 검사는 아니다.
- `ExploreUiChecks`: 결과 사진의 고정 폭·유연한 제목, Safe Area 밖 비입력 배경, UGUI 손잡이의 높이 앵커 및 프로필 리소스 소유를 정적으로 확인한다. 실제 레이아웃 렌더링 검사는 아니다.
- `DetectionChecks`: 운영 `NatureDetectionPolicy`를 직접 링크해 클래스별 NMS, 원본 예측/마스크 보존, 결정적 동률, 비정상 입력, 사진 사각형 투영·경계 배지 계산을 실행한다. ONNX 모델 추론·실제 사진 정합성 검사는 아니다.
- `VoiceChecks`: 목록 준비/빈 목록/부분 실패/실패의 운영 정책, 저장 설정 보존, TTS_SERVICE 매니페스트 멱등성을 실행한다. 네이티브 항목 격리·재조회·초기화/종료 콜백 방어·오류 우선 안내는 정적 연결 검사다.
- `EffectChecks`: 가시성별 권한 소비, 시간 경계·복귀·크기·예약 영역을 운영 정책으로 실행한다. AR 최초 레이아웃·역할 완료 기록·캐릭터 모션과 입자 중복 분리·표시 소유자 연결은 정적으로 확인한다.
- `IntegrationChecks`: 대화 흐름과 성공/저장 우선순위의 운영 정책, 저장 효과의 영구 부모·표시 조건 연결을 검사한다. 앱 클릭 통합 검사가 아니다.

실행 시 출력하는 각 묶음의 실제 결과를 기록한다. 일부 효과 검사는 크기·시간 입력 조합이며 테스트 개수를 사용자 경험 검증 개수로 표현하지 않는다. 현재 진행 및 실기기 미검증 사항은 루트 `실기기_피드백_문제정리_수정계획_2026.11.04.md` 8절을 참고한다.


## Gemini TTS 연결 검사 (2026-11-04)

일반 실행에는 GeminiSpeechPolicy/GeminiSpeechProtocol/WavePcmDecoder 운영 소스를 연결한107개 검사가 포함된다. 실제 WAV6종과 요청/응답·오류·연결 계약을 검사하지만 Unity 오디오 재생과 실기기 청취를 대신하지 않는다. 기존 Newtonsoft.Json 관리 DLL 참조를 사용한다.

명시적으로 외부 음성 합성을1회 검증할 때만 아래 명령을 사용한다. 기존 환경 변수 또는 로컬 Resources 설정의 키를 내부에서 읽고, 요청 본문·키·원격 오류 응답을 출력하지 않는다. 일반 코드 검사에서는 실행되지 않는다.

```powershell
dotnet run --project Tools/CodeOnlyChecks/CodeOnlyChecks.csproj -- . --probe-gemini-tts
```

이 선택 검사는 실제 API를 호출한다. 요약 결과는 output/tts/gemini_integration_probe_2026.11.04.json에 저장한다. 휴대폰·Unity 재생 검사는 포함하지 않는다.

# 코드 검사 실행

이 도구는 앱 정책을 직접 실행하고 현재 소스의 연결·취소·자원 소유권 계약을 확인합니다. 실제 Unity 화면·터치·기기 음성·AR 실행을 대신하지 않습니다. 과거 누적 검사 수는 docs/archive/reports에 보관합니다.

## 준비

- .NET SDK 10. 프로젝트는 net10.0이며 이번 환경은 10.0.401입니다.
- ProjectSettings/ProjectVersion.txt와 같은 Unity Editor의 Managed/UnityEngine 라이브러리.
- Unity 패키지 복원 후 Newtonsoft.Json DLL. 특정 PackageCache 해시는 고정하지 않습니다.

저장소 루트에서:

```powershell
dotnet run --project Tools/CodeOnlyChecks/CodeOnlyChecks.csproj -- .
```

기본 Unity Hub 설치 경로와 다르면 `-p:UnityEditorRoot=설치경로` 또는 `-p:UnityManaged=UnityEngine_DLL_폴더`를 지정하세요. 새 복제 후 Library가 없으면 Unity에서 패키지를 복원하거나, 이미 복원한 Newtonsoft.Json DLL을 `-p:NewtonsoftJsonDll=DLL_전체경로`로 지정할 수 있습니다. 환경에 없는 DLL을 저장소에 복사하지 않습니다.

## 검사 범위

- 식물 라벨·관찰 상태·저장 정책·화면 복귀·중복 질문 차단.
- 시작 화면·탐험 UI·채팅·글자·음성 설정·캐릭터 모션/효과 정책.
- YOLO 좌표·임계값·Gemini 음성 카탈로그/프로토콜·오디오 형식.
- 식물 상세 사진 선택·캐시·헤더·관찰 문구 및 일시정지/복귀 흐름.
- GeminiPromptBuilder의 발견 이력·후속 질문·사진 없는 답변·JSON 경계 계약7개.
- 정적 연결 검사는 Roslyn으로 현재 메서드를 읽습니다. SourceFiles가 실제 파일 위치를 찾고, 분리된 책임 묶음은 docs/refactoring/source-groups.json을 사용합니다. 정적 검사를 런타임 통합 테스트라고 표현하지 않습니다.

## 검증 구분

Unity가 생성한 Assembly-CSharp*.csproj의 컴파일은 로컬 보조 검사입니다. 새 clone 직후 그 파일이 있다고 가정하지 않습니다. Editor/Android 조건 컴파일은 공유 출력 충돌을 피하도록 순서대로 실행합니다.

전체 결과와 실기기 확인은 [검증 안내](../../docs/testing/README.md), 파일 이동/GUID 보존은 [저장소 검사](../RepositoryChecks/README.md)를 참고하세요. 외부 Gemini TTS probe는 명시적 옵션에서만 실행되며 일반 검사 명령은 API를 호출하지 않습니다.

검사 일부는 설치된 UGUI/TMP 소스의 한글 줄바꿈 처리도 확인합니다. 별도 검증 작업 위치에서는 복원한 캐시를 `-p:UnityPackageCache=캐시경로`로 DLL 탐색에 지정하고, 실행 프로세스의 `NATURE_UNITY_PACKAGE_CACHE`도 같은 경로로 지정합니다. 이는 개발 환경 의존성이며 검사 대상 앱 코드를 외부 작업 폴더에서 읽는 방식이 아닙니다.

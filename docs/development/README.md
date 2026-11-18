# 개발 환경과 실행

- Unity 6000.4.5f1 및 Android 지원 모듈. 패키지 버전은 Packages/manifest.json과 packages-lock.json을 기준으로 합니다.
- Git LFS: 복제 후 `git lfs install`, `git lfs pull`로 이미지·음성·Unity 자산의 실파일을 받습니다.
- 코드 검사는 .NET SDK 10을 사용합니다. Unity 라이브러리 참조가 준비되어야 하며 Tools/CodeOnlyChecks의 안내를 따릅니다.
- 앱을 열 때 Unity Hub에서 저장소 루트를 프로젝트로 선택하고 Assets/Scenes/SampleScene.unity를 사용합니다.

## API 설정

실제 키를 커밋하지 않습니다. Editor는 GEMINI_API_KEY를 우선 확인하며 로컬 Assets/Resources/gemini_config.json의 apiKey도 읽습니다. 예시 형식은 `{ "apiKey": "YOUR_LOCAL_KEY" }`입니다. 기기에서 환경변수가 그대로 제공된다고 가정하지 마세요. 이 로컬 파일과 메타는 Git 제외 대상입니다.

키가 없으면 외부 AI 기능을 정상 호출할 수 없습니다. 저장소에서 키를 제외하는 것은 배포 앱에 포함된 키를 보호하는 방식과 다르며, 공개 서비스 배포 시 인증·중계 구조를 별도로 설계해야 합니다.

```powershell
dotnet run --project Tools/CodeOnlyChecks/CodeOnlyChecks.csproj -- .
```

발표 도구의 Node/Python 환경은 앱 실행에 필요하지 않습니다. 해당 Tools 폴더에서 별도로 준비합니다. Unity·APK·실기기 확인은 코드 검사와 구별합니다.

[문서 목차](../README.md)

[코드·문서 변경 규칙](coding-guidelines.md) · [키 없는 설정 예시](gemini_config.example.json)

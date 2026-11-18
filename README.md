# AR Nature Guides · AR 자연도감

**주변의 꽃을 발견하고, 캐릭터와 관찰한 내용을 이야기하며, 나만의 도감에 기록하는 초등학생용 Android 앱입니다.**

[상세 포트폴리오](https://app.notion.com/p/40d045186b3b8158a2c7e972cbb77f83) · [식물 인식 시연](https://docs.google.com/videos/d/1Z8WGKUhELGJFhjbWfYnoSMtNTRjTFgtEexzJ7qFqM_s/play) · [AI 채팅 시연](https://docs.google.com/videos/d/1zpi5EZIJZqR4OKa_9iy8ndW63w3QHgAHONk75Ug7WmU/play)

## 앱 화면과 사용 흐름

<img src="docs/assets/screenshots/plant-detail-before-refactor.png" alt="민들레의 직접 촬영 사진, 참고 사진, 관찰 포인트가 있는 식물 이야기 화면" width="260">

*이전 빌드에서 촬영한 식물 이야기 화면입니다. [시연 순서와 화면 자료](docs/portfolio/demo.md)*

**촬영·앨범 선택 → 식물 인식 → 캐릭터 안내 → 사진 비교·질문 → 탐험 기록**

- **식물 인식과 AR** — 기기에서 YOLO로 데이지·민들레·장미·해바라기·튤립의 후보를 검출합니다. 촬영 모드에서는 실제 평면에 캐릭터를 배치하고, 앨범에서는 사진 위에서 안내합니다.
- **식물 이야기** — 직접 찍은 사진과 꽃·잎·전체 모습의 참고 사진을 비교하고, 식물마다 다른 관찰 포인트와 사진 출처를 확인합니다.
- **대화형 탐구** — 짧은 설명에서 시작해 추천 질문으로 더 깊게 탐구합니다. 음성으로 질문하고 원하는 목소리, 높낮이, 속도로 설명을 들을 수 있습니다.
- **탐험 기록** — 사진과 설명을 휴대폰의 도감 4칸에 저장하고 다시 열어 봅니다.

## 프로젝트 구성

2026년 6월부터 10월까지 기획, Unity 앱 설계, AR·AI 연동, UI와 검증을 진행한 1인 프로젝트입니다. 이후 식물 이야기 화면을 보강하고 포트폴리오 검토를 위해 코드와 문서를 정리했습니다.

| 구성 | 역할 |
| --- | --- |
| Unity 6000.4.5f1 · C# | Android 앱, 화면 전환, 관찰 상태 |
| AR Foundation · ARCore 6.4.3 | 평면 추적과 캐릭터 배치 |
| YOLOv8 ONNX · Unity Inference Engine 2.6.1 | 기기 내 식물 후보 검출 |
| Gemini · Android 음성 기능 | 이미지 설명, 대화, 음성 생성과 입력 |
| PlayerPrefs · JSON | 기기에 도감 기록과 설정 저장 |

새 촬영이나 화면 이동 뒤에 이전 답변이 보이는 문제를 막기 위해 관찰 ID와 요청 상태를 확인한 뒤 결과를 반영합니다. 앨범의 탐지 박스는 화면에 표시된 사진 영역을 기준으로 좌표를 변환합니다. [아키텍처](docs/architecture/README.md) · [구현 사례](docs/portfolio/case-studies.md)

## 실행 방법

1. 저장소를 복제한 뒤 루트에서 `git lfs install`과 `git lfs pull`을 실행해 모델과 에셋을 받습니다.
2. Unity Hub에서 **Unity 6000.4.5f1** 및 **Android Build Support**를 설치하고 저장소 루트를 엽니다.
3. `Assets/Scenes/SampleScene.unity`를 엽니다. 카메라 AR은 ARCore 지원 Android 기기에서 확인합니다.
4. 대화와 생성 음성에는 인터넷 연결과 로컬 Gemini 키 설정이 필요합니다. [개발 환경·키 설정](docs/development/README.md)

## 검증과 문서

정리 후 정책·소스 검사와 Editor·Android 조건의 C# 컴파일을 통과했습니다. 최신 빌드의 Android 실기기 회귀 검증은 대기 중입니다. [검증 결과](docs/testing/reports/portfolio-refactor-2026-11-18.md) · [실기기 확인표](docs/testing/device-checklist.md)

실행 모델의 입력·출력과 사진 4장의 예시 검출 결과는 모델 카드에 있습니다. 학습 데이터와 원시 평가 결과는 확보되지 않았습니다. [모델 카드](docs/ml/README.md)

| 위치 | 내용 |
| --- | --- |
| [Assets/Scripts](Assets/Scripts) | 탐험·인식·AR·도감·상세·대화·음성 코드 |
| [Tools](Tools) | 코드·저장소 검사와 모델 평가 도구 |
| [docs](docs/README.md) | 실행, 설계, 검증, 포트폴리오 문서 |
| [출처](docs/references/README.md) | 사진·폰트·음성·기타 에셋의 출처 기록 |

# AR Nature Guides — AR 자연도감

**Unity 기반 온디바이스 꽃 탐지, Gemini 이미지 설명, AR 캐릭터와 음성 대화를 연결한 Android 자연 탐구 교육 애플리케이션입니다.**

[📖 상세 포트폴리오 (Notion)](https://app.notion.com/p/40d045186b3b8158a2c7e972cbb77f83) · [🎬 식물 인식 시연](https://docs.google.com/videos/d/1Z8WGKUhELGJFhjbWfYnoSMtNTRjTFgtEexzJ7qFqM_s/play) · [🎬 AI 채팅 시연](https://docs.google.com/videos/d/1zpi5EZIJZqR4OKa_9iy8ndW63w3QHgAHONk75Ug7WmU/play)

## 📸 Preview

실제 AR 탐험 화면, 꽃 인식 전후, 캐릭터 반응, 도감 및 채팅 UI는 [Notion 포트폴리오](https://app.notion.com/p/40d045186b3b8158a2c7e972cbb77f83)에 정리되어 있습니다.

- [식물 인식 시연 영상](https://docs.google.com/videos/d/1Z8WGKUhELGJFhjbWfYnoSMtNTRjTFgtEexzJ7qFqM_s/play)
- [AI 채팅 시연 영상](https://docs.google.com/videos/d/1zpi5EZIJZqR4OKa_9iy8ndW63w3QHgAHONk75Ug7WmU/play)

## 📌 Project Overview

| 항목 | 내용 |
| --- | --- |
| 개발 기간 | 2026.06 ~ 2026.10 (Notion 기록 기준) |
| 개발 인원 | 1인 개발 |
| 담당 역할 | 기획, Unity 앱 설계, AR·AI 연동, UI/UX, 기능 통합 및 테스트 |
| 플랫폼 | Android (ARCore 지원 기기) |
| 개발 환경 | Unity 6, C# |

주변의 꽃을 발견한 아이가 별도 검색 없이 **꽃을 인식하고, 캐릭터·음성으로 설명을 듣고, 관찰한 내용을 도감에 모으는 과정**을 하나의 앱으로 구현했습니다.

## ✨ Key Features

1. **꽃 탐지 및 이미지 분석** — AR 카메라 촬영 또는 갤러리 사진에서 YOLOv8 ONNX 모델로 데이지·민들레·장미·해바라기·튤립 5종의 후보를 찾습니다. Gemini에 이미지와 YOLO 후보 정보를 보내 설명을 생성합니다.
2. **AR 캐릭터 상호작용** — AR Foundation/ARCore의 평면 인식·레이캐스트로 캐릭터를 배치하고 인식 성공·실패·질문 상태에 따라 역할, 대사와 동작을 변경합니다.
3. **AI 채팅·음성 대화** — 현재 식물과 최근 대화 맥락을 Gemini에 전달하며 Android STT/TTS로 질문과 음성 답변을 제공합니다.
4. **식물 도감·관찰 기록** — 발견한 식물 사진과 설명을 PlayerPrefs·JSON으로 저장하고 상세 정보와 계절별 특징을 확인합니다. 도감 카드 4칸과 중복 저장 방지 기능을 제공합니다.
5. **화면·관찰 상태 관리** — 탐험·도감·선생님·채팅·상세 등 화면 전환과 촬영 단위의 관찰 상태를 분리하여 처리합니다.

## 🛠 Tech Stack

| 분류 | 기술 | 역할 |
| --- | --- | --- |
| Engine / Language | Unity 6, C# | Android 앱 및 화면·상태 관리 |
| AR | AR Foundation, ARCore | 평면 인식, 캐릭터 공간 배치 |
| Vision | YOLOv8 (ONNX), Unity Inference Engine | 꽃 5종 온디바이스 탐지 |
| Generative AI | Gemini REST API | 이미지 확인·설명 및 대화 |
| Voice | Android SpeechRecognizer, TextToSpeech | 한국어 음성 질문·응답 |
| Storage | PlayerPrefs, JSON | 식물 도감·관찰 기록 |

## 🏗 System Architecture

```text
[AR 카메라 또는 갤러리 사진]
             │
 [Unity Inference Engine / YOLO ONNX]
             │ 꽃 후보·위치
 [Gemini REST API] ── 이미지 확인·설명 생성
             │
    [ObservationSession]
      ├─ AR 캐릭터 역할·상태·동작
      ├─ UI 및 AI 채팅 / Android STT·TTS
      └─ 도감 기록 (PlayerPrefs / JSON)
```

- **On-device vision:** YOLO 추론은 Unity 앱 내에서 실행합니다. 모바일에서는 CPU 백엔드를 사용하는 구성입니다.
- **요청 목적 분리:** 첫 인식, 추가 질문, 식물 상세 정보, 선생님 대화에 따라 Gemini 요청을 구분합니다.
- **상태 관리:** `AppScreenFlow`는 화면 전환, `ObservationSession`은 촬영 1회의 분석·저장 상태를 관리합니다.

## 🔧 Challenges & Solutions

### 1. 탐지 좌표와 실제 표시 위치 불일치

- **문제:** 갤러리 사진의 꽃 탐지 박스가 화면에 표시된 사진 위치와 맞지 않았습니다.
- **원인:** YOLO의 640×640 입력 좌표와 실제 이미지·UI 표시 영역의 크기 및 비율이 달랐습니다.
- **해결:** 좌표 정규화와 이미지 표시 영역의 비율 변환을 적용하고, 분석 화면과 긴 대화 화면을 분리했습니다.
- **결과:** 사진 표시 영역을 기준으로 탐지 박스를 배치하고 카메라 UI의 겹침을 줄였습니다.

### 2. Gemini 후속 질문에서 설명 반복

- **문제:** 이미 꽃을 인식한 후 질문해도 첫 인사나 기본 설명이 반복되었습니다.
- **원인:** 최초 인식과 후속 질문의 목적 및 대화 맥락이 충분히 구분되지 않았습니다.
- **해결:** 현재 식물 정보와 최근 대화 8개를 전달하고, 요청 종류와 질문 의도별 응답 지침을 분리했습니다.
- **결과:** 후속 질문에서 이전 설명 반복을 줄이고 질문 내용에 먼저 답하도록 요청 구조를 개선했습니다.

## 📊 Results

- 꽃 5종 대상 YOLO 온디바이스 탐지와 Gemini 설명 흐름 구현.
- AR 캐릭터 공간 배치 및 인식 상태별 반응, Android 음성 입출력 연동.
- 탐험 화면, AI 채팅, 식물 도감과 로컬 저장 기능을 하나의 Android 앱으로 구성.

> 탐지 정확도나 기기별 성능을 나타내는 수치는 별도의 검증 근거 없이 기재하지 않았습니다.

## 🚀 Getting Started

### Requirements

- Unity 6 및 Android Build Support
- ARCore 지원 Android 기기 및 관련 권한
- 프로젝트에서 사용하는 AR Foundation, Unity Inference Engine 패키지와 YOLO ONNX 모델
- Gemini API 사용 설정 및 인터넷 연결(생성형 AI 기능)

### Project Setup

1. 이 저장소를 로컬로 복제합니다.
2. Unity Hub에서 저장소의 Unity 프로젝트 폴더를 엽니다.
3. 패키지 임포트와 Android/ARCore 프로젝트 설정을 확인합니다.
4. YOLO ONNX 모델과 Gemini API 설정 등 환경별 필수 리소스를 준비합니다.
5. Unity에서 실제 시작 씬과 Android 빌드 설정을 확인한 후 ARCore 지원 기기에서 실행합니다.

기기 권한, 실제 모델·API 키 설정 위치 및 빌드 세부 절차는 사용 중인 프로젝트 설정에 따라 확인해야 합니다. **실제 키·비밀번호를 저장소에 커밋하지 마세요.**

## 🔗 Links

- [상세 포트폴리오 — 실제 화면·아키텍처·문제 해결](https://app.notion.com/p/40d045186b3b8158a2c7e972cbb77f83)
- [식물 인식 시연](https://docs.google.com/videos/d/1Z8WGKUhELGJFhjbWfYnoSMtNTRjTFgtEexzJ7qFqM_s/play)
- [AI 채팅 시연](https://docs.google.com/videos/d/1zpi5EZIJZqR4OKa_9iy8ndW63w3QHgAHONk75Ug7WmU/play)

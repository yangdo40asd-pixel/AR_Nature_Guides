> 이력 문서: 작성 당시의 계획·검증 기록입니다. 옛 경로와 미완료 항목을 현재 동작이나 작업 지시로 간주하지 않습니다. 최신 상태는 [문서 목차](../../README.md)를 확인하세요.

# AR_Nature_Guides — PPT 제작 준비 문서
> 컴퓨터공학과 프로젝트 종결 발표용 | 총 16슬라이드 권장 | 예상 발표 시간 10~15분

---

## 디자인 가이드 (pptx 제작 시 적용)

| 항목 | 권장값 |
|------|--------|
| **컬러 팔레트** | Forest & Moss — Primary `#2C5F2D`, Secondary `#97BC62`, Accent `#F5F5F5` |
| **제목/결론 슬라이드** | 다크 그린 배경 + 흰색 텍스트 |
| **본문 슬라이드** | 크림(`#F5F5F5`) 배경 + 다크 그린 텍스트 |
| **헤더 폰트** | Georgia 또는 Cambria |
| **본문 폰트** | Calibri / 맑은 고딕 |
| **시각 모티프** | 둥근 이미지 프레임 + 잎사귀 아이콘 원형 배지 |
| **삽입 이미지** | `Assets/Figma/` UI 시안, `season_*_placeholder` 계절 이미지, 앱 스크린샷(직접 캡처) |

---

## 슬라이드별 상세 내용

---

### Slide 01 — 표지

**제목**
```
AR Nature Guides
AR 기반 식물 인식 교육 애플리케이션
```

**부제**
```
온디바이스 YOLO + 생성형 AI(Gemini)를 활용한
초등학생 대상 자연 탐구 학습 시스템
```

**하단 정보**
```
컴퓨터공학과 | [학번] [이름]
지도교수: [교수명] | 2026.06
```

**비주얼**: AR 카메라 + 꽃 오버레이 목업 이미지 (Figma UI 또는 실기기 스크린샷)

**발표자 노트**
> "안녕하세요. 오늘 발표할 프로젝트는 AR Nature Guides입니다. 스마트폰 카메라로 꽃을 비추면 AI가 식물을 인식하고, 생성형 AI가 아이들 눈높이에 맞는 설명을 제공하는 교육용 AR 앱입니다."

---

### Slide 02 — 목차

```
1. 프로젝트 개요
2. 개발 배경 및 문제 정의
3. 기술 스택
4. 시스템 구성 요소
5. 데이터 플로우
6. 시스템 설계도
7. 핵심 기능
8. 구현 하이라이트
9. 한계 및 향후 과제
10. 프로젝트 의의
```

**비주얼**: 좌측 번호 리스트 + 우측 잎사귀 일러스트

---

### Slide 03 — 프로젝트 개요

**한 줄 요약**
> 초등학생(3~6학년)이 실시간 AR 카메라 또는 갤러리 사진으로 식물을 인식하고, AI가 생성한 자연어 설명을 음성·텍스트로 학습하는 모바일 교육 앱

| 항목 | 내용 |
|------|------|
| 프로젝트명 | AR_Nature_Guides |
| 개발 환경 | Unity 6 (6000.4.5f1) / Android (ARCore) |
| 대상 사용자 | 초등학생 3~6학년 |
| 인식 대상 | 데이지, 민들레, 장미, 해바라기, 튤립 (5종) |
| 핵심 가치 | 현장 탐구 + AI 설명 + 도감 수집의 게이미피케이션 |

**비주얼**: 2×2 그리드 아이콘 카드 (카메라 / AI / 음성 / 도감)

**발표자 노트**
> "단순 식별 앱이 아니라, 인식-설명-기록-질문의 학습 루프를 하나의 앱 안에 통합한 것이 핵심입니다."

---

### Slide 04 — 개발 배경

**배경 (Why)**
- 초등 자연 탐구 교육에서 **현장 식물 식별의 어려움** (전문 지식 부족, 교재와 실물 간 괴리)
- 기존 식물 앱은 **성인 대상 정보 나열** 위주 → 아동 학습에 부적합
- AR·온디바이스 AI·LLM 기술 성숙으로 **실시간 현장 학습** 구현 가능

**문제 정의 (Problem)**
```
P1. 비전문가(아동)가 현장에서 식물을 즉시 식별하기 어렵다
P2. 식별 후 학습 정보가 어렵거나 단편적이다
P3. 탐구 경험이 기록·누적되지 않아 학습 동기가 떨어진다
```

**해결 방향 (Solution)**
```
S1. YOLO 온디바이스 추론 → 실시간/오프라인 1차 식별
S2. Gemini API → 아동 친화적 구조화 설명 생성
S3. STT/TTS + 도감 → 음성 질의응답 및 발견 기록 수집
```

**비주얼**: Before(교과서만) → After(AR+AI 탐구) 2컬럼 비교

---

### Slide 05 — 기술 스택

**4계층 기술 스택 표**

| 계층 | 기술 | 역할 |
|------|------|------|
| **플랫폼** | Unity 6, Android ARCore | AR 세션, 카메라, 평면 인식 |
| **비전 AI** | Unity Sentis 2.6.1, YOLOv8 (`best.onnx`) | 온디바이스 객체 검출 |
| **생성 AI** | Google Gemini 2.5 Flash API | 멀티모달 식별·설명 생성 |
| **음성** | Android STT/TTS (JNI Bridge) | 음성 질문·TTS 낭독 |
| **UI** | UGUI + TextMeshPro | Screen/World Space 혼합 UI |
| **저장** | PlayerPrefs + JsonUtility | 로컬 도감 영구 저장 |
| **외부 연동** | Native Gallery, SpeechToText 플러그인 | 갤러리·음성 네이티브 API |

**비주얼**: 계층형 스택 다이어그램 (Platform → Vision → AI → UI)

**발표자 노트**
> "Edge AI(YOLO)와 Cloud AI(Gemini)를 하이브리드로 설계했습니다. YOLO 신뢰도 70% 이상이면 Gemini는 설명만 생성하고, 미만이면 이미지를 직접 분석합니다."

---

### Slide 06 — 시스템 구성 요소 (4-Layer Architecture)

```
┌─────────────────────────────────────────────────────────┐
│  C. UI & Visualization Layer                            │
│  UIManager · YOLOVisualizer · PlantDictionaryUI         │
├─────────────────────────────────────────────────────────┤
│  B. AI & Logic Layer                                    │
│  GeminiManager · STTManager · TTSManager · PlantContext │
├─────────────────────────────────────────────────────────┤
│  A. Vision Layer                                        │
│  ARFrameProvider · GalleryManager · SimpleYOLLOInference│
│  YOLOOutputParser · YOLODataTypes                       │
├─────────────────────────────────────────────────────────┤
│  D. Data Layer                                          │
│  LocalDBManager · PlantData · FlutterBridge              │
└─────────────────────────────────────────────────────────┘
```

**모듈별 역할 (16개 C# 스크립트)**

| 모듈 | 파일 | 책임 |
|------|------|------|
| 프레임 공급 | `ARFrameProvider.cs` | AR 카메라 → Texture2D |
| 갤러리 입력 | `GalleryManager.cs` | 네이티브 갤러리 → 정적 이미지 추론 |
| 추론 엔진 | `SimpleYOLLOInference.cs` | Sentis Worker, GPU 추론 |
| 결과 파싱 | `YOLOOutputParser.cs` | 텐서 → BoundingBox 리스트 |
| AR 시각화 | `YOLOVisualizer.cs` | ARRaycast → World Space UI |
| LLM 연동 | `GeminiManager.cs` | REST API, JSON 파싱, UI 바인딩 |
| 음성 입력 | `STTManager.cs` | Android SpeechRecognizer |
| 음성 출력 | `TTSManager.cs` | Android TextToSpeech |
| 상태 관리 | `PlantContext.cs` | 현재 식물·신뢰도·캡처 이미지 |
| UI 제어 | `UIManager.cs` | Idle/Listening/Processing 상태 |
| 도감 UI | `PlantDictionaryUI.cs`, `PlantSlotUI.cs` | 발견 기록 표시 |
| 데이터 | `PlantData.cs`, `LocalDBManager.cs` | JSON 직렬화 저장 |

**비주얼**: 4계층 블록 다이어그램 (위 표를 그래픽화)

---

### Slide 07 — 데이터 플로우 (플로우차트)

**메인 파이프라인**

```mermaid
flowchart TD
    subgraph Input["입력"]
        A1[AR 카메라 실시간]
        A2[갤러리 사진]
        A3[음성 질문]
    end

    subgraph Vision["비전 처리"]
        B1[ARFrameProvider]
        B2[GalleryManager]
        B3[SimpleYOLLOInference]
        B4[YOLOOutputParser]
    end

    subgraph Logic["AI 로직"]
        C1{YOLO 신뢰도 ≥ 70%?}
        C2[Gemini: 설명 생성]
        C3[Gemini: 이미지 직접 식별]
        C4[PlantContext 상태 갱신]
    end

    subgraph Output["출력"]
        D1[YOLOVisualizer AR 오버레이]
        D2[정보 카드 UI]
        D3[TTS 음성 출력]
        D4[LocalDBManager 도감 저장]
    end

    A1 --> B1 --> B3
    A2 --> B2 --> B3
    B3 --> B4 --> C4
    B4 --> D1
    C4 --> C1
    C1 -->|Yes| C2
    C1 -->|No| C3
    A3 --> C2
    A3 --> C3
    C2 --> D2
    C3 --> D2
    C2 --> D3
    C2 --> D4
```

**STT → Gemini → TTS 서브 플로우**

```mermaid
sequenceDiagram
    participant User as 사용자
    participant STT as STTManager
    participant Ctx as PlantContext
    participant Gem as GeminiManager
    participant TTS as TTSManager
    participant UI as UIManager

    User->>STT: 음성 버튼 클릭
    STT->>UI: Listening 상태
    STT->>Ctx: 현재 식물명 조회
    User->>STT: "이 꽃은 언제 피어?"
    STT->>Gem: plantName + userQuestion
    Gem->>Gem: REST API 호출
    Gem->>UI: 정보 카드 갱신
    Gem->>TTS: 질문 유형별 텍스트 선택
    TTS->>User: 음성 낭독
```

**비주얼**: 위 mermaid를 이미지로 export하여 슬라이드에 삽입

---

### Slide 08 — 시스템 설계도 (아키텍처)

**컴포넌트 다이어그램**

```mermaid
graph LR
    subgraph Client["Unity Android Client"]
        AR[AR Foundation<br/>ARCore]
        Sentis[Unity Sentis<br/>GPU Inference]
        UI[UGUI Canvas<br/>Screen + World]
        Native[Android JNI<br/>STT / TTS / Gallery]
    end

    subgraph Cloud["Cloud Service"]
        Gemini[Google Gemini 2.5 Flash<br/>generateContent API]
    end

    subgraph Storage["Local Storage"]
        Prefs[PlayerPrefs<br/>PlantDatabase JSON]
    end

    AR -->|Camera Frame| Sentis
    Native -->|Gallery Image| Sentis
    Sentis -->|BoundingBox| UI
    Sentis -->|Class Label| Gemini
    Native -->|Voice Text| Gemini
    Gemini -->|Structured JSON| UI
    Gemini -->|Description| Native
    UI --> Prefs
```

**설계 원칙**
1. **Singleton 패턴** — `GeminiManager`, `UIManager`, `STTManager`, `TTSManager`, `LocalDBManager`, `GalleryManager`
2. **전역 상태 홀더** — `PlantContext` (static)로 YOLO↔STT↔Gemini 연결
3. **관심사 분리** — Vision / AI / UI / Data 4계층
4. **하이브리드 AI** — Edge(YOLO) + Cloud(Gemini) 신뢰도 기반 분기
5. **Canvas 이중화** — Screen Space(메인 UI) + World Space(AR 오버레이)

**비주얼**: 클라이언트-클라우드-로컬 3영역 블록 다이어그램

---

### Slide 09 — 핵심 기능 ① 실시간 식물 인식

**기능 설명**
- AR Foundation 카메라 프레임을 실시간 캡처
- Unity Sentis + 커스텀 YOLOv8 모델(`best.onnx`, ~12MB)로 GPU 추론
- 출력 텐서 `[1, 116, 8400]` 파싱 → 바운딩박스 + 클래스 + 신뢰도
- ARRaycastManager로 2D 검출 좌표 → 3D 월드 좌표 변환
- World Space에 검출 박스·말풍선 프리팹 배치

**기술 포인트 (CS 관점)**
- 온디바이스 추론으로 **네트워크 없이 1차 식별** 가능
- YOLOv8-seg 마스크 계수 32차원 지원 (`BoundingBoxPrediction`)
- 신뢰도 임계값: Parser 0.5 / Gemini 분기 0.7

**비주얼**: YOLO 검출 박스 스크린샷 + 좌표 변환 다이어그램

---

### Slide 10 — 핵심 기능 ② AI 설명 & 음성 상호작용

**Gemini 연동**
- 모델: `gemini-2.5-flash`
- 출력 필드: 학명, 개화시기, 특징, 생태정보, 계절별(봄/여름/가을/겨울) 정보
- YOLO 신뢰도 ≥ 70%: 라벨 기반 설명 생성 / < 70%: 이미지 멀티모달 식별
- JSON 응답 파싱 → TextMeshPro UI 실시간 바인딩

**STT/TTS**
- Android `SpeechRecognizer` → 음성 텍스트 → Gemini에 `userQuestion` 전달
- 질문 유형별 TTS 선택 (예: "언제 피어?" → `bloomSeason` 우선 낭독)
- `PlantContext.LastCapturedJpgBytes`로 멀티모달 이미지 동반 전송

**비주얼**: 정보 카드 UI (Figma 시안) + 음성 플로우 아이콘

---

### Slide 11 — 핵심 기능 ③ 도감 & 갤러리

**식물 도감 (Encyclopedia)**
- `PlantSaveEntry` 구조체: 이름, 학명, 개화시기, 특징, 생태정보, 발견일, 발견 횟수, 계절 정보
- `LocalDBManager`: PlayerPrefs + JsonUtility 영구 저장
- `PlantDictionaryUI`: 발견 n종 / 완료율 / 남은 목표량 표시
- 중복 발견 시 `discoveryCount` 자동 증가

**갤러리 모드**
- `GalleryManager` + Native Gallery 플러그인
- 야외 촬영 사진을 앱 내에서 선택 → YOLO 추론 파이프라인 동일 적용
- AR 없이도 학습 가능 (실내·사후 학습)

**비주얼**: 도감 패널 프리팹 스크린샷 + 카드 UI

---

### Slide 12 — 구현 하이라이트

**주요 구현 성과**

| # | 구현 항목 | 기술적 의미 |
|---|----------|------------|
| 1 | YOLO → ARRaycast → World Space | 2D 검출을 3D 공간 좌표로 변환하는 AR 파이프라인 |
| 2 | PlantContext 전역 상태 | 멀티 모듈 간 식물 정보 일관성 보장 |
| 3 | Edge+Cloud AI 하이브리드 | 신뢰도 기반 추론 경로 분기 (비용·정확도 최적화) |
| 4 | 멀티모달 Gemini 연동 | 텍스트+이미지+질문 컨텍스트 통합 프롬프트 |
| 5 | 4계층 모듈 분리 | 16개 스크립트, 단일 책임 원칙 적용 |
| 6 | Android APK 빌드 완료 | `ar.apk` (~75MB) 실기기 배포 |

**프로젝트 규모**
- C# 스크립트: 16개 (핵심 로직 ~3,500줄+)
- Unity 패키지: 12개 핵심 의존성
- ONNX 모델: 1개 (커스텀 학습)
- UI 프리팹: 6개 + Figma 에셋 30+

**비주얼**: 체크리스트 + 코드 스니펫 캡처 (PlantContext, Gemini 분기 로직)

---

### Slide 13 — 한계 및 향후 과제

**현재 한계 (솔직하게, 종결 발표용)**

| 한계 | 원인 | 향후 과제 |
|------|------|----------|
| Canvas Render Mode 혼선 | Screen/World Space UI 미분리 | UI Canvas 2개로 완전 분리 |
| ARRaycast 불안정 | 평면 인식 전 raycast 실패 | ARPlaneManager 튜닝, Fallback 좌표 |
| 인식 종 5개 한정 | 커스텀 YOLO 학습 데이터 규모 | 데이터셋 확장·모델 재학습 |
| 오프라인 Gemini 불가 | Cloud API 의존 | 온디바이스 소형 LLM 검토 |
| Flutter 연동 미완 | `FlutterBridge.cs` placeholder | 크로스플랫폼 셸 통합 |

**발표자 노트**
> "프로젝트 종결 시점에서 핵심 파이프라인은 구현 완료했으나, UI 안정화와 AR 평면 인식 개선은 향후 과제로 남깁니다. 이는 프로토타입 단계의 자연스러운 한계입니다."

---

### Slide 14 — 프로젝트 의의

**학술·기술적 의의**
1. **Edge-Cloud AI 융합 사례** — 온디바이스 YOLO와 클라우드 LLM의 역할 분담 설계
2. **AR 교육 앱 아키텍처** — 4계층 분리로 확장·유지보수 용이
3. **멀티모달 UX** — Vision + Language + Speech 통합 상호작용
4. **실증적 프로토타입** — Unity 6 + Sentis + AR Foundation 최신 스택 검증

**교육적 의의**
- 현장 탐구 → AI 설명 → 도감 수집의 **학습 루프** 설계
- 초등학생 눈높이 자연어 생성 (Gemini 프롬프트 엔지니어링)
- 게이미피케이션(발견 횟수, 완료율)으로 자기주도 학습 유도

**비주얼**: 3개 핵심 키워드 대형 콜아웃 — `Edge AI` / `AR Education` / `Multimodal LLM`

---

### Slide 15 — 데모 시연 (선택)

**시연 시나리오 (2~3분)**
```
1. 앱 실행 → AR 카메라 활성화
2. 꽃 비추기 → YOLO 검출 박스 표시
3. 촬영 버튼 → Gemini 정보 카드 생성
4. 음성 버튼 → "이 꽃은 언제 피어?" → TTS 응답
5. 도감 메뉴 → 발견 기록 확인
```

**대안**: 시연 실패 대비 → `test0619/` 테스트 이미지 + 에디터 시뮬레이션 영상

---

### Slide 16 — Q&A / 감사

```
감사합니다

Q & A

프로젝트: AR_Nature_Guides
GitHub: [저장소 URL]
기술 문의: [이메일]
```

**비주얼**: 다크 그린 배경 (표지와 동일 톤)

---

## 부록: 예상 질문 & 답변 준비

| 예상 질문 | 답변 포인트 |
|----------|------------|
| 왜 YOLO를 선택했나? | 실시간성·경량·온디바이스 추론 적합. MobileNet보다 검출 정밀도 우수 |
| Gemini 비용은? | Flash 모델 사용, 호출당 토큰 제한. YOLO 1차 필터로 호출 최소화 |
| AR 없이도 동작하나? | GalleryManager로 갤러리 사진 추론 가능 |
| 데이터는 어디 저장? | PlayerPrefs 로컬 JSON. 서버 DB 없음 (프라이버시 우선) |
| FlutterBridge는? | 향후 Flutter 셸 앱과 Unity 뷰 통합 placeholder |
| 정확도는? | YOLO 커스텀 5종, 신뢰도 70% 미만 시 Gemini 이미지 식별로 보완 |

---

## pptx 제작 체크리스트

- [ ] 표지 슬라이드 (다크 배경)
- [ ] 목차
- [ ] 개요 / 배경 / 기술스택 (3슬라이드)
- [ ] 구성요소 + 4계층 다이어그램
- [ ] 플로우차트 (mermaid → PNG export)
- [ ] 설계도 (클라이언트-클라우드 다이어그램)
- [ ] 핵심기능 3슬라이드 (인식 / AI·음성 / 도감)
- [ ] 구현 하이라이트
- [ ] 한계 및 향후 과제
- [ ] 의의
- [ ] Q&A
- [ ] 앱 스크린샷 3~5장 삽입
- [ ] Figma UI 시안 2~3장 삽입
- [ ] 발표자 노트 각 슬라이드에 추가

---

## 다음 단계

이 문서를 기반으로 `.pptx` 파일을 직접 생성할 수 있습니다.
"pptx 만들어줘"라고 요청하면 Forest & Moss 테마로 16슬라이드를 생성합니다.
const pptxgen = require("pptxgenjs");
const path = require("path");

const ROOT = path.resolve(__dirname, "../..");
const OUTPUT = path.join(ROOT, "output", "presentations");
require("fs").mkdirSync(OUTPUT, { recursive: true });
const OUT = path.join(OUTPUT, "AR_Nature_Guides_Presentation.pptx");

const C = {
  forest: "2C5F2D",
  moss: "97BC62",
  cream: "F5F5F5",
  white: "FFFFFF",
  dark: "1A3A1A",
  lightGreen: "E8F0E4",
};

function makeShadow() {
  return { type: "outer", color: "000000", blur: 4, offset: 2, angle: 135, opacity: 0.12 };
}

function addHeader(slide, pres, title, slideNum) {
  slide.addShape(pres.shapes.RECTANGLE, {
    x: 0, y: 0, w: 10, h: 0.85,
    fill: { color: C.forest },
    line: { color: C.forest },
  });
  slide.addText(title, {
    x: 0.5, y: 0.15, w: 8.5, h: 0.55,
    fontSize: 22, fontFace: "Georgia", color: C.white, bold: true, margin: 0,
  });
  if (slideNum) {
    slide.addText(String(slideNum), {
      x: 9.1, y: 0.2, w: 0.6, h: 0.4,
      fontSize: 11, color: C.moss, align: "right", margin: 0,
    });
  }
}

function contentSlide(pres, title, slideNum) {
  const slide = pres.addSlide();
  slide.background = { color: C.cream };
  addHeader(slide, pres, title, slideNum);
  return slide;
}

const pres = new pptxgen();
pres.layout = "LAYOUT_16x9";
pres.author = "AR_Nature_Guides";
pres.title = "AR Nature Guides - 프로젝트 발표";
pres.subject = "컴퓨터공학과 프로젝트 종결 발표";

// ── Slide 01: 표지 ──
{
  const s = pres.addSlide();
  s.background = { color: C.forest };
  s.addShape(pres.shapes.RECTANGLE, {
    x: 0, y: 4.8, w: 10, h: 0.825,
    fill: { color: C.moss, transparency: 30 },
    line: { color: C.moss, transparency: 30 },
  });
  s.addText("AR Nature Guides", {
    x: 0.6, y: 1.2, w: 8.8, h: 0.9,
    fontSize: 40, fontFace: "Georgia", color: C.white, bold: true, margin: 0,
  });
  s.addText("AR 기반 식물 인식 교육 애플리케이션", {
    x: 0.6, y: 2.1, w: 8.8, h: 0.55,
    fontSize: 20, fontFace: "Calibri", color: C.moss, margin: 0,
  });
  s.addText([
    { text: "온디바이스 YOLO + 생성형 AI(Gemini)를 활용한", options: { breakLine: true } },
    { text: "초등학생 대상 자연 탐구 학습 시스템" },
  ], {
    x: 0.6, y: 2.8, w: 8.5, h: 0.9,
    fontSize: 14, fontFace: "Calibri", color: "D4E8C8", margin: 0,
  });
  s.addText("컴퓨터공학과  |  2026.06", {
    x: 0.6, y: 5.0, w: 8.8, h: 0.4,
    fontSize: 13, fontFace: "Calibri", color: C.white, margin: 0,
  });
  const imgPath = path.join(ROOT, "Assets", "Art", "UI", "season_spring_placeholder_1781831417350.png");
  try {
    s.addImage({ path: imgPath, x: 7.2, y: 1.0, w: 2.3, h: 2.3, rounding: true });
  } catch (_) {}
}

// ── Slide 02: 목차 ──
{
  const s = contentSlide(pres, "목차", "02");
  const items = [
    "1. 프로젝트 개요",
    "2. 개발 배경 및 문제 정의",
    "3. 기술 스택",
    "4. 시스템 구성 요소",
    "5. 데이터 플로우",
    "6. 시스템 설계도",
    "7. 핵심 기능",
    "8. 구현 하이라이트",
    "9. 한계 및 향후 과제",
    "10. 프로젝트 의의",
  ];
  s.addText(
    items.map((t, i) => ({
      text: t,
      options: { bullet: false, breakLine: i < items.length - 1, fontSize: 15, color: C.dark },
    })),
    { x: 0.6, y: 1.1, w: 5.5, h: 4.2, fontFace: "Calibri", paraSpaceAfter: 6 }
  );
  s.addShape(pres.shapes.OVAL, {
    x: 6.8, y: 1.8, w: 2.5, h: 2.5,
    fill: { color: C.moss, transparency: 25 },
    line: { color: C.forest, width: 2 },
  });
  s.addText("AR\n+ AI\n+ Nature", {
    x: 6.8, y: 2.3, w: 2.5, h: 1.5,
    fontSize: 16, fontFace: "Georgia", color: C.forest, bold: true, align: "center", valign: "middle", margin: 0,
  });
}

// ── Slide 03: 프로젝트 개요 ──
{
  const s = contentSlide(pres, "프로젝트 개요", "03");
  s.addText(
    "초등학생(3~6학년)이 실시간 AR 카메라 또는 갤러리 사진으로 식물을 인식하고,\nAI가 생성한 자연어 설명을 음성·텍스트로 학습하는 모바일 교육 앱",
    { x: 0.6, y: 1.0, w: 8.8, h: 0.8, fontSize: 13, fontFace: "Calibri", color: C.dark, italic: true }
  );
  s.addTable(
    [
      [
        { text: "항목", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "내용", options: { fill: { color: C.forest }, color: C.white, bold: true } },
      ],
      ["프로젝트명", "AR_Nature_Guides"],
      ["개발 환경", "Unity 6 (6000.4.5f1) / Android (ARCore)"],
      ["대상 사용자", "초등학생 3~6학년"],
      ["인식 대상", "데이지, 민들레, 장미, 해바라기, 튤립 (5종)"],
      ["핵심 가치", "현장 탐구 + AI 설명 + 도감 수집 (게이미피케이션)"],
    ],
    { x: 0.6, y: 2.0, w: 8.8, colW: [2.2, 6.6], fontSize: 12, border: { pt: 0.5, color: C.moss }, align: "left", valign: "middle" }
  );
  const cards = [
    { label: "카메라", sub: "AR 실시간 인식" },
    { label: "AI", sub: "YOLO + Gemini" },
    { label: "음성", sub: "STT / TTS" },
    { label: "도감", sub: "발견 기록" },
  ];
  cards.forEach((c, i) => {
    const x = 0.6 + i * 2.25;
    s.addShape(pres.shapes.RECTANGLE, {
      x, y: 4.5, w: 2.0, h: 0.85,
      fill: { color: C.lightGreen }, line: { color: C.moss, width: 1 },
      shadow: makeShadow(),
    });
    s.addText(c.label, { x, y: 4.55, w: 2.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, align: "center", margin: 0 });
    s.addText(c.sub, { x, y: 4.9, w: 2.0, h: 0.35, fontSize: 10, color: C.dark, align: "center", margin: 0 });
  });
}

// ── Slide 04: 개발 배경 ──
{
  const s = contentSlide(pres, "개발 배경 및 문제 정의", "04");
  s.addText("배경 (Why)", { x: 0.6, y: 1.0, w: 4.2, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "현장 식물 식별의 어려움 (전문 지식 부족)", options: { bullet: true, breakLine: true } },
    { text: "기존 앱은 성인 대상 정보 나열 위주", options: { bullet: true, breakLine: true } },
    { text: "AR·온디바이스 AI·LLM 기술 성숙", options: { bullet: true } },
  ], { x: 0.6, y: 1.4, w: 4.2, h: 1.5, fontSize: 12, color: C.dark, fontFace: "Calibri" });

  s.addShape(pres.shapes.RECTANGLE, { x: 5.1, y: 1.0, w: 4.3, h: 4.3, fill: { color: C.lightGreen }, line: { color: C.moss } });
  s.addText("문제 → 해결", { x: 5.3, y: 1.1, w: 4.0, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "P1. 아동의 현장 식별 어려움", options: { breakLine: true, fontSize: 11, color: C.dark } },
    { text: "→ S1. YOLO 온디바이스 1차 식별", options: { breakLine: true, fontSize: 11, color: C.forest, bold: true } },
    { text: "P2. 학습 정보의 난이도·단편성", options: { breakLine: true, fontSize: 11, color: C.dark } },
    { text: "→ S2. Gemini 아동 친화 설명 생성", options: { breakLine: true, fontSize: 11, color: C.forest, bold: true } },
    { text: "P3. 탐구 경험 미누적", options: { breakLine: true, fontSize: 11, color: C.dark } },
    { text: "→ S3. STT/TTS + 도감 수집", options: { fontSize: 11, color: C.forest, bold: true } },
  ], { x: 5.3, y: 1.5, w: 3.9, h: 3.5, fontFace: "Calibri", paraSpaceAfter: 4 });
}

// ── Slide 05: 기술 스택 ──
{
  const s = contentSlide(pres, "기술 스택", "05");
  s.addTable(
    [
      [
        { text: "계층", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "기술", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "역할", options: { fill: { color: C.forest }, color: C.white, bold: true } },
      ],
      ["플랫폼", "Unity 6, Android ARCore", "AR 세션, 카메라, 평면 인식"],
      ["비전 AI", "Unity Sentis 2.6.1, YOLOv8", "온디바이스 객체 검출 (best.onnx)"],
      ["생성 AI", "Google Gemini 2.5 Flash", "멀티모달 식별·설명 생성"],
      ["음성", "Android STT/TTS (JNI)", "음성 질문·TTS 낭독"],
      ["UI", "UGUI + TextMeshPro", "Screen/World Space 혼합 UI"],
      ["저장", "PlayerPrefs + JsonUtility", "로컬 도감 영구 저장"],
      ["외부 연동", "Native Gallery, SpeechToText", "갤러리·음성 네이티브 API"],
    ],
    { x: 0.5, y: 1.05, w: 9.0, colW: [1.5, 3.2, 4.3], fontSize: 11, border: { pt: 0.5, color: C.moss }, align: "left", valign: "middle" }
  );
  s.addShape(pres.shapes.RECTANGLE, {
    x: 0.5, y: 4.85, w: 9.0, h: 0.55,
    fill: { color: C.forest },
    line: { color: C.forest },
  });
  s.addText("Edge AI (YOLO) + Cloud AI (Gemini) 하이브리드  |  신뢰도 ≥70% → 설명 생성  |  <70% → 이미지 직접 식별", {
    x: 0.6, y: 4.92, w: 8.8, h: 0.4,
    fontSize: 11, color: C.white, align: "center", margin: 0,
  });
}

// ── Slide 06: 구성 요소 ──
{
  const s = contentSlide(pres, "시스템 구성 요소", "06");
  const layers = [
    { name: "C. UI & Visualization", items: "UIManager · YOLOVisualizer · PlantDictionaryUI", color: "7CB87A" },
    { name: "B. AI & Logic", items: "GeminiManager · STTManager · TTSManager · PlantContext", color: C.moss },
    { name: "A. Vision", items: "ARFrameProvider · GalleryManager · SimpleYOLLOInference · YOLOOutputParser", color: "5A9A58" },
    { name: "D. Data", items: "LocalDBManager · PlantData · FlutterBridge", color: C.forest },
  ];
  layers.forEach((l, i) => {
    const y = 1.05 + i * 1.0;
    s.addShape(pres.shapes.RECTANGLE, {
      x: 0.5, y, w: 9.0, h: 0.85,
      fill: { color: l.color },
      line: { color: C.forest, width: 0.5 },
    });
    s.addText(l.name, { x: 0.65, y: y + 0.05, w: 2.5, h: 0.35, fontSize: 12, bold: true, color: C.white, margin: 0 });
    s.addText(l.items, { x: 0.65, y: y + 0.38, w: 8.5, h: 0.4, fontSize: 10, color: C.white, margin: 0 });
  });
  s.addText("총 16개 C# 스크립트  |  Singleton + PlantContext 전역 상태  |  4계층 관심사 분리", {
    x: 0.5, y: 5.05, w: 9.0, h: 0.35, fontSize: 11, color: C.dark, align: "center", italic: true, margin: 0,
  });
}

// ── Slide 07: 데이터 플로우 ──
{
  const s = contentSlide(pres, "데이터 플로우", "07");
  const steps = [
    { n: "1", t: "입력", d: "AR 카메라 / 갤러리 / 음성" },
    { n: "2", t: "비전", d: "ARFrameProvider → YOLO → Parser" },
    { n: "3", t: "AI 분기", d: "신뢰도 ≥70%? Gemini 설명 / 이미지 식별" },
    { n: "4", t: "출력", d: "AR 오버레이 + 정보카드 + TTS + 도감" },
  ];
  steps.forEach((st, i) => {
    const x = 0.5 + i * 2.35;
    s.addShape(pres.shapes.OVAL, {
      x: x + 0.75, y: 1.2, w: 0.55, h: 0.55,
      fill: { color: C.forest }, line: { color: C.forest },
    });
    s.addText(st.n, { x: x + 0.75, y: 1.28, w: 0.55, h: 0.4, fontSize: 14, bold: true, color: C.white, align: "center", margin: 0 });
    if (i < 3) {
      s.addShape(pres.shapes.LINE, {
        x: x + 1.35, y: 1.47, w: 1.0, h: 0,
        line: { color: C.moss, width: 2, endArrowType: "triangle" },
      });
    }
    s.addShape(pres.shapes.RECTANGLE, {
      x: x, y: 2.0, w: 2.1, h: 1.1,
      fill: { color: C.lightGreen }, line: { color: C.moss },
      shadow: makeShadow(),
    });
    s.addText(st.t, { x: x, y: 2.05, w: 2.1, h: 0.35, fontSize: 13, bold: true, color: C.forest, align: "center", margin: 0 });
    s.addText(st.d, { x: x + 0.1, y: 2.4, w: 1.9, h: 0.6, fontSize: 10, color: C.dark, align: "center", margin: 0 });
  });

  s.addText("STT → Gemini → TTS 시퀀스", { x: 0.5, y: 3.3, w: 4.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "음성 버튼 → STTManager (Listening)", options: { breakLine: true } },
    { text: "PlantContext에서 현재 식물명 조회", options: { breakLine: true } },
    { text: "GeminiManager: plantName + userQuestion + 이미지", options: { breakLine: true } },
    { text: "UI 카드 갱신 + TTS 질문 유형별 낭독", options: { breakLine: true } },
  ], { x: 0.5, y: 3.65, w: 5.5, h: 1.5, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  s.addShape(pres.shapes.RECTANGLE, { x: 6.2, y: 3.2, w: 3.3, h: 2.0, fill: { color: C.forest }, line: { color: C.forest } });
  s.addText("PlantContext\n(전역 상태 홀더)", {
    x: 6.2, y: 3.6, w: 3.3, h: 1.0,
    fontSize: 14, bold: true, color: C.white, align: "center", valign: "middle", margin: 0,
  });
  s.addText("YOLO ↔ STT ↔ Gemini\n연결 고리", {
    x: 6.2, y: 4.5, w: 3.3, h: 0.5,
    fontSize: 10, color: C.moss, align: "center", margin: 0,
  });
}

// ── Slide 08: 시스템 설계도 ──
{
  const s = contentSlide(pres, "시스템 설계도", "08");
  const boxes = [
    { title: "Unity Android Client", items: "AR Foundation · Sentis · UGUI · JNI", x: 0.4, color: C.forest },
    { title: "Cloud Service", items: "Gemini 2.5 Flash API", x: 3.6, color: "4A7A48" },
    { title: "Local Storage", items: "PlayerPrefs / JSON", x: 6.8, color: C.moss },
  ];
  boxes.forEach((b) => {
    s.addShape(pres.shapes.RECTANGLE, {
      x: b.x, y: 1.2, w: 2.8, h: 2.2,
      fill: { color: b.color }, line: { color: C.dark, width: 1 },
      shadow: makeShadow(),
    });
    s.addText(b.title, { x: b.x, y: 1.35, w: 2.8, h: 0.45, fontSize: 13, bold: true, color: C.white, align: "center", margin: 0 });
    s.addText(b.items, { x: b.x + 0.15, y: 2.0, w: 2.5, h: 1.2, fontSize: 11, color: C.white, align: "center", margin: 0 });
  });
  s.addShape(pres.shapes.LINE, { x: 3.2, y: 2.3, w: 0.4, h: 0, line: { color: C.dark, width: 2, endArrowType: "triangle" } });
  s.addShape(pres.shapes.LINE, { x: 6.4, y: 2.3, w: 0.4, h: 0, line: { color: C.dark, width: 2, endArrowType: "triangle" } });

  s.addText("설계 원칙", { x: 0.4, y: 3.6, w: 2.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "Singleton 패턴 (6개 Manager)", options: { bullet: true, breakLine: true } },
    { text: "PlantContext 전역 상태 홀더", options: { bullet: true, breakLine: true } },
    { text: "Vision / AI / UI / Data 4계층 분리", options: { bullet: true, breakLine: true } },
    { text: "Edge+Cloud AI 하이브리드 (신뢰도 분기)", options: { bullet: true, breakLine: true } },
    { text: "Canvas 이중화 (Screen + World Space)", options: { bullet: true } },
  ], { x: 0.4, y: 3.95, w: 9.2, h: 1.5, fontSize: 11, color: C.dark, fontFace: "Calibri" });
}

// ── Slide 09: 핵심기능 ① ──
{
  const s = contentSlide(pres, "핵심 기능 ①  실시간 식물 인식", "09");
  s.addText([
    { text: "AR Foundation 카메라 프레임 실시간 캡처", options: { bullet: true, breakLine: true } },
    { text: "Unity Sentis + YOLOv8 (best.onnx, ~12MB) GPU 추론", options: { bullet: true, breakLine: true } },
    { text: "출력 텐서 [1, 116, 8400] → 바운딩박스 + 클래스 + 신뢰도", options: { bullet: true, breakLine: true } },
    { text: "ARRaycastManager: 2D 검출 → 3D 월드 좌표 변환", options: { bullet: true, breakLine: true } },
    { text: "World Space 검출 박스·말풍선 프리팹 배치", options: { bullet: true } },
  ], { x: 0.5, y: 1.05, w: 5.5, h: 2.8, fontSize: 12, color: C.dark, fontFace: "Calibri" });

  s.addShape(pres.shapes.RECTANGLE, { x: 6.2, y: 1.1, w: 3.3, h: 2.5, fill: { color: C.lightGreen }, line: { color: C.moss } });
  s.addText("기술 포인트", { x: 6.3, y: 1.2, w: 3.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "온디바이스 추론 (네트워크 불필요)", options: { breakLine: true } },
    { text: "YOLOv8-seg 마스크 32차원 지원", options: { breakLine: true } },
    { text: "신뢰도: Parser 0.5 / Gemini 0.7", options: { breakLine: true } },
  ], { x: 6.3, y: 1.6, w: 3.0, h: 1.8, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  const imgPath = path.join(ROOT, "Assets", "Art", "UI", "Btn_Capture_Main.png");
  try {
    s.addImage({ path: imgPath, x: 0.5, y: 4.0, w: 1.2, h: 1.2 });
  } catch (_) {}
  s.addText("인식 대상: 데이지 · 민들레 · 장미 · 해바라기 · 튤립", {
    x: 2.0, y: 4.5, w: 7.5, h: 0.4, fontSize: 12, color: C.forest, bold: true, margin: 0,
  });
}

// ── Slide 10: 핵심기능 ② ──
{
  const s = contentSlide(pres, "핵심 기능 ②  AI 설명 & 음성 상호작용", "10");
  s.addText("Gemini 연동", { x: 0.5, y: 1.0, w: 4.0, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "모델: gemini-2.5-flash", options: { bullet: true, breakLine: true } },
    { text: "출력: 학명, 개화시기, 특징, 생태정보, 계절별 정보", options: { bullet: true, breakLine: true } },
    { text: "JSON 파싱 → TextMeshPro UI 실시간 바인딩", options: { bullet: true } },
  ], { x: 0.5, y: 1.35, w: 4.5, h: 1.5, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  s.addText("STT / TTS", { x: 5.2, y: 1.0, w: 4.0, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "Android SpeechRecognizer → userQuestion", options: { bullet: true, breakLine: true } },
    { text: "질문 유형별 TTS (예: 개화시기 우선)", options: { bullet: true, breakLine: true } },
    { text: "JPG 이미지 멀티모달 동반 전송", options: { bullet: true } },
  ], { x: 5.2, y: 1.35, w: 4.5, h: 1.5, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  const figmaImgs = ["학명.png", "개화시기.png", "특징.png", "생태정보.png"];
  figmaImgs.forEach((img, i) => {
    const p = path.join(ROOT, "Assets", "Art", "UI", img);
    try {
      s.addImage({ path: p, x: 0.5 + i * 2.3, y: 3.2, w: 2.0, h: 1.5, sizing: { type: "contain", w: 2.0, h: 1.5 } });
    } catch (_) {}
  });
}

// ── Slide 11: 핵심기능 ③ ──
{
  const s = contentSlide(pres, "핵심 기능 ③  도감 & 갤러리", "11");
  s.addText("식물 도감 (Encyclopedia)", { x: 0.5, y: 1.0, w: 4.5, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "PlantSaveEntry: 이름, 학명, 개화시기, 특징, 생태, 계절 정보", options: { bullet: true, breakLine: true } },
    { text: "LocalDBManager: PlayerPrefs + JSON 영구 저장", options: { bullet: true, breakLine: true } },
    { text: "발견 n종 / 완료율 / 발견 횟수 카운팅", options: { bullet: true } },
  ], { x: 0.5, y: 1.35, w: 4.8, h: 1.8, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  s.addText("갤러리 모드", { x: 5.5, y: 1.0, w: 4.0, h: 0.35, fontSize: 14, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "GalleryManager + Native Gallery 플러그인", options: { bullet: true, breakLine: true } },
    { text: "야외 촬영 사진 → 동일 YOLO 파이프라인", options: { bullet: true, breakLine: true } },
    { text: "AR 없이도 실내·사후 학습 가능", options: { bullet: true } },
  ], { x: 5.5, y: 1.35, w: 4.3, h: 1.8, fontSize: 11, color: C.dark, fontFace: "Calibri" });

  const seasons = ["season_spring", "season_summer", "season_autumn", "season_winter"];
  const seasonNames = ["봄", "여름", "가을", "겨울"];
  seasons.forEach((prefix, i) => {
    const files = require("fs").readdirSync(path.join(ROOT, "Assets", "Resources", "SeasonPlaceholders"));
    const match = files.find((f) => f.toLowerCase().includes(prefix.split("_")[1]));
    if (match) {
      try {
        s.addImage({
          path: path.join(ROOT, "Assets", "Resources", "SeasonPlaceholders", match),
          x: 0.5 + i * 2.3, y: 3.3, w: 2.0, h: 1.5,
          sizing: { type: "contain", w: 2.0, h: 1.5 },
        });
        s.addText(seasonNames[i], { x: 0.5 + i * 2.3, y: 4.85, w: 2.0, h: 0.3, fontSize: 11, bold: true, color: C.forest, align: "center", margin: 0 });
      } catch (_) {}
    }
  });
}

// ── Slide 12: 구현 하이라이트 ──
{
  const s = contentSlide(pres, "구현 하이라이트", "12");
  s.addTable(
    [
      [
        { text: "#", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "구현 항목", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "기술적 의미", options: { fill: { color: C.forest }, color: C.white, bold: true } },
      ],
      ["1", "YOLO → ARRaycast → World Space", "2D 검출을 3D AR 좌표로 변환"],
      ["2", "PlantContext 전역 상태", "멀티 모듈 간 식물 정보 일관성"],
      ["3", "Edge+Cloud AI 하이브리드", "신뢰도 기반 추론 경로 분기"],
      ["4", "멀티모달 Gemini 연동", "텍스트+이미지+질문 통합 프롬프트"],
      ["5", "4계층 모듈 분리", "16개 스크립트, 단일 책임 원칙"],
      ["6", "Android APK 빌드", "ar.apk (~75MB) 실기기 배포"],
    ],
    { x: 0.5, y: 1.0, w: 9.0, colW: [0.5, 3.5, 5.0], fontSize: 10, border: { pt: 0.5, color: C.moss }, align: "left", valign: "middle" }
  );
  s.addText("C# 16개  |  Unity 패키지 12개  |  ONNX 1개  |  UI 프리팹 6개 + Figma 30+", {
    x: 0.5, y: 4.9, w: 9.0, h: 0.4, fontSize: 11, color: C.dark, align: "center", italic: true, margin: 0,
  });
}

// ── Slide 13: 한계 및 향후 과제 ──
{
  const s = contentSlide(pres, "한계 및 향후 과제", "13");
  s.addTable(
    [
      [
        { text: "한계", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "원인", options: { fill: { color: C.forest }, color: C.white, bold: true } },
        { text: "향후 과제", options: { fill: { color: C.forest }, color: C.white, bold: true } },
      ],
      ["Canvas Render Mode 혼선", "Screen/World UI 미분리", "UI Canvas 2개 완전 분리"],
      ["ARRaycast 불안정", "평면 인식 전 raycast 실패", "ARPlaneManager 튜닝"],
      ["인식 종 5개 한정", "학습 데이터 규모", "데이터셋 확장·재학습"],
      ["오프라인 Gemini 불가", "Cloud API 의존", "온디바이스 소형 LLM 검토"],
      ["Flutter 연동 미완", "placeholder 상태", "크로스플랫폼 셸 통합"],
    ],
    { x: 0.5, y: 1.05, w: 9.0, colW: [2.8, 3.0, 3.2], fontSize: 10, border: { pt: 0.5, color: C.moss }, align: "left", valign: "middle" }
  );
  s.addText("핵심 파이프라인은 구현 완료 — UI 안정화·AR 평면 인식은 향후 과제", {
    x: 0.5, y: 4.85, w: 9.0, h: 0.4, fontSize: 11, color: C.forest, align: "center", italic: true, margin: 0,
  });
}

// ── Slide 14: 프로젝트 의의 ──
{
  const s = contentSlide(pres, "프로젝트 의의", "14");
  const keywords = [
    { k: "Edge AI", d: "온디바이스 YOLO\n+ Cloud LLM\n역할 분담" },
    { k: "AR Education", d: "4계층 아키텍처\n확장·유지보수\n용이" },
    { k: "Multimodal LLM", d: "Vision + Language\n+ Speech 통합\n상호작용" },
  ];
  keywords.forEach((kw, i) => {
    const x = 0.5 + i * 3.1;
    s.addShape(pres.shapes.RECTANGLE, {
      x, y: 1.2, w: 2.8, h: 2.5,
      fill: { color: C.forest }, line: { color: C.forest },
      shadow: makeShadow(),
    });
    s.addText(kw.k, { x, y: 1.4, w: 2.8, h: 0.6, fontSize: 16, bold: true, color: C.white, align: "center", margin: 0 });
    s.addText(kw.d, { x: x + 0.15, y: 2.2, w: 2.5, h: 1.3, fontSize: 11, color: C.moss, align: "center", margin: 0 });
  });

  s.addText("교육적 의의", { x: 0.5, y: 3.9, w: 3.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, margin: 0 });
  s.addText([
    { text: "현장 탐구 → AI 설명 → 도감 수집 학습 루프", options: { bullet: true, breakLine: true } },
    { text: "초등학생 눈높이 자연어 생성 (프롬프트 엔지니어링)", options: { bullet: true, breakLine: true } },
    { text: "게이미피케이션(발견 횟수, 완료율)으로 자기주도 학습 유도", options: { bullet: true } },
  ], { x: 0.5, y: 4.25, w: 9.0, h: 1.2, fontSize: 11, color: C.dark, fontFace: "Calibri" });
}

// ── Slide 15: 데모 시연 ──
{
  const s = contentSlide(pres, "데모 시연 시나리오", "15");
  const demo = [
    "1. 앱 실행 → AR 카메라 활성화",
    "2. 꽃 비추기 → YOLO 검출 박스 표시",
    "3. 촬영 버튼 → Gemini 정보 카드 생성",
    "4. 음성 버튼 → \"이 꽃은 언제 피어?\" → TTS 응답",
    "5. 도감 메뉴 → 발견 기록 확인",
  ];
  demo.forEach((d, i) => {
    const y = 1.15 + i * 0.75;
    s.addShape(pres.shapes.OVAL, {
      x: 0.6, y: y + 0.05, w: 0.45, h: 0.45,
      fill: { color: C.moss }, line: { color: C.forest },
    });
    s.addText(String(i + 1), { x: 0.6, y: y + 0.1, w: 0.45, h: 0.35, fontSize: 12, bold: true, color: C.white, align: "center", margin: 0 });
    s.addText(d, { x: 1.2, y, w: 5.5, h: 0.55, fontSize: 13, color: C.dark, fontFace: "Calibri", valign: "middle", margin: 0 });
  });

  s.addShape(pres.shapes.RECTANGLE, { x: 6.5, y: 1.2, w: 3.0, h: 3.5, fill: { color: C.lightGreen }, line: { color: C.moss } });
  s.addText("시연 대안", { x: 6.5, y: 1.35, w: 3.0, h: 0.35, fontSize: 13, bold: true, color: C.forest, align: "center", margin: 0 });
  s.addText("test0619/ 테스트 이미지\n+\nUnity 에디터\n시뮬레이션", {
    x: 6.5, y: 2.2, w: 3.0, h: 2.0,
    fontSize: 12, color: C.dark, align: "center", valign: "middle", margin: 0,
  });
}

// ── Slide 16: Q&A ──
{
  const s = pres.addSlide();
  s.background = { color: C.forest };
  s.addText("감사합니다", {
    x: 0.5, y: 1.5, w: 9.0, h: 1.0,
    fontSize: 44, fontFace: "Georgia", color: C.white, bold: true, align: "center", margin: 0,
  });
  s.addText("Q & A", {
    x: 0.5, y: 2.8, w: 9.0, h: 0.8,
    fontSize: 32, fontFace: "Georgia", color: C.moss, align: "center", margin: 0,
  });
  s.addText([
    { text: "프로젝트: AR_Nature_Guides", options: { breakLine: true } },
    { text: "GitHub: github.com/yangdo40asd-pixel/AR_Nature_Guides", options: { breakLine: true } },
    { text: "Unity 6 + AR Foundation + Sentis + Gemini", options: { breakLine: true } },
  ], {
    x: 0.5, y: 4.0, w: 9.0, h: 1.2,
    fontSize: 13, fontFace: "Calibri", color: "D4E8C8", align: "center", margin: 0,
  });
}

pres.writeFile({ fileName: OUT }).then(() => {
  console.log("Created:", OUT);
}).catch((err) => {
  console.error(err);
  process.exit(1);
});
"""Rebuild AR Nature Guides presentation (16 slides, original format)."""
from pathlib import Path
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.enum.shapes import MSO_SHAPE
from pptx.dml.color import RGBColor

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "output/presentations/AR_Nature_Guides_Presentation_v2.pptx"
OUT.parent.mkdir(parents=True, exist_ok=True)

# Forest theme
C_DARK = RGBColor(0x14, 0x53, 0x2D)
C_MAIN = RGBColor(0x2C, 0x5F, 0x2D)
C_ACCENT = RGBColor(0x97, 0xBC, 0x62)
C_LIGHT = RGBColor(0xF0, 0xF7, 0xF4)
C_WHITE = RGBColor(0xFF, 0xFF, 0xFF)
C_TEXT = RGBColor(0x1A, 0x2E, 0x24)
C_MUTED = RGBColor(0x4B, 0x6B, 0x5A)

SW = Inches(10)
SH = Inches(5.625)


def new_prs():
    prs = Presentation()
    prs.slide_width = SW
    prs.slide_height = SH
    return prs


def blank_slide(prs):
    return prs.slides.add_slide(prs.slide_layouts[6] if len(prs.slide_layouts) > 6 else prs.slide_layouts[0])


def rect(slide, l, t, w, h, fill=None, line=None, radius=False):
    st = MSO_SHAPE.ROUNDED_RECTANGLE if radius else MSO_SHAPE.RECTANGLE
    sh = slide.shapes.add_shape(st, l, t, w, h)
    if fill:
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
    else:
        sh.fill.background()
    if line:
        sh.line.color.rgb = line
        sh.line.width = Pt(1)
    else:
        sh.line.fill.background()
    return sh


def textbox(slide, l, t, w, h, text, size=14, bold=False, color=C_TEXT, align=PP_ALIGN.LEFT, font="Malgun Gothic"):
    tb = slide.shapes.add_textbox(l, t, w, h)
    tf = tb.text_frame
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.text = text
    p.font.size = Pt(size)
    p.font.bold = bold
    p.font.name = font
    p.font.color.rgb = color
    p.alignment = align
    return tb


def bullets(slide, l, t, w, h, items, size=13, color=C_TEXT, spacing=1.15):
    tb = slide.shapes.add_textbox(l, t, w, h)
    tf = tb.text_frame
    tf.word_wrap = True
    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.text = item
        p.level = 0
        p.font.size = Pt(size)
        p.font.name = "Malgun Gothic"
        p.font.color.rgb = color
        p.space_after = Pt(4)
        p.line_spacing = spacing
        p.bullet = True
    return tb


def header_bar(slide, title, num):
    rect(slide, Inches(0), Inches(0), SW, Inches(0.72), fill=C_MAIN)
    textbox(slide, Inches(0.45), Inches(0.12), Inches(7.5), Inches(0.5), title,
            size=24, bold=True, color=C_WHITE)
    textbox(slide, Inches(8.85), Inches(0.08), Inches(0.9), Inches(0.55), num,
            size=22, bold=True, color=C_ACCENT, align=PP_ALIGN.RIGHT)


def footer_note(slide, note):
    textbox(slide, Inches(0.45), Inches(5.2), Inches(9.1), Inches(0.3), note,
            size=9, color=C_MUTED)


def add_table(slide, l, t, w, h, rows):
    tbl = slide.shapes.add_table(len(rows), len(rows[0]), l, t, w, h).table
    for r, row in enumerate(rows):
        for c, val in enumerate(row):
            cell = tbl.cell(r, c)
            cell.text = val
            for p in cell.text_frame.paragraphs:
                p.font.size = Pt(11 if r else 12)
                p.font.name = "Malgun Gothic"
                p.font.bold = (r == 0)
                p.font.color.rgb = C_WHITE if r == 0 else C_TEXT
            if r == 0:
                cell.fill.solid()
                cell.fill.fore_color.rgb = C_MAIN
            else:
                cell.fill.solid()
                cell.fill.fore_color.rgb = C_LIGHT if r % 2 else C_WHITE
    return tbl


def cards_row(slide, items, top=Inches(3.55)):
    w = Inches(2.05)
    gap = Inches(0.18)
    left = Inches(0.55)
    for title, sub in items:
        rect(slide, left, top, w, Inches(1.35), fill=C_LIGHT, line=C_ACCENT, radius=True)
        textbox(slide, left + Inches(0.12), top + Inches(0.18), w - Inches(0.24), Inches(0.4),
                title, size=14, bold=True, color=C_MAIN, align=PP_ALIGN.CENTER)
        textbox(slide, left + Inches(0.12), top + Inches(0.62), w - Inches(0.24), Inches(0.55),
                sub, size=11, color=C_MUTED, align=PP_ALIGN.CENTER)
        left += w + gap


def slide_title(prs, title, subtitle_lines, dept="컴퓨터공학과  |  2026.06"):
    slide = blank_slide(prs)
    rect(slide, Inches(0), Inches(0), SW, SH, fill=C_DARK)
    rect(slide, Inches(0.55), Inches(0.55), Inches(0.08), Inches(1.6), fill=C_ACCENT)
    textbox(slide, Inches(0.8), Inches(0.7), Inches(8.5), Inches(0.8), "AR Nature Guides",
            size=40, bold=True, color=C_WHITE)
    y = 1.55
    for line in subtitle_lines:
        textbox(slide, Inches(0.8), Inches(y), Inches(8.5), Inches(0.45), line,
                size=16, color=RGBColor(0xD8, 0xF3, 0xDC))
        y += 0.38
    textbox(slide, Inches(0.8), Inches(4.85), Inches(5), Inches(0.35), dept,
            size=12, color=C_ACCENT)
    return slide


def slide_toc(prs):
    slide = blank_slide(prs)
    header_bar(slide, "목차", "02")
    items = [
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
    ]
    bullets(slide, Inches(0.55), Inches(1.0), Inches(5.2), Inches(4.0), items, size=14)
    rect(slide, Inches(6.2), Inches(1.35), Inches(3.25), Inches(3.2), fill=C_LIGHT, line=C_ACCENT, radius=True)
    textbox(slide, Inches(6.55), Inches(2.0), Inches(2.6), Inches(1.8),
            "AR\n+\nAI\n+\nNature", size=28, bold=True, color=C_MAIN, align=PP_ALIGN.CENTER)
    return slide


def slide_overview(prs):
    slide = blank_slide(prs)
    header_bar(slide, "프로젝트 개요", "03")
    textbox(slide, Inches(0.55), Inches(0.95), Inches(9.0), Inches(0.7),
            "초등학생(3~6학년)이 AR 카메라로 식물을 인식하고,\nAI 설명을 음성·텍스트로 학습하며 도감에 수집하는 모바일 교육 앱",
            size=14, color=C_TEXT)
    add_table(slide, Inches(0.55), Inches(1.85), Inches(5.6), Inches(2.5), [
        ["항목", "내용"],
        ["프로젝트명", "AR_Nature_Guides"],
        ["개발 환경", "Unity 6 / Android (ARCore)"],
        ["대상 사용자", "초등학생 3~6학년"],
        ["도감 방식", "빈 카드 4개 → 순서대로 채움"],
        ["핵심 가치", "현장 탐구 + AI 설명 + 도감 수집"],
    ])
    cards_row(slide, [
        ("카메라", "AR 실시간 인식"),
        ("AI", "YOLO + Gemini"),
        ("음성", "STT / TTS"),
        ("도감", "사진 카드 수집"),
    ])
    return slide


def slide_background(prs):
    slide = blank_slide(prs)
    header_bar(slide, "개발 배경 및 문제 정의", "04")
    rect(slide, Inches(0.55), Inches(1.0), Inches(4.3), Inches(3.9), fill=C_LIGHT, radius=True)
    textbox(slide, Inches(0.8), Inches(1.2), Inches(3.8), Inches(0.35), "배경 (Why)",
            size=16, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.8), Inches(1.65), Inches(3.8), Inches(2.8), [
        "현장 식물 식별의 어려움 (전문 지식 부족)",
        "기존 앱은 성인 대상 정보 나열 위주",
        "AR·온디바이스 AI·LLM 기술 성숙",
    ], size=12)
    rect(slide, Inches(5.1), Inches(1.0), Inches(4.35), Inches(3.9), fill=C_WHITE, line=C_ACCENT, radius=True)
    textbox(slide, Inches(5.35), Inches(1.2), Inches(3.9), Inches(0.35), "문제 → 해결",
            size=16, bold=True, color=C_MAIN)
    bullets(slide, Inches(5.35), Inches(1.65), Inches(3.9), Inches(3.0), [
        "P1. 아동의 현장 식별 어려움 → S1. YOLO 온디바이스 1차 식별",
        "P2. 학습 정보의 난이도·단편성 → S2. Gemini 아동 친화 설명 생성",
        "P3. 탐구 경험 미누적 → S3. STT/TTS + 도감 카드 수집",
    ], size=12)
    return slide


def slide_tech(prs):
    slide = blank_slide(prs)
    header_bar(slide, "기술 스택", "05")
    add_table(slide, Inches(0.55), Inches(1.0), Inches(9.0), Inches(3.55), [
        ["계층", "기술", "역할"],
        ["플랫폼", "Unity 6, Android ARCore", "AR 세션, 카메라, 평면 인식"],
        ["비전 AI", "Unity Sentis, YOLOv8", "온디바이스 객체 검출"],
        ["생성 AI", "Google Gemini 2.5 Flash", "멀티모달 식별·설명 생성"],
        ["음성", "Android STT/TTS", "음성 질문·TTS 낭독"],
        ["UI", "UGUI + TextMeshPro", "Screen Space UI"],
        ["저장", "PlayerPrefs + JsonUtility", "로컬 도감 영구 저장"],
    ])
    footer_note(slide, "Edge AI (YOLO) + Cloud AI (Gemini) 하이브리드  |  신뢰도 분기 처리")
    return slide


def slide_components(prs):
    slide = blank_slide(prs)
    header_bar(slide, "시스템 구성 요소", "06")
    layers = [
        ("A. Vision", "ARFrameProvider · SimpleYOLLOInference · YOLOOutputParser"),
        ("B. AI & Logic", "GeminiManager · STTManager · TTSManager · PlantContext"),
        ("C. UI & Visualization", "UIManager · YOLOVisualizer · PlantDictionaryUI · PlantSlotUI"),
        ("D. Data", "LocalDBManager · PlantData · FlowerARDisplayManager"),
    ]
    top = 1.1
    for title, body in layers:
        rect(slide, Inches(0.55), Inches(top), Inches(9.0), Inches(0.95), fill=C_LIGHT, line=C_ACCENT, radius=True)
        textbox(slide, Inches(0.8), Inches(top + 0.12), Inches(2.2), Inches(0.35), title,
                size=14, bold=True, color=C_MAIN)
        textbox(slide, Inches(2.9), Inches(top + 0.18), Inches(6.4), Inches(0.55), body, size=12, color=C_TEXT)
        top += 1.05
    footer_note(slide, "Singleton + PlantContext 전역 상태  |  4계층 관심사 분리")
    return slide


def slide_dataflow(prs):
    slide = blank_slide(prs)
    header_bar(slide, "데이터 플로우", "07")
    steps = [
        ("1", "입력", "AR 카메라 / 음성"),
        ("2", "비전", "ARFrameProvider → YOLO → Parser"),
        ("3", "AI 분기", "신뢰도 기준 Gemini 설명 생성"),
        ("4", "출력", "정보카드 + TTS + 도감 슬롯 저장"),
    ]
    left = Inches(0.55)
    for num, title, sub in steps:
        rect(slide, left, Inches(1.15), Inches(2.05), Inches(1.55), fill=C_LIGHT, line=C_MAIN, radius=True)
        textbox(slide, left + Inches(0.12), Inches(1.28), Inches(0.5), Inches(0.4), num,
                size=20, bold=True, color=C_ACCENT)
        textbox(slide, left + Inches(0.55), Inches(1.3), Inches(1.4), Inches(0.35), title,
                size=14, bold=True, color=C_MAIN)
        textbox(slide, left + Inches(0.2), Inches(1.75), Inches(1.65), Inches(0.75), sub,
                size=11, color=C_TEXT)
        if num != "4":
            textbox(slide, left + Inches(2.05), Inches(1.75), Inches(0.2), Inches(0.3), "→",
                    size=18, bold=True, color=C_MAIN, align=PP_ALIGN.CENTER)
        left += Inches(2.25)

    rect(slide, Inches(0.55), Inches(3.1), Inches(4.2), Inches(1.85), fill=C_WHITE, line=C_ACCENT, radius=True)
    textbox(slide, Inches(0.8), Inches(3.25), Inches(3.7), Inches(0.3), "음성 상호작용 루프",
            size=13, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.8), Inches(3.6), Inches(3.7), Inches(1.2), [
        "음성 버튼 → STTManager",
        "PlantContext에서 현재 식물 정보 조회",
        "GeminiManager → UI 갱신 + TTS",
    ], size=11)

    rect(slide, Inches(5.0), Inches(3.1), Inches(4.55), Inches(1.85), fill=C_MAIN, radius=True)
    textbox(slide, Inches(5.3), Inches(3.45), Inches(4.0), Inches(1.0),
            "PlantContext\n(전역 상태 홀더)\n\nYOLO ↔ STT ↔ Gemini 연결 고리",
            size=13, bold=True, color=C_WHITE, align=PP_ALIGN.CENTER)
    return slide


def slide_architecture(prs):
    slide = blank_slide(prs)
    header_bar(slide, "시스템 설계도", "08")
    boxes = [
        ("Unity Android Client", "AR Foundation · Sentis · UGUI"),
        ("Cloud Service", "Gemini 2.5 Flash API"),
        ("Local Storage", "PlayerPrefs / JSON · 4-slot Dictionary"),
    ]
    left = Inches(0.55)
    for title, sub in boxes:
        rect(slide, left, Inches(1.15), Inches(2.9), Inches(1.5), fill=C_LIGHT, line=C_MAIN, radius=True)
        textbox(slide, left + Inches(0.15), Inches(1.35), Inches(2.6), Inches(0.4), title,
                size=13, bold=True, color=C_MAIN, align=PP_ALIGN.CENTER)
        textbox(slide, left + Inches(0.15), Inches(1.85), Inches(2.6), Inches(0.6), sub,
                size=11, color=C_TEXT, align=PP_ALIGN.CENTER)
        left += Inches(3.05)

    textbox(slide, Inches(0.55), Inches(2.95), Inches(2.0), Inches(0.3), "설계 원칙",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.55), Inches(3.25), Inches(9.0), Inches(1.8), [
        "Singleton 패턴 (Manager 클래스)",
        "PlantContext 전역 상태 홀더",
        "Vision / AI / UI / Data 4계층 분리",
        "Edge + Cloud AI 하이브리드 (신뢰도 분기)",
        "AR_UI_Canvas 기반 Screen Space UI",
    ], size=12)
    return slide


def slide_feature1(prs):
    slide = blank_slide(prs)
    header_bar(slide, "핵심 기능 ①  실시간 식물 인식", "09")
    bullets(slide, Inches(0.55), Inches(1.0), Inches(5.5), Inches(2.5), [
        "AR Foundation 카메라 프레임 실시간 캡처",
        "Unity Sentis + YOLOv8 온디바이스 GPU 추론",
        "바운딩박스 + 클래스 + 신뢰도 파싱",
        "ARRaycastManager: 2D 검출 → 3D AR 좌표",
        "World Space 검출 박스·말풍선 배치",
    ], size=12)
    rect(slide, Inches(6.3), Inches(1.0), Inches(3.15), Inches(2.3), fill=C_LIGHT, line=C_ACCENT, radius=True)
    textbox(slide, Inches(6.55), Inches(1.15), Inches(2.7), Inches(0.3), "기술 포인트",
            size=13, bold=True, color=C_MAIN)
    bullets(slide, Inches(6.55), Inches(1.5), Inches(2.7), Inches(1.6), [
        "온디바이스 추론 (네트워크 불필요)",
        "신뢰도 기반 후속 처리 분기",
        "Btn_Capture_Main으로 촬영 트리거",
    ], size=11)
    footer_note(slide, "인식 후 PlantContext에 식물명·크롭 이미지 저장")
    return slide


def slide_feature2(prs):
    slide = blank_slide(prs)
    header_bar(slide, "핵심 기능 ②  AI 설명 & 음성 상호작용", "10")
    rect(slide, Inches(0.55), Inches(1.0), Inches(4.3), Inches(3.7), fill=C_LIGHT, radius=True)
    textbox(slide, Inches(0.8), Inches(1.15), Inches(3.8), Inches(0.3), "Gemini 연동",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.8), Inches(1.5), Inches(3.8), Inches(2.8), [
        "모델: gemini-2.5-flash",
        "출력: 학명, 개화시기, 특징, 생태정보",
        "JSON 파싱 → Plant_Info_Card_Panel 바인딩",
        "크롭 JPG 멀티모달 동반 전송",
    ], size=12)
    rect(slide, Inches(5.1), Inches(1.0), Inches(4.35), Inches(3.7), fill=C_WHITE, line=C_ACCENT, radius=True)
    textbox(slide, Inches(5.35), Inches(1.15), Inches(3.9), Inches(0.3), "STT / TTS",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(5.35), Inches(1.5), Inches(3.9), Inches(2.8), [
        "Android SpeechRecognizer → userQuestion",
        "질문 유형별 TTS 응답 (예: 개화시기)",
        "Voice_Search_Panel 음성 버튼 연동",
    ], size=12)
    return slide


def slide_feature3(prs):
    slide = blank_slide(prs)
    header_bar(slide, "핵심 기능 ③  도감 & AR", "11")
    rect(slide, Inches(0.55), Inches(1.0), Inches(4.5), Inches(3.8), fill=C_LIGHT, radius=True)
    textbox(slide, Inches(0.8), Inches(1.15), Inches(4.0), Inches(0.3), "식물 도감",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.8), Inches(1.5), Inches(4.0), Inches(3.0), [
        "항상 빈 카드 4개 (Card_Plant_Item × 4)",
        "인식 시 슬롯 1→2→3→4 순서대로 채움",
        "캡처 사진 400×320 + 발견! 뱃지 표시",
        "LocalDBManager: PlayerPrefs + JSON 저장",
        "발견 n종 / 완료율 표시",
    ], size=12)
    rect(slide, Inches(5.3), Inches(1.0), Inches(4.15), Inches(3.8), fill=C_WHITE, line=C_ACCENT, radius=True)
    textbox(slide, Inches(5.55), Inches(1.15), Inches(3.7), Inches(0.3), "AR 꽃 표시",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(5.55), Inches(1.5), Inches(3.7), Inches(2.5), [
        "Btn_AR 버튼으로 3D 꽃 모델 토글",
        "FlowerARDisplayManager 제어",
        "카메라 앞 AR 꽃 오버레이",
        "Refresh 시 AR 꽃 숨김",
    ], size=12)
    return slide


def slide_highlights(prs):
    slide = blank_slide(prs)
    header_bar(slide, "구현 하이라이트", "12")
    add_table(slide, Inches(0.55), Inches(1.0), Inches(9.0), Inches(3.5), [
        ["#", "구현 항목", "기술적 의미"],
        ["1", "YOLO → ARRaycast → World Space", "2D 검출을 3D AR 좌표로 변환"],
        ["2", "PlantContext 전역 상태", "멀티 모듈 간 식물 정보 일관성"],
        ["3", "Edge+Cloud AI 하이브리드", "신뢰도 기반 추론 경로 분기"],
        ["4", "4슬롯 도감 + 캡처 사진", "게이미피케이션 수집 UX"],
        ["5", "Btn_AR 3D 꽃 토글", "AR 시각화 강화"],
        ["6", "Android APK 빌드", "실기기 배포 완료"],
    ])
    footer_note(slide, "Unity 6 + AR Foundation + Sentis + Gemini 통합 파이프라인")
    return slide


def slide_limits(prs):
    slide = blank_slide(prs)
    header_bar(slide, "한계 및 향후 과제", "13")
    add_table(slide, Inches(0.55), Inches(1.0), Inches(9.0), Inches(3.4), [
        ["한계", "원인", "향후 과제"],
        ["ARRaycast 불안정", "평면 인식 전 raycast 실패", "ARPlaneManager 튜닝"],
        ["인식 정확도 변동", "환경·조명·각도 영향", "데이터셋 확장·재학습"],
        ["오프라인 Gemini 불가", "Cloud API 의존", "온디바이스 소형 LLM 검토"],
        ["Flutter 연동 미완", "placeholder 상태", "크로스플랫폼 셸 통합"],
    ])
    footer_note(slide, "핵심 파이프라인은 구현 완료 — UI 안정화·AR 평면 인식은 향후 과제")
    return slide


def slide_meaning(prs):
    slide = blank_slide(prs)
    header_bar(slide, "프로젝트 의의", "14")
    cards_row(slide, [
        ("Edge AI", "온디바이스 YOLO\n+ Cloud LLM"),
        ("AR Education", "4계층 아키텍처\n확장·유지보수 용이"),
        ("Multimodal LLM", "Vision+Language\n+ Speech 통합"),
    ], top=Inches(1.2))
    rect(slide, Inches(0.55), Inches(2.85), Inches(9.0), Inches(1.85), fill=C_LIGHT, radius=True)
    textbox(slide, Inches(0.8), Inches(3.0), Inches(2.5), Inches(0.3), "교육적 의의",
            size=14, bold=True, color=C_MAIN)
    bullets(slide, Inches(0.8), Inches(3.35), Inches(8.5), Inches(1.2), [
        "현장 탐구 → AI 설명 → 도감 수집 학습 루프",
        "초등학생 눈높이 자연어 생성 (프롬프트 엔지니어링)",
        "게이미피케이션(발견 횟수, 완료율)으로 자기주도 학습 유도",
    ], size=12)
    return slide


def slide_demo(prs):
    slide = blank_slide(prs)
    header_bar(slide, "데모 시연 시나리오", "15")
    steps = [
        ("1", "앱 실행 → AR 카메라 활성화"),
        ("2", "꽃 비추기 → YOLO 검출 박스 표시"),
        ("3", "촬영 버튼 → Gemini 정보 카드 생성"),
        ("4", "음성 버튼 → 질문 → TTS 응답"),
        ("5", "도감 메뉴 → 카드 수집 기록 확인"),
    ]
    top = 1.1
    for num, text in steps:
        rect(slide, Inches(0.55), Inches(top), Inches(0.55), Inches(0.55), fill=C_MAIN, radius=True)
        textbox(slide, Inches(0.62), Inches(top + 0.08), Inches(0.4), Inches(0.4), num,
                size=16, bold=True, color=C_WHITE, align=PP_ALIGN.CENTER)
        rect(slide, Inches(1.25), Inches(top), Inches(8.3), Inches(0.55), fill=C_LIGHT, radius=True)
        textbox(slide, Inches(1.45), Inches(top + 0.1), Inches(7.9), Inches(0.4), text,
                size=13, color=C_TEXT)
        top += 0.72
    rect(slide, Inches(0.55), Inches(4.85), Inches(9.0), Inches(0.45), fill=C_WHITE, line=C_ACCENT, radius=True)
    textbox(slide, Inches(0.8), Inches(4.93), Inches(8.5), Inches(0.3),
            "시연 대안: test0619/ 테스트 이미지 + Unity 에디터 시뮬레이션",
            size=10, color=C_MUTED)
    return slide


def slide_qa(prs):
    slide = blank_slide(prs)
    rect(slide, Inches(0), Inches(0), SW, SH, fill=C_DARK)
    textbox(slide, Inches(0), Inches(1.6), SW, Inches(0.9), "감사합니다",
            size=44, bold=True, color=C_WHITE, align=PP_ALIGN.CENTER)
    textbox(slide, Inches(0), Inches(2.55), SW, Inches(0.7), "Q & A",
            size=32, bold=True, color=C_ACCENT, align=PP_ALIGN.CENTER)
    textbox(slide, Inches(0), Inches(3.55), SW, Inches(1.0),
            "프로젝트: AR_Nature_Guides\nUnity 6 + AR Foundation + Sentis + Gemini",
            size=14, color=RGBColor(0xD8, 0xF3, 0xDC), align=PP_ALIGN.CENTER)
    return slide


def main():
    prs = new_prs()
    slide_title(prs, "AR Nature Guides", [
        "AR 기반 식물 인식 교육 애플리케이션",
        "온디바이스 YOLO + 생성형 AI(Gemini)를 활용한",
        "초등학생 대상 자연 탐구 학습 시스템",
    ])
    slide_toc(prs)
    slide_overview(prs)
    slide_background(prs)
    slide_tech(prs)
    slide_components(prs)
    slide_dataflow(prs)
    slide_architecture(prs)
    slide_feature1(prs)
    slide_feature2(prs)
    slide_feature3(prs)
    slide_highlights(prs)
    slide_limits(prs)
    slide_meaning(prs)
    slide_demo(prs)
    slide_qa(prs)
    prs.save(OUT)
    print(f"Saved: {OUT} ({len(prs.slides)} slides)")


if __name__ == "__main__":
    main()
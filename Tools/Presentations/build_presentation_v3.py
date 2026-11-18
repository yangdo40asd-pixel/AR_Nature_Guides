"""
AR Nature Guides — careful slide-by-slide PPT builder (v3).
"""
from __future__ import annotations

import os
from pathlib import Path

from PIL import Image
from pptx import Presentation
from pptx.util import Inches, Pt, Emu
from pptx.enum.text import PP_ALIGN
from pptx.enum.shapes import MSO_SHAPE
from pptx.dml.color import RGBColor

ROOT = Path(__file__).resolve().parents[2]
ASSETS = Path(__file__).resolve().parent / "assets"
FIGMA = ROOT / "Assets/Art/UI"
SEASON = ROOT / "Assets" / "Resources" / "SeasonPlaceholders"
OUT = ROOT / "output/presentations/AR_Nature_Guides_Presentation_v3.pptx"
OUT.parent.mkdir(parents=True, exist_ok=True)

SW, SH = Inches(10), Inches(5.625)
MARGIN = Inches(0.5)
HEADER_H = Inches(0.72)

C_DARK = RGBColor(0x14, 0x53, 0x2D)
C_MAIN = RGBColor(0x2C, 0x5F, 0x2D)
C_ACCENT = RGBColor(0x97, 0xBC, 0x62)
C_LIGHT = RGBColor(0xF0, 0xF7, 0xF4)
C_WHITE = RGBColor(0xFF, 0xFF, 0xFF)
C_TEXT = RGBColor(0x1A, 0x2E, 0x24)
C_MUTED = RGBColor(0x4B, 0x6B, 0x5A)
FONT = "Malgun Gothic"


def emu(w):
    return int(w)


class S:
    """Slide canvas helper with safe zones."""

    def __init__(self, prs: Presentation):
        self.prs = prs
        self.slide = prs.slides.add_slide(prs.slide_layouts[6])
        self.content_top = Inches(0.88)
        self.content_bottom = Inches(5.15)
        self.content_left = MARGIN
        self.content_right = Inches(10) - MARGIN
        self.content_w = self.content_right - self.content_left

    def header(self, title: str, num: str):
        bar = self.slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, SW, HEADER_H)
        bar.fill.solid()
        bar.fill.fore_color.rgb = C_MAIN
        bar.line.fill.background()
        self._tb(Inches(0.45), Inches(0.14), Inches(7.8), Inches(0.48), title, 24, True, C_WHITE)
        self._tb(Inches(8.9), Inches(0.1), Inches(0.65), Inches(0.5), num, 22, True, C_ACCENT, PP_ALIGN.RIGHT)

    def footer(self, text: str):
        self._tb(MARGIN, Inches(5.22), Inches(9), Inches(0.28), text, 9, False, C_MUTED)

    def _tb(self, l, t, w, h, text, size=14, bold=False, color=C_TEXT, align=PP_ALIGN.LEFT):
        tb = self.slide.shapes.add_textbox(l, t, w, h)
        tf = tb.text_frame
        tf.word_wrap = True
        tf.auto_size = None
        p = tf.paragraphs[0]
        p.text = text
        p.font.size = Pt(size)
        p.font.bold = bold
        p.font.name = FONT
        p.font.color.rgb = color
        p.alignment = align
        return tb

    def bullets(self, l, t, w, h, items, size=12, color=C_TEXT, level=0):
        tb = self.slide.shapes.add_textbox(l, t, w, h)
        tf = tb.text_frame
        tf.word_wrap = True
        for i, item in enumerate(items):
            p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
            p.text = item
            p.level = level
            p.font.size = Pt(size)
            p.font.name = FONT
            p.font.color.rgb = color
            p.space_after = Pt(5)
            p.bullet = True
        return tb

    def panel(self, l, t, w, h, fill=C_LIGHT, line=C_ACCENT):
        sh = self.slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, l, t, w, h)
        sh.fill.solid()
        sh.fill.fore_color.rgb = fill
        sh.line.color.rgb = line
        sh.line.width = Pt(1)
        return sh

    def add_image(self, path: str | Path, l, t, max_w, max_h, center=False):
        path = Path(path)
        if not path.exists():
            return None
        with Image.open(path) as im:
            iw, ih = im.size
        ratio = iw / ih
        box_ratio = max_w / max_h
        if ratio > box_ratio:
            w = max_w
            h = int(max_w / ratio)
        else:
            h = max_h
            w = int(max_h * ratio)
        if center:
            l = l + (max_w - w) // 2
            t = t + (max_h - h) // 2
        return self.slide.shapes.add_picture(str(path), l, t, w, h)

    def table(self, l, t, w, h, rows):
        tbl = self.slide.shapes.add_table(len(rows), len(rows[0]), l, t, w, h).table
        for r, row in enumerate(rows):
            for c, val in enumerate(row):
                cell = tbl.cell(r, c)
                cell.text = val
                cell.margin_left = cell.margin_right = Inches(0.06)
                cell.margin_top = cell.margin_bottom = Inches(0.04)
                for p in cell.text_frame.paragraphs:
                    p.font.name = FONT
                    p.font.size = Pt(10 if r else 11)
                    p.font.bold = r == 0
                    p.font.color.rgb = C_WHITE if r == 0 else C_TEXT
                if r == 0:
                    cell.fill.solid()
                    cell.fill.fore_color.rgb = C_MAIN
                else:
                    cell.fill.solid()
                    cell.fill.fore_color.rgb = C_LIGHT if r % 2 else C_WHITE
        return tbl


def slide01_title(prs):
    s = S(prs)
    bg = s.slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, SW, SH)
    bg.fill.solid()
    bg.fill.fore_color.rgb = C_DARK
    bg.line.fill.background()
    accent = s.slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.55), Inches(0.65), Inches(0.07), Inches(1.5))
    accent.fill.solid()
    accent.fill.fore_color.rgb = C_ACCENT
    accent.line.fill.background()

    s._tb(Inches(0.78), Inches(0.78), Inches(5.2), Inches(0.75), "AR Nature Guides", 38, True, C_WHITE)
    for i, line in enumerate([
        "AR 기반 식물 인식 교육 애플리케이션",
        "온디바이스 YOLO + 생성형 AI(Gemini)",
        "초등학생 대상 자연 탐구 학습 시스템",
    ]):
        s._tb(Inches(0.78), Inches(1.55 + i * 0.38), Inches(5.0), Inches(0.36), line, 15, False, RGBColor(0xD8, 0xF3, 0xDC))
    s._tb(Inches(0.78), Inches(4.9), Inches(4), Inches(0.3), "컴퓨터공학과  |  2026.06", 12, False, C_ACCENT)

    # Hero image — right half, rounded frame
    frame_l, frame_t = Inches(5.35), Inches(0.55)
    frame_w, frame_h = Inches(4.15), Inches(4.55)
    s.panel(frame_l, frame_t, frame_w, frame_h, fill=RGBColor(0x0F, 0x2A, 0x1A), line=C_ACCENT)
    s.add_image(ASSETS / "slide01_hero.jpg", frame_l + Inches(0.08), frame_t + Inches(0.08),
                frame_w - Inches(0.16), frame_h - Inches(0.16), center=True)


def slide02_toc(prs):
    s = S(prs)
    s.header("목차", "02")
    s.bullets(s.content_left, s.content_top + Inches(0.05), Inches(4.8), Inches(3.9), [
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
    ], size=13)

    # Decorative image right
    frame_l, frame_t = Inches(5.55), Inches(1.05)
    frame_w, frame_h = Inches(3.95), Inches(3.75)
    s.panel(frame_l, frame_t, frame_w, frame_h, fill=C_WHITE, line=C_ACCENT)
    s.add_image(ASSETS / "slide02_bg.jpg", frame_l + Inches(0.06), frame_t + Inches(0.06),
                frame_w - Inches(0.12), frame_h - Inches(0.12), center=True)
    s._tb(Inches(6.1), Inches(4.55), Inches(2.9), Inches(0.5), "AR + AI + Nature", 20, True, C_MAIN, PP_ALIGN.CENTER)


def slide03_overview(prs):
    s = S(prs)
    s.header("프로젝트 개요", "03")
    s._tb(s.content_left, s.content_top, s.content_w, Inches(0.55),
          "초등학생(3~6학년)이 AR 카메라로 식물을 인식하고,\nAI 설명을 음성·텍스트로 학습하며 도감에 수집하는 모바일 교육 앱",
          13, False, C_TEXT)
    s.table(s.content_left, Inches(1.55), Inches(5.5), Inches(2.15), [
        ["항목", "내용"],
        ["프로젝트명", "AR_Nature_Guides"],
        ["개발 환경", "Unity 6 / Android (ARCore)"],
        ["대상 사용자", "초등학생 3~6학년"],
        ["도감 방식", "빈 카드 4개 → 순서대로 채움"],
        ["핵심 가치", "현장 탐구 + AI 설명 + 도감 수집"],
    ])

    cards = [
        (FIGMA / "Btn_Capture_Main.png", "카메라", "AR 실시간 인식"),
        (FIGMA / "Icon.png", "AI", "YOLO + Gemini"),
        (FIGMA / "74207120-노란-웃는-얼굴-긍정적-인-사람-감정-아이콘-플랫-벡터-일러스트-레이션-removebg-preview.png", "음성", "STT / TTS"),
        (FIGMA / "Btn_Menu_Leaf.png", "도감", "사진 카드 수집"),
    ]
    positions = [(Inches(5.85), Inches(1.55)), (Inches(7.0), Inches(1.55)),
                 (Inches(5.85), Inches(2.85)), (Inches(7.0), Inches(2.85))]
    for (icon, title, sub), (x, y) in zip(cards, positions):
        s.panel(x, y, Inches(1.05), Inches(1.15), fill=C_WHITE, line=C_ACCENT)
        s.add_image(icon, x + Inches(0.22), y + Inches(0.12), Inches(0.6), Inches(0.6), center=True)
        s._tb(x + Inches(0.05), y + Inches(0.72), Inches(0.95), Inches(0.22), title, 11, True, C_MAIN, PP_ALIGN.CENTER)
        s._tb(x + Inches(0.02), y + Inches(0.9), Inches(0.98), Inches(0.22), sub, 8, False, C_MUTED, PP_ALIGN.CENTER)


def slide04_background(prs):
    """Careful two-column: text left, illustration right — no overlap."""
    s = S(prs)
    s.header("개발 배경 및 문제 정의", "04")

    left_w = Inches(4.55)
    right_l = Inches(5.25)
    right_w = Inches(4.25)
    top = s.content_top

    # Left text panel
    s.panel(s.content_left, top, left_w, Inches(3.95), fill=C_LIGHT, line=C_ACCENT)
    s._tb(s.content_left + Inches(0.22), top + Inches(0.18), left_w - Inches(0.4), Inches(0.3),
          "배경 (Why)", 15, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.22), top + Inches(0.55), left_w - Inches(0.4), Inches(1.2), [
        "현장 식물 식별의 어려움 (전문 지식 부족)",
        "기존 앱은 성인 대상 정보 나열 위주",
        "AR·온디바이스 AI·LLM 기술 성숙",
    ], size=11)

    s._tb(s.content_left + Inches(0.22), top + Inches(1.95), left_w - Inches(0.4), Inches(0.3),
          "문제 → 해결", 15, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.22), top + Inches(2.3), left_w - Inches(0.4), Inches(1.45), [
        "P1. 현장 식별 어려움 → S1. YOLO 온디바이스 1차 식별",
        "P2. 정보 난이도·단편성 → S2. Gemini 아동 친화 설명",
        "P3. 탐구 경험 미누적 → S3. STT/TTS + 도감 수집",
    ], size=10)

    # Right image panel — fixed frame, centered image
    img_top = top + Inches(0.12)
    img_h = Inches(3.7)
    s.panel(right_l, top, right_w, Inches(3.95), fill=C_WHITE, line=C_MAIN)
    s.add_image(ASSETS / "slide04_problem_solution.jpg",
                right_l + Inches(0.1), img_top,
                right_w - Inches(0.2), img_h, center=True)


def slide05_tech(prs):
    s = S(prs)
    s.header("기술 스택", "05")
    s.table(s.content_left, s.content_top, s.content_w, Inches(3.5), [
        ["계층", "기술", "역할"],
        ["플랫폼", "Unity 6, Android ARCore", "AR 세션, 카메라, 평면 인식"],
        ["비전 AI", "Unity Sentis, YOLOv8", "온디바이스 객체 검출"],
        ["생성 AI", "Google Gemini 2.5 Flash", "멀티모달 식별·설명 생성"],
        ["음성", "Android STT/TTS", "음성 질문·TTS 낭독"],
        ["UI", "UGUI + TextMeshPro", "Screen Space UI"],
        ["저장", "PlayerPrefs + JsonUtility", "로컬 도감 영구 저장"],
    ])
    s.footer("Edge AI (YOLO) + Cloud AI (Gemini) 하이브리드  |  신뢰도 분기 처리")


def slide06_components(prs):
    s = S(prs)
    s.header("시스템 구성 요소", "06")
    layers = [
        ("A. Vision", "ARFrameProvider · SimpleYOLLOInference · YOLOOutputParser"),
        ("B. AI & Logic", "GeminiManager · STTManager · TTSManager · PlantContext"),
        ("C. UI & Visualization", "UIManager · YOLOVisualizer · PlantDictionaryUI · PlantSlotUI"),
        ("D. Data", "LocalDBManager · PlantData · FlowerARDisplayManager"),
    ]
    y = s.content_top
    for title, body in layers:
        s.panel(s.content_left, y, s.content_w, Inches(0.82), fill=C_LIGHT, line=C_ACCENT)
        s._tb(s.content_left + Inches(0.18), y + Inches(0.14), Inches(1.8), Inches(0.3), title, 13, True, C_MAIN)
        s._tb(s.content_left + Inches(2.0), y + Inches(0.2), Inches(7.2), Inches(0.45), body, 11, False, C_TEXT)
        y += Inches(0.92)
    s.footer("Singleton + PlantContext 전역 상태  |  4계층 관심사 분리")


def slide07_dataflow(prs):
    s = S(prs)
    s.header("데이터 플로우", "07")
    s.add_image(ASSETS / "slide07_dataflow.png", s.content_left, s.content_top,
                s.content_w, Inches(4.1), center=True)


def slide08_architecture(prs):
    s = S(prs)
    s.header("시스템 설계도", "08")
    s.add_image(ASSETS / "slide08_architecture.png", s.content_left, s.content_top,
                s.content_w, Inches(3.85), center=True)


def slide09_feature1(prs):
    s = S(prs)
    s.header("핵심 기능 ①  실시간 식물 인식", "09")
    s.bullets(s.content_left, s.content_top, Inches(4.9), Inches(2.4), [
        "AR Foundation 카메라 프레임 실시간 캡처",
        "Unity Sentis + YOLOv8 온디바이스 GPU 추론",
        "바운딩박스 + 클래스 + 신뢰도 파싱",
        "ARRaycastManager: 2D 검출 → 3D AR 좌표",
        "Btn_Capture_Main으로 촬영 트리거",
    ], size=11)

    frame_l = Inches(5.55)
    s.panel(frame_l, s.content_top, Inches(3.95), Inches(3.85), fill=C_WHITE, line=C_ACCENT)
    s.add_image(ASSETS / "slide09_ar_recognition.jpg", frame_l + Inches(0.08), s.content_top + Inches(0.08),
                Inches(3.79), Inches(3.0), center=True)
    s.add_image(FIGMA / "Btn_Capture_Main.png", frame_l + Inches(1.55), Inches(4.15), Inches(0.75), Inches(0.75), center=True)
    s.footer("온디바이스 추론 — 인식 후 PlantContext에 식물명·크롭 이미지 저장")


def slide10_feature2(prs):
    s = S(prs)
    s.header("핵심 기능 ②  AI 설명 & 음성 상호작용", "10")

    s.panel(s.content_left, s.content_top, Inches(4.35), Inches(3.85), fill=C_LIGHT, line=C_ACCENT)
    s._tb(s.content_left + Inches(0.2), s.content_top + Inches(0.15), Inches(3.5), Inches(0.28), "Gemini 연동", 14, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.2), s.content_top + Inches(0.5), Inches(3.9), Inches(1.5), [
        "모델: gemini-2.5-flash",
        "학명, 개화시기, 특징, 생태정보 출력",
        "JSON → Plant_Info_Card_Panel 바인딩",
        "크롭 JPG 멀티모달 전송",
    ], size=11)

    s.panel(s.content_left, Inches(3.55), Inches(4.35), Inches(1.35), fill=C_WHITE, line=C_ACCENT)
    s._tb(s.content_left + Inches(0.2), Inches(3.68), Inches(3.5), Inches(0.25), "STT / TTS", 13, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.2), Inches(3.95), Inches(3.9), Inches(0.85), [
        "Android SpeechRecognizer → userQuestion",
        "질문 유형별 TTS 응답",
    ], size=10)

    icons = [
        (FIGMA / "학명.png", "학명"),
        (FIGMA / "개화시기.png", "개화시기"),
        (FIGMA / "특징.png", "특징"),
        (FIGMA / "생태정보.png", "생태정보"),
    ]
    x = Inches(5.15)
    y = s.content_top
    for icon, label in icons:
        s.panel(x, y, Inches(1.05), Inches(1.55), fill=C_WHITE, line=C_ACCENT)
        s.add_image(icon, x + Inches(0.22), y + Inches(0.15), Inches(0.6), Inches(0.6), center=True)
        s._tb(x + Inches(0.05), y + Inches(1.12), Inches(0.95), Inches(0.3), label, 10, True, C_MAIN, PP_ALIGN.CENTER)
        x += Inches(1.12)
        if x > Inches(8.5):
            x = Inches(5.15)
            y += Inches(1.72)


def slide11_feature3(prs):
    s = S(prs)
    s.header("핵심 기능 ③  도감 & AR", "11")

    s.panel(s.content_left, s.content_top, Inches(4.2), Inches(3.9), fill=C_LIGHT, line=C_ACCENT)
    s._tb(s.content_left + Inches(0.2), s.content_top + Inches(0.15), Inches(3.6), Inches(0.28), "식물 도감", 14, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.2), s.content_top + Inches(0.5), Inches(3.8), Inches(2.8), [
        "항상 빈 카드 4개 (Card_Plant_Item × 4)",
        "인식 시 슬롯 1→2→3→4 순서대로 채움",
        "캡처 사진 400×320 + 발견! 뱃지",
        "LocalDBManager: PlayerPrefs + JSON",
    ], size=11)

    frame_l = Inches(4.95)
    frame_t = s.content_top
    s.panel(frame_l, frame_t, Inches(4.55), Inches(2.05), fill=C_WHITE, line=C_MAIN)
    s.add_image(ASSETS / "slide11_dictionary.jpg", frame_l + Inches(0.1), frame_t + Inches(0.1),
                Inches(4.35), Inches(1.85), center=True)

    seasons = [
        (SEASON / "Season_Spring_Placeholder.png", "봄"),
        (SEASON / "Season_Summer_Placeholder.png", "여름"),
        (SEASON / "Season_Autumn_Placeholder.png", "가을"),
        (SEASON / "Season_Winter_Placeholder.png", "겨울"),
    ]
    x = Inches(4.95)
    y = Inches(3.25)
    for icon, label in seasons:
        s.panel(x, y, Inches(1.05), Inches(1.15), fill=C_WHITE, line=C_ACCENT)
        s.add_image(icon, x + Inches(0.05), y + Inches(0.05), Inches(0.95), Inches(0.78), center=True)
        s._tb(x, y + Inches(0.88), Inches(1.05), Inches(0.22), label, 9, True, C_MAIN, PP_ALIGN.CENTER)
        x += Inches(1.12)

    s._tb(Inches(4.95), Inches(4.78), Inches(4.5), Inches(0.25),
          "Btn_AR: FlowerARDisplayManager 3D 꽃 토글", 9, False, C_MUTED, PP_ALIGN.CENTER)


def slide12_highlights(prs):
    s = S(prs)
    s.header("구현 하이라이트", "12")
    s.table(s.content_left, s.content_top, s.content_w, Inches(3.45), [
        ["#", "구현 항목", "기술적 의미"],
        ["1", "YOLO → ARRaycast → World Space", "2D 검출을 3D AR 좌표로 변환"],
        ["2", "PlantContext 전역 상태", "멀티 모듈 간 식물 정보 일관성"],
        ["3", "Edge+Cloud AI 하이브리드", "신뢰도 기반 추론 경로 분기"],
        ["4", "4슬롯 도감 + 캡처 사진", "게이미피케이션 수집 UX"],
        ["5", "Btn_AR 3D 꽃 토글", "AR 시각화 강화"],
        ["6", "Android APK 빌드", "실기기 배포 완료"],
    ])
    s.footer("Unity 6 + AR Foundation + Sentis + Gemini 통합 파이프라인")


def slide13_limits(prs):
    s = S(prs)
    s.header("한계 및 향후 과제", "13")
    s.table(s.content_left, s.content_top, s.content_w, Inches(3.2), [
        ["한계", "원인", "향후 과제"],
        ["ARRaycast 불안정", "평면 인식 전 raycast 실패", "ARPlaneManager 튜닝"],
        ["인식 정확도 변동", "환경·조명·각도 영향", "데이터셋 확장·재학습"],
        ["오프라인 Gemini 불가", "Cloud API 의존", "온디바이스 소형 LLM 검토"],
        ["Flutter 연동 미완", "placeholder 상태", "크로스플랫폼 셸 통합"],
    ])
    s.footer("핵심 파이프라인은 구현 완료 — UI 안정화·AR 평면 인식은 향후 과제")


def slide14_meaning(prs):
    s = S(prs)
    s.header("프로젝트 의의", "14")
    cards = [
        ("Edge AI", "온디바이스 YOLO\n+ Cloud LLM"),
        ("AR Education", "4계층 아키텍처\n확장·유지보수 용이"),
        ("Multimodal LLM", "Vision+Language\n+ Speech 통합"),
    ]
    x = s.content_left
    for title, body in cards:
        s.panel(x, s.content_top, Inches(2.95), Inches(1.45), fill=C_LIGHT, line=C_ACCENT)
        s._tb(x + Inches(0.15), s.content_top + Inches(0.18), Inches(2.6), Inches(0.3), title, 13, True, C_MAIN, PP_ALIGN.CENTER)
        s._tb(x + Inches(0.15), s.content_top + Inches(0.55), Inches(2.6), Inches(0.75), body, 10, False, C_TEXT, PP_ALIGN.CENTER)
        x += Inches(3.05)

    s.panel(s.content_left, Inches(2.55), s.content_w, Inches(2.15), fill=C_WHITE, line=C_ACCENT)
    s._tb(s.content_left + Inches(0.2), Inches(2.7), Inches(2), Inches(0.28), "교육적 의의", 14, True, C_MAIN)
    s.bullets(s.content_left + Inches(0.2), Inches(3.05), Inches(8.8), Inches(1.4), [
        "현장 탐구 → AI 설명 → 도감 수집 학습 루프",
        "초등학생 눈높이 자연어 생성 (프롬프트 엔지니어링)",
        "게이미피케이션(발견 횟수, 완료율)으로 자기주도 학습 유도",
    ], size=11)


def slide15_demo(prs):
    s = S(prs)
    s.header("데모 시연 시나리오", "15")
    steps = [
        "앱 실행 → AR 카메라 활성화",
        "꽃 비추기 → YOLO 검출 박스 표시",
        "촬영 버튼 → Gemini 정보 카드 생성",
        "음성 버튼 → 질문 → TTS 응답",
        "도감 메뉴 → 카드 수집 기록 확인",
    ]
    y = s.content_top
    for i, text in enumerate(steps, 1):
        circ = s.slide.shapes.add_shape(MSO_SHAPE.OVAL, s.content_left, y, Inches(0.42), Inches(0.42))
        circ.fill.solid()
        circ.fill.fore_color.rgb = C_MAIN
        circ.line.fill.background()
        s._tb(s.content_left + Inches(0.1), y + Inches(0.06), Inches(0.25), Inches(0.3), str(i), 14, True, C_WHITE, PP_ALIGN.CENTER)
        s.panel(s.content_left + Inches(0.55), y, Inches(4.0), Inches(0.42), fill=C_LIGHT, line=C_ACCENT)
        s._tb(s.content_left + Inches(0.72), y + Inches(0.08), Inches(3.7), Inches(0.3), text, 11, False, C_TEXT)
        y += Inches(0.52)

    frame_l = Inches(5.55)
    s.panel(frame_l, s.content_top, Inches(3.95), Inches(3.55), fill=C_WHITE, line=C_MAIN)
    s.add_image(FIGMA / "season_spring_placeholder_1781831417350.png",
                frame_l + Inches(0.08), s.content_top + Inches(0.08),
                Inches(3.79), Inches(2.6), center=True)
    s._tb(frame_l + Inches(0.15), Inches(4.05), Inches(3.65), Inches(0.55),
          "시연 대안: test0619/ 테스트 이미지\n+ Unity 에디터 시뮬레이션", 9, False, C_MUTED, PP_ALIGN.CENTER)


def slide16_qa(prs):
    s = S(prs)
    bg = s.slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, SW, SH)
    bg.fill.solid()
    bg.fill.fore_color.rgb = C_DARK
    bg.line.fill.background()
    s._tb(0, Inches(1.55), SW, Inches(0.8), "감사합니다", 42, True, C_WHITE, PP_ALIGN.CENTER)
    s._tb(0, Inches(2.45), SW, Inches(0.65), "Q & A", 30, True, C_ACCENT, PP_ALIGN.CENTER)
    s._tb(0, Inches(3.35), SW, Inches(0.9),
          "프로젝트: AR_Nature_Guides\nUnity 6 + AR Foundation + Sentis + Gemini",
          14, False, RGBColor(0xD8, 0xF3, 0xDC), PP_ALIGN.CENTER)


def main():
    prs = Presentation()
    prs.slide_width = SW
    prs.slide_height = SH

    slide01_title(prs)
    slide02_toc(prs)
    slide03_overview(prs)
    slide04_background(prs)
    slide05_tech(prs)
    slide06_components(prs)
    slide07_dataflow(prs)
    slide08_architecture(prs)
    slide09_feature1(prs)
    slide10_feature2(prs)
    slide11_feature3(prs)
    slide12_highlights(prs)
    slide13_limits(prs)
    slide14_meaning(prs)
    slide15_demo(prs)
    slide16_qa(prs)

    prs.save(str(OUT))
    print(f"Saved {len(prs.slides)} slides -> {OUT}")


if __name__ == "__main__":
    main()
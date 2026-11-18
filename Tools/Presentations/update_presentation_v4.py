"""
원본 PPT(v0) 디자인·이미지는 그대로 두고 텍스트만 현재 구현에 맞게 갱신.
"""
import shutil
from pathlib import Path

from pptx import Presentation

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "docs/archive/presentations/AR_Nature_Guides_Presentation.pptx"
OUT = ROOT / "output/presentations/AR_Nature_Guides_Presentation_v4.pptx"
OUT.parent.mkdir(parents=True, exist_ok=True)

# 순서 중요: 긴 문자열 먼저
REPLACEMENTS = [
    ("인식 대상: 데이지 · 민들레 · 장미 · 해바라기 · 튤립", "캡처 사진 저장 · Btn_AR 3D 꽃 토글"),
    ("데이지, 민들레, 장미, 해바라기, 튤립 (5종)", "빈 카드 4개 → 순서대로 채움"),
    ("인식 대상", "도감 방식"),
    ("PlantSaveEntry: 이름, 학명, 개화시기, 특징, 생태, 계절 정보", "Card_Plant_Item × 4 · 슬롯 1→4 순서 채움"),
    ("발견 n종 / 완료율 / 발견 횟수 카운팅", "capturedPhoto 400×320 + 발견! 뱃지"),
    ("핵심 기능 ③  도감 & 갤러리", "핵심 기능 ③  도감 & AR"),
    ("UIManager · YOLOVisualizer · PlantDictionaryUI", "UIManager · YOLOVisualizer · PlantDictionaryUI · PlantSlotUI"),
    ("LocalDBManager · PlantData · FlutterBridge", "LocalDBManager · PlantData · FlowerARDisplayManager"),
    ("멀티모달 Gemini 연동", "4슬롯 도감 + 캡처 사진"),
    ("텍스트+이미지+질문 통합 프롬프트", "인식 사진 기반 카드 수집 UX"),
    ("인식 종 5개 한정", "인식 정확도 변동"),
    ("학습 데이터 규모", "환경·조명·각도 영향"),
    ("데이터셋 확장·재학습", "데이터셋 확장·재학습"),
    ("5. 도감 메뉴 → 발견 기록 확인", "5. 도감 메뉴 → 카드 수집 기록 확인"),
    ("발견 기록", "사진 카드 수집"),
    ("AR 오버레이 + 정보카드 + TTS + 도감", "AR 오버레이 + 정보카드 + TTS + 도감 슬롯"),
]


def _apply(text: str) -> str:
    for old, rep in REPLACEMENTS:
        if old in text:
            text = text.replace(old, rep)
    return text


def replace_in_text_frame(tf):
    changed = False
    for p in tf.paragraphs:
        full = p.text
        new_full = _apply(full)
        if new_full != full:
            if p.runs:
                p.runs[0].text = new_full
                for r in p.runs[1:]:
                    r.text = ""
            else:
                p.text = new_full
            changed = True
            continue
        for run in p.runs:
            original = run.text
            new = _apply(original)
            if new != original:
                run.text = new
                changed = True
    return changed


def walk_shape(shape):
    total = 0
    if shape.has_text_frame:
        if replace_in_text_frame(shape.text_frame):
            total += 1
    if shape.has_table:
        for row in shape.table.rows:
            for cell in row.cells:
                if replace_in_text_frame(cell.text_frame):
                    total += 1
    if shape.shape_type == 6:  # GROUP
        for sh in shape.shapes:
            total += walk_shape(sh)
    return total


def main():
    shutil.copy2(SRC, OUT)
    prs = Presentation(str(OUT))
    n = 0
    for slide in prs.slides:
        for shape in slide.shapes:
            n += walk_shape(shape)
    prs.save(str(OUT))
    print(f"Saved: {OUT}")
    print(f"Updated text frames: {n}")


if __name__ == "__main__":
    main()
"""
기존 사진에 YOLO 인식 점수(%)를 그려 저장한다.
앱과 맞춤: Assets/best.onnx, 입력 640x640 stretch, 성공 기준 0.40, 박스 표시 0.35
"""
from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont
import onnxruntime as ort

ROOT = Path(__file__).resolve().parents[2]
MODEL = ROOT / "Assets/Models/Detection/best.onnx"
INPUT_DIR = Path(__file__).resolve().parent / "fixtures"
OUTPUT_DIR = ROOT / "output/model-evaluation"

LABELS = ["데이지", "민들레", "장미", "해바라기", "튤립"]
BOX_THRESHOLD = 0.35
SUCCESS_THRESHOLD = 0.40
NMS_IOU = 0.45
INPUT_SIZE = 640


def load_font(size: int) -> ImageFont.ImageFont:
    candidates = [
        Path(r"C:\Windows\Fonts\malgun.ttf"),
        Path(r"C:\Windows\Fonts\malgunbd.ttf"),
        ROOT / "Assets/Art/Fonts/Maplestory/Maplestory Bold.ttf",
    ]
    for path in candidates:
        if path.is_file():
            return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def iou(a, b) -> float:
    ax1, ay1, ax2, ay2 = a
    bx1, by1, bx2, by2 = b
    ix1, iy1 = max(ax1, bx1), max(ay1, by1)
    ix2, iy2 = min(ax2, bx2), min(ay2, by2)
    inter = max(0.0, ix2 - ix1) * max(0.0, iy2 - iy1)
    area_a = max(0.0, ax2 - ax1) * max(0.0, ay2 - ay1)
    area_b = max(0.0, bx2 - bx1) * max(0.0, by2 - by1)
    union = area_a + area_b - inter
    return inter / union if union > 0 else 0.0


def nms(dets: list[dict]) -> list[dict]:
    dets = sorted(dets, key=lambda d: d["score"], reverse=True)
    kept = []
    while dets:
        best = dets.pop(0)
        kept.append(best)
        dets = [d for d in dets if iou(best["xyxy"], d["xyxy"]) < NMS_IOU]
    return kept


def infer(session: ort.InferenceSession, image: Image.Image) -> list[dict]:
    w, h = image.size
    resized = image.convert("RGB").resize((INPUT_SIZE, INPUT_SIZE), Image.BILINEAR)
    arr = np.asarray(resized).astype(np.float32) / 255.0
    arr = np.transpose(arr, (2, 0, 1))[None, ...]

    out = session.run(None, {session.get_inputs()[0].name: arr})[0][0]  # (9, 8400)
    cx, cy, bw, bh = out[0], out[1], out[2], out[3]
    cls = out[4:]
    scores = cls.max(axis=0)
    classes = cls.argmax(axis=0)

    sx, sy = w / INPUT_SIZE, h / INPUT_SIZE
    dets = []
    for i in range(scores.shape[0]):
        score = float(scores[i])
        if score < BOX_THRESHOLD:
            continue
        x1 = (float(cx[i]) - float(bw[i]) / 2.0) * sx
        y1 = (float(cy[i]) - float(bh[i]) / 2.0) * sy
        x2 = (float(cx[i]) + float(bw[i]) / 2.0) * sx
        y2 = (float(cy[i]) + float(bh[i]) / 2.0) * sy
        class_id = int(classes[i])
        label = LABELS[class_id] if 0 <= class_id < len(LABELS) else f"class{class_id}"
        dets.append({"xyxy": (x1, y1, x2, y2), "score": score, "label": label})
    return nms(dets)


def draw(image: Image.Image, dets: list[dict], title: str) -> Image.Image:
    img = image.convert("RGB").copy()
    draw_im = ImageDraw.Draw(img)
    font = load_font(max(22, img.width // 40))
    small = load_font(max(18, img.width // 48))

    best = dets[0]["score"] if dets else 0.0
    passed = best >= SUCCESS_THRESHOLD
    banner = (
        f"{title}  |  최고 {best * 100:.1f}%  |  성공기준 {SUCCESS_THRESHOLD * 100:.0f}%  |  "
        f"{'성공' if passed else '실패(기준 미달)'}"
    )
    banner_h = int(font.size * 2.2)
    draw_im.rectangle((0, 0, img.width, banner_h), fill=(20, 70, 30) if passed else (90, 30, 30))
    draw_im.text((16, 10), banner, font=small, fill=(255, 255, 255))

    for det in dets:
        x1, y1, x2, y2 = det["xyxy"]
        color = (40, 180, 70) if det["score"] >= SUCCESS_THRESHOLD else (230, 160, 40)
        draw_im.rectangle((x1, y1, x2, y2), outline=color, width=max(3, img.width // 400))
        text = f"{det['label']}  {det['score'] * 100:.1f}%"
        tw, th = draw_im.textbbox((0, 0), text, font=font)[2:]
        ty = max(banner_h, y1 - th - 8)
        draw_im.rectangle((x1, ty, x1 + tw + 16, ty + th + 8), fill=color)
        draw_im.text((x1 + 8, ty + 2), text, font=font, fill=(255, 255, 255))

    if not dets:
        msg = f"박스 없음 (표시 기준 {BOX_THRESHOLD * 100:.0f}% 미만)"
        draw_im.text((16, banner_h + 16), msg, font=font, fill=(255, 80, 80))
    return img


def main() -> int:
    if not MODEL.is_file():
        print("모델 없음:", MODEL)
        return 1
    if not INPUT_DIR.is_dir():
        print("입력 폴더 없음:", INPUT_DIR)
        return 1

    OUTPUT_DIR.mkdir(parents=True, exist_ok=True)
    session = ort.InferenceSession(str(MODEL), providers=["CPUExecutionProvider"])
    images = sorted(
        [p for p in INPUT_DIR.iterdir() if p.suffix.lower() in {".jpg", ".jpeg", ".png"}]
    )
    if not images:
        print("이미지 없음:", INPUT_DIR)
        return 1

    summary_lines = [
        "파일\t최고점수\t판정\t검출",
        f"(박스 표시 {BOX_THRESHOLD:.2f} / 성공 {SUCCESS_THRESHOLD:.2f})",
    ]
    print(f"모델: {MODEL.name}  이미지 {len(images)}장")
    for path in images:
        img = Image.open(path)
        dets = infer(session, img)
        out = draw(img, dets, path.name)
        dest = OUTPUT_DIR / f"{path.stem}_score.jpg"
        out.save(dest, quality=92)
        best = dets[0]["score"] if dets else 0.0
        verdict = "성공" if dets and best >= SUCCESS_THRESHOLD else "실패"
        detail = ", ".join(f"{d['label']} {d['score']*100:.1f}%" for d in dets) or "-"
        summary_lines.append(f"{path.name}\t{best*100:.1f}%\t{verdict}\t{detail}")
        print(f"  {path.name}: {verdict}  {detail}  -> {dest.name}")

    (OUTPUT_DIR / "scores.txt").write_text("\n".join(summary_lines), encoding="utf-8")
    print("저장:", OUTPUT_DIR)
    return 0


if __name__ == "__main__":
    sys.exit(main())

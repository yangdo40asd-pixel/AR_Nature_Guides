"""YOLO 인식 여부 보드. 화면 비율 8:2 (가로:세로). 왼쪽 8 이미지, 오른쪽 2 결과."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "output/model-evaluation"
SRC = [
    ("KakaoTalk_20260904_102829135_score.jpg", "민들레", 45.6, True),
    ("KakaoTalk_20260904_102830415_score.jpg", "장미", 53.3, True),
    ("35341_51124_340_score.jpg", "장미", 56.1, True),
    ("5d1824b_score.jpg", "해바라기", 95.9, True),
]

W, H = 4000, 1000  # 8:2
LEFT_W = int(W * 0.8)
RIGHT_W = W - LEFT_W
PAD = 18


def font(size: int) -> ImageFont.ImageFont:
    path = Path(r"C:\Windows\Fonts\malgunbd.ttf")
    if not path.is_file():
        path = Path(r"C:\Windows\Fonts\malgun.ttf")
    if path.is_file():
        return ImageFont.truetype(str(path), size)
    return ImageFont.load_default()


def fit(im: Image.Image, box_w: int, box_h: int) -> Image.Image:
    im = im.convert("RGB")
    scale = min(box_w / im.width, box_h / im.height)
    nw, nh = max(1, int(im.width * scale)), max(1, int(im.height * scale))
    return im.resize((nw, nh), Image.LANCZOS)


def main() -> None:
    canvas = Image.new("RGB", (W, H), (18, 22, 20))
    draw = ImageDraw.Draw(canvas)
    title_f = font(36)
    body_f = font(28)
    small_f = font(22)

    n = len(SRC)
    cell_w = (LEFT_W - PAD * (n + 1)) // n
    cell_h = H - PAD * 2

    for i, (name, label, score, ok) in enumerate(SRC):
        path = OUT_DIR / name
        if not path.is_file():
            continue
        im = fit(Image.open(path), cell_w, cell_h - 44)
        x = PAD + i * (cell_w + PAD)
        y = PAD + 40
        canvas.paste(im, (x + (cell_w - im.width) // 2, y + (cell_h - 44 - im.height) // 2))
        status = "성공" if ok else "실패"
        color = (90, 210, 120) if ok else (230, 90, 90)
        draw.text((x + 8, PAD), f"{i + 1}. {label}  {score:.1f}%  {status}", font=small_f, fill=color)

    rx = LEFT_W
    draw.rectangle((rx, 0, W, H), fill=(28, 48, 34))
    draw.line((rx, 0, rx, H), fill=(90, 160, 100), width=4)
    draw.text((rx + 28, 36), "인식 여부", font=title_f, fill=(255, 255, 255))
    draw.text((rx + 28, 90), "성공 기준  40%", font=small_f, fill=(180, 210, 180))
    draw.text((rx + 28, 124), "박스 표시  35%", font=small_f, fill=(180, 210, 180))

    y = 180
    for i, (_, label, score, ok) in enumerate(SRC):
        status = "성공" if ok else "실패"
        color = (110, 220, 130) if ok else (240, 110, 110)
        draw.text((rx + 28, y), f"{i + 1}  {label}", font=body_f, fill=(240, 240, 240))
        draw.text((rx + 28, y + 40), f"{score:.1f}%   {status}", font=title_f, fill=color)
        y += 180

    dest = OUT_DIR / "YOLO_인식여부_8x2.png"
    canvas.save(dest, quality=95)
    dest_jpg = OUT_DIR / "YOLO_인식여부_8x2.jpg"
    canvas.save(dest_jpg, quality=92)
    print("saved", dest)
    print("saved", dest_jpg)


if __name__ == "__main__":
    main()

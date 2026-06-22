from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import textwrap
import math


W, H = 1920, 1080
OUT = Path("AR_Nature_Guides_Work_Structure_Flowchart_1920x1080.png")

BG = "#f7f8f2"
TEXT = "#1d2824"
MUTED = "#5d6962"
GREEN = "#2f7d5a"
GREEN_DARK = "#1f623f"
BLUE = "#4567b1"
TEAL = "#2c8279"
GOLD = "#a86f14"
PURPLE = "#7650b3"
RED = "#a34a3b"
WHITE = "#ffffff"
SHADOW = "#d8ddd4"


def font(size, bold=False):
    return ImageFont.truetype(f"C:/Windows/Fonts/{'arialbd.ttf' if bold else 'arial.ttf'}", size)


F_TITLE = font(42, True)
F_SUB = font(22)
F_HEAD = font(23, True)
F_BOX = font(24, True)
F_NOTE = font(17)
F_SMALL = font(18, True)


def size(draw, text, fnt):
    box = draw.textbbox((0, 0), text, font=fnt)
    return box[2] - box[0], box[3] - box[1]


def center_text(draw, rect, text, fnt, fill=TEXT, gap=6, wrap=20):
    x1, y1, x2, y2 = rect
    lines = []
    for raw in text.split("\n"):
        lines.extend(textwrap.wrap(raw, width=wrap) or [""])
    heights = [size(draw, line, fnt)[1] for line in lines]
    total_h = sum(heights) + gap * (len(lines) - 1)
    y = y1 + (y2 - y1 - total_h) / 2
    for line, h in zip(lines, heights):
        w, _ = size(draw, line, fnt)
        draw.text((x1 + (x2 - x1 - w) / 2, y), line, font=fnt, fill=fill)
        y += h + gap


def draw_note(draw, rect, title, note, title_wrap=16, note_wrap=24):
    x1, y1, x2, y2 = rect
    center_text(draw, (x1 + 16, y1 + 12, x2 - 16, y1 + 58), title, F_BOX, wrap=title_wrap)
    center_text(draw, (x1 + 18, y1 + 60, x2 - 18, y2 - 12), note, F_NOTE, fill=MUTED, gap=4, wrap=note_wrap)


def process(draw, rect, title, note, color):
    x1, y1, x2, y2 = rect
    draw.rounded_rectangle((x1 + 6, y1 + 8, x2 + 6, y2 + 8), radius=10, fill=SHADOW)
    draw.rounded_rectangle(rect, radius=8, fill=WHITE, outline=color, width=4)
    draw_note(draw, rect, title, note)


def terminal(draw, rect, title, color=GREEN):
    x1, y1, x2, y2 = rect
    draw.rounded_rectangle((x1 + 6, y1 + 8, x2 + 6, y2 + 8), radius=36, fill=SHADOW)
    draw.rounded_rectangle(rect, radius=36, fill=WHITE, outline=color, width=4)
    center_text(draw, rect, title, F_BOX, wrap=16)


def io(draw, rect, title, note, color):
    x1, y1, x2, y2 = rect
    slant = 26
    pts = [(x1 + slant, y1), (x2, y1), (x2 - slant, y2), (x1, y2)]
    draw.polygon([(x + 6, y + 8) for x, y in pts], fill=SHADOW)
    draw.polygon(pts, fill=WHITE)
    draw.line(pts + [pts[0]], fill=color, width=4)
    draw_note(draw, rect, title, note)


def decision(draw, center, wh, title, color):
    cx, cy = center
    w, h = wh
    pts = [(cx, cy - h / 2), (cx + w / 2, cy), (cx, cy + h / 2), (cx - w / 2, cy)]
    draw.polygon([(x + 6, y + 8) for x, y in pts], fill=SHADOW)
    draw.polygon(pts, fill=WHITE)
    draw.line(pts + [pts[0]], fill=color, width=4)
    center_text(draw, (cx - w / 2 + 24, cy - h / 2 + 18, cx + w / 2 - 24, cy + h / 2 - 18), title, F_BOX, wrap=12)


def document(draw, rect, title, note, color):
    x1, y1, x2, y2 = rect
    wave = 18
    pts = [(x1, y1), (x2, y1), (x2, y2 - wave), (x1 + (x2 - x1) * 0.62, y2 - 8), (x1, y2 - wave)]
    draw.polygon([(x + 6, y + 8) for x, y in pts], fill=SHADOW)
    draw.polygon(pts, fill=WHITE)
    draw.line(pts + [pts[0]], fill=color, width=4)
    draw_note(draw, (x1, y1, x2, y2 - 10), title, note)


def arrow_head(draw, p1, p2, color, width):
    draw.line((*p1, *p2), fill=color, width=width)
    angle = math.atan2(p2[1] - p1[1], p2[0] - p1[0])
    head = 18
    left = (p2[0] - head * math.cos(angle - math.pi / 7), p2[1] - head * math.sin(angle - math.pi / 7))
    right = (p2[0] - head * math.cos(angle + math.pi / 7), p2[1] - head * math.sin(angle + math.pi / 7))
    draw.polygon([p2, left, right], fill=color)


def arrow(draw, points, color=GREEN, width=5, label=None, label_pos=0.5):
    for a, b in zip(points[:-2], points[1:-1]):
        draw.line((*a, *b), fill=color, width=width)
    arrow_head(draw, points[-2], points[-1], color, width)
    if label:
        seg = max(0, min(len(points) - 2, round((len(points) - 2) * label_pos)))
        x = (points[seg][0] + points[seg + 1][0]) / 2
        y = (points[seg][1] + points[seg + 1][1]) / 2
        tw, th = size(draw, label, F_SMALL)
        draw.rounded_rectangle((x - tw / 2 - 10, y - th / 2 - 6, x + tw / 2 + 10, y + th / 2 + 6), radius=8, fill=BG)
        draw.text((x - tw / 2, y - th / 2), label, font=F_SMALL, fill=color)


def mid_right(r):
    return r[2], (r[1] + r[3]) / 2


def mid_left(r):
    return r[0], (r[1] + r[3]) / 2


def mid_top(r):
    return (r[0] + r[2]) / 2, r[1]


def mid_bottom(r):
    return (r[0] + r[2]) / 2, r[3]


def main():
    img = Image.new("RGB", (W, H), BG)
    draw = ImageDraw.Draw(img)

    draw.text((58, 34), "AR Nature Guides - Work Structure Flowchart", font=F_TITLE, fill=TEXT)
    draw.text(
        (60, 86),
        "Internal architecture flow: image acquisition, on-device vision, plant context, AI explanation, local persistence, and AR/UI output.",
        font=F_SUB,
        fill=MUTED,
    )

    # Area bands
    bands = [
        (54, 145, 1866, 460, "#e8f2dc", "MAIN IMAGE RECOGNITION PIPELINE"),
        (54, 500, 1866, 725, "#eef1ff", "AI EXPLANATION & OUTPUT PIPELINE"),
        (54, 765, 920, 980, "#fff4dc", "LOCAL DATA PIPELINE"),
        (1000, 765, 1866, 980, "#f2e9ff", "OPTIONAL VOICE QUESTION PIPELINE"),
    ]
    for x1, y1, x2, y2, fill, title in bands:
        draw.rounded_rectangle((x1, y1, x2, y2), radius=18, fill=fill, outline="#c8d1c4", width=2)
        draw.text((x1 + 24, y1 + 18), title, font=F_HEAD, fill=MUTED)

    # Main recognition row
    start = (78, 274, 286, 348)
    input_box = (340, 246, 570, 376)
    frame = (628, 246, 858, 376)
    yolo = (916, 246, 1146, 376)
    detected_c = (1298, 311)
    context = (1460, 246, 1690, 376)

    terminal(draw, start, "APP START")
    io(draw, input_box, "IMAGE INPUT", "AR camera frame or gallery photo", TEAL)
    process(draw, frame, "FRAME ACQUISITION", "ARFrameProvider / GalleryManager converts source into Texture2D", TEAL)
    process(draw, yolo, "YOLO VISION INFERENCE", "Unity Sentis runs the plant detection model", BLUE)
    decision(draw, detected_c, (210, 128), "PLANT\nDETECTED?", BLUE)
    process(draw, context, "PLANT CONTEXT", "Store current label, confidence, bounding box, and question context", GOLD)

    arrow(draw, [mid_right(start), mid_left(input_box)])
    arrow(draw, [mid_right(input_box), mid_left(frame)])
    arrow(draw, [mid_right(frame), mid_left(yolo)])
    arrow(draw, [mid_right(yolo), (1194, 311), (1194, 311), (detected_c[0] - 105, detected_c[1])])
    arrow(draw, [(detected_c[0] + 105, detected_c[1]), mid_left(context)], label="YES")
    arrow(draw, [(detected_c[0], detected_c[1] + 64), (1298, 430), (1840, 430), (1840, 515)], color=RED, label="NO: retry / feedback", label_pos=0.4)

    # AI and output row
    gemini = (190, 570, 454, 684)
    response = (566, 570, 830, 684)
    card = (942, 570, 1206, 684)
    ar_vis = (1320, 552, 1584, 666)
    result = (1648, 570, 1838, 684)

    process(draw, gemini, "GEMINI MANAGER", "Build prompt, request plant explanation, parse structured response", PURPLE)
    process(draw, response, "PLANT DATA OBJECT", "Scientific name, bloom season, traits, ecology, and child-friendly text", GOLD)
    document(draw, card, "PLANT INFO CARD", "Display generated plant explanation in the main UI", GREEN_DARK)
    process(draw, ar_vis, "AR VISUALIZER", "Render detection marker and optional AR flower object", GREEN_DARK)
    terminal(draw, result, "RESULT READY\n/ LOOP", GREEN_DARK)

    arrow(draw, [mid_bottom(context), (1575, 480), (322, 480), mid_top(gemini)], color=PURPLE)
    arrow(draw, [mid_right(gemini), mid_left(response)], color=PURPLE)
    arrow(draw, [mid_right(response), mid_left(card)], color=GREEN)
    arrow(draw, [mid_right(card), mid_left(ar_vis)], color=GREEN)
    arrow(draw, [mid_right(ar_vis), mid_left(result)], color=GREEN)
    arrow(draw, [(1840, 515), mid_right(result)], color=RED)

    # Local data row
    db = (170, 842, 440, 936)
    dict_ui = (590, 842, 860, 936)
    process(draw, db, "LOCAL DATABASE", "Save discovered plants and cached encyclopedia entries", GOLD)
    document(draw, dict_ui, "ENCYCLOPEDIA UI", "Refresh discovery list, slots, and completion status", GOLD)
    arrow(draw, [mid_bottom(response), (698, 752), mid_top(db)], color=GOLD)
    arrow(draw, [mid_right(db), mid_left(dict_ui)], color=GOLD)
    arrow(draw, [mid_right(dict_ui), (940, 889), (940, 1000), (1744, 1000), mid_bottom(result)], color=GOLD)

    # Voice row
    voice = (1050, 842, 1300, 936)
    stt = (1390, 842, 1590, 936)
    tts = (1640, 842, 1840, 936)
    io(draw, voice, "VOICE INPUT", "Optional spoken question about the detected plant", PURPLE)
    process(draw, stt, "STT MANAGER", "Convert speech into question text", PURPLE)
    process(draw, tts, "TTS MANAGER", "Read the generated answer aloud", PURPLE)
    arrow(draw, [mid_right(voice), mid_left(stt)], color=PURPLE)
    arrow(draw, [mid_right(stt), (1620, 889), (1620, 742), (322, 742), mid_bottom(gemini)], color=PURPLE)
    arrow(draw, [mid_bottom(response), (698, 748), (1740, 748), mid_top(tts)], color=PURPLE)
    arrow(draw, [mid_top(tts), (1740, 736), (1740, 704), mid_bottom(result)], color=PURPLE)

    # Legend
    legend = [
        ("Rounded", "start / loop"),
        ("Parallelogram", "input source"),
        ("Rectangle", "internal process"),
        ("Diamond", "decision"),
        ("Document", "display/output"),
    ]
    x = 60
    for shape, desc in legend:
        draw.text((x, 1018), f"{shape}: {desc}", font=F_NOTE, fill=MUTED)
        x += 350

    img.save(OUT, quality=95)
    print(OUT.resolve())


if __name__ == "__main__":
    main()

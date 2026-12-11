"""Generate the Unity sprites from the supplied art. Run with Pillow and OpenCV installed."""

import shutil
from pathlib import Path

import cv2
import numpy as np
from PIL import Image, ImageDraw


RAW = Path(__file__).resolve().parent
SPRITES = RAW.parent / "UnityProject" / "Assets" / "Art" / "Sprites"
BROWN = "#7B4A2D"
TEAL = "#275452"
SAGE = "#668D74"
CREAM = "#E7D6AC"
GOLD = "#D69F43"


def extract(sheet, bounds, output):
    image = sheet.crop(bounds).convert("RGBA")
    pixels = np.array(image)
    alpha = pixels[:, :, 3]
    if alpha.min() == 255:
        white = np.uint8(np.min(pixels[:, :, :3], axis=2) > 242)
        padded = cv2.copyMakeBorder(white, 1, 1, 1, 1, cv2.BORDER_CONSTANT, value=1)
        cv2.floodFill(padded, None, (0, 0), 2)
        alpha[padded[1:-1, 1:-1] == 2] = 0
    count, labels, stats, _ = cv2.connectedComponentsWithStats(np.uint8(alpha > 32), connectivity=8)
    if count < 2:
        raise ValueError(f"No sprite detected in {output}")
    largest = 1 + np.argmax(stats[1:, cv2.CC_STAT_AREA])
    silhouette = cv2.dilate(np.uint8(labels == largest), np.ones((5, 5), dtype=np.uint8))
    alpha[(silhouette == 0) | (alpha <= 8)] = 0
    image = Image.fromarray(pixels)
    image.crop(image.getbbox()).save(SPRITES / output)


def icon(name, polygons, strokes=()):
    image = Image.new("RGBA", (384, 384))
    draw = ImageDraw.Draw(image)
    for points, fill, outline in polygons:
        draw.polygon([(x * 3, y * 3) for x, y in points], fill=fill, outline=outline, width=9)
    for points, color, width in strokes:
        draw.line([(x * 3, y * 3) for x, y in points], fill=color, width=width * 3, joint="curve")
    image.resize((128, 128), Image.Resampling.LANCZOS).save(SPRITES / name)


def main():
    SPRITES.mkdir(parents=True, exist_ok=True)
    with Image.open(RAW / "character_parts.png") as sheet:
        width, height = sheet.size
        split = round(width * 0.61)
        extract(sheet, (0, 0, split + 5, height), "bird_rider_body.png")
        extract(sheet, (split - 7, 0, width, height), "bird_wing.png")
    with Image.open(RAW / "obstacles_sheet.png") as sheet:
        width, height = sheet.size
        extract(sheet, (0, 0, width // 2, height), "obstacle_top_starfruit.png")
        extract(sheet, (width // 2, 0, width, height), "obstacle_bottom_cliff.png")
    shutil.copyfile(RAW / "background_village.jpg", SPRITES / "background_village.jpg")

    icon("starfruit_item.png", [
        ([(63, 16), (70, 44), (105, 37), (90, 63), (110, 86), (76, 87),
          (65, 114), (52, 88), (20, 92), (37, 67), (20, 44), (52, 47)], GOLD, BROWN),
        ([(64, 59), (61, 31), (53, 53), (30, 49), (45, 65), (32, 81), (58, 74),
          (64, 99), (71, 74), (96, 81), (80, 63), (95, 45), (72, 53)], "#F4D685", None),
        ([(66, 22), (77, 9), (96, 13), (84, 27), (70, 29)], SAGE, TEAL),
    ])
    icon("gold_item.png", [
        ([(19, 76), (32, 45), (58, 28), (90, 33), (110, 64), (103, 90),
          (78, 104), (36, 98)], GOLD, BROWN),
        ([(24, 75), (49, 64), (83, 67), (105, 65), (99, 87), (77, 100), (38, 94)], "#A86E35", None),
        ([(34, 47), (59, 32), (88, 37), (80, 54), (52, 60)], "#F7DA83", None),
        ([(52, 60), (80, 54), (88, 37), (105, 64), (81, 68)], "#EAB856", None),
    ], [([(82, 18), (82, 37)], CREAM, 3), ([(73, 27), (92, 27)], CREAM, 3)])
    icon("bag_icon.png", [
        ([(44, 41), (35, 21), (46, 15), (61, 20), (75, 15), (92, 22), (83, 43),
          (96, 62), (103, 82), (100, 100), (83, 112), (46, 112), (27, 101),
          (23, 81), (31, 58)], CREAM, BROWN),
        ([(83, 50), (96, 72), (98, 92), (91, 103), (81, 107), (47, 107),
          (34, 100), (55, 99), (72, 88)], "#C3A878", None),
        ([(60, 58), (82, 62), (80, 88), (59, 84), (56, 69)], GOLD, BROWN),
    ], [([(42, 42), (84, 43), (67, 49), (62, 60)], BROWN, 4)])

    icon("feather_fx.png", [
        ([(31, 109), (45, 82), (45, 57), (60, 35), (78, 21), (104, 15),
          (98, 41), (89, 61), (73, 81), (51, 89)], "white", None),
    ], [([(28, 113), (52, 82), (84, 40)], "white", 6)])
    icon("sparkle_fx.png", [
        ([(64, 8), (77, 49), (120, 64), (78, 77), (64, 120), (50, 77),
          (8, 64), (49, 49)], "white", None),
    ])
    dots = Image.new("RGBA", (96, 96))
    ImageDraw.Draw(dots).ellipse((3, 3, 92, 92), fill="white")
    dots.resize((32, 32), Image.Resampling.LANCZOS).save(SPRITES / "hand_joint.png")


if __name__ == "__main__":
    main()

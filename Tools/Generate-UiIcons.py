"""Draws the white, tintable UI icons used by the UI Toolkit theme.

Run from the project root: python Tools/Generate-UiIcons.py [output-directory]
Requires Pillow. Icons are 64x64 white glyphs with alpha; USS recolours them with -unity-background-image-tint-color.
"""
import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw

GRID = 64
SCALE = 8
WHITE = (255, 255, 255, 255)
CLEAR = (0, 0, 0, 0)
OUTPUT = Path(sys.argv[1]) if len(sys.argv) > 1 else (
    Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "UI" / "Icons"
)


class Canvas:
    def __init__(self):
        self.image = Image.new("RGBA", (GRID * SCALE, GRID * SCALE), CLEAR)
        self.draw = ImageDraw.Draw(self.image)

    @staticmethod
    def s(value):
        return value * SCALE

    def box(self, x0, y0, x1, y1):
        return [self.s(x0), self.s(y0), self.s(x1), self.s(y1)]

    def dot(self, x, y, r, color=WHITE):
        self.draw.ellipse(self.box(x - r, y - r, x + r, y + r), fill=color)

    def line(self, points, width=5, color=WHITE, close=False):
        pairs = list(zip(points, points[1:] + ([points[0]] if close else [])))
        for a, b in pairs:
            self.draw.line([self.s(a[0]), self.s(a[1]), self.s(b[0]), self.s(b[1])], fill=color, width=round(width * SCALE))
        for point in points:
            self.dot(point[0], point[1], width / 2, color)

    def ring(self, x, y, r, width=5, color=WHITE):
        self.draw.ellipse(self.box(x - r, y - r, x + r, y + r), outline=color, width=round(width * SCALE))

    def disc(self, x, y, r, color=WHITE):
        self.dot(x, y, r, color)

    def rrect(self, x0, y0, x1, y1, radius, width=5, fill=False, color=WHITE):
        if fill:
            self.draw.rounded_rectangle(self.box(x0, y0, x1, y1), radius=self.s(radius), fill=color)
        else:
            self.draw.rounded_rectangle(
                self.box(x0, y0, x1, y1), radius=self.s(radius), outline=color, width=round(width * SCALE)
            )

    def arc(self, x, y, r, start, end, width=5, color=WHITE):
        self.draw.arc(self.box(x - r, y - r, x + r, y + r), start, end, fill=color, width=round(width * SCALE))
        for angle in (start, end):
            self.dot(x + r * math.cos(math.radians(angle)), y + r * math.sin(math.radians(angle)), width / 2, color)

    def polygon(self, points, color=WHITE):
        self.draw.polygon([(self.s(px), self.s(py)) for px, py in points], fill=color)

    def save(self, name):
        OUTPUT.mkdir(parents=True, exist_ok=True)
        self.image.resize((GRID, GRID), Image.LANCZOS).save(OUTPUT / f"{name}.png")


def arrow_head(c, cx, cy, r, angle, size=9):
    a = math.radians(angle)
    tip = (cx + r * math.cos(a) - size * math.sin(a) * 0.9, cy + r * math.sin(a) + size * math.cos(a) * 0.9)
    base = (cx + r * math.cos(a), cy + r * math.sin(a))
    normal = (math.cos(a), math.sin(a))
    c.polygon([
        (base[0] + normal[0] * size * 0.8, base[1] + normal[1] * size * 0.8),
        (base[0] - normal[0] * size * 0.8, base[1] - normal[1] * size * 0.8),
        tip,
    ])


def orders():
    c = Canvas()
    c.rrect(13, 12, 51, 57, 7)
    c.rrect(23, 6, 41, 18, 4, fill=True)
    c.line([(22, 31), (42, 31)], 4)
    c.line([(22, 41), (42, 41)], 4)
    c.line([(22, 50), (33, 50)], 4)
    c.save("orders")


def team():
    c = Canvas()
    c.disc(43, 22, 7.5)
    c.draw.pieslice(c.box(29, 33, 59, 63), 180, 360, fill=WHITE)
    c.disc(24, 25, 12.5, CLEAR)
    c.draw.pieslice(c.box(7, 37, 41, 79), 180, 360, fill=CLEAR)
    c.disc(24, 25, 9.5)
    c.draw.pieslice(c.box(9, 39, 39, 77), 180, 360, fill=WHITE)
    c.save("team")


def build():
    c = Canvas()
    hexagon = [(32, 6), (56, 19), (56, 45), (32, 58), (8, 45), (8, 19)]
    c.line(hexagon, 5, close=True)
    c.line([(8, 19), (32, 32), (56, 19)], 5)
    c.line([(32, 32), (32, 58)], 5)
    c.save("build")


def platform():
    c = Canvas()
    c.line([(32, 8), (57, 20), (32, 32), (7, 20)], 5, close=True)
    c.line([(7, 32), (32, 44), (57, 32)], 5)
    c.line([(7, 44), (32, 56), (57, 44)], 5)
    c.save("platform")


def operations():
    c = Canvas()
    for y, knob in ((16, 40), (32, 22), (48, 44)):
        c.line([(8, y), (56, y)], 4)
        c.disc(knob, y, 7.5)
        c.disc(knob, y, 3.2, CLEAR)
    c.save("operations")


def city():
    c = Canvas()
    c.rrect(9, 28, 30, 57, 3, 5)
    c.rrect(28, 9, 55, 57, 3, 5)
    for x, y in ((36, 18), (46, 18), (36, 29), (46, 29), (36, 40), (46, 40)):
        c.rrect(x - 2.2, y - 2.2, x + 2.2, y + 2.2, 1, fill=True)
    for x, y in ((15, 37), (22, 37), (15, 47), (22, 47)):
        c.rrect(x - 2, y - 2, x + 2, y + 2, 1, fill=True)
    c.save("city")


def coin():
    c = Canvas()
    c.disc(32, 32, 27)
    c.ring(32, 32, 17.5, 4, CLEAR)
    c.save("coin")


def star():
    c = Canvas()
    points = []
    for index in range(10):
        radius = 28 if index % 2 == 0 else 12.5
        angle = math.radians(-90 + index * 36)
        points.append((32 + radius * math.cos(angle), 33 + radius * math.sin(angle)))
    c.polygon(points)
    c.line(points, 5, close=True)
    c.save("star")


def warning():
    c = Canvas()
    c.line([(32, 9), (57, 53), (7, 53)], 5.5, close=True)
    c.line([(32, 24), (32, 37)], 5)
    c.disc(32, 45, 3.2)
    c.save("warning")


def person():
    c = Canvas()
    c.disc(32, 21, 10.5)
    c.draw.pieslice(c.box(11, 36, 53, 78), 180, 360, fill=WHITE)
    c.save("person")


def clock():
    c = Canvas()
    c.ring(32, 32, 25, 5)
    c.line([(32, 17), (32, 32), (42, 38)], 5)
    c.save("clock")


def plus():
    c = Canvas()
    c.line([(32, 12), (32, 52)], 6.5)
    c.line([(12, 32), (52, 32)], 6.5)
    c.save("plus")


def minus():
    c = Canvas()
    c.line([(12, 32), (52, 32)], 6.5)
    c.save("minus")


def recenter():
    c = Canvas()
    c.ring(32, 32, 13, 5)
    c.disc(32, 32, 3.5)
    for a, b in (((32, 5), (32, 15)), ((32, 49), (32, 59)), ((5, 32), (15, 32)), ((49, 32), (59, 32))):
        c.line([a, b], 5)
    c.save("recenter")


def help_icon():
    c = Canvas()
    c.ring(32, 32, 26, 5)
    c.arc(32, 26, 9, 180, 450, 5)
    c.line([(32, 35), (32, 40)], 5)
    c.disc(32, 48, 3.4)
    c.save("help")


def globe():
    c = Canvas()
    c.ring(32, 32, 25, 4.5)
    c.draw.ellipse(c.box(20, 7, 44, 57), outline=WHITE, width=round(4 * SCALE))
    c.line([(7, 32), (57, 32)], 4)
    c.save("globe")


def check():
    c = Canvas()
    c.line([(14, 34), (27, 47), (51, 19)], 7.5)
    c.save("check")


def circle():
    c = Canvas()
    c.ring(32, 32, 22, 5)
    c.save("circle")


def check_circle():
    c = Canvas()
    c.disc(32, 32, 26)
    c.line([(20, 33), (29, 42), (45, 23)], 6, CLEAR)
    c.save("check-circle")


def lock():
    c = Canvas()
    c.arc(32, 26, 12, 180, 360, 6)
    c.line([(20, 26), (20, 31)], 6)
    c.line([(44, 26), (44, 31)], 6)
    c.rrect(13, 29, 51, 57, 7, fill=True)
    c.disc(32, 41, 4.4, CLEAR)
    c.line([(32, 41), (32, 49)], 4.4, CLEAR)
    c.save("lock")


def pin():
    c = Canvas()
    c.disc(32, 26, 18)
    c.polygon([(16.5, 33), (47.5, 33), (32, 59)])
    c.disc(32, 26, 7, CLEAR)
    c.save("pin")


def flask():
    c = Canvas()
    c.line([(25, 8), (39, 8)], 5)
    c.line([(27, 8), (27, 26), (11, 53), (53, 53), (37, 26), (37, 8)], 5, close=False)
    c.line([(18, 42), (46, 42)], 4)
    c.save("flask")


def recycle():
    c = Canvas()
    c.arc(32, 32, 20, 200, 335, 5.5)
    arrow_head(c, 32, 32, 20, 335)
    c.arc(32, 32, 20, 20, 155, 5.5)
    arrow_head(c, 32, 32, 20, 155)
    c.save("recycle")


def mail():
    c = Canvas()
    c.rrect(7, 14, 57, 50, 7, 5)
    c.line([(10, 19), (32, 36), (54, 19)], 5)
    c.save("mail")


def headset():
    c = Canvas()
    c.arc(32, 32, 20, 180, 360, 5.5)
    c.rrect(8, 31, 18, 47, 4, fill=True)
    c.rrect(46, 31, 56, 47, 4, fill=True)
    c.arc(32, 46, 14, 20, 100, 4)
    c.save("headset")


def trend():
    c = Canvas()
    c.line([(8, 46), (23, 30), (33, 38), (55, 14)], 5.5)
    c.line([(40, 14), (55, 14), (55, 29)], 5.5)
    c.save("trend")


def bolt():
    c = Canvas()
    c.polygon([(36, 5), (13, 36), (29, 36), (25, 59), (51, 25), (34, 25)])
    c.save("bolt")


def furn_desk():
    c = Canvas()
    c.rrect(17, 9, 47, 29, 3, 4.5)
    c.line([(32, 29), (32, 35)], 4.5)
    c.rrect(5, 35, 59, 42, 2, fill=True)
    c.line([(10, 42), (10, 58)], 5)
    c.line([(54, 42), (54, 58)], 5)
    c.save("furn-desk")


def furn_qa():
    c = Canvas()
    c.rrect(9, 7, 55, 39, 4, 4.5)
    c.line([(20, 23), (28, 31), (44, 15)], 5)
    c.line([(32, 39), (32, 52)], 5)
    c.line([(18, 56), (46, 56)], 5)
    c.save("furn-qa")


def furn_meeting():
    c = Canvas()
    c.draw.ellipse(c.box(10, 22, 54, 42), fill=WHITE)
    for x, y in ((32, 10), (32, 54), (5, 32), (59, 32)):
        c.disc(x, y, 5)
    c.save("furn-meeting")


def furn_kitchen():
    c = Canvas()
    c.rrect(8, 26, 48, 54, 7, 5)
    c.arc(50, 38, 8, 270, 90, 4.5)
    c.line([(18, 6), (18, 18)], 4)
    c.line([(28, 9), (28, 20)], 4)
    c.line([(38, 6), (38, 18)], 4)
    c.save("furn-kitchen")


def furn_support():
    c = Canvas()
    c.arc(32, 30, 19, 180, 360, 5)
    c.rrect(9, 29, 19, 45, 4, fill=True)
    c.rrect(45, 29, 55, 45, 4, fill=True)
    c.arc(32, 44, 13, 20, 100, 4)
    c.rrect(6, 52, 58, 58, 2, fill=True)
    c.save("furn-support")


def furn_partition():
    c = Canvas()
    for x in (8, 26, 44):
        c.rrect(x, 10, x + 12, 50, 3, fill=True)
    c.line([(6, 56), (58, 56)], 4)
    c.save("furn-partition")


def furn_board():
    c = Canvas()
    c.rrect(6, 8, 58, 44, 4, 4.5)
    c.rrect(13, 15, 25, 25, 1.5, fill=True)
    c.rrect(29, 15, 41, 25, 1.5, fill=True)
    c.rrect(13, 30, 25, 38, 1.5, fill=True)
    c.line([(20, 44), (13, 58)], 4.5)
    c.line([(44, 44), (51, 58)], 4.5)
    c.save("furn-board")


def furn_booth():
    c = Canvas()
    c.draw.pieslice(c.box(10, 6, 54, 50), 180, 360, fill=WHITE)
    c.rrect(10, 26, 54, 58, 3, fill=True)
    c.rrect(19, 29, 45, 56, 10, fill=True, color=CLEAR)
    c.disc(32, 41, 4.5)
    c.save("furn-booth")


def furn_rack():
    c = Canvas()
    c.rrect(13, 5, 51, 59, 4, 4.5)
    for y in (17, 31, 45):
        c.line([(20, y), (35, y)], 4)
        c.disc(43, y, 2.8)
    c.save("furn-rack")


def furn_archive():
    c = Canvas()
    c.rrect(9, 6, 55, 58, 4, 4.5)
    c.line([(9, 32), (55, 32)], 4.5)
    c.line([(25, 19), (39, 19)], 4.5)
    c.line([(25, 45), (39, 45)], 4.5)
    c.save("furn-archive")


def furn_coffee():
    c = Canvas()
    c.rrect(14, 18, 44, 46, 5, fill=True)
    c.arc(45, 31, 8, 270, 90, 4.5)
    c.line([(8, 52), (54, 52)], 4.5)
    c.line([(22, 6), (22, 12)], 4)
    c.line([(32, 4), (32, 12)], 4)
    c.save("furn-coffee")


def furn_counter():
    c = Canvas()
    c.disc(32, 13, 7)
    c.draw.pieslice(c.box(18, 20, 46, 46), 180, 360, fill=WHITE)
    c.rrect(5, 34, 59, 58, 4, fill=True)
    c.line([(14, 46), (50, 46)], 3.5, CLEAR)
    c.save("furn-counter")


def furn_workstation():
    c = Canvas()
    c.rrect(4, 9, 30, 29, 3, 4.5)
    c.rrect(34, 9, 60, 29, 3, 4.5)
    c.line([(17, 29), (17, 35)], 4)
    c.line([(47, 29), (47, 35)], 4)
    c.rrect(5, 35, 59, 42, 2, fill=True)
    c.line([(10, 42), (10, 58)], 5)
    c.line([(54, 42), (54, 58)], 5)
    c.save("furn-workstation")


def furn_sofa():
    c = Canvas()
    c.rrect(12, 14, 52, 34, 6, fill=True)
    c.rrect(4, 26, 16, 50, 5, fill=True)
    c.rrect(48, 26, 60, 50, 5, fill=True)
    c.rrect(12, 36, 52, 50, 3, fill=True)
    c.line([(32, 37), (32, 49)], 3, CLEAR)
    c.line([(10, 50), (10, 57)], 4.5)
    c.line([(54, 50), (54, 57)], 4.5)
    c.save("furn-sofa")


def furn_plant():
    c = Canvas()
    c.draw.polygon([(18, 40), (46, 40), (42, 59), (22, 59)], fill=WHITE)
    c.line([(32, 40), (32, 22)], 4)
    c.draw.ellipse(c.box(10, 8, 32, 26), fill=WHITE)
    c.draw.ellipse(c.box(32, 14, 54, 32), fill=WHITE)
    c.draw.ellipse(c.box(24, 2, 40, 18), fill=WHITE)
    c.save("furn-plant")


def furn_training():
    c = Canvas()
    c.draw.polygon([(32, 6), (60, 18), (32, 30), (4, 18)], fill=WHITE)
    c.line([(16, 24), (16, 38)], 4.5)
    c.line([(48, 24), (48, 38)], 4.5)
    c.arc(32, 36, 16, 0, 180, 4.5)
    c.line([(56, 19), (56, 40)], 3.5)
    c.disc(56, 44, 4)
    c.save("furn-training")


ICONS = [
    orders, team, build, platform, operations, city, coin, star, warning, person, clock, plus, minus, recenter,
    help_icon, globe, check, circle, check_circle, lock, pin, flask, recycle, mail, headset,
    trend, bolt, furn_desk, furn_qa, furn_meeting, furn_kitchen, furn_support, furn_partition, furn_board,
    furn_booth, furn_rack, furn_archive, furn_coffee, furn_counter,
    furn_workstation, furn_sofa, furn_plant, furn_training,
]

if __name__ == "__main__":
    for icon in ICONS:
        icon()
    print(f"Wrote {len(ICONS)} icons to {OUTPUT}")

"""Мінімальна бібліотека для малювання діаграм (SVG -> PNG).

Діаграми IDEF0 / IDEF3 / DFD будуються з явно заданими координатами,
щоб повторити вигляд діаграм BPwin (AllFusion Process Modeler).
"""
import math
from xml.sax.saxutils import escape

import cairosvg
from PIL import ImageFont

FONT_FILE = "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf"
FONT_FILE_B = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
FAMILY = "Liberation Sans, Arial, sans-serif"
_fonts = {}


def _font(size, bold=False):
    key = (size, bold)
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(FONT_FILE_B if bold else FONT_FILE, size)
    return _fonts[key]


def text_width(s, size, bold=False):
    return _font(size, bold).getlength(s)


def wrap(text, size, maxw, bold=False):
    lines = []
    for para in text.split("\n"):
        cur = ""
        for word in para.split(" "):
            cand = word if not cur else cur + " " + word
            if text_width(cand, size, bold) <= maxw or not cur:
                cur = cand
            else:
                lines.append(cur)
                cur = word
        lines.append(cur)
    return lines


class SVG:
    def __init__(self, w, h, bg="white"):
        self.w, self.h = w, h
        self.items = []
        self.rect(0, 0, w, h, fill=bg, stroke="none")

    # ---------- примітиви ----------
    def raw(self, s):
        self.items.append(s)

    def rect(self, x, y, w, h, fill="white", stroke="black", sw=1.5, rx=0, dash=None):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.raw(f'<rect x="{x:.1f}" y="{y:.1f}" width="{w:.1f}" height="{h:.1f}" rx="{rx}" '
                 f'fill="{fill}" stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def line(self, x1, y1, x2, y2, stroke="black", sw=1.3, dash=None):
        d = f' stroke-dasharray="{dash}"' if dash else ""
        self.raw(f'<line x1="{x1:.1f}" y1="{y1:.1f}" x2="{x2:.1f}" y2="{y2:.1f}" '
                 f'stroke="{stroke}" stroke-width="{sw}"{d}/>')

    def polygon(self, pts, fill="black", stroke="black", sw=1.0):
        p = " ".join(f"{x:.1f},{y:.1f}" for x, y in pts)
        self.raw(f'<polygon points="{p}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')

    def circle(self, cx, cy, r, fill="white", stroke="black", sw=1.3):
        self.raw(f'<circle cx="{cx:.1f}" cy="{cy:.1f}" r="{r}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}"/>')

    def text(self, x, y, s, size=13, anchor="middle", bold=False, italic=False, color="black", bg=None):
        if bg:
            w = text_width(s, size, bold)
            x0 = {"start": x, "middle": x - w / 2, "end": x - w}[anchor]
            self.rect(x0 - 2, y - size * 0.85, w + 4, size * 1.15, fill=bg, stroke="none", sw=0)
        fw = ' font-weight="bold"' if bold else ""
        fs = ' font-style="italic"' if italic else ""
        self.raw(f'<text x="{x:.1f}" y="{y:.1f}" font-family="{FAMILY}" font-size="{size}" '
                 f'text-anchor="{anchor}" fill="{color}"{fw}{fs}>{escape(s)}</text>')

    def mtext(self, cx, cy, s, size=13, maxw=150, anchor="middle", bold=False, bg=None, lh=1.18, italic=False):
        """Багаторядковий текст, центрований по вертикалі відносно cy."""
        lines = wrap(s, size, maxw, bold)
        total = len(lines) * size * lh
        y = cy - total / 2 + size * 0.85
        for ln in lines:
            self.text(cx, y, ln, size, anchor, bold, italic, bg=bg)
            y += size * lh
        return lines

    # ---------- стрілки ----------
    def arrowhead(self, x1, y1, x2, y2, size=9, fill="black"):
        ang = math.atan2(y2 - y1, x2 - x1)
        a1, a2 = ang + math.radians(160), ang - math.radians(160)
        self.polygon([(x2, y2), (x2 + size * math.cos(a1), y2 + size * math.sin(a1)),
                      (x2 + size * math.cos(a2), y2 + size * math.sin(a2))], fill=fill, stroke=fill)

    def path(self, pts, end=True, start=False, dash=None, sw=1.3, stroke="black", double_end=False, radius=6):
        """Ламана з округленими кутами (як у BPwin) і наконечниками."""
        d = f"M {pts[0][0]:.1f} {pts[0][1]:.1f} "
        for i in range(1, len(pts) - 1):
            (x0, y0), (x1, y1), (x2, y2) = pts[i - 1], pts[i], pts[i + 1]
            l1 = math.hypot(x1 - x0, y1 - y0)
            l2 = math.hypot(x2 - x1, y2 - y1)
            r = min(radius, l1 / 2, l2 / 2)
            if l1 == 0 or l2 == 0:
                continue
            ax, ay = x1 - (x1 - x0) / l1 * r, y1 - (y1 - y0) / l1 * r
            bx, by = x1 + (x2 - x1) / l2 * r, y1 + (y2 - y1) / l2 * r
            d += f"L {ax:.1f} {ay:.1f} Q {x1:.1f} {y1:.1f} {bx:.1f} {by:.1f} "
        d += f"L {pts[-1][0]:.1f} {pts[-1][1]:.1f}"
        da = f' stroke-dasharray="{dash}"' if dash else ""
        self.raw(f'<path d="{d}" fill="none" stroke="{stroke}" stroke-width="{sw}"{da}/>')
        if end:
            self.arrowhead(*pts[-2], *pts[-1], fill=stroke)
            if double_end:
                (xa, ya), (xb, yb) = pts[-2], pts[-1]
                L = math.hypot(xb - xa, yb - ya)
                self.arrowhead(xa, ya, xb - (xb - xa) / L * 8, yb - (yb - ya) / L * 8, fill=stroke)
        if start:
            self.arrowhead(*pts[1], *pts[0], fill=stroke)

    def tunnel(self, x, y, horizontal=True):
        """Знак тунелювання – квадратні дужки навколо кінця стрілки."""
        if horizontal:
            self.text(x, y + 5, "(   )", 14, "middle")
        else:
            self.text(x, y + 5, "(   )", 14, "middle")

    # ---------- збереження ----------
    def svg(self):
        return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{self.w}" height="{self.h}" '
                f'viewBox="0 0 {self.w} {self.h}">' + "\n".join(self.items) + "</svg>")

    def save(self, png_path, scale=2.0):
        svg = self.svg()
        cairosvg.svg2png(bytestring=svg.encode("utf-8"), write_to=png_path, scale=scale)
        return png_path


# ---------------------------------------------------------------------------
#  Рамка діаграми у стилі BPwin
# ---------------------------------------------------------------------------
def bpwin_frame(s, node, title, number, author="Панасюк М.М.", project="Продаж туристичного продукту",
                header=True):
    W, H = s.w, s.h
    s.rect(4, 4, W - 8, H - 8, fill="none", stroke="black", sw=1.5)
    if header:
        hh = 46
        s.line(4, 4 + hh, W - 4, 4 + hh, sw=1.2)
        cols = [4, 150, 470, 640, 780, W - 4]
        for c in cols[1:-1]:
            s.line(c, 4, c, 4 + hh, sw=1)
        s.text(10, 20, "USED AT:", 9, "start")
        s.text(156, 20, f"AUTHOR: {author}", 9, "start")
        s.text(156, 38, f"PROJECT: {project}", 9, "start")
        s.text(476, 20, "DATE: 30.11.2026", 9, "start")
        s.text(476, 38, "REV:  1", 9, "start")
        s.text(646, 20, "■ WORKING", 9, "start")
        s.text(646, 31, "□ DRAFT", 9, "start")
        s.text(646, 42, "□ RECOMMENDED", 9, "start")
        s.text(786, 20, "READER     DATE", 9, "start")
        s.text(786, 38, "CONTEXT:", 9, "start")
    fh = 30
    s.line(4, H - 4 - fh, W - 4, H - 4 - fh, sw=1.2)
    s.line(160, H - 4 - fh, 160, H - 4, sw=1)
    s.line(W - 180, H - 4 - fh, W - 180, H - 4, sw=1)
    s.text(10, H - 22, "NODE:", 9, "start")
    s.text(85, H - 14, node, 14, "middle", bold=True)
    s.text(166, H - 22, "TITLE:", 9, "start")
    s.text((160 + W - 180) / 2, H - 13, title, 14, "middle", bold=True)
    s.text(W - 174, H - 22, "NUMBER:", 9, "start")
    s.text(W - 90, H - 13, number, 14, "middle", bold=True)

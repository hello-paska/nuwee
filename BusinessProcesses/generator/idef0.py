"""Помічники для діаграм IDEF0 (функціональні блоки, ICOM-стрілки)."""
from svgkit import SVG, bpwin_frame


class Block:
    def __init__(self, x, y, w, h, name, num):
        self.x, self.y, self.w, self.h, self.name, self.num = x, y, w, h, name, num

    # точки на сторонах: frac 0..1
    def L(self, f=0.5):
        return (self.x, self.y + self.h * f)

    def R(self, f=0.5):
        return (self.x + self.w, self.y + self.h * f)

    def T(self, f=0.5):
        return (self.x + self.w * f, self.y)

    def B(self, f=0.5):
        return (self.x + self.w * f, self.y + self.h)


class IDEF0:
    def __init__(self, w, h, node, title, number, **kw):
        self.s = SVG(w, h)
        bpwin_frame(self.s, node, title, number, **kw)
        self.blocks = {}

    def block(self, key, x, y, w, h, name, num, decomposed=True, cost=None, size=14):
        s = self.s
        s.rect(x, y, w, h, fill="#ffffff", stroke="black", sw=2)
        s.mtext(x + w / 2, y + h / 2 - 4, name, size, w - 16)
        s.text(x + w - 6, y + h - 6, num, 12, "end", bold=True)
        if not decomposed:  # діагональна риска – декомпозицію не виконано
            s.line(x, y + 12, x + 12, y, sw=1.3)
        if cost is not None:
            s.text(x + 6, y + h - 6, cost, 11, "start")
        b = Block(x, y, w, h, name, num)
        self.blocks[key] = b
        return b

    def arrow(self, pts, label=None, lx=None, ly=None, anchor="start", size=12, maxw=150,
              tunnel_start=False, tunnel_end=False, icom=None, icom_pos=None):
        s = self.s
        s.path(pts)
        if label:
            if lx is None:
                lx, ly = pts[0][0] + 6, pts[0][1] - 6
            lines = s.mtext(lx, ly, label, size, maxw, anchor=anchor, bg="white")
        if icom:
            ix, iy = icom_pos if icom_pos else (pts[0][0] + 4, pts[0][1] + 14)
            s.text(ix, iy, icom, 10, "start", bold=True, color="#333")
        if tunnel_start:
            self._tunnel(pts[0], pts[1])
        if tunnel_end:
            self._tunnel(pts[-1], pts[-2])

    def _tunnel(self, p, q):
        """Квадратні (круглі у BPwin) дужки навколо кінця стрілки – знак тунелювання."""
        x, y = p
        if abs(p[1] - q[1]) < 1:  # горизонтальна
            c = x + (14 if q[0] > x else -14)
            self.s.text(c - 8, y + 5, "(", 15, "middle")
            self.s.text(c + 8, y + 5, ")", 15, "middle")
        else:
            c = y + (14 if q[1] > y else -14)
            self.s.text(x - 8, c + 5, "(", 15, "middle")
            self.s.text(x + 8, c + 5, ")", 15, "middle")

    def branch(self, start, bus_y, targets, label=None, lx=None, ly=None, anchor="start", maxw=150,
               icom=None, up=True, sublabels=None):
        """Гранична стрілка механізму/управління, що розгалужується на кілька блоків.

        start – точка на межі діаграми; bus_y – рівень горизонтальної шини;
        targets – список точок входу у блоки (низ або верх блоків).
        """
        s = self.s
        sx, sy = start
        s.path([(sx, sy), (sx, bus_y)], end=False)
        xs = [t[0] for t in targets] + [sx]
        for i, t in enumerate(targets):
            tx, ty = t
            if abs(tx - sx) < 1:
                s.path([(sx, bus_y), (tx, ty)])
            else:
                s.path([(sx, bus_y), (tx, bus_y), (tx, ty)], radius=8)
            if sublabels and sublabels[i]:
                stx, sty, sl = sublabels[i]
                s.mtext(stx, sty, sl, 11, 120, anchor="start", bg="white")
        if label:
            if lx is None:
                lx, ly = sx + 6, sy - 14 if up else sy + 14
            s.mtext(lx, ly, label, 12, maxw, anchor=anchor, bg="white")
        if icom:
            if anchor == "end":
                s.text(sx + 4, sy - 4 if up else sy + 14, icom, 10, "start", bold=True, color="#333")
            else:
                s.text(sx - 4, sy - 4 if up else sy + 14, icom, 10, "end", bold=True, color="#333")

    def note(self, x, y, w, text, size=12):
        lines = self.s.mtext(x + w / 2, y, text, size, w - 12)
        h = len(lines) * size * 1.18 + 12
        self.s.rect(x, y - h / 2, w, h, fill="none", stroke="black", sw=1)

    def save(self, path):
        return self.s.save(path)

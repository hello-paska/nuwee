"""ЛР3: IDEF3-модель (контекстна діаграма, декомпозиції з перехрестями, Swim Lane)."""
import os
from svgkit import SVG, bpwin_frame

UW, UH = 124, 74   # розмір одиниці роботи (UOW)


class IDEF3:
    def __init__(self, w, h, node, title, number):
        self.s = SVG(w, h)
        bpwin_frame(self.s, node, title, number)
        self.o = {}

    def uow(self, key, x, y, name, num, w=UW, h=UH, size=12):
        s = self.s
        s.rect(x, y, w, h, fill="#ffffff", stroke="black", sw=1.8)
        s.line(x, y + h - 18, x + w, y + h - 18, sw=1)
        s.line(x + w / 2, y + h - 18, x + w / 2, y + h, sw=1)
        s.mtext(x + w / 2, y + (h - 18) / 2, name, size, w - 10)
        s.text(x + 5, y + h - 5, num, 11, "start", True)
        self.o[key] = (x, y, w, h)

    def junction(self, key, cx, cy, kind, num, sync=False):
        """kind: 'X' – виключне АБО, 'O' – АБО, '&' – І. sync – синхронне перехрестя."""
        s = self.s
        w, h = 26, 56
        x, y = cx - w / 2, cy - h / 2
        s.rect(x, y, w, h, fill="white", stroke="black", sw=1.6)
        s.line(x + 5, y, x + 5, y + h, sw=1)
        if sync:
            s.line(x + w - 5, y, x + w - 5, y + h, sw=1)
        s.text(cx + 1, cy + 6, kind, 16, "middle", True)
        s.text(cx, y + h + 14, num, 11, "middle", True)
        self.o[key] = (x, y, w, h)

    def referent(self, key, x, y, name, num, w=150, h=50):
        s = self.s
        s.rect(x, y, w, h, fill="#ffffff", stroke="black", sw=1.2)
        s.line(x, y + 16, x + w, y + 16, sw=0.8)
        s.text(x + 5, y + 12, f"Посилання {num}", 9, "start", italic=True)
        s.mtext(x + w / 2, y + 16 + (h - 16) / 2, name, 11, w - 8)
        self.o[key] = (x, y, w, h)

    # точки підключення
    def L(self, k, f=0.5):
        x, y, w, h = self.o[k]; return (x, y + h * f)

    def R(self, k, f=0.5):
        x, y, w, h = self.o[k]; return (x + w, y + h * f)

    def T(self, k, f=0.5):
        x, y, w, h = self.o[k]; return (x + w * f, y)

    def B(self, k, f=0.5):
        x, y, w, h = self.o[k]; return (x + w * f, y + h)

    def prec(self, pts, label=None, lx=None, ly=None):
        self.s.path(pts)
        if label:
            self.s.mtext(lx, ly, label, 11, 110, "start", bg="white", italic=True)

    def rel(self, pts):
        self.s.path(pts, dash="6,4")

    def flow(self, pts, label=None, lx=None, ly=None):
        self.s.path(pts, double_end=True)
        if label:
            self.s.mtext(lx, ly, label, 11, 110, "start", bg="white")

    def save(self, p):
        return self.s.save(p)


def context(path):
    d = IDEF3(1000, 560, "A-0", "Продаж туристичного продукту (IDEF3)", "1")
    d.uow("U", 360, 200, "Продаж туристичного продукту", "1", w=280, h=140, size=18)
    d.s.mtext(500, 430, "Мета: показати логіку і послідовність виконання робіт з продажу туру, "
                        "розгалуження потоків робіт та паралельні роботи.", 13, 560)
    d.s.mtext(500, 470, "Точка зору: менеджер туристичного агентства.", 13, 560)
    return d.save(path)


def decomposition(path):
    d = IDEF3(1360, 700, "1", "Продаж туристичного продукту", "2")
    y = 300
    xs = {"1.1": 24, "1.2": 168, "1.3": 312, "1.4": 456}
    names = {"1.1": "Прийом заявки та консультування клієнта", "1.2": "Внесення передоплати",
             "1.3": "Відправлення заявки туроператору", "1.4": "Розгляд заявки та бронювання туроператором"}
    for k, x in xs.items():
        d.uow(k, x, y, names[k], k)
    for a, b in [("1.1", "1.2"), ("1.2", "1.3"), ("1.3", "1.4")]:
        d.prec([d.R(a), d.L(b)])
    d.junction("J1", 616, y + UH / 2, "X", "J1")
    d.prec([d.R("1.4"), d.L("J1")])
    # відмова
    d.uow("1.5", 680, 120, "Коригування вимог клієнтом", "1.5")
    d.prec([d.T("J1"), (616, 120 + UH / 2), d.L("1.5")], "відмова", 560, 200)
    d.referent("R1", 840, 132, "Повторне бронювання (UOW 1.3)", "1")
    d.prec([d.R("1.5"), d.L("R1")])
    # підтвердження -> J2 (асинхронне АБО)
    d.junction("J2", 690, y + UH / 2, "O", "J2")
    d.prec([d.R("J1"), d.L("J2")], "бронь підтверджено", 560, y + UH / 2 + 75)
    ys = [y - 70, y + 50, y + 170]
    pn = [("1.6", "Придбання квитків на транспорт"), ("1.7", "Страхування туриста"), ("1.8", "Оформлення візи")]
    for (k, n), yy in zip(pn, ys):
        d.uow(k, 760, yy + 20 if k != "1.6" else yy + 30, n, k)
    d.junction("J3", 940, y + UH / 2, "O", "J3")
    for k, _ in pn:
        x0, y0, w0, h0 = d.o[k]
        cy = y0 + h0 / 2
        d.prec([d.R("J2", 0.5), (725, y + UH / 2), (725, cy), (760, cy)])
        d.prec([(884, cy), (910, cy), (910, y + UH / 2), d.L("J3")])
    d.referent("R2", 560, 560, "Специфікація заявки клієнта (перелік послуг)", "2", w=180, h=56)
    d.rel([d.T("R2", 130 / 180), d.B("J2")])
    d.uow("1.9", 990, y, "Укладення договору", "1.9")
    d.uow("1.10", 990, y + 140, "Остаточний розрахунок з клієнтом", "1.10")
    d.uow("1.11", 1180, y + 140, "Видача документів клієнту", "1.11")
    d.prec([d.R("J3"), d.L("1.9")])
    d.prec([d.B("1.9"), d.T("1.10")])
    d.prec([d.R("1.10"), d.L("1.11")])
    d.referent("R3", 1180, 150, "Пам'ятка туриста, путівка ТУР-1", "3", w=150, h=56)
    d.rel([d.B("R3"), d.T("1.11")])
    # легенда
    s = d.s
    lx, ly = 30, 520
    s.text(lx, ly, "Позначення:", 12, "start", True)
    s.path([(lx, ly + 20), (lx + 50, ly + 20)]); s.text(lx + 60, ly + 24, "стрілка пріоритету (Precedence)", 11, "start")
    s.path([(lx, ly + 42), (lx + 50, ly + 42)], dash="6,4"); s.text(lx + 60, ly + 46, "стрілка відношення (Relational)", 11, "start")
    s.text(lx, ly + 72, "X – виключне АБО;  O – асинхронне АБО;  & – асинхронне І", 11, "start")
    return d.save(path)


def visa(path):
    d = IDEF3(1360, 640, "1.8", "Оформлення візи", "3")
    y = 260
    d.uow("1.8.1", 24, y, "Прийом документів від клієнта", "1.8.1")
    d.uow("1.8.2", 184, y, "Перевірка анкети та комплектності документів", "1.8.2")
    d.prec([d.R("1.8.1"), d.L("1.8.2")])
    d.junction("J4", 350, y + UH / 2, "X", "J4")
    d.prec([d.R("1.8.2"), d.L("J4")])
    d.uow("1.8.3", 410, 90, "Доукомплектування документів клієнтом", "1.8.3")
    d.prec([d.T("J4"), (350, 90 + UH / 2), d.L("1.8.3")], "документи неповні", 250, 150)
    d.referent("R4", 580, 102, "Повторна перевірка (UOW 1.8.2)", "4")
    d.prec([d.R("1.8.3"), d.L("R4")])
    d.junction("J5", 440, y + UH / 2, "&", "J5")
    d.prec([d.R("J4"), d.L("J5")])
    s = d.s
    s.mtext(368, y + UH / 2 + 60, "документи повні", 11, 70, "start", bg="white", italic=True)
    d.uow("1.8.4", 510, y - 40, "Оплата консульського збору", "1.8.4")
    d.uow("1.8.5", 510, y + 80, "Отримання підтвердження броні готелю (ваучера)", "1.8.5")
    d.junction("J6", 690, y + UH / 2, "&", "J6")
    for k in ["1.8.4", "1.8.5"]:
        x0, y0, w0, h0 = d.o[k]; cy = y0 + h0 / 2
        d.prec([d.R("J5"), (475, y + UH / 2), (475, cy), (510, cy)])
        d.prec([(634, cy), (660, cy), (660, y + UH / 2), d.L("J6")])
    d.uow("1.8.6", 740, y, "Подання документів до консульства", "1.8.6")
    d.uow("1.8.7", 900, y, "Розгляд документів консульством", "1.8.7")
    d.uow("1.8.8", 1060, y, "Отримання паспорта з візою", "1.8.8")
    d.prec([d.R("J6"), d.L("1.8.6")])
    d.prec([d.R("1.8.6"), d.L("1.8.7")])
    d.prec([d.R("1.8.7"), d.L("1.8.8")])
    d.referent("R5", 760, 450, "Візові вимоги консульства країни", "5", w=160)
    d.rel([d.L("R5"), (246, 475), d.B("1.8.2", 0.5)])
    d.referent("R6", 960, 450, "Строк розгляду: від кількох днів до кількох місяців", "6", w=200, h=56)
    d.rel([d.T("R6", 0.2), d.B("1.8.7")])
    s.text(30, 560, "J4 – виключне АБО (X);  J5, J6 – асинхронне І (&): роботи 1.8.4 та 1.8.5 виконуються "
                    "паралельно, подання документів починається після завершення обох.", 11, "start")
    return d.save(path)


def swimlane(path):
    W, H = 1360, 860
    d = IDEF3(W, H, "1", "Swim Lane: Продаж туристичного продукту", "4")
    s = d.s
    lanes = [("Клієнт", 52, 200), ("Менеджер з туризму", 200, 560), ("Касир", 560, 700),
             ("Туроператор", 700, 820)]
    for i, (name, y0, y1) in enumerate(lanes):
        s.rect(4, y0, W - 8, y1 - y0, fill="#f6f6f6" if i % 2 == 0 else "#ffffff", stroke="black", sw=1)
        s.rect(4, y0, 40, y1 - y0, fill="#e2e2e2", stroke="black", sw=1)
        cy = (y0 + y1) / 2
        s.raw(f'<text x="28" y="{cy:.0f}" font-family="Liberation Sans" font-size="13" font-weight="bold" '
              f'text-anchor="middle" transform="rotate(-90 28 {cy:.0f})">{name}</text>')
    # роботи
    d.uow("1.1", 70, 250, "Прийом заявки та консультування клієнта", "1.1")
    d.uow("1.2", 210, 593, "Внесення передоплати", "1.2")
    d.uow("1.3", 350, 250, "Відправлення заявки туроператору", "1.3")
    d.uow("1.4", 490, 723, "Розгляд заявки та бронювання туроператором", "1.4")
    d.junction("J1", 660, 760, "X", "J1")
    d.uow("1.5", 700, 89, "Коригування вимог клієнтом", "1.5")
    d.referent("R1", 860, 101, "Повторне бронювання (UOW 1.3)", "1")
    d.junction("J2", 700, 390, "O", "J2")
    d.uow("1.6", 760, 215, "Придбання квитків на транспорт", "1.6")
    d.uow("1.7", 760, 335, "Страхування туриста", "1.7")
    d.uow("1.8", 760, 455, "Оформлення візи", "1.8")
    d.junction("J3", 930, 390, "O", "J3")
    d.uow("1.9", 980, 353, "Укладення договору", "1.9")
    d.uow("1.10", 980, 593, "Остаточний розрахунок з клієнтом", "1.10")
    d.uow("1.11", 1150, 353, "Видача документів клієнту", "1.11")
    d.prec([d.B("1.1"), (132, 630), d.L("1.2")])
    d.prec([d.R("1.2"), (342, 630), (342, 287), d.L("1.3")])
    d.prec([d.B("1.3"), (412, 760), d.L("1.4")])
    d.prec([d.R("1.4"), d.L("J1")])
    d.prec([d.T("J1"), (660, 126), d.L("1.5")], "відмова", 600, 180)
    d.prec([d.R("1.5"), d.L("R1")])
    d.prec([d.R("J1"), (700 - 10 + 10, 760), d.B("J2")], "підтверджено", 706, 690)
    for k in ["1.6", "1.7", "1.8"]:
        x0, y0, w0, h0 = d.o[k]; cy = y0 + h0 / 2
        d.prec([d.R("J2"), (735, 390), (735, cy), (760, cy)])
        d.prec([(884, cy), (905, cy), (905, 390), d.L("J3")])
    d.prec([d.R("J3"), d.L("1.9")])
    d.prec([d.B("1.9"), d.T("1.10")])
    d.prec([d.R("1.10"), (1212, 630), d.B("1.11")])
    return d.save(path)


def build_all(outdir):
    os.makedirs(outdir, exist_ok=True)
    return {
        "context": context(os.path.join(outdir, "lab3_context.png")),
        "decomp": decomposition(os.path.join(outdir, "lab3_decomp_1.png")),
        "visa": visa(os.path.join(outdir, "lab3_decomp_1_8.png")),
        "swim": swimlane(os.path.join(outdir, "lab3_swimlane.png")),
    }


if __name__ == "__main__":
    import sys
    print(build_all(sys.argv[1]))

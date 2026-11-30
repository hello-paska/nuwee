"""ЛР1: ієрархія функцій процесу та функціональна організаційна структура."""
import os
from svgkit import SVG

HIER = ("Продаж туристичного продукту", [
    ("Прийом заявки клієнта", [("Консультування клієнта та вибір туру", []),
                               ("Оформлення заявки на бронювання", []),
                               ("Прийом передоплати", [])]),
    ("Підбір та бронювання туру", [
        ("Бронювання туру у туроператора", ["Заповнення форми заявки туроператора",
                                            "Відправлення заявки (факс, e-mail)",
                                            "Отримання підтвердження та ваучера"]),
        ("Придбання квитків на транспорт", []),
        ("Страхування туриста", []),
        ("Оформлення візи", ["Прийом та перевірка документів",
                             "Заповнення візової анкети",
                             "Подання документів до консульства",
                             "Отримання паспорта з візою"])]),
    ("Оформлення договору та розрахунок з клієнтом", [("Укладення договору на туристичне обслуговування", []),
                                                     ("Остаточний розрахунок з клієнтом", []),
                                                     ("Видача документів клієнту", [])]),
])


def _box(s, cx, y, w, h, text, size=12, fill="#ffffff", bold=False):
    s.rect(cx - w / 2, y, w, h, fill=fill, stroke="black", sw=1.5, rx=4)
    s.mtext(cx, y + h / 2, text, size, w - 12, bold=bold)


def hierarchy(path):
    W, H = 1200, 820
    s = SVG(W, H)
    _box(s, 600, 20, 300, 56, HIER[0], 16, "#dfe9f5", True)
    xs = [200, 600, 1000]
    for (name, kids), cx in zip(HIER[1], xs):
        s.path([(600, 76), (600, 100), (cx, 100), (cx, 120)], end=False, radius=0)
        _box(s, cx, 120, 300, 56, name, 14, "#eef3e2", True)
        lx = cx - 135
        y = 200
        for kname, ops in kids:
            s.path([(lx, 176), (lx, y + 24), (lx + 20, y + 24)], end=False, radius=0)
            _box(s, lx + 20 + 125, y, 250, 48, kname, 12)
            ky = y
            y += 60
            for op in ops:
                ox = lx + 40
                s.path([(ox, ky + 48), (ox, y + 20), (ox + 15, y + 20)], end=False, radius=0)
                _box(s, ox + 15 + 105, y, 210, 40, op, 11, "#fbf7e6")
                y += 50
            if ops:
                y += 8
    s.text(20, H - 20, "Рівні: 1 – процес; 2 – функції-етапи; 3 – функції-підетапи; 4 – функції-операції "
                       "(жовті блоки).", 12, "start", italic=True)
    return s.save(path)


ORG = ("Директор ТОВ «Світ мандрів»", [
    ("Начальник відділу продажу", [("Менеджери з туризму", "6 осіб", True), ("Касири", "2 особи", True)], True),
    ("Керівник візового відділу", [("Візові менеджери", "2 особи", True), ("Кур'єр", "1 особа", True)], True),
    ("Головний бухгалтер", [("Бухгалтер", "1 особа", False)], False),
    ("Менеджер з маркетингу", [("Маркетолог / SMM", "1 особа", False)], False),
    ("Офіс-менеджер", [("Системний адміністратор", "1 особа", False), ("Прибиральниця", "1 особа", False)], False),
])


def org(path):
    W, H = 1240, 470
    s = SVG(W, H)
    HL = "#ffd9a8"
    _box(s, 620, 20, 300, 50, ORG[0], 14, "#dfe9f5", True)
    n = len(ORG[1])
    colw = (W - 40) / n
    for i, (head, subs, hl) in enumerate(ORG[1]):
        cx = 20 + colw * i + colw / 2
        s.path([(620, 70), (620, 95), (cx, 95), (cx, 115)], end=False, radius=0)
        _box(s, cx, 115, colw - 24, 50, head, 12, HL if hl else "#ffffff", True)
        y = 200
        for name, cnt, h2 in subs:
            lx = cx - colw / 2 + 20
            s.path([(lx, 165), (lx, y + 28), (lx + 14, y + 28)], end=False, radius=0)
            _box(s, cx + 12, y, colw - 44, 56, f"{name}\n{cnt}", 12, HL if h2 else "#ffffff")
            y += 76
    s.rect(30, H - 50, 30, 20, fill=HL, stroke="black", sw=1)
    s.text(70, H - 35, "– підрозділи та виконавці, що беруть участь у процесі «Продаж туристичного продукту»", 12,
           "start")
    return s.save(path)


def build_all(outdir):
    os.makedirs(outdir, exist_ok=True)
    return {"hier": hierarchy(os.path.join(outdir, "lab1_hierarchy.png")),
            "org": org(os.path.join(outdir, "lab1_org.png"))}


if __name__ == "__main__":
    import sys
    print(build_all(sys.argv[1]))

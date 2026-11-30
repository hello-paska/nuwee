"""Генерує всі діаграми та звіти (.docx) лабораторних робіт № 1–5.

Запуск:  python3 build_all.py  [вихідний_каталог]   (за замовчуванням ../)
"""
import os
import sys

import build_lab1
import build_lab2
import build_lab3
import build_lab4
import build_lab5
import lab1_struct
import lab2_idef0
import lab3_idef3
import lab4_dfd
import lab5_abc

ROOT = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), ".."))


def d(n):
    p = os.path.join(ROOT, f"Lab{n}")
    os.makedirs(os.path.join(p, "diagrams"), exist_ok=True)
    return p


def main():
    p1 = d(1)
    build_lab1.build(lab1_struct.build_all(os.path.join(p1, "diagrams")), os.path.join(p1, "ЛР1_Структурна_модель.docx"))
    p2 = d(2)
    build_lab2.build(lab2_idef0.build_all(os.path.join(p2, "diagrams")), os.path.join(p2, "ЛР2_IDEF0.docx"))
    p3 = d(3)
    build_lab3.build(lab3_idef3.build_all(os.path.join(p3, "diagrams")), os.path.join(p3, "ЛР3_IDEF3.docx"))
    p4 = d(4)
    build_lab4.build(lab4_dfd.build_all(os.path.join(p4, "diagrams")), os.path.join(p4, "ЛР4_DFD.docx"))
    p5 = d(5)
    res = lab5_abc.compute()
    costs = {k: v["cost"] for k, v in res.items()}
    img = lab2_idef0.build_all(os.path.join(p5, "diagrams"), costs=costs, prefix="lab5")
    txt = lab5_abc.activity_cost_report(res, os.path.join(p5, "ActivityCostReport.txt"))
    build_lab5.build(img, res, txt, os.path.join(p5, "ЛР5_ABC.docx"))
    print("Готово:", ROOT)


if __name__ == "__main__":
    main()

"""Пост-обробка DOCX після pandoc: поля 2 см, рамки таблиць, ширина колонок за вмістом, дрібніший шрифт у таблицях."""
import sys
from docx import Document
from docx.shared import Cm, Pt
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

path = sys.argv[1]
doc = Document(path)

for section in doc.sections:
    section.page_width, section.page_height = Cm(21), Cm(29.7)  # A4
    section.left_margin = section.right_margin = Cm(2)
    section.top_margin = section.bottom_margin = Cm(2)
usable = doc.sections[0].page_width - doc.sections[0].left_margin - doc.sections[0].right_margin


def set_borders(table):
    tbl_pr = table._tbl.tblPr
    borders = OxmlElement("w:tblBorders")
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), "4")
        el.set(qn("w:color"), "999999")
        borders.append(el)
    for old in tbl_pr.findall(qn("w:tblBorders")):
        tbl_pr.remove(old)
    tbl_pr.append(borders)
    layout = OxmlElement("w:tblLayout")
    layout.set(qn("w:type"), "fixed")
    tbl_pr.append(layout)


for table in doc.tables:
    set_borders(table)
    ncols = len(table.columns)
    # «Вага» колонки: найдовше слово (щоб не ламати слова) і середня довжина тексту
    longest_word = [1] * ncols
    avg_len = [1.0] * ncols
    for ci in range(ncols):
        texts = [row.cells[ci].text for row in table.rows if ci < len(row.cells)]
        words = [w for t in texts for w in t.split()]
        longest_word[ci] = min(max((len(w) for w in words), default=1), 22)
        avg_len[ci] = max(sum(len(t) for t in texts) / max(len(texts), 1), 1)
    weights = [max(lw + 3, al ** 0.85) for lw, al in zip(longest_word, avg_len)]  # +3 — внутрішні відступи комірки
    total = sum(weights)
    widths = [int(usable * w / total) for w in weights]
    grid = table._tbl.tblGrid
    for gc, w in zip(grid.findall(qn("w:gridCol")), widths):
        gc.set(qn("w:w"), str(int(w / 635)))  # EMU → twips
    for row in table.rows:
        for ci, cell in enumerate(row.cells):
            if ci < ncols:
                cell.width = widths[ci]
            for p in cell.paragraphs:
                p.paragraph_format.space_after = Pt(0)
                for r in p.runs:
                    r.font.size = Pt(9)

# Оновити зміст (поле TOC) автоматично при відкритті у Word
settings = doc.settings.element
if settings.find(qn("w:updateFields")) is None:
    upd = OxmlElement("w:updateFields")
    upd.set(qn("w:val"), "true")
    settings.append(upd)

doc.save(path)

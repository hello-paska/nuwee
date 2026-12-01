"""Допоміжні функції для формування звітів у форматі MS Word (.docx)."""
from docx import Document
from docx.enum.section import WD_ORIENT
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

FONT = "Times New Roman"


class Report:
    def __init__(self, lab_no, theme):
        self.doc = Document()
        self.fig = 0
        self.tab = 0
        self.lab_no = lab_no
        sec = self.doc.sections[0]
        sec.page_height, sec.page_width = Cm(29.7), Cm(21.0)
        sec.left_margin, sec.right_margin = Cm(2.5), Cm(1.5)
        sec.top_margin, sec.bottom_margin = Cm(2.0), Cm(2.0)
        st = self.doc.styles["Normal"]
        st.font.name = FONT
        st.font.size = Pt(14)
        st.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
        pf = st.paragraph_format
        pf.space_after = Pt(0)
        pf.space_before = Pt(0)
        pf.line_spacing = 1.15
        for lvl, size in [(1, 15), (2, 14)]:
            h = self.doc.styles[f"Heading {lvl}"]
            h.font.name = FONT
            h.font.size = Pt(size)
            h.font.bold = True
            h.font.color.rgb = RGBColor(0, 0, 0)
            h.element.rPr.rFonts.set(qn("w:eastAsia"), FONT)
            rf = h.element.rPr.rFonts
            rf.set(qn("w:ascii"), FONT)
            rf.set(qn("w:hAnsi"), FONT)
            h.paragraph_format.space_before = Pt(12)
            h.paragraph_format.space_after = Pt(6)
        self._title_page(theme)

    # ------------------------------------------------------------------
    def _p(self, text="", align=None, bold=False, size=None, italic=False, indent=True, space_after=0):
        p = self.doc.add_paragraph()
        if align == "c":
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        elif align == "r":
            p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        else:
            p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
            if indent:
                p.paragraph_format.first_line_indent = Cm(1.25)
        p.paragraph_format.space_after = Pt(space_after)
        if text:
            self._runs(p, text, bold, size, italic)
        return p

    @staticmethod
    def _runs(p, text, bold=False, size=None, italic=False):
        # підтримка **жирного** фрагмента
        parts = text.split("**")
        for i, part in enumerate(parts):
            if not part:
                continue
            r = p.add_run(part)
            r.bold = bold or (i % 2 == 1)
            r.italic = italic
            if size:
                r.font.size = Pt(size)

    def _title_page(self, theme):
        c = lambda t, **k: self._p(t, "c", **k)
        c("МІНІСТЕРСТВО ОСВІТИ І НАУКИ УКРАЇНИ", bold=True)
        c("Національний університет водного господарства та природокористування", bold=True)
        c("Кафедра комп'ютерних технологій та економічної кібернетики")
        for _ in range(7):
            self._p()
        c(f"ЗВІТ", bold=True, size=18)
        c(f"про виконання лабораторної роботи № {self.lab_no}", size=16)
        c("з дисципліни «Моделювання та аналіз бізнес-процесів»")
        c(f"на тему: «{theme}»", bold=True)
        self._p()
        c("Індивідуальне завдання: варіант 1 «Продаж туристичного продукту»", italic=True)
        for _ in range(6):
            self._p()
        self._p("Виконав: студент групи ІТБ-51м", "r")
        self._p("Панасюк М.М.", "r")
        self._p()
        self._p("Перевірив: доцент кафедри комп'ютерних", "r")
        self._p("технологій та економічної кібернетики", "r")
        self._p("Барановський С.В.", "r")
        for _ in range(3):
            self._p()
        c("Рівне – 2026")
        self.page_break()

    # ------------------------------------------------------------------
    def page_break(self):
        self.doc.add_paragraph().add_run().add_break(WD_BREAK.PAGE)

    def h1(self, t):
        self.doc.add_heading(t, level=1)

    def h2(self, t):
        self.doc.add_heading(t, level=2)

    def para(self, t):
        return self._p(t)

    def bullets(self, items):
        for it in items:
            p = self.doc.add_paragraph()
            p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
            p.paragraph_format.left_indent = Cm(1.25)
            p.paragraph_format.first_line_indent = Cm(-0.6)
            self._runs(p, "– " + it)

    def numbered(self, items):
        for i, it in enumerate(items, 1):
            p = self.doc.add_paragraph()
            p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
            p.paragraph_format.left_indent = Cm(1.25)
            p.paragraph_format.first_line_indent = Cm(-0.6)
            self._runs(p, f"{i}) " + it)

    def image(self, path, caption, width_cm=16.5):
        self.fig += 1
        p = self.doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(6)
        p.add_run().add_picture(path, width=Cm(width_cm))
        self._p(f"Рис. {self.lab_no}.{self.fig}. {caption}", "c", size=12, space_after=6)
        return f"{self.lab_no}.{self.fig}"

    def next_fig(self):
        return f"{self.lab_no}.{self.fig + 1}"

    def next_tab(self):
        return f"{self.lab_no}.{self.tab + 1}"

    def table(self, title, header, rows, widths=None, size=11, bold_first_col=False):
        self.tab += 1
        p = self._p(f"Таблиця {self.lab_no}.{self.tab}", "r", size=12)
        p.paragraph_format.space_before = Pt(6)
        self._p(title, "c", bold=True, size=12)
        t = self.doc.add_table(rows=1, cols=len(header))
        t.style = "Table Grid"
        t.alignment = WD_TABLE_ALIGNMENT.CENTER
        for i, h in enumerate(header):
            cell = t.rows[0].cells[i]
            cell.text = ""
            r = cell.paragraphs[0].add_run(h)
            r.bold = True
            r.font.size = Pt(size)
            cell.paragraphs[0].alignment = WD_ALIGN_PARAGRAPH.CENTER
            self._shade(cell, "E7E6E6")
        for row in rows:
            cells = t.add_row().cells
            for i, v in enumerate(row):
                cells[i].text = ""
                par = cells[i].paragraphs[0]
                txt = str(v)
                bold = False
                if txt.startswith("**") and txt.endswith("**"):
                    txt, bold = txt[2:-2], True
                r = par.add_run(txt)
                r.font.size = Pt(size)
                r.bold = bold or (bold_first_col and i == 0)
        if widths:
            t.autofit = False
            for i, w in enumerate(widths):
                t.columns[i].width = Cm(w)
            for row in t.rows:
                for i, w in enumerate(widths):
                    row.cells[i].width = Cm(w)
        self._p(space_after=4)
        return t

    @staticmethod
    def _shade(cell, color):
        tcPr = cell._tc.get_or_add_tcPr()
        shd = OxmlElement("w:shd")
        shd.set(qn("w:val"), "clear")
        shd.set(qn("w:color"), "auto")
        shd.set(qn("w:fill"), color)
        tcPr.append(shd)

    def code(self, text, size=7.5):
        for line in text.splitlines():
            p = self.doc.add_paragraph()
            p.paragraph_format.line_spacing = 1.0
            r = p.add_run(line if line else " ")
            r.font.name = "Courier New"
            r._element.rPr.rFonts.set(qn("w:eastAsia"), "Courier New")
            r.font.size = Pt(size)

    def save(self, path):
        self.doc.save(path)
        return path

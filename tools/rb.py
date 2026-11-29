# -*- coding: utf-8 -*-
"""Генератор отчётов в стиле БГУИР (шаблон = отчёт ЛР5 ч.2: титульный лист, стили Heading 1/2, Listing).
Использование: from rb import Report; r = Report(...); r.h1(..); r.save(path)"""
import copy, os, subprocess, docx
from docx.shared import Cm, Pt
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

TEMPLATE = r"E:\ssp\lab5\report\Отчет_ЛР5_2.docx"


class Report:
    def __init__(self, lab_title, variant_text):
        self.d = docx.Document(TEMPLATE)
        ps = self.d.paragraphs
        for p in ps:
            if p.text.startswith("по лабораторной работе"):
                self._set(p, lab_title)
            elif p.text.startswith("Вариант"):
                self._set(p, variant_text)
        # индекс абзаца с разрывом страницы после титула
        k = [i for i, p in enumerate(ps) if p.text == "СОДЕРЖАНИЕ"][0]
        self.toc_head = copy.deepcopy(ps[k]._p)
        body = self.d.element.body
        keep = ps[k - 1]._p
        started = False
        for el in list(body):
            if el is keep:
                started = True
                continue
            if started and el.tag != qn("w:sectPr"):
                body.remove(el)
        self.fig = 0
        self.tab = 0
        # СОДЕРЖАНИЕ + поле TOC
        body.insert(list(body).index(body.find(qn("w:sectPr"))), self.toc_head)
        self._toc_field()
        self._pagebreak()

    @staticmethod
    def _set(p, text):
        for r in p.runs[1:]:
            r._r.getparent().remove(r._r)
        if p.runs:
            p.runs[0].text = text
        else:
            p.add_run(text)

    def _toc_field(self):
        p = self.d.add_paragraph()
        r = p.add_run()
        for t, txt in (("begin", None), (None, ' TOC \\o "1-2" \\h \\z \\u '), ("separate", None), (None, "Обновите поле (F9)"), ("end", None)):
            if t:
                fc = OxmlElement("w:fldChar"); fc.set(qn("w:fldCharType"), t); r._r.append(fc)
            elif txt and txt.startswith(" TOC"):
                it = OxmlElement("w:instrText"); it.set(qn("xml:space"), "preserve"); it.text = txt; r._r.append(it)
            else:
                tt = OxmlElement("w:t"); tt.text = txt; r._r.append(tt)

    def _pagebreak(self):
        p = self.d.add_paragraph()
        p.add_run().add_break(docx.enum.text.WD_BREAK.PAGE)

    def h1(self, t):
        self.d.add_paragraph(t, style="Heading 1")

    def h2(self, t):
        self.d.add_paragraph(t, style="Heading 2")

    def p(self, t):
        para = self.d.add_paragraph(t)
        para.paragraph_format.first_line_indent = Cm(1.25)
        para.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        return para

    def bullets(self, items):
        for i, t in enumerate(items, 1):
            para = self.d.add_paragraph(f"{i} {t}" + (";" if i < len(items) else "."))
            para.paragraph_format.first_line_indent = Cm(1.25)

    def code(self, text):
        for line in text.rstrip("\n").split("\n"):
            self.d.add_paragraph(line.replace("\t", "    "), style="Listing")

    def img(self, path, caption, width=14.5):
        self.fig += 1
        para = self.d.add_paragraph()
        para.alignment = WD_ALIGN_PARAGRAPH.CENTER
        para.add_run().add_picture(path, width=Cm(width))
        c = self.d.add_paragraph(f"Рисунок {self.fig} – {caption}")
        c.alignment = WD_ALIGN_PARAGRAPH.CENTER

    def table(self, rows, caption=None):
        if caption:
            self.tab += 1
            self.d.add_paragraph(f"Таблица {self.tab} – {caption}")
        t = self.d.add_table(rows=len(rows), cols=len(rows[0]))
        tblPr = t._tbl.tblPr
        b = OxmlElement("w:tblBorders")
        for e in ("top", "left", "bottom", "right", "insideH", "insideV"):
            x = OxmlElement(f"w:{e}"); x.set(qn("w:val"), "single"); x.set(qn("w:sz"), "4"); x.set(qn("w:color"), "000000"); b.append(x)
        tblPr.append(b)
        for i, row in enumerate(rows):
            for j, v in enumerate(row):
                cell = t.cell(i, j)
                cell.text = str(v)
                for pp in cell.paragraphs:
                    for r in pp.runs:
                        r.font.size = Pt(12)
                        r.bold = (i == 0)
        self.d.add_paragraph()

    def appendix(self, title, files):
        """Приложение с листингами: files = [(имя, путь)]"""
        self._pagebreak()
        self.h1(title)
        for name, path in files:
            self.p(f"Файл {name}:")
            self.code(open(path, encoding="utf-8-sig").read())

    def save(self, path):
        self.d.save(path)
        ps1 = r"E:\ssp\tools\docx2pdf.ps1"
        subprocess.run(["powershell", "-NoProfile", "-File", ps1, path], check=True)

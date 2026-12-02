"""Build the separate client PDF from the maintained Markdown operations guide."""
from pathlib import Path
import re
from xml.sax.saxutils import escape

from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.lib.pagesizes import A4
from reportlab.lib.styles import ParagraphStyle, getSampleStyleSheet
from reportlab.lib.units import mm
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, Preformatted,
    KeepTogether,
)

ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / 'output' / 'pdf' / 'MediFlow-Setup-Backup-and-Update-Guide.pdf'
GREEN = colors.HexColor('#123a2e')
MINT = colors.HexColor('#e8f5f0')
INK = colors.HexColor('#1b3029')
MUTED = colors.HexColor('#536b60')
STYLES = getSampleStyleSheet()
STYLES.add(ParagraphStyle('BodyMF', fontName='Helvetica', fontSize=9.4, leading=13.2,
    textColor=INK, spaceAfter=7))
STYLES.add(ParagraphStyle('TitleMF', fontName='Helvetica-Bold', fontSize=24, leading=28,
    textColor=GREEN, spaceAfter=13))
STYLES.add(ParagraphStyle('SubtitleMF', fontName='Helvetica-Bold', fontSize=14, leading=18,
    textColor=GREEN, spaceAfter=12))
STYLES.add(ParagraphStyle('HeadingMF', fontName='Helvetica-Bold', fontSize=11.2, leading=14,
    textColor=GREEN, spaceBefore=8, spaceAfter=6, keepWithNext=True))
STYLES.add(ParagraphStyle('BulletMF', parent=STYLES['BodyMF'], leftIndent=11,
    firstLineIndent=-8, spaceAfter=4))
STYLES.add(ParagraphStyle('TableMF', parent=STYLES['BodyMF'], fontSize=8.5, leading=11.5,
    spaceAfter=0))
STYLES.add(ParagraphStyle('TableHeadMF', parent=STYLES['TableMF'], fontName='Helvetica-Bold',
    textColor=GREEN))
STYLES.add(ParagraphStyle('CodeMF', fontName='Courier', fontSize=7.5, leading=10.5,
    textColor=INK, spaceAfter=0))


def rich(text):
    value = escape(text)
    value = re.sub(r'\*\*(.+?)\*\*', r'<b>\1</b>', value)
    # Official installation source stays readable and clickable when printed/exported.
    value = re.sub(r'(https://www\.postgresql\.org/download/windows/)',
                   r'<link href="\1" color="#147a5b">\1</link>', value)
    return value


def footer(canvas, doc):
    canvas.saveState()
    width, height = A4
    canvas.setFillColor(GREEN)
    canvas.rect(0, height - 7 * mm, width, 7 * mm, fill=1, stroke=0)
    canvas.setFont('Helvetica-Bold', 8)
    canvas.setFillColor(MUTED)
    canvas.drawString(18 * mm, height - 16 * mm, 'MEDIFLOW  /  CLIENT OPERATIONS')
    canvas.setStrokeColor(colors.HexColor('#d6e4dc'))
    canvas.line(18 * mm, 16 * mm, width - 18 * mm, 16 * mm)
    canvas.setFont('Helvetica', 8)
    canvas.drawString(18 * mm, 11 * mm, 'Release 2026.12.02  |  Keep with the server package')
    canvas.drawRightString(width - 18 * mm, 11 * mm, f'{doc.page} / 12')
    canvas.restoreState()


def table(lines, available_width):
    rows = [[cell.strip() for cell in line.strip().strip('|').split('|')] for line in lines]
    rows = [row for row in rows if not all(re.fullmatch(r'[-: ]+', c) for c in row)]
    count = len(rows[0])
    fractions = [0.09, 0.60, 0.31] if count == 3 else [0.40, 0.60]
    compact = rows[0][0] in ('Check', 'Item')
    if rows[0][0] == 'Check':
        fractions = [0.64, 0.36]
    elif rows[0][0] == 'Item':
        fractions = [0.52, 0.48]
    elif rows[0][0] == 'Symptom':
        fractions = [0.30, 0.70]
    cells = [[Paragraph(rich(cell), STYLES['TableHeadMF' if i == 0 else 'TableMF'])
              for cell in row] for i, row in enumerate(rows)]
    result = Table(cells, colWidths=[available_width * part for part in fractions], repeatRows=1)
    result.setStyle(TableStyle([
        ('BACKGROUND', (0, 0), (-1, 0), MINT),
        ('VALIGN', (0, 0), (-1, -1), 'TOP'),
        ('LEFTPADDING', (0, 0), (-1, -1), 8),
        ('RIGHTPADDING', (0, 0), (-1, -1), 8),
        ('TOPPADDING', (0, 0), (-1, -1), 3 if compact else 4),
        ('BOTTOMPADDING', (0, 0), (-1, -1), 3 if compact else 4),
        ('LINEBELOW', (0, 0), (-1, -1), 0.4, colors.HexColor('#d6e4dc')),
    ]))
    return [result, Spacer(1, 7)]


def section(text, available_width):
    lines = text.strip().splitlines()
    flow = []
    i = 0
    while i < len(lines):
        line = lines[i].strip()
        if not line:
            i += 1
            continue
        if line.startswith('```'):
            code = []
            i += 1
            while i < len(lines) and not lines[i].startswith('```'):
                code.append(lines[i])
                i += 1
            box = Table([[Preformatted('\n'.join(code), STYLES['CodeMF'])]], colWidths=[available_width])
            box.setStyle(TableStyle([
                ('BACKGROUND', (0, 0), (-1, -1), colors.HexColor('#f0f5f2')),
                ('BOX', (0, 0), (-1, -1), 0.4, colors.HexColor('#cbded1')),
                ('LEFTPADDING', (0, 0), (-1, -1), 10),
                ('RIGHTPADDING', (0, 0), (-1, -1), 10),
                ('TOPPADDING', (0, 0), (-1, -1), 8),
                ('BOTTOMPADDING', (0, 0), (-1, -1), 8),
            ]))
            flow.extend([KeepTogether([box]), Spacer(1, 8)])
        elif line.startswith('|'):
            batch = []
            while i < len(lines) and lines[i].startswith('|'):
                batch.append(lines[i])
                i += 1
            flow.extend(table(batch, available_width))
            continue
        elif line.startswith('### '):
            flow.append(Paragraph(rich(line[4:]), STYLES['HeadingMF']))
        elif line.startswith('## '):
            flow.append(Paragraph(rich(line[3:]), STYLES['SubtitleMF']))
        elif line.startswith('# '):
            flow.append(Paragraph(rich(line[2:]), STYLES['TitleMF']))
        elif line.startswith('- '):
            flow.append(Paragraph('- ' + rich(line[2:]), STYLES['BulletMF']))
        elif re.match(r'^\d+\. ', line):
            flow.append(Paragraph(rich(line), STYLES['BulletMF']))
        else:
            flow.append(Paragraph(rich(line), STYLES['BodyMF']))
        i += 1
    return flow


def main():
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    source = (ROOT / 'docs' / 'client-operations-guide.md').read_text(encoding='utf-8')
    sections = source.split('\n---\n')
    assert len(sections) == 12
    doc = SimpleDocTemplate(str(OUTPUT), pagesize=A4,
        rightMargin=18 * mm, leftMargin=18 * mm, topMargin=23 * mm, bottomMargin=22 * mm,
        title='MediFlow - Setup, Backup and Update Guide', author='MediFlow',
        subject='Windows server installation, operations, backup, recovery and updates')
    flow = []
    for index, block in enumerate(sections):
        if index:
            flow.append(PageBreak())
        flow.extend(section(block, doc.width))
    doc.build(flow, onFirstPage=footer, onLaterPages=footer)
    from pypdf import PdfReader
    reader = PdfReader(str(OUTPUT))
    if len(reader.pages) != 12:
        raise RuntimeError(f'Expected 12 designed pages, got {len(reader.pages)}; adjust the layout before delivery.')
    print(f'Created {OUTPUT} ({len(reader.pages)} pages)')


if __name__ == '__main__':
    main()

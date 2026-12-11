"""Build a pixel TTF with Cyrillic on Ari-W9500's grid. usage: build_font.py <out.ttf>"""
import sys
import os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from cyr_glyphs import G, ARI_COPY
from ari_grid import grid

U = 100  # font units per pixel; em = 11 pixels
glyphs = dict(G)
for cyr, lat in ARI_COPY.items():
    rows, m = grid(lat)
    glyphs[cyr] = (round(m["m_HorizontalBearingY"] / (31 / 11)), rows)

def draw(top, rows):
    pen = TTGlyphPen(None)
    for j, row in enumerate(rows):
        y1 = (top - j) * U; y0 = y1 - U
        i = 0
        while i < len(row):
            if row[i] == "#":
                k = i
                while k < len(row) and row[k] == "#": k += 1
                x0, x1 = (1 + i) * U, (1 + k) * U
                pen.moveTo((x0, y0)); pen.lineTo((x0, y1)); pen.lineTo((x1, y1)); pen.lineTo((x1, y0)); pen.closePath()
                i = k
            else:
                i += 1
    return pen.glyph()

order = [".notdef"] + [f"uni{ord(c):04X}" for c in sorted(glyphs)]
fb = FontBuilder(11 * U, isTTF=True)
fb.setupGlyphOrder(order)
fb.setupCharacterMap({ord(c): f"uni{ord(c):04X}" for c in glyphs})
nd = TTGlyphPen(None); nd.moveTo((100, 0)); nd.lineTo((100, 900)); nd.lineTo((700, 900)); nd.lineTo((700, 0)); nd.closePath()
gl = {".notdef": nd.glyph()}
mt = {".notdef": (800, 100)}
for c, (top, rows) in glyphs.items():
    n = f"uni{ord(c):04X}"; gl[n] = draw(top, rows); mt[n] = ((len(rows[0]) + 1) * U, U)
fb.setupGlyf(gl)
fb.setupHorizontalMetrics(mt)
fb.setupHorizontalHeader(ascent=900, descent=-200)
fb.setupNameTable({"familyName": "BTB Pixel Cyrillic", "styleName": "Black"})
fb.setupOS2(sTypoAscender=900, sTypoDescender=-200, sTypoLineGap=0, usWinAscent=900, usWinDescent=200, sCapHeight=900, sxHeight=700, usWeightClass=900)
fb.setupPost()
fb.save(sys.argv[1])
print("glyphs", len(glyphs))

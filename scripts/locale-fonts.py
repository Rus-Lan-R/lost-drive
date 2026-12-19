"""Build compact static fonts for Unity IMGUI. Run with fonttools and uharfbuzz."""
import hashlib
from pathlib import Path
import re
from tempfile import TemporaryDirectory
from urllib.request import urlopen
import sys
from fontTools.ttLib import TTFont
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.pens.recordingPen import DecomposingRecordingPen
from fontTools.pens.transformPen import TransformPen
from fontTools import subset
from fontTools.varLib.instancer import instantiateVariableFont
import uharfbuzz as hb

REV='ba5b6e57f9ba58c967fbe54dafb5eaa12fcc77c9'
ASSETS=Path(__file__).resolve().parents[1]/'Unity/Assets/Resources'
FONTS=ASSETS/'Fonts'
rows=[line.split('\t') for line in (ASSETS/'Locale.txt').read_text().splitlines()]
assert all(len(r)==4 for r in rows)
common=set(chr(i) for i in range(32,127))|set('·×³°−№→–—•…“”‘’«»±')
zh=set('中文太棒了找到了！'.join(r[2] for r in rows))|common
hi='हिन्दी वाह मिल गया जीत गए '+' '.join(r[3] for r in rows)
words=sorted(set(re.findall(r'[\u0900-\u0963\u0970-\u097f]+',hi)))
assert len(words)<6400
with TemporaryDirectory() as tmp:
    cache=Path(sys.argv[1]) if len(sys.argv)>1 else Path(tmp)
    def fetch(family, remote, sha):
        for suffix, file in [('txt','OFL.txt'),('ttf',remote)]:
            path=cache/f'{family}.{suffix}'
            if not path.exists():
                with urlopen(f'https://raw.githubusercontent.com/google/fonts/{REV}/ofl/{family}/{file}', timeout=90) as f:
                    path.write_bytes(f.read())
            if suffix=='txt':
                (FONTS/f'{family}-license.txt').write_bytes(
                    re.sub(rb"[ \t]+(?=\r?\n)", b"", path.read_bytes()).rstrip()+b"\n")
        assert hashlib.sha256(path.read_bytes()).hexdigest()==sha
        return path.read_bytes()

    # Unity's legacy GUI renderer does not shape Devanagari. Shape the fixed
    # vocabulary at build time and give each complete word its own glyph.
    from io import BytesIO
    chinese=TTFont(BytesIO(fetch('notosanssc','NotoSansSC%5Bwght%5D.ttf',
        'a3041811a78c361b1de50f953c805e0244951c21c5bd412f7232ef0d899af0da')))
    data=fetch('notosansdevanagari','NotoSansDevanagari%5Bwdth%2Cwght%5D.ttf',
        '14ec4af41f27482216d1c2229f417ff9b1425e1babb014e57d1d40d03229853e')
    cut=subset.Subsetter()
    cut.populate(text=''.join(zh))
    cut.subset(chinese)
    instantiateVariableFont(chinese,{'wght':560},inplace=True)
    for i in (1,3,4,6,16):
        chinese['name'].removeNames(nameID=i)
        chinese['name'].setName('YardHan' if i==6 else 'Yard Han',i,3,1,1033)
    assert not (zh-set(map(chr,chinese.getBestCmap()))),zh-set(map(chr,chinese.getBestCmap()))
    chinese.recalcTimestamp=False
    chinese.save(FONTS/'YardHan.ttf')
    dv=TTFont(BytesIO(data))
    axes={'wght':580,'wdth':95}
    glyphs=dv.getGlyphSet(location=axes)
    face=hb.Face(data)
    font=hb.Font(face)
    font.set_variations(axes)
    assert face.upem==1000
    outlines={'.notdef':TTGlyphPen(None).glyph()}
    advance={'.notdef':(500,0)}
    cmap={}
    def add(code,word):
        name=f'u{code:04X}'
        pen=TTGlyphPen(None)
        x=0
        if len(word)==1 and ord(word) not in dv.getBestCmap():
            source=chinese.getGlyphSet()
            char=chinese.getBestCmap()[ord(word)]
            pieces=DecomposingRecordingPen(source)
            source[char].draw(pieces)
            pieces.replay(pen)
            x=source[char].width
        else:
            buf=hb.Buffer()
            buf.add_str(word)
            buf.guess_segment_properties()
            hb.shape(font,buf)
            for info,pos in zip(buf.glyph_infos,buf.glyph_positions):
                assert info.codepoint!=0,word
                pieces=DecomposingRecordingPen(glyphs)
                glyphs[dv.getGlyphName(info.codepoint)].draw(pieces)
                pieces.replay(TransformPen(pen,(1,0,0,1,x+pos.x_offset,pos.y_offset)))
                x+=pos.x_advance
        glyph=pen.glyph()
        glyph.recalcBounds(None)
        outlines[name]=glyph
        advance[name]=(x,glyph.xMin)
        cmap[code]=name
    for c in sorted(common|set(re.sub('[\u0900-\u0963\u0970-\u097f]+','',hi))):
        add(ord(c),c)
    for i,word in enumerate(words):
        add(0xE000+i,word)
    builder=FontBuilder(1000,isTTF=True)
    builder.setupGlyphOrder(list(outlines))
    builder.setupCharacterMap(cmap)
    builder.setupGlyf(outlines)
    builder.setupHorizontalMetrics(advance)
    builder.setupHorizontalHeader(ascent=920,descent=-300)
    builder.setupNameTable(dict(familyName='Yard Hindi',styleName='Regular',uniqueFontIdentifier='YardHindi',
                                fullName='Yard Hindi',psName='YardHindi',version='Version 1.0',
                                copyright='Based on Noto Sans Devanagari and Noto Sans SC. SIL Open Font License 1.1.'))
    builder.setupOS2(sTypoAscender=920,sTypoDescender=-300,usWinAscent=1000,usWinDescent=400)
    builder.setupPost()
    builder.font.recalcTimestamp=False
    builder.font['head'].created=builder.font['head'].modified=3850000000
    builder.save(FONTS/'YardHindi.ttf')
    (ASSETS/'HindiWords.txt').write_text('\n'.join(words)+'\n')
    print(len(zh),'Chinese font characters,',len(words),'shaped Hindi words')

import json, sys
from PIL import Image
U=31/11
meta=json.load(open('dump/ari/meta.json'))
def grid(ch):
    m=meta[ch]
    try: im=Image.open(f"dump/ari/{ord(ch):04x}.png")
    except FileNotFoundError: return [], m
    w=round(m['m_Width']/U); h=round(m['m_Height']/U); px=im.load(); W,H=im.size
    rows=[]
    for j in range(h):
        y=min(H-1,int(1+(j+0.5)*U)); rows.append("".join('#' if px[min(W-1,int(1+(i+0.5)*U)),y] else '.' for i in range(w)))
    return rows, m
if __name__=="__main__":
    for ch in sys.argv[1]:
        rows,m=grid(ch)
        print(f"{ch} w={round(m['m_Width']/U)} adv={round(m['m_HorizontalAdvance']/U)} top={round(m['m_HorizontalBearingY']/U)} bx={round(m['m_HorizontalBearingX']/U)}")
        print("\n".join(rows))

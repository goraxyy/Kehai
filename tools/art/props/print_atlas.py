"""Draw the original packaging, bin signs, and paint swatches at their UV positions."""
import argparse
from pathlib import Path
import random
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from surfaces import PAINT, PRINTS, region


def font(name, size):
    mac = Path('/System/Library/Fonts')
    if name == 'jp':
        path = next(mac.glob('*W6.ttc'))
    else:
        file = {'bold':'Arial Bold.ttf', 'thin':'Arial.ttf', 'narrow':'DIN Condensed Bold.ttf'}[name]
        path = mac / 'Supplemental' / file
    return ImageFont.truetype(str(path), size)


def print_label(idx):
    ivory, ink, teal, blue = '#f4f0e1', '#253832', '#135c54', '#255675'
    img = Image.new('RGB', (496,320), ivory)
    d = ImageDraw.Draw(img)
    def text(x, y, s, size, col=ink, face='bold', anchor='lt'):
        d.text((x,y),s,fill=col,font=font(face,size),anchor=anchor)
    def barcode(x, y, w, h):
        rng = random.Random(1)
        end = x+w
        while x < end-5:
            thick=rng.choice((1,2,2,3,4,5))
            d.rectangle((x,y,x+thick,y+h),fill=ink)
            x+=thick+rng.choice((2,3,5,6))
    if idx < 4:
        tag = PRINTS[idx].split('_')[0]
        col = '#'+PAINT[tag] if idx!=2 else '#b9750d'
        d.rectangle((0,0,495,319),fill=col)
        d.rectangle((0,222,495,319),fill=ivory)
        d.line((33,197,462,197),fill=ivory,width=3)
        text(34,34,'KEHAI   /   SORTING',21,ivory)
        text(34,98,['一般ごみ','古紙','プラスチック','ごみ箱'][idx],[56,63,43,55][idx],ivory,'jp')
        text(33,254,['WASTE','PAPER','PLASTIC','GENERAL'][idx],39)
        text(461,253,'0'+str(idx+1),42,col,'bold','rt')
        if idx==1:
            for off in (14,7,0):
                d.rectangle((363+off,52+off,435+off,144+off),fill=col,outline=ivory,width=5)
            for y in (73,90,107,124):
                d.line((375,y,420,y),width=4,fill=ivory)
        elif idx==2:
            d.polygon([(383,46),(414,46),(414,69),(431,89),(431,154),(366,154),(366,89),(383,69)],fill=ivory)
            d.rectangle((381,32,416,41),fill=ivory)
            for y in (98,113,128):
                d.line((371,y,426,y),fill=col,width=5)
        else:
            d.polygon([(358,76),(445,76),(434,156),(369,156)],fill=ivory)
            d.rectangle((351,57,452,68),fill=ivory)
            d.rectangle((384,43,418,61),fill=ivory)
            for x in (385,401,417):
                d.line((x,90,x,142),fill=col,width=5)
    elif idx in (4,5):
        cold = idx==5
        c = blue if cold else teal
        d.rectangle((0,0,495,78),fill=c)
        text(19,17,'要冷蔵  /  CHILLED' if cold else '常温  /  DRY GOODS',34,ivory,'jp')
        text(20,102,'K H   0 7',40)
        text(477,100,'02 – 05°C' if cold else 'B   /   14',34,c,'bold','rt')
        d.line((18,154,477,154),fill=ink,width=3)
        text(20,172,'センター便    06:00',23,ink,'jp')
        text(477,173,'12  PCS' if cold else '24  PCS',24,ink,'bold','rt')
        barcode(20,219,322,59)
        text(20,289,'4   0136  0331  2754   8',17)
        text(475,222,'C2' if cold else 'A1',61,c,'bold','rt')
    elif idx==6:
        d.rectangle((0,0,495,319),fill=teal)
        text(24,27,'通い箱',53,ivory,'jp')
        text(470,32,'KH 07',41,ivory,'bold','rt')
        text(26,119,'RETURN TO DEPOT',37,ivory)
        d.rectangle((24,185,471,296),fill=ivory)
        barcode(43,202,284,69)
        text(452,215,'B16',47,teal,'bold','rt')
    else:
        d.rectangle((0,0,495,319),fill='#c79a65')
        for x in (66,153):
            d.polygon([(x,27),(x-41,93),(x-14,93),(x-14,187),(x+14,187),(x+14,93),(x+41,93)],fill=ink)
        d.rectangle((21,200,198,213),fill=ink)
        text(20,245,'天地無用',44,ink,'jp')
        d.arc((254,32,459,228),180,360,fill=ink,width=13)
        d.line((260,129,454,129),fill=ink,width=11)
        d.line((357,130,357,192),fill=ink,width=12)
        d.arc((309,164,363,217),0,180,fill=ink,width=11)
        text(357,249,'KEEP DRY',30,ink,'bold','mt')
    return np.asarray(img,dtype=float)


def build(output):
    src = np.zeros((2048,2048,3),dtype=np.uint8)
    rng = np.random.default_rng(34)
    for i,key in enumerate(PRINTS+list(PAINT)):
        x,y,w,h=region(key)
        if key in PRINTS:
            rgb = print_label(i)
        else:
            rgb = np.array(list(bytes.fromhex(PAINT[key])),dtype=float)
        card = key in ('kraft','inner','flute','handling')
        grain = rng.normal(0,6.5 if card else 2.4,(h,w,1))
        if card:
            grain += np.sin(np.arange(w)*1.3)[None,:,None]*2.2
            grain += rng.normal(0,2,(1,w,1))
        if key in ('edge','steel','pewter'):
            grain += rng.normal(0,4,(h,1,1))
        pad=8 if key in PRINTS else 5
        tex = np.clip(rgb+grain,0,255).astype(np.uint8)
        src[y-pad:y+h+pad,x-pad:x+w+pad]=np.pad(tex,((pad,pad),(pad,pad),(0,0)),mode='edge')
    output.mkdir(exist_ok=True,parents=True)
    Image.fromarray(src).save(output/'KH_ShopProps_BaseColor.png')


if __name__=='__main__':
    cli=argparse.ArgumentParser()
    cli.add_argument('folder',type=Path)
    build(cli.parse_args().folder)

# CS_Form のアイコンのなかったツールのアイコンを作る。 使い方: py -3 make-icons.py <出力フォルダ> [名前…]
# <名前>.ico(9つの大きさ入り)と、確認用の <名前>.png(256x256)ができる。
# ChotChotChat・WebCamera は CS_Wpf、FiddleAroundString・Othello は Essentials の同名ツールと同じ絵を使っている。
import math
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

S = 1024  # 大きく描いて縮める(輪郭がなめらかになる)
SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
WHITE = (255, 255, 255, 255)


def tile(top, bottom):
    """上から下へ色が変わる、角の丸い土台"""
    strip = Image.new("RGBA", (1, S))
    for y in range(S):
        t = y / (S - 1)
        strip.putpixel((0, y), tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((24, 24, S - 24, S - 24), radius=210, fill=255)
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    img.paste(strip.resize((S, S)), (0, 0), mask)
    return img


def layer(img, draw_fn, shadow=True):
    """絵を1枚重ねる。shadow なら、下にやわらかい影をつける"""
    top = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(top))
    if shadow:
        dark = Image.new("RGBA", (S, S), (0, 0, 0, 0))
        dark.paste((0, 0, 0, 90), (0, 16), top.split()[3])
        img.alpha_composite(dark.filter(ImageFilter.GaussianBlur(16)))
    img.alpha_composite(top)


def line(d, points, width, fill):
    """端と角を丸くした太い線"""
    d.line(points, fill=fill, width=width, joint="curve")
    for x, y in points:
        d.ellipse((x - width / 2, y - width / 2, x + width / 2, y + width / 2), fill=fill)


def polar(cx, cy, r, degree):
    a = math.radians(degree)
    return cx + r * math.cos(a), cy + r * math.sin(a)


def picture(d, box, sky, hill, sun):
    """山と太陽の「写真」(白いふちつき)"""
    x1, y1, x2, y2 = box
    w, h = x2 - x1, y2 - y1
    d.rounded_rectangle(box, radius=int(w * .09), fill=WHITE)
    m = w * .07
    d.rounded_rectangle((x1 + m, y1 + m, x2 - m, y2 - m), radius=int(w * .05), fill=sky)
    r = w * .085
    d.ellipse((x1 + w * .68 - r, y1 + h * .32 - r, x1 + w * .68 + r, y1 + h * .32 + r), fill=sun)
    base = y2 - m
    d.polygon([(x1 + m, base), (x1 + m, y1 + h * .72), (x1 + w * .36, y1 + h * .40), (x1 + w * .60, y1 + h * .70),
               (x1 + w * .72, y1 + h * .58), (x2 - m, y1 + h * .78), (x2 - m, base)], fill=hill)


def magic_circle(d, cx, cy, r, color, width):
    """二重の円に、三角を2つ重ねた星"""
    d.ellipse((cx - r, cy - r, cx + r, cy + r), outline=color, width=width)
    q = r * .80
    d.ellipse((cx - q, cy - q, cx + q, cy + q), outline=color, width=max(1, width // 2))
    for start in (-90, 90):
        p = [polar(cx, cy, q * .97, start + i * 120) for i in range(3)]
        line(d, p + [p[0]], int(width * .8), color)


def save(name, img, folder):
    img.resize((256, 256), Image.LANCZOS).save("%s/%s.ico" % (folder, name), format="ICO", sizes=[(s, s) for s in SIZES])


def run(icons):
    out = sys.argv[1]
    for name in sys.argv[2:] or icons:
        img = icons[name]()
        save(name, img, out)
        img.resize((256, 256), Image.LANCZOS).save("%s/%s.png" % (out, name))


INK = (40, 46, 70, 255)
GRAY = (200, 208, 224, 255)
RED, ORANGE, YELLOW = (232, 74, 74, 255), (250, 150, 50, 255), (255, 210, 80, 255)
GREEN, BLUE, PURPLE = (50, 180, 110, 255), (60, 120, 230, 255), (150, 90, 220, 255)


def art(top, bottom, *layers):
    """土台の色と、下から順に重ねる絵"""
    def make():
        img = tile(top, bottom)
        for fn in layers:
            layer(img, fn)
        return img
    return make


def text(d, x, y, s, size, fill, font="consolab.ttf"):
    """(x, y) を中心にした文字"""
    d.text((x, y), s, font=ImageFont.truetype(font, size), fill=fill, anchor="mm")


def box(d, x1, y1, x2, y2, fill, r=30, outline=None, width=0):
    d.rounded_rectangle((x1, y1, x2, y2), radius=r, fill=fill, outline=outline, width=width)


def window(d, x1, y1, x2, y2, bar=BLUE):
    """題名の帯がついた窓"""
    box(d, x1, y1, x2, y2, WHITE, 44)
    box(d, x1, y1, x2, y1 + 120, bar, 44)
    d.rectangle((x1, y1 + 70, x2, y1 + 120), fill=bar)
    for i in range(3):
        d.ellipse((x2 - 60 - i * 58, y1 + 42, x2 - 24 - i * 58, y1 + 78), fill=WHITE)


def paper(d, x1, y1, x2, y2, rows=0, color=GRAY):
    """文字の行が並んだ紙"""
    box(d, x1, y1, x2, y2, WHITE, 44)
    for i in range(rows):
        y = y1 + (y2 - y1) * (i + 1) / (rows + 1)
        box(d, x1 + 60, y - 18, x2 - (60 if i % 2 == 0 else 150), y + 18, color, 18)


def arrow(d, x1, y1, x2, y2, fill, width=60, head=110):
    """まっすぐな矢印"""
    a = math.degrees(math.atan2(y2 - y1, x2 - x1))
    line(d, [(x1, y1), polar(x2, y2, head, a + 180)], width, fill)
    d.polygon([(x2, y2), polar(x2, y2, head * 1.5, a + 150), polar(x2, y2, head * 1.5, a + 210)], fill=fill)


def gear(d, cx, cy, r, fill, hole):
    for i in range(8):
        line(d, [(cx, cy), polar(cx, cy, r, i * 45)], int(r * .36), fill)
    d.ellipse((cx - r * .78, cy - r * .78, cx + r * .78, cy + r * .78), fill=fill)
    d.ellipse((cx - r * .34, cy - r * .34, cx + r * .34, cy + r * .34), fill=hole)


def cells(d, x, y, w, h, gap, colors):
    """横一列のます目"""
    for i, c in enumerate(colors):
        box(d, x + i * (w + gap), y, x + i * (w + gap) + w, y + h, c, 22)


def tab_control(d):
    box(d, 130, 200, 380, 400, WHITE, 40)
    box(d, 400, 230, 630, 400, (190, 215, 250, 255), 40)
    box(d, 650, 230, 880, 400, (150, 190, 240, 255), 40)
    box(d, 130, 320, 894, 840, WHITE, 40)
    for i, w in enumerate((800, 640, 720)):
        box(d, 210, 430 + i * 120, w, 480 + i * 120, GRAY, 24)


def variable_argument(d):
    text(d, 512, 400, "f(…)", 330, WHITE)
    cells(d, 160, 640, 200, 170, 52, [YELLOW, (255, 160, 120, 255), (150, 230, 170, 255)])


def background_worker(d):
    window(d, 120, 150, 760, 640)
    box(d, 190, 380, 690, 450, GRAY, 35)
    box(d, 190, 380, 480, 450, GREEN, 35)


def bmp_to_gif(d):
    box(d, 110, 140, 560, 480, WHITE, 50)
    text(d, 335, 310, "BMP", 190, BLUE)
    box(d, 464, 560, 914, 900, YELLOW, 50)
    text(d, 689, 730, "GIF", 190, INK)


def capture_frame(d):
    for sx, sy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
        x, y = 512 - sx * 370, 512 - sy * 330
        line(d, [(x, y + sy * 170), (x, y), (x + sx * 170, y)], 56, WHITE)


def camera(d):
    box(d, 400, 310, 624, 440, INK, 40)
    box(d, 260, 370, 764, 720, INK, 60)
    d.ellipse((392, 420, 632, 660), fill=WHITE)
    d.ellipse((442, 470, 582, 610), fill=BLUE)


def class_list(d):
    for i, c in enumerate((BLUE, GREEN, ORANGE)):
        y = 160 + i * 250
        box(d, 140, y, 884, y + 200, WHITE, 44)
        box(d, 180, y + 40, 300, y + 160, c, 30)
        text(d, 240, y + 98, "C", 130, WHITE)
        box(d, 360, y + 80, 800 - i * 90, y + 124, GRAY, 22)


def context_help(d):
    d.polygon([(170, 150), (170, 700), (300, 580), (390, 790), (490, 745), (400, 545), (570, 530)], fill=WHITE)


def dialog(d):
    window(d, 120, 190, 904, 834)
    d.ellipse((200, 380, 360, 540), fill=BLUE)
    text(d, 280, 460, "i", 140, WHITE)
    box(d, 420, 400, 820, 444, GRAY, 22)
    box(d, 420, 480, 720, 524, GRAY, 22)
    box(d, 560, 650, 820, 760, BLUE, 40)


def cross_arrows(d, cx, cy, r, color):
    for a in (0, 90, 180, 270):
        arrow(d, cx, cy, *polar(cx, cy, r, a), color, 50, 80)


def draw_image(d):
    d.ellipse((150, 440, 570, 860), fill=WHITE)
    line(d, [(200, 210), (560, 330)], 54, RED)
    line(d, [(180, 340), (480, 420)], 54, BLUE)


def pencil(d):
    d.polygon([(470, 700), (770, 190), (900, 266), (600, 776)], fill=YELLOW)
    d.polygon([(470, 700), (600, 776), (450, 880)], fill=(250, 220, 180, 255))
    d.polygon([(457, 820), (500, 845), (450, 880)], fill=INK)
    d.polygon([(770, 190), (804, 132), (934, 208), (900, 266)], fill=RED)


def drop_down(d):
    box(d, 130, 200, 894, 390, WHITE, 44)
    d.polygon([(720, 255), (840, 255), (780, 340)], fill=BLUE)
    box(d, 200, 272, 560, 318, GRAY, 22)


def drop_down_list(d):
    box(d, 130, 440, 894, 850, WHITE, 44)
    box(d, 130, 560, 894, 700, (170, 205, 255, 255), 0)
    for y, w in ((500, 620), (630, 700), (775, 540)):
        box(d, 200, y - 22, w, y + 22, BLUE if y == 630 else GRAY, 22)


def encryption(d):
    text(d, 290, 330, "A", 330, WHITE)
    text(d, 734, 330, "#", 330, YELLOW)
    arrow(d, 410, 330, 620, 330, WHITE, 44, 80)
    d.ellipse((180, 580, 440, 840), outline=YELLOW, width=70)
    line(d, [(430, 710), (840, 710)], 70, YELLOW)
    line(d, [(820, 710), (820, 830)], 60, YELLOW)
    line(d, [(690, 710), (690, 800)], 60, YELLOW)


def fizz_buzz(d):
    d.ellipse((90, 130, 590, 630), fill=(110, 220, 240, 255))
    text(d, 340, 380, "3", 340, WHITE)
    d.ellipse((434, 394, 934, 894), fill=YELLOW)
    text(d, 684, 644, "5", 340, INK)


def charts(d):
    d.pieslice((120, 130, 580, 590), 0, 250, fill=YELLOW)
    d.pieslice((120, 130, 580, 590), 250, 360, fill=RED)
    line(d, [(160, 860), (380, 700), (560, 780), (860, 420)], 56, WHITE)
    for x, y in ((160, 860), (380, 700), (560, 780), (860, 420)):
        d.ellipse((x - 48, y - 48, x + 48, y + 48), fill=GREEN)


def console(d):
    box(d, 110, 170, 914, 854, (28, 32, 44, 255), 60)
    box(d, 110, 170, 914, 270, GRAY, 50)
    text(d, 512, 480, "Hello", 230, (120, 240, 150, 255))
    text(d, 512, 690, "World", 230, WHITE)


def screens(d):
    for x, y, c in ((110, 170, BLUE), (530, 170, GREEN), (320, 520, ORANGE)):
        box(d, x, y, x + 384, y + 260, WHITE, 36)
        box(d, x + 34, y + 34, x + 350, y + 226, c, 16)
        box(d, x + 162, y + 255, x + 222, y + 310, WHITE, 0)
        box(d, x + 100, y + 295, x + 284, y + 330, WHITE, 16)


def pass_value(d):
    window(d, 90, 150, 500, 520)
    window(d, 524, 510, 934, 880, ORANGE)


def merge(d):
    picture(d, (90, 150, 480, 480), (150, 210, 255, 255), GREEN, YELLOW)
    picture(d, (544, 150, 934, 480), (255, 200, 160, 255), PURPLE, WHITE)
    picture(d, (230, 600, 794, 910), (150, 210, 255, 255), GREEN, YELLOW)


def crop(d):
    line(d, [(270, 110), (270, 754), (914, 754)], 70, WHITE)
    line(d, [(110, 270), (754, 270), (754, 914)], 70, WHITE)


def sequence(d):
    for x, c in ((250, YELLOW), (774, (150, 230, 170, 255))):
        line(d, [(x, 340), (x, 880)], 26, WHITE)
        box(d, x - 140, 140, x + 140, 330, c, 40)
        text(d, x, 232, "A" if x < 500 else "B", 160, INK)
    arrow(d, 270, 480, 760, 480, WHITE, 40, 80)
    arrow(d, 754, 720, 264, 720, WHITE, 40, 80)


def bars(d):
    for i, (w, c) in enumerate(((820, GREEN), (560, YELLOW), (360, ORANGE))):
        y = 200 + i * 230
        box(d, 130, y, 894, y + 150, WHITE, 75)
        box(d, 154, y + 24, w, y + 126, c, 51)


def resize(d):
    box(d, 130, 130, 894, 894, None, 50, WHITE, 40)
    picture(d, (170, 500, 560, 850), (150, 210, 255, 255), GREEN, YELLOW)


def rotation(d):
    pts = [polar(512, 540, 300, a - 28) for a in (40, 140, 220, 320)]
    d.polygon(pts, fill=WHITE)
    d.arc((120, 120, 904, 904), 215, 325, fill=YELLOW, width=60)
    x, y = polar(512, 512, 362, 325)
    d.polygon([polar(x, y, 130, 55), polar(x, y, 100, 325), polar(x, y, 100, 145)], fill=YELLOW)


def compare(d):
    paper(d, 100, 170, 470, 700, 4)
    paper(d, 554, 170, 924, 700, 4)
    box(d, 614, 364, 864, 400, RED, 18)


def equal(d):
    d.ellipse((352, 600, 672, 920), fill=YELLOW)
    line(d, [(440, 720), (584, 720)], 40, INK)
    line(d, [(440, 800), (584, 800)], 40, INK)
    line(d, [(560, 660), (464, 860)], 34, RED)


def thumbnails(d):
    tones = ((150, 210, 255, 255), (255, 200, 160, 255), (200, 240, 190, 255), (220, 200, 255, 255))
    for i, sky in enumerate(tones):
        x, y = 110 + i % 2 * 420, 140 + i // 2 * 390
        picture(d, (x, y, x + 384, y + 350), sky, (GREEN, PURPLE, BLUE, ORANGE)[i], YELLOW)


def xml_file(d):
    box(d, 180, 110, 844, 914, WHITE, 60)
    text(d, 512, 380, "</>", 300, ORANGE)
    text(d, 512, 700, "XML", 250, INK)


ICONS = {
    "BackgroundWorker": art((110, 170, 240), (40, 80, 170), background_worker, lambda d: gear(d, 700, 700, 220, YELLOW, INK)),
    "Bmp2Gif": art((190, 130, 240), (100, 60, 180), bmp_to_gif, lambda d: arrow(d, 335, 520, 440, 760, WHITE, 50, 80)),
    "CaptureWindow": art((90, 200, 200), (20, 110, 130), capture_frame, camera),
    "ClassList": art((130, 150, 230), (60, 70, 160), class_list),
    "ContextHelp": art((90, 170, 250), (30, 90, 200), context_help, lambda d: text(d, 730, 480, "?", 640, YELLOW)),
    "Dialog": art((140, 160, 190), (70, 86, 120), dialog),
    "DialogChild": art((120, 200, 170), (30, 120, 110), lambda d: window(d, 90, 120, 710, 650), lambda d: window(d, 400, 440, 934, 900, ORANGE)),
    "DrawImage": art((90, 100, 130), (40, 46, 70), draw_image, pencil),
    "DropDown": art((120, 160, 240), (60, 80, 190), drop_down, drop_down_list),
    "Encryption": art((80, 90, 130), (30, 34, 60), encryption),
    "FizzBuzz": art((240, 120, 170), (180, 50, 120), fizz_buzz),
    "Graphics": art((80, 110, 170), (30, 50, 100), charts),
    "HelloWorld": art((120, 130, 150), (60, 66, 84), console),
    "MoveDialog": art((250, 170, 90), (220, 100, 40), lambda d: window(d, 250, 290, 774, 734), lambda d: cross_arrows(d, 512, 580, 420, INK)),
    "MultiScreen": art((100, 110, 200), (50, 50, 130), screens),
    "PassValue": art((110, 200, 150), (30, 130, 90), pass_value, lambda d: arrow(d, 330, 440, 700, 720, RED, 60, 110)),
    "PictMerge": art((240, 150, 120), (190, 70, 80), merge, lambda d: arrow(d, 512, 440, 512, 660, WHITE, 60, 100)),
    "PictTrimming": art((90, 180, 160), (30, 110, 110), lambda d: picture(d, (270, 270, 754, 754), (150, 210, 255, 255), GREEN, YELLOW), crop),
    "PlantUML": art((100, 170, 110), (30, 100, 60), sequence),
    "ProgressBar": art((90, 130, 210), (40, 60, 140), bars),
    "ResizeImg": art((110, 160, 230), (50, 80, 180), resize, lambda d: arrow(d, 580, 480, 820, 220, YELLOW, 56, 100)),
    "Rotation": art((180, 120, 230), (90, 50, 170), rotation),
    "StrCompare": art((90, 170, 220), (30, 90, 160), compare, equal),
    "TabControl": art((90, 140, 220), (40, 70, 160), tab_control),
    "Thumbnail": art((100, 110, 140), (50, 56, 80), thumbnails),
    "VariableArgument": art((150, 110, 210), (80, 50, 150), variable_argument),
    "XmlReadWrite": art((250, 170, 90), (220, 100, 40), xml_file),
}

if __name__ == "__main__":
    run(ICONS)

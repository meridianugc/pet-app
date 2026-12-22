"""Real gun photos from Wikimedia Commons, only public domain, CC0, CC BY and CC BY-SA.
  python photos.py find WORK [keys...]     candidates per gun: WORK/key/N.jpg, WORK/key/info.json, WORK/key.jpg (sheet)
  python photos.py use WORK DEST picks.txt  picks.txt lines: "key 3 0 5" -> DEST/key_1.jpg.. (2:1, 1024 wide) and credits.txt"""
import sys, os, json, re, html, time, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFilter
import io
API = "https://commons.wikimedia.org/w/api.php"
Q = dict(glock17="Glock 17 pistol", m1911="M1911A1 pistol", mp5="Heckler Koch MP5", rem870="Remington 870 shotgun", m4a1="M4A1 carbine", makarov="Makarov PM pistol", mac10="MAC-10 submachine gun", rem700="Remington 700 rifle", mosin="Mosin-Nagant 91/30 sniper",
    m9="Beretta 92FS", p226="SIG P226", usp45="HK USP pistol", cz75="CZ 75 pistol", deagle="Desert Eagle pistol", hipower="Browning Hi-Power", ppk="Walther PPK", fiveseven="FN Five-seven pistol", mp9="Smith Wesson M&P pistol", luger="Luger P08 pistol",
    python357="Colt Python revolver", model29="Smith Wesson Model 29", saa="Colt Single Action Army", model10="Smith Wesson Model 10", uzi="Uzi submachine gun", p90="FN P90", ump45="HK UMP", thompson="Thompson submachine gun M1928", mp7="HK MP7", scorpion="Skorpion vz. 61",
    moss500="Mossberg 500", benelli_m4="Benelli M4", spas12="Franchi SPAS-12", doublebarrel="sawed-off double barrel shotgun", saiga12="Saiga-12", m16a2="M16A2 rifle", scarh="FN SCAR-H", ak47="AK-47 rifle", galil="IMI Galil", g36="HK G36", aug="Steyr AUG", famas="FAMAS rifle",
    fal="FN FAL", g3="HK G3 rifle", m14="M14 rifle", garand="M1 Garand", sks="SKS rifle", win94="Winchester Model 1894", barrett="Barrett M82", awm="Accuracy International Arctic Warfare rifle", svd="Dragunov SVD", m249="M249 SAW", m60="M60 machine gun", pkm="PKM machine gun", rpk="RPK machine gun")
OK = re.compile(r"^(public domain|pd|cc0|cc[ -]by(-sa)?[ -]\d)", re.I)
UA = {"User-Agent": "game-photo-fetch/1.0 (python-urllib)"}
def get(url):
    for i in range(5):
        try: return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=40).read()
        except Exception as e:
            err = e; time.sleep(2 + 3 * i)
    raise err
def text(s): return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s or ""))).strip()
def find(work, key):
    d = os.path.join(work, key); os.makedirs(d, exist_ok=True)
    p = dict(action="query", format="json", generator="search", gsrsearch=Q[key] + " filetype:bitmap", gsrnamespace=6, gsrlimit=40, prop="imageinfo", iiprop="url|size|extmetadata|mime", iiurlwidth=640)
    pages = sorted(json.loads(get(API + "?" + urllib.parse.urlencode(p))).get("query", {}).get("pages", {}).values(), key=lambda x: x["index"])
    out = []
    for g in pages:
        i = g["imageinfo"][0]; m = i.get("extmetadata", {}); lic = text(m.get("LicenseShortName", {}).get("value"))
        if not OK.match(lic) or i["width"] < 900 or i["width"] / i["height"] < 1.15 or i.get("mime") not in ("image/jpeg", "image/png"): continue
        out.append(dict(title=g["title"], thumb=i["thumburl"], url=i["url"], page=i["descriptionurl"], width=i["width"], height=i["height"], license=lic, author=text(m.get("Artist", {}).get("value"))[:80] or "Unknown"))
        if len(out) == 12: break
    s = Image.new("RGB", (4 * 320, 3 * 200), "white"); dr = ImageDraw.Draw(s)
    for n, c in enumerate(out):
        try:
            im = Image.open(io.BytesIO(get(c["thumb"]))); im = im.convert("RGBA"); bg = Image.new("RGBA", im.size, "white"); bg.alpha_composite(im); im = bg.convert("RGB")
        except Exception as e: c["bad"] = str(e); continue
        im.thumbnail((316, 180)); s.paste(im, (n % 4 * 320, n // 4 * 200 + 14)); dr.text((n % 4 * 320 + 3, n // 4 * 200 + 1), f"{key} {n} {c['license'][:14]} {c['title'][5:38]}", fill="red")
    s.save(os.path.join(work, key + ".jpg"), quality=80); json.dump(out, open(os.path.join(d, "info.json"), "w"), indent=1); print(key, len(out), flush=True)
def frame(im):
    """Trims plain margins, then pads to 2:1 with the photo's own edge color or a soft blur of itself."""
    im = im.convert("RGBA"); bg = Image.new("RGBA", im.size, "white"); bg.alpha_composite(im); im = bg.convert("RGB"); im.thumbnail((2000, 2000))
    small = im.resize((200, max(1, 200 * im.height // im.width))); px = small.load(); W, H = small.size
    edge = [px[x, y] for x in range(W) for y in (0, H-1)] + [px[x, y] for y in range(H) for x in (0, W-1)]
    med = tuple(sorted(c[i] for c in edge)[len(edge)//2] for i in range(3)); plain = sum(max(abs(c[i]-med[i]) for i in range(3)) < 18 for c in edge) / len(edge) > 0.93
    if plain:
        from PIL import ImageChops
        box = ImageChops.difference(im, Image.new("RGB", im.size, med)).convert("L").point(lambda v: 255 if v > 28 else 0).filter(ImageFilter.MedianFilter(5)).getbbox()
        if box:
            m = int(im.width * 0.03); im = im.crop((max(0, box[0]-m), max(0, box[1]-m), min(im.width, box[2]+m), min(im.height, box[3]+m)))
    w, h = im.size
    if w / h > 2: size = (w, w // 2)
    else:
        if not plain and w / h > 1.25:      # a scene: crop a little of the height before padding
            nh = int(max(w / 2, h * 0.8)); t = (h - nh) // 2; im = im.crop((0, t, w, t + nh)); w, h = im.size
        size = (h * 2, h) if w / h < 2 else (w, w // 2)
    if plain: c = Image.new("RGB", size, med)
    else:
        k = max(size[0] / w, size[1] / h); c = im.resize((int(w*k)+1, int(h*k)+1)).crop((0, 0, *size)).resize((256, 128)).filter(ImageFilter.GaussianBlur(9)).resize(size)
    c.paste(im, ((size[0] - w) // 2, (size[1] - h) // 2)); return c.resize((1024, 512), Image.LANCZOS)
def use(work, dest, picks):
    os.makedirs(dest, exist_ok=True); jobs = []
    for line in open(picks):
        a = line.split()
        if len(a) < 2: continue
        info = json.load(open(os.path.join(work, a[0], "info.json")))
        for n, k in enumerate(a[1:], 1): jobs.append((f"{a[0]}_{n}", info[int(k)]))
    def one(j):
        name, c = j; url = c["thumb"].replace("/640px-", "/1280px-") if c["width"] > 1280 else c["url"]
        frame(Image.open(io.BytesIO(get(url)))).save(os.path.join(dest, name + ".jpg"), quality=86)
        return "|".join((name, c["author"].replace("|", "/"), c["license"], c["page"]))
    with ThreadPoolExecutor(3) as ex: rows = list(ex.map(one, jobs))
    open(os.path.join(dest, "credits.txt"), "w").write("\n".join(rows) + "\n"); print(len(rows), "photos")
if __name__ == "__main__":
    if sys.argv[1] == "find":
        with ThreadPoolExecutor(3) as ex: list(ex.map(lambda k: find(sys.argv[2], k), sys.argv[3:] or list(Q)))
    else: use(*sys.argv[2:5])

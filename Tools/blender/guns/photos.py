"""Real gun photos from Wikimedia Commons, only public domain, CC0, CC BY and CC BY-SA.
  python photos.py find WORK [keys...]      candidates per gun, no downloads: WORK/key/info.json
  python photos.py fetch WORK picks.txt     downloads only the picked ones as WORK/key/N.img, one a minute at most
  python photos.py use WORK DEST picks.txt  picks.txt lines: "key 3 0 5" -> DEST/key_1.jpg.. (2:1, 1024 wide) and credits.txt"""
import sys, os, json, re, html, time, urllib.parse, urllib.request, urllib.error
from concurrent.futures import ThreadPoolExecutor
from PIL import Image, ImageDraw, ImageFilter
import io
ARTICLE = dict(glock17="Glock", m1911="M1911 pistol", mp5="Heckler & Koch MP5", rem870="Remington Model 870", m4a1="M4 carbine", makarov="Makarov pistol", mac10="MAC-10", rem700="Remington Model 700", mosin="Mosin–Nagant",
    m9="Beretta 92", p226="SIG Sauer P226", usp45="Heckler & Koch USP", cz75="CZ 75", deagle="Desert Eagle", hipower="Browning Hi-Power", ppk="Walther PP", fiveseven="FN Five-seven", mp9="Smith & Wesson M&P", luger="Luger pistol",
    python357="Colt Python", model29="Smith & Wesson Model 29", saa="Colt Single Action Army", model10="Smith & Wesson Model 10", uzi="Uzi", p90="FN P90", ump45="Heckler & Koch UMP", thompson="Thompson submachine gun", mp7="Heckler & Koch MP7", scorpion="Škorpion",
    moss500="Mossberg 500", benelli_m4="Benelli M4", spas12="Franchi SPAS-12", doublebarrel="Sawed-off shotgun", saiga12="Saiga-12", m16a2="M16 rifle", scarh="FN SCAR", ak47="AK-47", galil="IMI Galil", g36="Heckler & Koch G36", aug="Steyr AUG", famas="FAMAS",
    fal="FN FAL", g3="Heckler & Koch G3", m14="M14 rifle", garand="M1 Garand", sks="SKS", win94="Winchester Model 1894", barrett="Barrett M82", awm="Accuracy International Arctic Warfare", svd="Dragunov sniper rifle", m249="M249 light machine gun", m60="M60 machine gun", pkm="PK machine gun", rpk="RPK")
CATEGORY = dict(glock17="Glock 17", m1911="M1911A1", rem870="Remington 870", m4a1="M4 carbine", makarov="Makarov PM", rem700="Remington 700", mosin="Mosin-Nagant M1891/30", m9="Beretta 92FS", ppk="Walther PPK", luger="Luger P08", saa="Colt Single Action Army", scorpion="Škorpion vz. 61", m16a2="M16A2",
    scarh="FN SCAR-H", svd="Dragunov SVD", m249="M249", m60="M60 machine gun", pkm="PKM", awm="Accuracy International AWM", thompson="Thompson submachine gun M1928", win94="Winchester Model 1894", garand="M1 Garand", mp5="Heckler & Koch MP5")
Q = ARTICLE
OK = re.compile(r"^(public domain|pd|cc0|cc[ -]by(-sa)?[ -]\d)", re.I)
UA = {"User-Agent": "game-photo-fetch/1.0 (python-urllib)"}
def get(url):
    """One request at a time, waiting as long as the server asks when it says slow down."""
    for i in range(8):
        try: return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=40).read()
        except urllib.error.HTTPError as e:
            err = e
            if e.code == 404: raise
            print("  wait", e.code, e.headers.get("retry-after"), url[:60], flush=True)
            time.sleep(int(e.headers.get("retry-after") or 5 + 5 * i) + 1)
        except Exception as e: err = e; time.sleep(3 + 3 * i)
    raise err
def text(s): return re.sub(r"\s+", " ", html.unescape(re.sub(r"<[^>]+>", "", s or ""))).strip()
def ask(site, **p):
    """An API question, asked again politely while the wiki says it is busy."""
    for i in range(6):
        r = json.loads(get(f"https://{site}/w/api.php?" + urllib.parse.urlencode(dict(p, action="query", format="json", maxlag=5))))
        if "error" not in r: return r
        time.sleep(6 + 6 * i)
    raise SystemExit(str(r["error"])[:200])
INFO = dict(prop="imageinfo", iiprop="url|size|extmetadata|mime", iiurlwidth=960, iiextmetadatafilter="LicenseShortName|Artist")
def find(work, key):
    d = os.path.join(work, key); os.makedirs(d, exist_ok=True)
    if os.path.exists(os.path.join(d, "info.json")): return
    # The pictures of the gun's encyclopedia article first, then its Commons category.
    pages = []
    for site, gen in (("en.wikipedia.org", dict(generator="images", titles=ARTICLE[key], redirects=1, gimlimit=60)),
                      ("commons.wikimedia.org", dict(generator="categorymembers", gcmtitle="Category:" + CATEGORY.get(key, ARTICLE[key]), gcmtype="file", gcmlimit=60))):
        if len(pages) > 14: break
        got = ask(site, **gen, **INFO).get("query", {}).get("pages", {}).values(); pages += [g for g in got if g.get("imageinfo") and g["title"] not in {x["title"] for x in pages}]
        time.sleep(1.5)
    out = []
    for g in pages:
        i = g["imageinfo"][0]; g["title"] = g["title"]; m = i.get("extmetadata", {}); lic = text(m.get("LicenseShortName", {}).get("value"))
        if not OK.match(lic) or i["width"] < 900 or i["width"] / i["height"] < 1.15 or i.get("mime") not in ("image/jpeg", "image/png") or i.get("size", 0) > 6e6: continue
        out.append(dict(title=g["title"], url=i["url"], page=i["descriptionurl"], width=i["width"], height=i["height"], size=i.get("size", 0), license=lic, author=text(m.get("Artist", {}).get("value"))[:80] or "Unknown"))
        if len(out) == 30: break
    json.dump(out, open(os.path.join(d, "info.json"), "w"), indent=1); print(key, len(out), flush=True)
def fetch(work, picks, gap=45):
    for line in open(picks):
        a = line.split()
        if len(a) < 2: continue
        info = json.load(open(os.path.join(work, a[0], "info.json")))
        for k in a[1:]:
            path = os.path.join(work, a[0], k + ".img")
            if os.path.exists(path): continue
            raw = get(info[int(k)]["url"].split("?")[0]); open(path, "wb").write(raw); print(a[0], k, len(raw), flush=True); time.sleep(gap)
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
        for n, k in enumerate(a[1:], 1): jobs.append((f"{a[0]}_{n}", k, info[int(k)]))
    def one(j):
        name, k, c = j
        frame(Image.open(os.path.join(work, name.rsplit("_", 1)[0], f"{k}.img"))).save(os.path.join(dest, name + ".jpg"), quality=86)
        return "|".join((name, c["author"].replace("|", "/"), c["license"], c["page"]))
    with ThreadPoolExecutor(3) as ex: rows = list(ex.map(one, jobs))
    open(os.path.join(dest, "credits.txt"), "w").write("\n".join(rows) + "\n"); print(len(rows), "photos")
if __name__ == "__main__":
    if sys.argv[1] == "find":
        with ThreadPoolExecutor(1) as ex: list(ex.map(lambda k: find(sys.argv[2], k), sys.argv[3:] or list(Q)))
    elif sys.argv[1] == "fetch": fetch(*sys.argv[2:4])
    else: use(*sys.argv[2:5])

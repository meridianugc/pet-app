"""Gives every Malibu house a real opening where its garage door is: the door comes out of the wall and becomes a part of its own,
"Garage0" (and "Garage1"), that the game can roll up. Works on the finished .fbx files, so the houses stay exactly as they are.
    python3 Tools/blender/malibu/cut_garages.py FOLDER_WITH_THE_FBX_FILES
Run it again after exporting a house anew; a file that already has its doors cut is left alone."""
import math, os, struct, sys, zlib
# half the width of the street wall, then each door: from, to (metres from the +x corner), top. The same numbers as in houses.py.
HOUSES = dict(bluff=(7.6, [(1.0, 5.9, 2.15)]), seaglass=(8.0, [(.8, 6.0, 2.2)]), sunset=(8.2, [(.7, 6.3, 2.2)]), overlook=(8.2, [(.8, 6.2, 2.2)]),
              casa=(8.4, [(.8, 3.5, 2.15), (3.9, 6.6, 2.15)]), barn=(7.8, [(.8, 6.0, 2.2)]), mid=(8.6, [(.8, 6.2, 2.2)]), cottage=(6.9, [(.8, 5.2, 2.15)]), pacific=(8.8, [(.8, 6.6, 2.25)]))
PLAIN = {'Y': 'h', 'C': 'b', 'I': 'i', 'L': 'q', 'F': 'f', 'D': 'd'}; MANY = {'i': 'i', 'l': 'q', 'f': 'f', 'd': 'd', 'b': 'b'}
class Node:
    def __init__(s, name, props, kids, null): s.name, s.props, s.kids, s.null = name, props, kids, null      # props: [type, value]
    def all(s, n): return [k for k in s.kids if k.name == n]
    def one(s, n): return s.all(n)[0]
    def copy(s): return Node(s.name, [list(p) for p in s.props], [k.copy() for k in s.kids], s.null)
def read(d):
    if struct.unpack_from('<I', d, 23)[0] >= 7500: raise SystemExit("expected an older binary FBX")
    def node(o):
        end, n, _ = struct.unpack_from('<III', d, o); k = d[o + 12]; name = d[o + 13:o + 13 + k].decode(); o += 13 + k
        if end == 0: return None, o
        props = []
        for _ in range(n):
            t = chr(d[o]); o += 1
            if t in PLAIN: f = '<' + PLAIN[t]; props.append([t, struct.unpack_from(f, d, o)[0]]); o += struct.calcsize(f)
            elif t in 'SR': k = struct.unpack_from('<I', d, o)[0]; props.append([t, d[o + 4:o + 4 + k]]); o += 4 + k
            else:
                c, packed, size = struct.unpack_from('<III', d, o); raw = d[o + 12:o + 12 + size]; o += 12 + size
                props.append([t, struct.unpack(f'<{c}{MANY[t]}', zlib.decompress(raw) if packed else raw)])
        kids, null = [], False
        while o < end:
            k, o = node(o)
            if k is None: null = True; break
            kids.append(k)
        return Node(name, props, kids, null), end
    o, top = 27, []
    while True:
        k, o = node(o)
        if k is None: return top, d[o:]
        top.append(k)
def write(head, top, foot):
    out = bytearray(head)
    def put(n):
        at = len(out); out.extend(bytes(12)); name = n.name.encode(); out.append(len(name)); out.extend(name); p0 = len(out)
        for t, v in n.props:
            out.append(ord(t))
            if t in PLAIN: out.extend(struct.pack('<' + PLAIN[t], v))
            elif t in 'SR': out.extend(struct.pack('<I', len(v)) + v)
            else:
                raw = struct.pack(f'<{len(v)}{MANY[t]}', *v); z = zlib.compress(raw, 1) if len(raw) > 128 else raw
                out.extend(struct.pack('<III', len(v), int(z is not raw), len(z)) + z)
        p1 = len(out)
        for k in n.kids: put(k)
        if n.null: out.extend(bytes(13))
        struct.pack_into('<III', out, at, len(out), len(n.props), p1 - p0)
    for n in top: put(n)
    out.extend(bytes(13)); out.extend(foot[:16] + bytes(4)); out.extend(bytes(16 - len(out) % 16)); out.extend(foot[-140:]); return bytes(out)
def keep(geo, want, mats=None):
    """the same mesh with only some of its faces. mats: new numbers for its materials"""
    g = geo.copy(); v = g.one('Vertices').props[0][1]; faces, cur = [], []
    for c, i in enumerate(g.one('PolygonVertexIndex').props[0][1]):
        cur.append((c, ~i if i < 0 else i))
        if i < 0: faces.append(cur); cur = []
    new, verts, idx, edges, corners, seen = {}, [], [], [], [], set()
    for f in want:
        ids = []
        for c, i in faces[f]:
            if i not in new: new[i] = len(new); verts.extend(v[i * 3:i * 3 + 3])
            ids.append(new[i]); corners.append(c)
        for j, a in enumerate(ids):
            e = tuple(sorted((a, ids[(j + 1) % len(ids)])))
            if e not in seen: seen.add(e); edges.append(len(idx) + j)
        idx.extend(ids[:-1] + [~ids[-1]])
    g.one('Vertices').props[0][1] = tuple(verts); g.one('PolygonVertexIndex').props[0][1] = tuple(idx); g.one('Edges').props[0][1] = tuple(edges)
    for layer, data, index, n in (('LayerElementNormal', 'Normals', 'NormalsIndex', 3), ('LayerElementUV', 'UV', 'UVIndex', 2)):
        l = g.one(layer); d = l.one(data).props[0][1]; was = l.one(index).props[0][1]; new, vals, ix = {}, [], []
        for c in corners:
            i = was[c]
            if i not in new: new[i] = len(new); vals.extend(d[i * n:i * n + n])
            ix.append(new[i])
        l.one(data).props[0][1] = tuple(vals); l.one(index).props[0][1] = tuple(ix)
    m = g.one('LayerElementMaterial').one('Materials').props[0]; m[1] = tuple(mats[m[1][f]] if mats else m[1][f] for f in want); return g
def cut(path, w, doors):
    d = open(path, 'rb').read(); top, foot = read(d); by = {n.name: n for n in top}; objs, links, defs = by['Objects'], by['Connections'], by['Definitions']
    called = lambda n: n.props[1][1].split(b'\0')[0].decode(); models = {called(n): n for n in objs.all('Model')}; geos = {called(n): n for n in objs.all('Geometry')}
    if 'Garage0' in models: return print(os.path.basename(path), "already done")
    near, geo = models['Near'], geos['Near']; names = {n.props[0][1]: called(n) for n in objs.all('Material')}
    mats = [c.props[1][1] for c in links.kids if c.props[2][1] == near.props[0][1] and c.props[1][1] in names]
    v = geo.one('Vertices').props[0][1]; faces, cur = [], []
    for i in geo.one('PolygonVertexIndex').props[0][1]:
        cur.append(~i if i < 0 else i)
        if i < 0: faces.append([v[j * 3:j * 3 + 3] for j in cur]); cur = []
    kind = geo.one('LayerElementMaterial').one('Materials').props[0][1]; used = set(); said = []
    for n, (a, b, h) in enumerate(doors):
        # In the file x runs the other way.
        inside = lambda p: a - w - .002 <= p[0] <= b - w + .002 and -.002 <= p[1] <= h + .002 and -.17 < p[2] < -.05
        mine = [f for f, q in enumerate(faces) if all(map(inside, q))]; panel = max(set(kind[f] for f in mine), key=[kind[f] for f in mine].count)
        back = [f for f in mine if names[mats[kind[f]]] == 'Flat#FFFFFF' and max(p[0] for p in faces[f]) - min(p[0] for p in faces[f]) > b - a - .01]
        assert len(back) == 1 and len(mine) >= 31, (path, len(mine), back)
        used.update(mine); order = sorted(set(kind[f] for f in mine if f not in back), key=lambda m: m != panel)
        # The sheet behind the boards takes the boards' own wood: one material less to draw.
        to = {m: i for i, m in enumerate(order)}; to[kind[back[0]]] = to.get(kind[back[0]], 0)
        part = keep(geo, mine, to); part.props[0][1] = 700000100 + n; part.props[1][1] = f'Garage{n}'.encode() + b'\0\1Geometry'
        node = near.copy(); node.props[0][1] = 700000200 + n; node.props[1][1] = f'Garage{n}'.encode() + b'\0\1Model'
        objs.kids.insert(objs.kids.index(geo) + 1 + n, part); objs.kids.insert(objs.kids.index(near) + 1 + n, node)
        for x, y in [(node.props[0][1], 0), (part.props[0][1], node.props[0][1])] + [(mats[m], node.props[0][1]) for m in order]: links.kids.append(Node('C', [['S', b'OO'], ['L', x], ['L', y]], [], False))
        said.append(f"{len(mine)} faces of {', '.join(names[mats[m]] for m in order)}")
    objs.kids[objs.kids.index(geo)] = keep(geo, [f for f in range(len(faces)) if f not in used])
    defs.one('Count').props[0][1] += 2 * len(doors)
    for t in defs.all('ObjectType'):
        if t.props[0][1] in (b'Geometry', b'Model'): t.one('Count').props[0][1] += len(doors)
    out = write(d[:27], top, foot); open(path, 'wb').write(out); print(os.path.basename(path), len(d), "->", len(out), '; '.join(said))
if __name__ == '__main__':
    for k, (w, doors) in HOUSES.items():
        for kind in ('hill', 'beach'): cut(os.path.join(sys.argv[1], f'{k}-{kind}.fbx'), w, doors)

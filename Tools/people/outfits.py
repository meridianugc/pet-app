import sys; sys.path.insert(0, '/root/rh')
import bpy, math
from mathutils import Vector
import look as L
TEX = L.TEX

def top_pred(fr, sleeve=0.4, drop=0.08, neck=0.035, vneck=0.0):
    def p(c):
        t = fr.arm_t(c)
        if t > sleeve: return False
        if t < 0 and c.z < fr.waist - drop: return False
        if c.z > fr.neck.z - neck + (0.0 if t >= 0 else 0): 
            return False
        if vneck > 0 and c.y < fr.spine3.y - 0.02 and abs(c.x) < vneck * (c.z - (fr.neck.z - 0.25)) / 0.25 and c.z > fr.neck.z - 0.25: return False
        return True
    return p

def pants_pred(fr, length=0.97, rise=0.02):
    def p(c):
        if fr.arm_t(c) >= 0: return False
        if c.z > fr.waist + rise: return False
        return fr.leg_s(c) < length
    return p

def zsnap(z): return lambda p: Vector((p.x, p.y, z))
def armsnap(fr, t):
    def f(p):
        sd = 'l' if p.x > 0 else 'r'; a, b = fr.sh[sd], fr.wr[sd]; d = b - a
        tt = (p - a).dot(d) / d.length_squared
        if tt < 0.05: return None
        return p - d * (tt - t)
    return f
def legsnap(fr, s):
    def f(p):
        sd = 'l' if p.x > 0 else 'r'
        if p.z > fr.waist - 0.12: return None
        return Vector((p.x, p.y, fr.hip[sd].z - s * (fr.hip[sd].z - fr.ank[sd].z)))
    return f

def make(look):
    """look: dict(male, skin_stubble, hair, top, pants, shoes...)"""
    def dress(Vb, Vmh, arm, body):
        fr = L.Frame(Vb); fr.set_body(body)
        out = []
        L.paint_skin(body, Vb, look)
        png = L.bake_skin(body, 2048, '/root/rh/out/%s_skin.png' % look['name'])
        body.data.materials.append(L.material('Skin', look.get('preview_skin', (0.85, 0.64, 0.52)), png, rough=0.55))
        out.append(L.eyes(Vmh, arm, body))
        out.append(L.lashes(Vb, arm, body))
        hc = look.get('hair_color', (0.12, 0.08, 0.05))
        hs = look.get('hair', 'short')
        if hs == 'bald': pass
        if hs in ('short', 'buzz'): out.append(L.hair_cap(Vb, arm, body, hs, hc))
        elif hs in ('long', 'mid'):
            out.append(L.hair_cap(Vb, arm, body, 'long', hc)); out.append(L.hair_long(Vb, arm, body, hc, 1.0 if hs == 'long' else 0.55))
        elif hs == 'bun':
            out.append(L.hair_cap(Vb, arm, body, 'bun', hc)); out.append(L.hair_bun(Vb, arm, body, hc))
        covered = []
        # layering: a closed top hides the pants under it, so the pants stop a little
        # under its hem and sit well inside it; a tucked shirt sits well inside the pants
        hem = None; top_off = None; tucked = None
        for kind, args in look['wear']:
            if kind == 'tee':
                sl, dr = args.get('sleeve', 0.4), args.get('drop', 0.1)
                pr = top_pred(fr, sleeve=sl, drop=dr)
                sn = [zsnap(fr.neck.z - 0.035), zsnap(fr.waist - dr), armsnap(fr, sl)]
                out.append(L.piece('Top', Vb, body, arm, L.material('Top', (0.8, 0.8, 0.8), TEX + args.get('tex', 'knit.png'), 0.8), pr, args.get('off', 0.009), snaps=sn))
                hem = fr.waist - dr; top_off = args.get('off', 0.009)
                covered.append(top_pred(fr, sleeve=args.get('sleeve', 0.4) - 0.06, drop=args.get('drop', 0.1) - 0.03, neck=0.06))
            elif kind == 'shirt':
                pr = top_pred(fr, sleeve=0.95, drop=0.05, neck=0.02)
                sn = [zsnap(fr.neck.z - 0.02), zsnap(fr.waist - 0.05), armsnap(fr, 0.95)]
                out.append(L.piece('Under', Vb, body, arm, L.material('Under', (0.9, 0.9, 0.9), TEX + 'canvas.png', 0.7), pr, 0.004, snaps=sn))
                tucked = 0.004
                covered.append(top_pred(fr, sleeve=0.9, drop=0.1, neck=0.05))
            elif kind == 'jacket':
                dr = args.get('drop', 0.2)
                pr = top_pred(fr, sleeve=0.93, drop=dr, neck=0.03, vneck=args.get('vneck', 0.09))
                sn = [zsnap(fr.waist - dr), armsnap(fr, 0.93)]
                out.append(L.piece('Top', Vb, body, arm, L.material('Top', (0.3, 0.3, 0.35), TEX + args.get('tex', 'wool.png'), 0.7), pr, args.get('off', 0.016), snaps=sn))
                hem = fr.waist - dr; top_off = args.get('off', 0.016)
            elif kind == 'pants':
                ln = args.get('length', 0.97)
                off = args.get('off', 0.007)
                rise = 0.02
                if hem is not None:
                    rise = min(rise, hem - fr.waist + 0.045)
                    off = max(0.004, min(off, top_off - 0.009))
                if tucked is not None: off = max(off, tucked + 0.006)
                pr = pants_pred(fr, ln, rise=rise)
                sn = [zsnap(fr.waist + rise), legsnap(fr, ln)]
                out.append(L.piece('Pants', Vb, body, arm, L.material('Pants', (0.3, 0.35, 0.5), TEX + args.get('tex', 'denim.png'), 0.85), pr, off, snaps=sn))
                print('PANTS rise', round(rise, 3), 'off', off)
                covered.append(pants_pred(fr, args.get('length', 0.97) - 0.05, rise=-0.03))
            elif kind == 'skirt':
                top = fr.waist + 0.02
                if hem is not None: top = min(top, hem + 0.045)
                bottom = fr.knee['l'].z + args.get('below_knee', 0.0)
                out.append(L.piece('Pants', Vb, body, arm, L.material('Pants', (0.3, 0.3, 0.3), TEX + args.get('tex', 'wool.png'), 0.85),
                                   lambda c: bottom < c.z < top, 0.004, src='helper-skirt'))
                out.append(L.piece('Pants', Vb, body, arm, L.material('Pants', (0.3, 0.3, 0.3), TEX + args.get('tex', 'wool.png'), 0.85),
                                   pants_pred(fr, 0.18, rise=top - fr.waist), 0.006))
            elif kind == 'coatskirt':
                top = fr.waist - 0.05
                bottom = fr.knee['l'].z - 0.04
                out.append(L.piece('Top', Vb, body, arm, L.material('Top', (0.9, 0.9, 0.9), TEX + 'canvas.png', 0.7),
                                   lambda c: bottom < c.z < top, 0.03, src='helper-skirt', snaps=[zsnap(bottom)]))
            elif kind == 'shoes':
                out.append(L.shoes(Vb, arm, body, L.material('Shoes', (0.9, 0.9, 0.9), TEX + 'leather.png', 0.5), args.get('boot', False)))
                covered.append(lambda c, fr=fr: c.z < fr.ank['l'].z - 0.01)
        # remove hidden skin
        if covered:
            L.cut_body(body, lambda c: any(p(c) for p in covered))
        return out
    return dress

import json,math,struct,sys
import numpy as np, mapbox_earcut as ec
def Y(lat):
    a=math.radians(max(-60,min(84,lat))); return math.degrees(1.25*math.log(math.tan(math.pi/4+0.4*a)))
def polys(f):
    for g in json.load(open('/tmp/ne/%s.json'%f))['features']:
        G=g['geometry']; yield from ([G['coordinates']] if G['type']=='Polygon' else G['coordinates'])
def tri(f,minlat=-58):
    V=[];T=[]
    for p in polys(f):
        if max(c[1] for c in p[0])<minlat: continue
        pts=[];ends=[]
        for ring in p:
            r=ring[:-1]; pts+= [(c[0],Y(c[1])) for c in r]; ends.append(len(pts))
        t=ec.triangulate_float64(np.array(pts),np.array(ends,dtype=np.uint32)); b=len(V); V+=pts; T+=[int(i)+b for i in t]
    return V,T
def lines(f):
    L=[]
    for g in json.load(open('/tmp/ne/%s.json'%f))['features']:
        G=g['geometry']
        for l in ([G['coordinates']] if G['type']=='LineString' else G['coordinates']): L.append([(c[0],Y(c[1])) for c in l])
    return L
def coast(f):
    return [[(c[0],Y(c[1])) for c in p[0]] for p in polys(f) if max(c[1] for c in p[0])>=-58]
out=b''
def q(p): return struct.pack('<hh',round(p[0]*180),round(p[1]*180))
for f in ['ne_110m_land','ne_110m_lakes']:
    V,T=tri(f); print(f,len(V),len(T)//3); out+=struct.pack('<HH',len(V),len(T)//3)+b''.join(q(v) for v in V)+struct.pack('<%dH'%len(T),*T)
for L in [coast('ne_110m_land'),lines('ne_110m_admin_0_boundary_lines_land')]:
    out+=struct.pack('<H',len(L))+b''.join(struct.pack('<H',len(l))+b''.join(q(v) for v in l) for l in L)
open(sys.argv[1],'wb').write(out); print(len(out),Y(78),Y(-56))

"""A Hound: four legs and no driver, welded together from dead tanks. Road wheels for hips, track links down its back,
a furnace in its chest that shows where the plates come off. Faces -y, 2.9 m at the back, feet on z=0."""
from suitlib import *
import suitlib
def mats():
    g=globals()
    g['HU']=mat('hull',(.115,.120,.080),.62,.35,wear=.7,rust=.10,scale=2.2)
    g['PL']=mat('plate',(.235,.205,.140),.60,.35,wear=.8,rust=.22,scale=1.8)
    g['BK']=mat('black',(.022,.022,.024),.55,.5,wear=.35,scale=4)
    g['ST']=mat('worn',(.30,.29,.28),.34,1,rust=.16,scale=5)
    g['G']=mat('glow',(1,.3,.05),.5,0,(1,.2,.02),5)
    g['H']=mat('hot',(1,.5,.2),.5,0,(1,.3,.08),16)
X=V((1,0,0)); Y=V((0,1,0)); Z=V((0,0,1))
def slab(pts,th,m,nrm,bev=.018): return poly([V(p) for p in pts],th,m,nrm,bev)
def block(c,sx,sy,sz,m,bev=.02,taper=1,yaw=0,pitch=0,roll=0):
    M=Matrix.Translation(V(c))@Matrix.Rotation(R(yaw),4,'Z')@Matrix.Rotation(R(pitch),4,'X')@Matrix.Rotation(R(roll),4,'Y'); return box(M,sx,sy,sz,m,bev,taper)
def bolts(c,u,v,nu,nv,du,dv,n,r=.020):
    n=V(n).normalized()
    for i in range(nu):
        for j in range(nv):
            p=V(c)+V(u)*du*(i-(nu-1)/2)+V(v)*dv*(j-(nv-1)/2); cyl(p,p+n*.022,r,r*.9,ST,n=12,bev=0)
def wheel(c,ax,r,w,m=None):
    """a tank's road wheel: rubber, dish, hub and bolts"""
    c=V(c); ax=V(ax).normalized(); cyl(c-ax*w/2,c+ax*w/2,r,r,BK,n=48,bev=.02); cyl(c+ax*(w/2-.03),c+ax*(w/2+.015),r*.80,r*.74,m or HU,n=40,bev=.01); cyl(c+ax*w/2,c+ax*(w/2+.075),r*.34,r*.28,ST,n=24,bev=.01)
    s=ax.cross(Z if abs(ax.z)<.9 else X).normalized(); t=ax.cross(s)
    for i in range(8): a=i*math.pi/4; p=c+(s*math.cos(a)+t*math.sin(a))*r*.56; cyl(p+ax*w/2,p+ax*(w/2+.045),.026,.022,ST,n=10,bev=0)
def piston(a,b,r=.045):
    a,b=V(a),V(b); m=a+(b-a)*.58; cyl(a,m,r,r,BK,n=20,bev=.006); cyl(m,m+(b-a)*.03,r*1.2,r*1.2,ST,n=20,bev=.004); cyl(m,b,r*.55,r*.55,ST,n=16,bev=0)
def build():
    mats()
    # ---- hull: a cut-down tank body, sloped at the front, open grille at the back
    on('Hull',(0,0,2.15))
    prof=[(-1.75,2.02),(-1.30,2.62),(.95,2.74),(1.62,2.48),(1.72,1.98),(1.20,1.60),(-1.25,1.52)]
    bm=bmesh.new(); L_=[bm.verts.new((-.56,y,z)) for y,z in prof]; R_=[bm.verts.new((.56,y,z)) for y,z in prof]; bm.faces.new(L_); bm.faces.new(R_[::-1])
    for i in range(len(prof)): j=(i+1)%len(prof); bm.faces.new((L_[i],R_[i],R_[j],L_[j]))
    obj(bm,HU,smooth=False,bev=.035)
    # glacis: two thick plates welded over the nose, and a spare bit of track on them
    slab([(-.60,-1.80,2.03),(.60,-1.80,2.03),(.52,-1.30,2.70),(-.52,-1.30,2.70)],.07,PL,(0,-.77,.63),.016)
    slab([(-.50,-1.78,1.98),(.50,-1.78,1.98),(.44,-1.28,1.50),(-.44,-1.28,1.50)],.06,PL,(0,-.69,-.72),.016)
    bolts((0,-1.585,2.37),X,(0,.60,.80),6,2,.18,.46,(0,-.77,.63))
    # chest furnace: glowing slits, always there under the plates
    for sg in(1,-1):
        for i in range(5):
            c=V((sg*.565,-.62+.26*i,2.10)); block(c,.03,.15,.52,G,.0); 
        for i in range(6): block((sg*.585,-.75+.26*i,2.10),.09,.075,.66,BK,.010)
        block((sg*.585,-.10,2.47),.10,1.62,.09,HU,.014); block((sg*.585,-.10,1.74),.10,1.62,.09,HU,.014)
    # spine of track links from neck to tail
    for i in range(13):
        y=-1.12+.20*i; z=2.685+.054*(y+1.12)*.9 if y<.95 else 2.74-.39*(y-.95); p=0 if y<.95 else -21
        block((0,y,z+.045),.50,.165,.075,BK,.012,pitch=p+3); block((0,y,z+.105),.07,.10,.11,ST,.012,.5,pitch=p+3)
        for sg in(1,-1): block((sg*.20,y,z+.090),.10,.12,.035,ST,.008,pitch=p+3)
    # back end: engine grille, two bent exhausts, a jerrican and a tow cable
    for i in range(6): block((0,1.60+.012*i,2.36-.075*i),.80,.10,.028,BK,.006,pitch=-20)
    block((0,1.62,2.18),.74,.05,.36,G,0,pitch=-12)
    for sg in(1,-1):
        a=V((sg*.36,1.45,2.52)); cyl(a,a+V((sg*.05,.16,.26)),.070,.070,ST); cyl(a+V((sg*.05,.16,.26)),a+V((sg*.08,.34,.56)),.074,.088,BK,cap=False); cyl(a+V((sg*.076,.31,.52)),a+V((sg*.077,.316,.53)),.070,.070,G)
    block((-.36,1.05,2.80),.34,.20,.26,PL,.03); block((-.36,1.05,2.94),.12,.05,.03,BK,.008)
    # belly guard and cables
    block((0,-.05,1.53),.70,2.1,.07,BK,.02)
    # hip carriers across the hull
    for y,z in((-1.28,2.16),(1.28,2.20)): cyl((-.80,y,z),(.80,y,z),.17,.17,BK,n=36); 
    # ---- side plates: bolted on, and they come off
    for sg,n in((1,'PlateL'),(-1,'PlateR')):
        on(n,(sg*.70,-.05,2.52)); x=sg*.70; o=(sg,0,.12)
        slab([(x,-.86,2.56),(x,.80,2.60),(x+sg*.10,.86,1.92),(x+sg*.07,.42,1.60),(x+sg*.07,-.66,1.56),(x+sg*.10,-.90,1.94)],.075,PL,o,.018)
        slab([(x+sg*.055,-.52,2.48),(x+sg*.055,.12,2.50),(x+sg*.13,.16,2.02),(x+sg*.13,-.56,2.00)],.05,HU,o,.014)
        bolts((x+sg*.05,.52,2.30),Y,Z,3,4,.18,.18,o); bolts((x+sg*.05,-.74,2.20),Y,Z,1,3,.2,.20,o)
        # a number from the tank it was
        for i,s in enumerate(((0,3),(1,3),(2,3),(2,2),(1.5,1),(1,0),(1,-1))): block((x+sg*.135,-.36+.085*s[0],2.14+.085*s[1]),.012,.078,.078,ST,0,roll=sg*-7)
    # ---- neck and head
    on('Neck',(0,-1.45,2.30)); A=V((0,-1.45,2.30)); B=V((0,-2.12,2.62)); d=(B-A)
    for i in range(6): p=A+d*(i/5.5); cyl(p-d*.035,p+d*.075,.215-.012*i,.205-.012*i,BK if i%2 else ST,n=30,bev=.014)
    for sg in(1,-1): piston(A+V((sg*.24,-.02,-.16)),B+V((sg*.17,.10,-.10)),.040); tube([A+V((sg*.16,.05,.20)),A+d*.5+V((sg*.23,0,.24)),B+V((sg*.12,.02,.16))],.022,BK)
    on('Head',B); h=B
    hp=[(.16,.20),(-.10,.30),(-.52,.20),(-1.02,-.02),(-1.06,-.14),(-.50,-.13),(.12,-.16)]
    bm=bmesh.new(); wd=[.23,.27,.25,.13,.12,.22,.22]; a_=[bm.verts.new(h+V((-w,y,z))) for (y,z),w in zip(hp,wd)]; b_=[bm.verts.new(h+V((w,y,z))) for (y,z),w in zip(hp,wd)]; bm.faces.new(a_); bm.faces.new(b_[::-1])
    for i in range(len(hp)): j=(i+1)%len(hp); bm.faces.new((a_[i],b_[i],b_[j],a_[j]))
    obj(bm,HU,smooth=False,bev=.028)
    slab([h+V((-.24,-.08,.315)),h+V((.24,-.08,.315)),h+V((.115,-1.02,.01)),h+V((-.115,-1.02,.01))],.055,PL,(0,-.31,.95),.014)
    for sg in(1,-1):
        slab([h+V((sg*.285,-.02,.24)),h+V((sg*.275,-.56,.13)),h+V((sg*.215,-.72,-.04)),h+V((sg*.25,-.20,-.12)),h+V((sg*.27,.08,-.06))],.05,PL,(sg,-.12,.1),.012)
        # ears: sheared-off fins
        slab([h+V((sg*.20,.02,.28)),h+V((sg*.23,.26,.26)),h+V((sg*.34,.40,.60)),h+V((sg*.27,.16,.50))],.035,BK,(sg,0,-.3),.008)
        for i in range(4): cyl(h+V((sg*(.215-.018*i),-.62-.10*i,-.10)),h+V((sg*(.205-.018*i),-.64-.10*i,-.25)),.030,.004,ST,n=8,bev=0)
    # lamps: three in a row on one side, one on the other
    for x,y,z,r in((.205,-.46,.215,.050),(.150,-.60,.165,.042),(.105,-.73,.110,.034),(-.180,-.52,.190,.062)):
        c=h+V((x,y,z)); f=V((x*.9,-.85,.42)).normalized(); cyl(c-f*.05,c+f*.045,r*1.30,r*1.22,BK,n=24,bev=.004); cyl(c+f*.030,c+f*.050,r,r*.9,H,n=20,bev=0)
    on('Jaw',h+V((0,-.02,-.12))); j=h+V((0,0,-.20))
    slab([j+V((-.20,.02,.02)),j+V((.20,.02,.02)),j+V((.105,-1.00,.02)),j+V((-.105,-1.00,.02))],.10,BK,(0,0,1),.016)
    for sg in(1,-1):
        for i in range(5): cyl(j+V((sg*(.185-.018*i),-.38-.13*i,.05)),j+V((sg*(.18-.018*i),-.39-.13*i,.17)),.032,.004,ST,n=8,bev=0)
        cyl(j+V((sg*.20,.0,.06)),j+V((sg*.29,.0,.06)),.085,.085,ST,n=24)
    # ---- turret on its back with two cut-down barrels
    on('Turret',(0,-.38,2.80)); c=V((0,-.38,2.80)); cyl(c-Z*.06,c+Z*.09,.34,.33,BK,n=44); cyl(c+Z*.09,c+Z*.13,.30,.30,ST,n=44)
    block(c+V((0,.06,.28)),.50,.66,.30,HU,.03,.82); slab([c+V((-.27,-.31,.16)),c+V((.27,-.31,.16)),c+V((.21,-.25,.44)),c+V((-.21,-.25,.44))],.05,PL,(0,-1,.2),.012)
    on('Rack',c+V((0,.42,.34))); q=c+V((0,.42,.50))
    block(q,.66,.52,.32,PL,.022); 
    for i in range(3):
        for k in range(2): p=q+V(((i-1)*.20,-.26,(k-.5)*.145)); cyl(p-Y*.02,p+Y*.05,.062,.062,BK,n=24,cap=True); cyl(p-Y*.035,p-Y*.01,.046,.020,ST,n=18,bev=0)
    on('Barrels',c+V((0,-.28,.28)))
    for sg in(1,-1):
        p=c+V((sg*.115,-.26,.28)); cyl(p,p-Y*.30,.070,.062,BK,n=28); cyl(p-Y*.28,p-Y*1.10,.042,.038,ST,n=26); cyl(p-Y*1.08,p-Y*1.30,.064,.064,BK,n=26); cyl(p-Y*1.295,p-Y*1.305,.036,.036,HU,n=18,bev=0)
        for i in range(3): cyl(p-Y*(1.12+.055*i),p-Y*(1.135+.055*i),.070,.070,ST,n=24,bev=0)
    # ---- legs
    for n,sx,sy in(('FL',1,-1),('FR',-1,-1),('BL',1,1),('BR',-1,1)):
        hip,kn,an=leg(sx,sy); bend=(kn-hip).normalized()
        on('Up'+n,hip); wheel(hip+X*sx*.03,(sx,0,0),.40 if sy>0 else .36,.24); f=V((0,-1,0))
        T=Part(hip+bend*.10,kn-bend*.02,f,[(0,.13,.24),(.3,.14,.23),(.75,.10,.15),(1,.09,.12)],3.4); T.shell(BK,nt=12,na=30); 
        ou=0 if (T.s.x>0)==(sx>0) else 180
        T.plate(PL,ou-62,ou+62,.16,.86,d=.018,th=.045,na=10,nt=8,bev=.014); T.plate(HU,60,120,.22,.90,d=.012,th=.035,na=6,nt=6,bev=.012)
        piston(hip+V((-sx*.05,sy*.26,-.10)),kn+V((-sx*.02,sy*.12,.02)),.050)
        on('Lo'+n,kn); cyl(kn-X*.16,kn+X*.16,.15,.15,BK,n=34,bev=.014); cyl(kn+X*sx*.15,kn+X*sx*.19,.105,.095,ST,n=28); 
        dn=(an-kn).normalized(); Q=Part(kn+dn*.06,an,f,[(0,.10,.15),(.25,.11,.16),(.7,.075,.10),(1,.065,.075)],3.2); Q.shell(HU,nt=12,na=28); ou=0 if (Q.s.x>0)==(sx>0) else 180
        Q.plate(PL,ou-55,ou+55,.14,.72,d=.012,th=.036,na=8,nt=6,bev=.012); Q.plate(BK,62,118,.10,.88,d=.012,th=.03,na=6,nt=6,bev=.01)
        piston(kn+V((-sx*.10,-sy*.13,-.10)),an+V((-sx*.05,-sy*.07,.20)),.036)
        on('Ft'+n,an); cyl(an-X*.13,an+X*.13,.095,.095,ST,n=28,bev=.01); block(an+V((0,-.05,-.12)),.36,.44,.10,BK,.02,.8)
        for i in(-1,0,1):
            b=an+V((i*.13,-.24,-.13)); block(b,.10,.24,.10,BK,.014,.8,yaw=i*-14); cyl(b+V((i*.03,-.10,-.01)),b+V((i*.075,-.30,-.095)),.044,.006,ST,n=10,bev=0)
        cyl(an+V((0,.15,-.14)),an+V((0,.33,-.215)),.050,.008,ST,n=10,bev=0)
def leg(sx,sy):
    """hip, knee, ankle. The game knows these numbers too (Hound.cs)."""
    if sy<0: return V((sx*.92,-1.28,2.16)),V((sx*1.04,-.88,1.24)),V((sx*1.04,-1.34,.22))
    return V((sx*.92,1.28,2.20)),V((sx*1.04,.84,1.24)),V((sx*1.04,1.52,.22))

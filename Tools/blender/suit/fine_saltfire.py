"""The Saltfire as the game shows it up close: layered plates over a mechanical frame, on the same bones as before.
HI[0] is the full model with every bolt and seam; off, only the shapes that change its outline. fine.py bakes one onto the other."""
from suitlib import *
import suitlib
HI=[True]
def mats():
    g=globals()
    g['W']=mat('white',(.74,.665,.55),.19,.72,wear=.35,scale=7,coat=1)
    g['W2']=mat('graph',(.105,.112,.125),.22,.9,wear=.5,scale=9,coat=.8)
    g['K']=mat('char',(.045,.048,.055),.30,.85,wear=.5,scale=9,coat=.3)
    g['C']=mat('copper',(.80,.30,.10),.17,1,scale=9,bump=.03)
    g['U']=mat('under',(.014,.014,.017),.55,.5,bump=.25,scale=70)
    g['G']=mat('glow',(1,.4,.08),.5,0,(1,.24,.03),6)
    g['H']=mat('hot',(1,.6,.2),.5,0,(1,.42,.10),16)
    g['VZ']=mat('visor',(.006,.007,.010),.05,.3,coat=1)
    g['S']=mat('steel',(.36,.36,.38),.25,1,scale=12,bump=.04)
F=lambda x:x if callable(x) else (lambda v:x)
def two(T,m,a0,a1,t0,t1,**k):
    """a plate and its mirror on the other side of the middle (90 degrees)"""
    a0,a1,t0,t1=F(a0),F(a1),F(t0),F(t1)
    T.plate(m,a0,a1,t0,t1,**k); T.plate(m,lambda w:180-a1(w),lambda w:180-a0(w),lambda v:t0(1-v),lambda v:t1(1-v),**k)
BV={}
def skin(T,t,a,d=.0):
    """the point and the way out of the outermost plate at this spot, so small things sit on it instead of over it"""
    from mathutils.bvhtree import BVHTree
    os=PARTS[BONE[0]]; k=(BONE[0],len([o for o in os if not o.get('tiny')]))
    if k not in BV:
        vs=[];fs=[]
        for o in os:
            if o.type!='MESH' or o.get('tiny'): continue
            n=len(vs); vs+= [v.co.copy() for v in o.data.vertices]; fs+=[[n+i for i in p.vertices] for p in o.data.polygons]
        BV[k]=BVHTree.FromPolygons(vs,fs)
    p=T.pt(t,a,.0); n=(T.pt(t,a,.06)-p).normalized(); h=BV[k].ray_cast(p+n*.075,-n,.11)
    if h[0] is None: return p+n*d,n
    m=h[1] if h[1].dot(n)>0 else -h[1]
    return h[0]+m*d,m
def tiny(o): o['tiny']=1; return o
def bolt(T,t,a,d=0,r=.0035,m=None):
    if not HI[0]: return
    p,n=skin(T,t,a); tiny(cyl(p-n*.004,p+n*.0012,r*1.5,r*1.5,U,n=16,bev=0)); tiny(cyl(p-n*.004,p+n*.0024,r,r,m or S,n=14,bev=.0006)); tiny(cyl(p+n*.001,p+n*.0027,r*.45,r*.45,U,n=6,bev=0))
def bolts(T,ts,as_,d=0,**k):
    for t in ts:
        for a in as_: bolt(T,t,a,d,**k)
def seam(T,pts,d=0,w=.0013,m=None):
    """a dark panel line along points (t,a), lying on the plate"""
    if not HI[0]: return
    out=[]
    for (t0,a0),(t1,a1) in zip(pts,pts[1:]):
        for i in range(12): k=i/12; out.append(skin(T,t0+(t1-t0)*k,a0+(a1-a0)*k))
    out.append(skin(T,*pts[-1])); bm=bmesh.new(); prev=None
    for i,(p,n) in enumerate(out):
        q=out[min(i+1,len(out)-1)][0]-out[max(i-1,0)][0]; x=q.cross(n).normalized()*w; a=bm.verts.new(p+x+n*.0006); b=bm.verts.new(p-x+n*.0006)
        if prev and (out[i][0]-out[i-1][0]).length<.05: bm.faces.new((prev[0],a,b,prev[1]))
        prev=(a,b)
    tiny(obj(bm,m or U,smooth=False))
def inlay(T,m,pts,h=.003,n=10,bev=.0012,gap=.0016,mir=None):
    """a raised panel with its own dark gap, lying on whatever plate is there; pts = corners (t,a) in order, four of them"""
    def grid(g,hh,mm,b):
        c=[V(p) for p in pts]; mid=sum(c,V((0,0)))/4; q=[]
        for p in c:
            e=p-mid; L=max(e.length,1e-6); q.append(mid+e*(1+g))
        bm=bmesh.new(); up=[];dn=[]
        for i in range(n+1):
            a=[];b_=[]
            for j in range(n+1):
                u,v=i/n,j/n; x=q[0].lerp(q[1],u).lerp(q[3].lerp(q[2],u),v); p,nn=skin(T,x[0],x[1]); a.append(bm.verts.new(p+nn*hh)); b_.append(bm.verts.new(p-nn*.004))
            up.append(a);dn.append(b_)
        for i in range(n):
            for j in range(n): bm.faces.new((up[i][j],up[i+1][j],up[i+1][j+1],up[i][j+1]))
        e=[(i,0) for i in range(n)]+[(n,j) for j in range(n)]+[(i,n) for i in range(n,0,-1)]+[(0,j) for j in range(n,0,-1)]
        for (a,b2),(c2,d) in zip(e,e[1:]+e[:1]): bm.faces.new((up[a][b2],up[c2][d],dn[c2][d],dn[a][b2]))
        return tiny(obj(bm,mm,bev=b))
    if not HI[0]: return
    grid(.07,.0005,U,0); grid(0,h,m,bev)
def inlay2(T,m,pts,**k): inlay(T,m,pts,**k); inlay(T,m,[(t,180-a) for t,a in pts],**k)
def slats(T,m,a0,a1,t0,t1,n,d,th=.006,fill=.55,tilt=0):
    """a row of thin vanes: a vent"""
    for i in range(n): a=t0+(t1-t0)*i/n; T.plate(m,a0,a1,lambda v,a=a:a+tilt*v,lambda v,a=a:a+(t1-t0)/n*fill+tilt*v,d=d,th=th,na=6,nt=1,bev=.0012)
def build(P):
    mats(); fw=V((0,-1,0)); hip,neck=V(P['hip']),V(P['neck'])
    # ---------- torso ----------
    on('Chest',hip+(neck-hip)*.16)
    T=Part(hip,neck,fw,[(0,.140,.108),(.10,.150,.116),(.28,.126,.098),(.42,.136,.104,0,.002),(.58,.170,.124,0,.006),(.74,.198,.138,0,.008),(.86,.186,.124,0,.002),(.95,.120,.094),(1,.074,.074)],2.45)
    T.shell(U,-.008,t0=.10,nt=40,na=72); on('Hips',hip); T.shell(U,-.010,t1=.24,nt=12,na=72); on('Chest')
    # inner frame that shows between the plates: dark ribs all round
    for i in range(9): T.plate(K,0,359.9,.20+.045*i,.224+.045*i,d=-.006,th=.006,na=60,nt=1,bev=.0015)
    # upper chest: one sweeping plate each side, high at the shoulder, cut back under the collar
    pec=dict(na=28,nt=18,bev=.004)
    two(T,W,lambda w:97+1.5*w,lambda w:176-14*w,lambda v:.585-.050*math.sin(math.pi*(1-v)*.62)+.012*v,lambda v:.800+.010*v,d=.012,th=.013,bulge=.020,**pec)
    two(T,W,lambda w:99+3*w,lambda w:160-16*w,lambda v:.812+.010*v,lambda v:.905-.018*v,d=.014,th=.012,bulge=.006,na=22,nt=8,bev=.004)
    # a second layer low on the breast, like a gill
    two(T,K,lambda w:100,lambda w:172,lambda v:.546-.050*math.sin(math.pi*(1-v)*.62)+.012*v,lambda v:.600-.050*math.sin(math.pi*(1-v)*.62)+.012*v,d=.006,th=.010,na=24,nt=3,bev=.003)
    two(T,C,lambda w:103,lambda w:166,lambda v:.572-.050*math.sin(math.pi*(1-v)*.62)+.012*v,lambda v:.578-.050*math.sin(math.pi*(1-v)*.62)+.012*v,d=.014,th=.006,na=24,nt=1,bev=.001)
    # the sternum: a tall narrow kite, the salt showing through its slats
    T.plate(K,lambda w:82+5*abs(2*w-1)**2,lambda w:98-5*abs(2*w-1)**2,.500,.925,d=.018,th=.018,na=8,nt=18,bev=.004)
    T.plate(S,lambda w:85.5+3*abs(2*w-1)**2,lambda w:94.5-3*abs(2*w-1)**2,.535,.885,d=.030,th=.010,na=6,nt=16,bev=.0025)
    for i in range(7):
        t=.575+.040*i; h=2.7-1.0*abs(i-3)/3; T.plate(G,90-h,90+h,lambda v,t=t:t-.012*abs(2*v-1),lambda v,t=t:t+.021-.012*abs(2*v-1),d=.0385,th=.0045,na=4,nt=1,bev=.0006)
    bolts(T,(.515,.908),(90,),.0365,r=.005)
    for a in (118,140): seam(T,[(.605,a+6),(.70,a),(.79,a-5)],.0405 if a==140 else .038); seam(T,[(.605,180-a-6),(.70,180-a),(.79,180-a+5)],.0405 if a==140 else .038)
    inlay2(T,W,[(.635,112),(.632,140),(.765,134),(.768,108)],h=.0042); inlay2(T,K,[(.655,149),(.690,158),(.770,150),(.765,142)],h=.0016)
    for i in range(4): inlay2(T,S,[(.668+.025*i,149.5-1.4*i),(.680+.025*i,155-1.8*i),(.687+.025*i,154.6-1.8*i),(.675+.025*i,149-1.4*i)],h=.0045,n=4,bev=.0006)
    inlay2(T,C,[(.612,112),(.612,150),(.620,149),(.620,111.5)],h=.0022,n=12,bev=.0004)
    inlay2(T,K,[(.845,112),(.845,136),(.880,132),(.885,112)],h=.0025); inlay2(T,C,[(.855,116),(.855,121),(.874,121),(.876,116)],h=.0045,n=4)
    # belly: seven narrow lames, each tucked under the next, pointed in the middle
    for i in range(7):
        z=.165+.056*i; w0=46-2.2*i; vv=lambda v,z=z:z-.030*(1-abs(2*v-1))**1.3
        T.plate(W if i%2==0 else W2,90-w0,90+w0,vv,lambda v,vv=vv:vv(v)+.050,d=.005+.0012*i,th=.010,na=26,nt=4,bev=.0028,bulge=.003)
        if i%2==0: T.plate(K,86.5,93.5,lambda v,z=z:z-.030+.004,lambda v,z=z:z+.016,d=.0165+.0012*i,th=.004,na=3,nt=1,bev=.001)
    # the sides: slanted vanes over the frame, with a copper hinge line
    for i in range(6): two(T,K,lambda w:138,lambda w:196,lambda v,i=i:.185+.060*i+.030*v,lambda v,i=i:.232+.060*i+.030*v,d=.004,th=.009,na=12,nt=2,bev=.0022)
    two(T,C,136.0,138.4,.18,.535,d=.008,th=.007,na=2,nt=12,bev=.001)
    for i in range(3): two(T,S,150,178,lambda v,i=i:.208+.120*i+.030*v,lambda v,i=i:.214+.120*i+.030*v,d=.0125,th=.002,na=8,nt=1,bev=0)
    # ribs at the side of the breast
    two(T,W2,lambda w:180-6*w,lambda w:204,lambda v:.56+.02*v,.80,d=.008,th=.011,na=10,nt=10,bev=.003)
    slats(T,S,183,200,.60,.74,6,.019,th=.0035); slats(T,S,-20,-3,.60,.74,6,.019,th=.0035)
    # back: shoulder blades, lats and a spine of vertebrae
    two(T,W,lambda w:206,lambda w:258-4*w,lambda v:.60-.05*v,lambda v:.89-.01*v,d=.010,th=.013,na=18,nt=14,bev=.004,bulge=.010)
    two(T,W2,lambda w:204,lambda w:256,lambda v:.30+.02*v,lambda v:.585-.05*v,d=.007,th=.011,na=16,nt=10,bev=.0035,bulge=.004)
    two(T,C,206,256,lambda v:.590-.05*v,lambda v:.596-.05*v,d=.009,th=.009,na=16,nt=1,bev=.001)
    for i in range(13): T.plate(K if i%2 else S,262,278,.14+.058*i,.186+.058*i,d=.006,th=.016 if i%2 else .011,na=6,nt=2,bev=.003)
    for a in (222,240): seam(T,[(.36,a),(.53,a+3)],.0195); seam(T,[(.36,540-a),(.53,540-a-3)],.0195)
    bolts(T,(.625,.865),(212,250,290,328),.0265)
    for i in (0,2,4,6): inlay2(T,K,[(.168+.056*i,112),(.172+.056*i,122),(.186+.056*i,122),(.182+.056*i,112)],h=.0012,n=5,bev=.0004)
    for a in (216,234): inlay(T,K,[(.68,a),(.68,a+13),(.84,a+13),(.84,a)],h=.002); inlay(T,K,[(.68,540-a),(.68,540-a-13),(.84,540-a-13),(.84,540-a)],h=.002)
    for k in range(4):
        for a in (213,314): inlay(T,S,[(.36+.045*k,a),(.37+.045*k,a+13),(.382+.045*k,a+13),(.372+.045*k,a)],h=.0035,n=5,bev=.0006)
    # ---------- hips ----------
    on('Hips')
    T.plate(W,lambda w:80-24*w,lambda w:100+24*w,-.150,lambda v:.110-.030*(1-abs(2*v-1)),d=.010,th=.013,na=18,nt=12,bev=.004,bulge=.004)
    T.plate(K,lambda w:66-14*w,lambda w:114+14*w,-.085,lambda v:.120-.030*(1-abs(2*v-1)),d=.002,th=.010,na=18,nt=8,bev=.003)
    inlay(T,K,[(-.10,87),(-.10,93),(.060,98),(.060,82)],h=.003); inlay(T,C,[(-.02,88.5),(-.02,91.5),(.045,94),(.045,86)],h=.0055,n=5)
    seam(T,[(-.06,77),(.03,71),(.085,62)]); seam(T,[(-.06,103),(.03,109),(.085,118)])
    two(T,W2,lambda w:132+2*w,lambda w:196,lambda v:-.03+.05*v,.128,d=.010,th=.013,na=18,nt=6,bev=.0035)
    two(T,K,lambda w:200,lambda w:256,-.07,.128,d=.008,th=.012,na=16,nt=6,bev=.0035); T.plate(W2,258,282,-.10,.135,d=.012,th=.012,na=8,nt=6,bev=.003)
    T.plate(S,0,359.9,.136,.150,d=.004,th=.012,na=72,nt=1,bev=.002); T.plate(C,0,359.9,.140,.146,d=.006,th=.0125,na=72,nt=1,bev=.0008)
    for a in (150,172,8,30): T.plate(K,a-6,a+6,.01,.10,d=.021,th=.008,na=4,nt=4,bev=.0025); bolt(T,.085,a,.030)
    # collar: a raised ring open at the front, stepped
    on('Chest')
    two(T,K,lambda w:101+4*w,lambda w:232,lambda v:.915+.020*v,lambda v:.985+.020*v,d=.016,th=.013,na=30,nt=5,bev=.003); two(T,C,106,230,lambda v:.990+.020*v,lambda v:.997+.020*v,d=.018,th=.010,na=30,nt=1,bev=.001)
    two(T,W,lambda w:108+6*w,lambda w:196,lambda v:.908+.006*v,lambda v:.950+.012*v,d=.018,th=.010,na=24,nt=3,bev=.003)
    helmet(P); 
    for sd,sg in (('L',1),('R',-1)): arm(P,sd,sg); leg(P,sd,sg)
    shield(P); back(P,T)
def helmet(P):
    neck,hd=V(P['neck']),V(P['head']); on('Head',neck); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    Part(neck-up*.03,hd-up*.03,hf,[(0,.060,.064),(1,.056,.060)]).shell(U)
    for i in range(5): Part(neck+(hd-neck)*(-.05+.15*i),neck+(hd-neck)*(.05+.15*i),hf,[(0,.066-.001*i,.070-.001*i),(1,.066-.001*i,.070-.001*i)]).shell(K if i%2 else S,bev=.003,nt=2)
    for sg in (1,-1): cyl(neck+V((sg*.045,-.055,-.01)),hd+V((sg*.040,-.048,-.10)),.009,.009,S,n=16); cyl(neck+V((sg*.045,-.055,.03)),hd+V((sg*.041,-.050,-.12)),.013,.013,K,n=16)
    # skull: narrow jaw, full brow, swept to the back
    H_=Part(hd-up*.140,hd+up*.128,hf,[(0,.034,.048,0,.034),(.08,.050,.072,0,.022),(.22,.064,.092,0,.010),(.40,.077,.108,0,.003),(.56,.0805,.114,0,0),(.72,.076,.110,0,-.006),(.86,.062,.092,0,-.014),(.95,.040,.060,0,-.020),(1,.012,.018,0,-.024)],2.25)
    H_.shell(U,-.006,nt=40,na=64)
    # the faceplate: one long plate from brow to chin on each side of a fine middle line, pulled in under the cheekbones
    two(H_,W,lambda w:91.0,lambda w:146-22*(1-w)**1.4,lambda v:.035+.16*v**1.6,lambda v:.452-.020*(1-v)+.030*v,d=.006,th=.010,na=18,nt=16,bev=.0025,bulge=-.003)
    two(H_,K,lambda w:98+4*w,lambda w:112+4*w,lambda v:.075+.02*v,lambda v:.150+.03*v,d=.0155,th=.0015,na=6,nt=4,bev=.0006); 
    for i in range(3): two(H_,S,101+1.5*i,114+1.5*i,.088+.024*i,.096+.024*i,d=.0165,th=.0025,na=5,nt=1,bev=.0006)
    two(H_,C,lambda w:148-20*(1-w)**1.4,lambda w:150.5-20*(1-w)**1.4,lambda v:.20,.47,d=.007,th=.0065,na=2,nt=14,bev=.0008)
    # cheek guard and jaw hinge
    two(H_,W,lambda w:152-20*(1-w)**1.4,lambda w:206,lambda v:.18-.05*v,lambda v:.480+.02*v,d=.005,th=.011,na=18,nt=12,bev=.003)
    two(H_,K,lambda w:112,lambda w:200,lambda v:.02+.14*v**1.5,lambda v:.040+.145*v**1.5,d=.002,th=.010,na=18,nt=2,bev=.002)
    # the visor: one wide blade of dark glass from ear to ear that dips to the middle, lit along its lower edge
    dip=lambda a:.060*abs((a-90)/90)**1.15
    va=lambda v:-2+184*v
    H_.plate(VZ,-2,182,lambda v:.462+dip(va(v)),lambda v:.535+.95*dip(va(v)),d=.001,th=.007,na=64,nt=8,bev=.002,bulge=.003)
    H_.plate(G,16,164,lambda v:.457+dip(16+148*v),lambda v:.463+dip(16+148*v),d=.002,th=.0095,na=44,nt=1,bev=0)
    H_.plate(K,-4,184,lambda v:.446+dip(-4+188*v),lambda v:.457+dip(-4+188*v),d=.003,th=.0095,na=64,nt=1,bev=.0015)
    H_.plate(K,-4,184,lambda v:.536+.95*dip(-4+188*v),lambda v:.550+.95*dip(-4+188*v),d=.003,th=.0105,na=64,nt=2,bev=.002)
    # brow and crown: three plates a side with fine gaps, a low keel between them
    two(H_,W,lambda w:93.5+.5*w,lambda w:150-6*w,lambda v:.558+.95*dip(93.5+56*v),lambda v:.955-.02*v,d=.005,th=.0115,na=16,nt=16,bev=.0028,bulge=.002)
    two(H_,W2,lambda w:152-6*w,lambda w:216-10*w,lambda v:.600+.03*v,lambda v:.930-.02*v,d=.004,th=.011,na=16,nt=14,bev=.0028)
    two(H_,C,lambda w:150.4-6*w,lambda w:151.6-6*w,.62,.92,d=.006,th=.0055,na=1,nt=12,bev=.0005)
    H_.plate(K,lambda w:87.2,lambda w:92.8,.552,.985,d=.010,th=.010,na=4,nt=18,bev=.002); H_.plate(S,89.2,90.8,.62,.93,d=.0195,th=.003,na=2,nt=14,bev=.0006)
    H_.plate(K,224,316,.12,.93,d=.003,th=.011,na=24,nt=16,bev=.003); 
    for i in range(6): H_.plate(S,240,300,.20+.075*i,.222+.075*i,d=.012,th=.005,na=12,nt=1,bev=.001)
    inlay2(H_,W,[(.64,97),(.66,120),(.84,116),(.84,97)],h=.0035); inlay2(H_,K,[(.70,160),(.72,188),(.82,184),(.80,160)],h=.0016); inlay2(H_,C,[(.735,164),(.745,182),(.755,182),(.745,164)],h=.003,n=6,bev=.0004)
    inlay2(H_,K,[(.405,97),(.425,117),(.437,117),(.418,97)],h=.0012,n=8,bev=.0003); inlay2(H_,K,[(.30,158),(.29,182),(.37,182),(.38,158)],h=.0016); inlay2(H_,S,[(.32,162),(.315,178),(.33,178),(.335,162)],h=.0035,n=5,bev=.0005); inlay2(H_,S,[(.345,162),(.34,178),(.355,178),(.36,162)],h=.0035,n=5,bev=.0005)
    bolts(H_,(.25,),(160,20),.0165,r=.003); bolts(H_,(.62,),(206,-26),.0155,r=.003)
    for a in (0,180):
        c=H_.pt(.50,a,.010); ax=(H_.pt(.5,a,.03)-c).normalized(); cyl(c-ax*.012,c+ax*.010,.031,.029,K); cyl(c+ax*.008,c+ax*.013,.024,.022,W2); cyl(c+ax*.011,c+ax*.015,.015,.014,C); cyl(c+ax*.014,c+ax*.0165,.008,.008,U)
        for i in range(6): q=Matrix.Rotation(R(60*i+30),3,ax)@(up*.0265); cyl(c+q+ax*.006,c+q+ax*.0118,.0022,.0022,S,n=10,bev=0) if HI[0] else None
def arm(P,sd,sg):
    sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0))); fw=V((0,-1,0)); out=180 if sg>0 else 0; inn=180-out
    def O(x): return x if sg>0 else 180-x       # angles given for the left arm: 180 = outside, 90 = front
    def pl(Q,m,a0,a1,t0,t1,**k):
        a0,a1,t0,t1=F(a0),F(a1),F(t0),F(t1)
        if sg>0: Q.plate(m,a0,a1,t0,t1,**k)
        else: Q.plate(m,lambda w:180-a1(w),lambda w:180-a0(w),lambda v:t0(1-v),lambda v:t1(1-v),**k)
    on('UpperArm'+sd,sh); ball(sh,.070,U); cyl(sh-V((sg*.05,0,0)),sh+V((sg*.062,0,0)),.050,.046,K); 
    ua=Part(sh,el,af,[(0,.060,.064),(.25,.064,.070),(.5,.062,.072,0,.002),(.85,.048,.053),(1,.045,.048)],2.3); ua.shell(U)
    for i in range(5): ua.plate(K,0,359.9,.22+.15*i,.26+.15*i,d=-.003,th=.006,na=36,nt=1,bev=.0015)
    pl(ua,W,lambda w:112-6*w,lambda w:238,lambda v:.30+.03*v,lambda v:.80-.05*v,d=.006,th=.011,na=24,nt=12,bev=.0035,bulge=.004)
    pl(ua,W2,lambda w:22,lambda w:106-6*w,lambda v:.34-.04*v,lambda v:.74+.06*v,d=.005,th=.011,na=18,nt=10,bev=.0035,bulge=.006)
    pl(ua,K,244,376,.36,.78,d=.003,th=.010,na=24,nt=8,bev=.003); pl(ua,C,24,236,.825,.836,d=.005,th=.008,na=36,nt=1,bev=.001); pl(ua,K,-20,250,.845,.90,d=.003,th=.009,na=36,nt=2,bev=.002)
    for t in (.40,.70): bolt(ua,t,O(228),.0175); bolt(ua,t,O(124),.0195)
    seam(ua,[(.36,O(176)),(.56,O(172)),(.74,O(178))],.0215)
    # shoulder: four lames over a cap that follows the muscle
    on('Shoulder'+sd,sh); c=sh+V((sg*-.006,0,-.004))
    SP=Part(c+V((sg*.004,0,.092)),c+V((sg*.058,0,-.108)),fw,[(0,.018,.030),(.10,.050,.062),(.28,.074,.086),(.5,.083,.094),(.75,.080,.088),(1,.068,.076)],2.15)
    SP.shell(K,-.004,t1=.92,nt=12,na=48,bev=.003)
    pl(SP,W,lambda w:70-16*w,lambda w:290+16*w,lambda v:.05,lambda v:.46+.05*math.sin(math.pi*v),d=.004,th=.012,na=34,nt=14,bev=.004)
    pl(SP,K,60,300,lambda v:.49+.05*math.sin(math.pi*v),lambda v:.57+.05*math.sin(math.pi*v),d=.001,th=.010,na=32,nt=2,bev=.0025); pl(SP,C,62,298,lambda v:.475+.05*math.sin(math.pi*v),lambda v:.485+.05*math.sin(math.pi*v),d=.004,th=.009,na=32,nt=1,bev=.001)
    pl(SP,W2,60,300,lambda v:.585+.05*math.sin(math.pi*v),lambda v:.74+.05*math.sin(math.pi*v),d=.004,th=.011,na=32,nt=4,bev=.0035); pl(SP,W,66,294,lambda v:.755+.05*math.sin(math.pi*v),lambda v:.90+.06*math.sin(math.pi*v),d=.002,th=.011,na=32,nt=4,bev=.0035)
    # the hatch the Splinters come out of
    seam(SP,[(.16,O(140)),(.40,O(140)),(.40,O(222)),(.16,O(222)),(.16,O(140))],.0172); bolts(SP,(.18,.38),(O(146),O(216)),.0165)
    pl(SP,S,160,200,.235,.25,d=.0155,th=.003,na=6,nt=1,bev=.0008); pl(SP,S,160,200,.275,.29,d=.0155,th=.003,na=6,nt=1,bev=.0008); pl(SP,S,160,200,.315,.33,d=.0155,th=.003,na=6,nt=1,bev=.0008)
    inlay(SP,K,[(.20,O(96)),(.43,O(90)),(.45,O(124)),(.24,O(128))],h=.0022); inlay(SP,C,[(.30,O(104)),(.41,O(101)),(.42,O(108)),(.31,O(111))],h=.0045,n=5)
    inlay(SP,K,[(.64,O(140)),(.66,O(220)),(.72,O(220)),(.70,O(140))],h=.0018,n=14); inlay(SP,K,[(.80,O(150)),(.82,O(176)),(.89,O(176)),(.87,O(150))],h=.0018); inlay(SP,K,[(.82,O(184)),(.80,O(210)),(.87,O(210)),(.89,O(184))],h=.0018)
    # elbow
    on('ForeArm'+sd,el); ball(el,.050,U); fa=Part(el,wr,af,[(0,.046,.050),(.18,.064,.068,0,.002),(.40,.070,.073,0,.002),(.70,.056,.058),(.92,.041,.042),(1,.038,.039)],2.35); ax=fa.s
    cyl(el-ax*.060,el+ax*.060,.031,.031,K); cyl(el-ax*.064,el+ax*.064,.024,.024,S); cyl(el-ax*.0675,el+ax*.0675,.015,.015,C); cyl(el-ax*.069,el+ax*.069,.007,.007,U)
    fa.shell(U); EC=Part(el-fa.u*.050-fa.f*.016,el+fa.u*.040-fa.f*.022,af,[(0,.022,.030),(.5,.036,.044),(1,.034,.036)],2.4); EC.plate(W2,205,335,.04,.96,d=.006,th=.010,na=14,nt=8,bev=.003)
    for i in range(7): fa.plate(K,0,359.9,.10+.115*i,.13+.115*i,d=-.003,th=.006,na=36,nt=1,bev=.0015)
    # gauntlet: long outer shell, inner shell, a raised spine with vents, and a cuff
    pl(fa,W,lambda w:118-10*w,lambda w:242-10*w,lambda v:.085-.05*math.sin(math.pi*v),lambda v:.80+.05*math.sin(math.pi*v),d=.007,th=.012,na=24,nt=18,bev=.0035,bulge=.006)
    pl(fa,W2,lambda w:28,lambda w:111-10*w,lambda v:.18-.06*v,.80,d=.006,th=.011,na=18,nt=16,bev=.0035,bulge=.003); pl(fa,K,246,384,.17,.84,d=.004,th=.010,na=24,nt=12,bev=.003)
    pl(fa,C,lambda w:163+5*w,lambda w:197-5*w,.145,.72,d=.0195,th=.0065,na=8,nt=14,bev=.002); pl(fa,K,lambda w:166+4*w,lambda w:194-4*w,.16,.70,d=.0205,th=.0075,na=8,nt=14,bev=.0025); 
    for i in range(5): pl(fa,S,171,189,lambda v,i=i:.23+.045*i+.012*abs(2*v-1),lambda v,i=i:.250+.045*i+.012*abs(2*v-1),d=.0265,th=.0035,na=4,nt=1,bev=.0008)
    pl(fa,G,176.5,183.5,.50,.655,d=.0262,th=.0032,na=2,nt=6,bev=.0004)
    for t in (.16,.74): bolt(fa,t,O(132),.0215); bolt(fa,t,O(222),.0215)
    seam(fa,[(.16,O(150)),(.42,O(146)),(.78,O(140))],.0245); seam(fa,[(.30,O(60)),(.34,O(92))],.0185); seam(fa,[(.34,O(60)),(.74,O(62))],.0190)
    for i in range(3): pl(fa,S,262+34*i,282+34*i,.28,.66,d=.0125,th=.0035,na=4,nt=8,bev=.0012)
    fa.plate(C,0,359.9,.872,.884,d=.006,th=.008,na=40,nt=1,bev=.001); fa.plate(K,0,359.9,.89,.965,d=.004,th=.010,na=40,nt=2,bev=.0025)
    inlay(ua,K,[(.42,O(184)),(.42,O(214)),(.68,O(210)),(.68,O(184))],h=.002); inlay(ua,C,[(.46,O(196)),(.46,O(201)),(.64,O(200)),(.64,O(196))],h=.004,n=5)
    inlay(ua,S,[(.46,O(56)),(.44,O(84)),(.50,O(84)),(.52,O(56))],h=.002,n=6); inlay(ua,S,[(.56,O(56)),(.54,O(84)),(.60,O(84)),(.62,O(56))],h=.002,n=6)
    inlay(fa,W,[(.24,O(126)),(.20,O(146)),(.52,O(143)),(.50,O(122))],h=.004); inlay(fa,K,[(.57,O(122)),(.57,O(142)),(.74,O(138)),(.74,O(118))],h=.002)
    for k in range(3): inlay(fa,S,[(.60+.045*k,O(124)),(.60+.045*k,O(138)),(.618+.045*k,O(138)),(.618+.045*k,O(124))],h=.0045,n=5,bev=.0006)
    inlay(fa,K,[(.42,O(70)),(.40,O(98)),(.72,O(94)),(.72,O(70))],h=.0022); inlay(fa,C,[(.45,O(86)),(.45,O(90)),(.69,O(88)),(.69,O(85))],h=.0045,n=6); inlay(fa,K,[(.30,O(206)),(.30,O(226)),(.66,O(220)),(.66,O(204))],h=.002)
    # torch nozzle, half sunk in the outer shell
    oa=O(208); a=fa.pt(.36,oa,.018); b=fa.pt(.96,oa,.026); u=(b-a).normalized(); cyl(a,b,.013,.012,K); cyl(a+u*.02,a+u*.032,.0155,.0155,C); cyl(b-u*.004,b+u*.018,.011,.0085,S); cyl(b+u*.016,b+u*.0195,.006,.006,H)
    n=len(PARTS[BONE[0]]); hand(P,sd,sg,fa,wr,af); Z=Matrix.Translation(wr)@Matrix.Scale(1.17,4)@Matrix.Translation(-wr)
    for o in PARTS[BONE[0]][n:]: o.data.transform(Z)
def hand(P,sd,sg,fa,wr,af):
    """a loose fist with every joint plated"""
    u,s,f=fa.u,fa.s,fa.f; o_=-s*sg       # u down the arm, f forward, o_ to the outside (back of the hand)
    # the back of the hand faces out, the thumb forward
    M=lambda p,x=u,y=o_:frame(p,x,y)
    c=wr+u*.048; box(M(c-o_*.002),.072,.034,.078,U,.010); cyl(wr-u*.004,wr+u*.018,.031,.030,S,n=32)
    def pad(p,w,d,l,m,b=.0035,tp=1,**k): return box(M(p),w,d,l,m,b,tp,**k)
    pad(c+o_*.017,.066,.010,.060,W,.0035,.94); pad(c+o_*.0225-u*.004,.030,.006,.040,K,.002); pad(c+o_*.0255-u*.004,.018,.003,.028,C,.001)
    for i in range(4):
        q=(1.5-i)*.0185; ln=(1,1.06,1.0,.84)[i]; k0=wr+f*q+u*(.090-.003*abs(i-1.2))+o_*.006
        cyl(k0-f*.0085,k0+f*.0085,.0100,.0100,K,n=20); pad(k0+o_*.0085,.0150,.0065,.017,C if i in(0,) else W2,.002)
        a1=(u*.80-o_*.60).normalized(); k1=k0+a1*.033*ln; box(frame((k0+k1)/2,a1,o_),.0160,.0160,.030*ln,U,.004); box(frame((k0+k1)/2+(o_*.8+u*.6).normalized()*.0085,a1,(o_*.8+u*.6)),.0155,.0055,.024*ln,W,.002)
        a2=(-o_*.97+-u*.20).normalized(); cyl(k1-f*.0080,k1+f*.0080,.0088,.0088,S,n=18); k2=k1+a2*.025*ln; box(frame((k1+k2)/2,a2,u),.0150,.0150,.022*ln,U,.004); box(frame((k1+k2)/2+u*.0078,a2,u),.0148,.0050,.018*ln,W2,.002)
        a3=(-u*.95+o_*.15).normalized(); cyl(k2-f*.0075,k2+f*.0075,.0080,.0080,K,n=16); k3=k2+a3*.022*ln; box(frame((k2+k3)/2,a3,-o_),.0142,.0135,.022*ln,K,.0045)
    t0=wr+u*.030+f*.030-o_*.004; t1=t0+(u*.72+f*.50-o_*.42).normalized()*.032; t2=t1+(u*.80-f*.20-o_*.60).normalized()*.028; cyl(t0-o_*.004,t0+o_*.010,.0125,.0120,K,n=20)
    for p,q,w in ((t0,t1,.0185),(t1,t2,.0165)): d=(q-p).normalized(); box(frame((p+q)/2,d,f),w,w,(q-p).length*.95,U,.005); box(frame((p+q)/2+f*w*.52,d,f),w*.95,.0055,(q-p).length*.78,W if w>.018 else W2,.002)
    cyl(t1-o_*.008,t1+o_*.008,.0095,.0095,S,n=18)
def leg(P,sd,sg):
    hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
    def O(x): return x if sg>0 else 180-x
    def pl(Q,m,a0,a1,t0,t1,**k):
        a0,a1,t0,t1=F(a0),F(a1),F(t0),F(t1)
        if sg>0: Q.plate(m,a0,a1,t0,t1,**k)
        else: Q.plate(m,lambda w:180-a1(w),lambda w:180-a0(w),lambda v:t0(1-v),lambda v:t1(1-v),**k)
    on('Thigh'+sd,hp); ball(hp,.086,U)
    tl=Part(hp,kn,lf,[(0,.084,.094),(.18,.092,.104,0,.002),(.42,.086,.100,0,.006),(.72,.066,.076,0,.002),(.92,.056,.060),(1,.054,.058)],2.3); tl.shell(U,nt=32,na=56)
    for i in range(8): tl.plate(K,0,359.9,.12+.10*i,.15+.10*i,d=-.003,th=.006,na=40,nt=1,bev=.0015)
    pl(tl,W,lambda w:62+12*w,lambda w:146-10*w,lambda v:.125-.045*v,lambda v:.80-.05*abs(2*v-1),d=.008,th=.013,na=22,nt=20,bev=.004,bulge=.008)
    pl(tl,W2,lambda w:150-10*w,lambda w:214-4*w,lambda v:.075+.02*v,lambda v:.72+.04*v,d=.007,th=.012,na=18,nt=18,bev=.0035,bulge=.003); pl(tl,C,lambda w:147.0-10*w,lambda w:149-10*w,.10,.74,d=.009,th=.0065,na=1,nt=16,bev=.0008)
    pl(tl,K,lambda w:-14,lambda w:57+12*w,lambda v:.20-.06*v,lambda v:.74+.02*v,d=.005,th=.011,na=18,nt=14,bev=.003); pl(tl,K,220,340,.14,.80,d=.004,th=.011,na=26,nt=14,bev=.003)
    # hip joint: two lames over the top of the thigh and a round cap
    pl(tl,K,lambda w:110,lambda w:250,lambda v:-.075-.03*math.sin(math.pi*v),lambda v:-.005-.03*math.sin(math.pi*v),d=.000,th=.011,na=22,nt=4,bev=.003); pl(tl,W2,lambda w:112,lambda w:246,lambda v:.012-.03*math.sin(math.pi*v),lambda v:.072-.02*math.sin(math.pi*v),d=.003,th=.012,na=22,nt=4,bev=.0035); pl(tl,C,114,244,lambda v:.000-.03*math.sin(math.pi*v),lambda v:.007-.03*math.sin(math.pi*v),d=.003,th=.009,na=22,nt=1,bev=.001)
    # hip flap and its vents
    pl(tl,K,lambda w:164,lambda w:200,.17,.50,d=.0185,th=.006,na=8,nt=8,bev=.002)
    for i in range(6): pl(tl,S,168,196,lambda v,i=i:.20+.045*i+.014*v,lambda v,i=i:.222+.045*i+.014*v,d=.0230,th=.0035,na=5,nt=1,bev=.0008)
    for i in range(4): pl(tl,S,240+22*i,252+22*i,.24,.68,d=.0135,th=.0035,na=3,nt=8,bev=.0012)
    seam(tl,[(.18,O(104)),(.44,O(100)),(.74,O(104))],.0290); seam(tl,[(.44,O(70)),(.44,O(100))],.0275); bolts(tl,(.16,.70),(O(128),),.0235); bolts(tl,(.14,.66),(O(206),),.0195)
    pl(tl,W2,lambda w:40,lambda w:140,lambda v:.825-.05*abs(2*v-1),lambda v:.885-.05*abs(2*v-1),d=.005,th=.011,na=20,nt=3,bev=.003); pl(tl,C,42,138,lambda v:.808-.05*abs(2*v-1),lambda v:.816-.05*abs(2*v-1),d=.006,th=.008,na=20,nt=1,bev=.001)
    inlay(tl,W,[(.20,O(84)),(.18,O(98)),(.40,O(95)),(.40,O(80))],h=.0042); inlay(tl,K,[(.50,O(106)),(.50,O(128)),(.68,O(124)),(.70,O(108))],h=.002)
    for k in range(3): inlay(tl,S,[(.53+.05*k,O(110)),(.53+.05*k,O(124)),(.548+.05*k,O(123)),(.548+.05*k,O(110))],h=.0045,n=5,bev=.0006)
    inlay(tl,C,[(.47,O(76)),(.47,O(94)),(.485,O(94)),(.485,O(76))],h=.003,n=8,bev=.0005); inlay(tl,K,[(.56,O(172)),(.56,O(196)),(.70,O(194)),(.70,O(172))],h=.002); inlay(tl,S,[(.32,O(8)),(.30,O(40)),(.60,O(46)),(.60,O(8))],h=.002)
    # knee: three caps that ride over each other
    on('Shin'+sd,kn); ball(kn,.058,U); ax=tl.s; cyl(kn-ax*.066,kn+ax*.066,.036,.036,K); cyl(kn-ax*.070,kn+ax*.070,.029,.029,S); cyl(kn-ax*.0735,kn+ax*.0735,.018,.018,C); cyl(kn-ax*.075,kn+ax*.075,.008,.008,U)
    KC=Part(kn+V((0,0,.068)),kn+V((0,0,-.085)),lf,[(0,.036,.046,0,.010),(.35,.052,.060,0,.016),(.65,.050,.060,0,.016),(1,.036,.050,0,.012)],2.3)
    KC.plate(W,lambda w:42+6*abs(2*w-1)**2,lambda w:138-6*abs(2*w-1)**2,lambda v:.10+.06*abs(2*v-1),lambda v:.72-.10*abs(2*v-1),d=.008,th=.013,na=18,nt=12,bev=.004,bulge=.006)
    KC.plate(K,60,120,.20,.55,d=.0255,th=.005,na=8,nt=6,bev=.002); KC.plate(C,lambda w:88-5*w,lambda w:92+5*w,.24,.50,d=.0305,th=.003,na=2,nt=5,bev=.0006); KC.plate(W2,48,132,lambda v:.73-.10*abs(2*v-1),lambda v:.95-.14*abs(2*v-1),d=.005,th=.011,na=18,nt=4,bev=.003); KC.plate(K,46,134,-.12,lambda v:.08+.06*abs(2*v-1),d=.004,th=.010,na=18,nt=4,bev=.003)
    # shin and calf
    sl=Part(kn,an,lf,[(0,.052,.058),(.14,.058,.068,0,-.004),(.32,.068,.084,0,-.014),(.52,.062,.076,0,-.010),(.78,.048,.054,0,-.002),(.93,.046,.050),(1,.048,.052)],2.3); sl.shell(U,nt=32,na=56)
    for i in range(7): sl.plate(K,0,359.9,.16+.11*i,.19+.11*i,d=-.003,th=.006,na=40,nt=1,bev=.0015)
    two(sl,W,lambda w:91.2,lambda w:148-8*w,lambda v:.185+.02*v,lambda v:.90-.05*v,d=.008,th=.012,na=18,nt=20,bev=.0035,bulge=.003)
    sl.plate(K,87.8,92.2,.20,.89,d=.010,th=.004,na=2,nt=14,bev=.0008); sl.plate(G,89,91,.30,.74,d=.0135,th=.002,na=1,nt=12,bev=0)
    two(sl,W2,lambda w:152-8*w,lambda w:214-4*w,lambda v:.15,lambda v:.66+.05*v,d=.007,th=.012,na=18,nt=14,bev=.0035,bulge=.006); two(sl,C,lambda w:149.4-8*w,lambda w:150.8-8*w,.18,.68,d=.009,th=.006,na=1,nt=12,bev=.0006)
    two(sl,K,lambda w:150-6*w,lambda w:216,lambda v:.69+.05*v,lambda v:.885-.02*v,d=.005,th=.010,na=18,nt=5,bev=.003); sl.plate(K,219,321,.16,.58,d=.005,th=.011,na=22,nt=10,bev=.003)
    seam(sl,[(.30,118),(.52,124),(.84,116)],.0240); seam(sl,[(.30,62),(.52,56),(.84,64)],.0240); bolts(sl,(.24,.82),(104,76),.0222); bolts(sl,(.22,.60),(204,-24),.0210)
    for i in range(4): two(sl,S,164,196,lambda v,i=i:.27+.055*i+.02*v,lambda v,i=i:.292+.055*i+.02*v,d=.0235,th=.003,na=6,nt=1,bev=.0008)
    for q in (lambda a:a,lambda a:180-a): inlay(sl,K,[(.36,q(100)),(.36,q(112)),(.66,q(110)),(.66,q(98))],h=.002); inlay(sl,W,[(.34,q(122)),(.36,q(138)),(.58,q(136)),(.56,q(128))],h=.004); inlay(sl,C,[(.70,q(104)),(.70,q(126)),(.712,q(126)),(.712,q(104))],h=.003,n=7,bev=.0005)
    # calf thruster: a pair of petals round a nozzle
    q=sl.pt(.46,270,.012); e=sl.pt(.80,270,.030); u=(e-q).normalized(); cyl(q,e,.032,.030,K); cyl(q+u*.03,q+u*.042,.0345,.0345,C); cyl(e-u*.01,e+u*.030,.029,.034,S,cap=False); cyl(e+u*.002,e+u*.008,.026,.026,H)
    NZ=Part(q,e+u*.02,sl.f,[(0,.030,.030),(.5,.036,.036),(1,.038,.038)],2); 
    for a in (200,270,340): NZ.plate(W2,a-28,a+28,.10,lambda v:.98-.10*abs(2*v-1),d=.002,th=.008,na=10,nt=8,bev=.0025)
    sl.plate(S,0,359.9,.915,.935,d=.006,th=.010,na=44,nt=1,bev=.002); sl.plate(K,0,359.9,.945,1.0,d=.004,th=.010,na=44,nt=2,bev=.003)
    # boot: heel, instep lames and a hard toe
    on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); sd_=sl.u; cyl(an-ax*.058,an+ax*.058,.026,.026,K); cyl(an-ax*.0625,an+ax*.0625,.017,.017,C)
    BT=Part(an-td*.088+sd_*.050,an+td*.205+sd_*.066,-sd_,[(0,.036,.044,0,.004),(.12,.046,.058,0,.014),(.34,.050,.062,0,.014),(.60,.053,.046,0,0),(.84,.050,.034,0,-.012),(1,.034,.020,0,-.022)],2.7); BT.shell(K,0,bev=.003,nt=24,na=44)
    BT.plate(W,8,172,lambda v:.72-.07*math.sin(math.pi*v),.985,d=.002,th=.010,na=22,nt=8,bev=.003); 
    for i in range(4): BT.plate(W2 if i%2 else W,14,166,lambda v,i=i:.40+.078*i-.06*math.sin(math.pi*v),lambda v,i=i:.466+.078*i-.06*math.sin(math.pi*v),d=.002+.001*(3-i),th=.009,na=20,nt=2,bev=.0025)
    BT.plate(W2,-10,62,.06,.36,d=.003,th=.010,na=12,nt=6,bev=.003); BT.plate(W2,118,190,.06,.36,d=.003,th=.010,na=12,nt=6,bev=.003); BT.plate(C,-12,192,.685,.697,d=.003,th=.007,na=24,nt=1,bev=.001) if 0 else None
    BT.plate(S,196,344,.02,.97,d=.000,th=.008,na=18,nt=16,bev=.002)
    for i in range(9): BT.plate(U,200,340,.08+.10*i,.10+.10*i,d=.007,th=.002,na=14,nt=1,bev=0) if HI[0] else None
    inlay(BT,K,[(.80,62),(.80,118),(.90,112),(.90,68)],h=.002,n=10); inlay(BT,C,[(.765,50),(.765,130),(.778,130),(.778,50)],h=.0026,n=12,bev=.0005); bolts(BT,(.12,.30),(40,140),r=.003)
# ---- the shield and the pack
def shield(P):
    # the shield: five blades stacked on the left forearm that swing out into a disc. Modeled open.
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.115
    on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.018,.030,.026,K); cyl(mid+ax*.018,mid+ax*.026,.015,.013,C)
    for i in range(5):
        on('Fan'+str(i),mid); a=R(72*i); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.05),r(-39,.40),r(-34,.56),r(-12,.64),r(12,.64),r(34,.56),r(39,.40),r(60,.05)],.012,W if i%2==0 else K,ax,.003)
        poly([r(-33,.575),r(-12,.655),r(12,.655),r(33,.575),r(32,.545),r(12,.62),r(-12,.62),r(-32,.545)],.018,C,ax,.002)
        poly([r(-8,.16),r(-2.2,.56),r(2.2,.56),r(8,.16)],.0165,G,ax,0)
def back(P,T):
    # back: salt cell + wings
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.185
    # the Lance: one long missile in a tube down the spine, between the two halves of the cell
    lo=cc-ub*.20+bk*.052; hi=cc+ub*.25+bk*.052; on('Chest'); 
    for q in(.10,.34): cyl(lo+ub*q-bk*.05,lo+ub*q+bk*.012,.030,.030,K)
    on('Lance',lo); cyl(lo,hi,.034,.034,K); LT=Part(lo,hi,bk,[(0,.036,.036),(1,.036,.036)],2)
    for q in range(3): [LT.plate(W,120*q+3,120*q+117,a0,a1,d=-.002,th=.007,na=12,nt=3,bev=.002) for a0,a1 in((.07,.42),(.47,.86))]; LT.plate(W2,120*q+40,120*q+80,.90,.99,d=-.002,th=.008,na=6,nt=2,bev=.002); 
    for q in(.03,.20,.40): cyl(lo+ub*q,lo+ub*(q+.018),.044,.044,C)
    cyl(lo-ub*.012,lo,.030,.038,K); cyl(hi,hi+ub*.008,.038,.034,K); cyl(hi+ub*.004,hi+ub*.075,.031,.006,C)
    for sg in(1,-1):
        sd='L' if sg>0 else 'R'; on('Chest'); a=cc+T.s*sg*.058-ub*.15; b=cc+T.s*sg*.058+ub*.15; cyl(a,b,.052,.052,K); cyl(a+ub*.03,b-ub*.03,.054,.054,G); 
        for i in range(6): p=a+ub*(.035+.046*i); cyl(p,p+ub*.026,.060,.060,K)
        [cyl(a+T.s*sg*.058+bk*(.012-.024*z)+ub*.01,b+T.s*sg*.058+bk*(.012-.024*z)-ub*.01,.0045,.0045,C if z else S,n=12,bev=0) for z in(0,1)]; root=cc+T.s*sg*.12+ub*.07; W0=V(P['wing'+('L' if sg>0 else 'R')]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized()
        ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.050,.046,K); ball(root+W0*.05,.052,C)
        # turbine at the root
        ta=root+ch*.02+W0*.03+bk*.04; tb=ta+ch*.26; cyl(ta+ch*.01,tb,.058,.052,K); uu=(tb-ta).normalized(); TB=Part(ta,tb,-bk,[(0,.060,.060),(.25,.068,.068),(.7,.064,.064),(1,.056,.056)],2)
        for q in range(4): TB.plate(W if q!=1 else W2,90*q+4,90*q+86,lambda v:.06,lambda v:.62-.05*abs(2*v-1),d=0,th=.007,na=12,nt=8,bev=.0025); TB.plate(W2 if q!=1 else W,90*q+6,90*q+84,lambda v:.66-.05*abs(2*v-1),.94,d=-.002,th=.007,na=12,nt=4,bev=.0025)
        TB.plate(C,0,359.9,.945,.99,d=.0,th=.006,na=40,nt=1,bev=.0015); TB.plate(S,0,359.9,-.05,.03,d=-.004,th=.008,na=40,nt=2,bev=.0025)
        if HI[0]:
            for q in range(12):
                x=(TB.s*math.cos(R(30*q))+TB.f*math.sin(R(30*q))); box(frame(ta-uu*.006+x*.030,x,uu*.7+TB.s.cross(x)*0+x.cross(uu)*.7),.016,.003,.050,S,0)
                NZ_=tb+uu*.022+x*.058; box(frame(NZ_,(uu+x*.18),x),.024,.005,.060,W2 if q%2 else S,.0015)
            for q in range(3): cyl(ta+uu*(.06+.06*q)+TB.f*-.070,ta+uu*(.06+.06*q)+TB.f*-.0755,.006,.006,S,n=12,bev=.001)
        cyl(ta-uu*.030,ta+uu*.002,.004,.016,C); cyl(tb,tb+ch*.05,.046,.056,C,cap=False); cyl(tb+ch*.004,tb+ch*.012,.050,.050,H); cyl(ta+ch*.001,ta+ch*.004,.050,.050,U)
        # arm and five blades
        on('Wing'+sd,root); ep=root+W0*.62-ch*.05; cyl(root+W0*.03,ep,.034,.020,K); 
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.10+.88*f)+nrm*(.010*i); d=(W0*(.35+1.0*f)+ch*(1.02-.62*f)).normalized(); L=.70+.62*f; w=(d.cross(nrm)).normalized(); w=w if w.dot(ch)>0 else -w; b0=.052; on('Blade'+sd+str(i),ro)
            pts=[ro-w*b0*.7,ro+d*L*.55-w*b0*1.15,ro+d*L-w*b0*.2,ro+d*L*.93+w*b0*.95,ro+d*L*.45+w*b0*1.35,ro+w*b0*.8]
            poly(pts,.011,W if i%2==0 else K,nrm,.003); poly([ro+d*L*.10-w*b0*.92,ro+d*L*.55-w*b0*1.30,ro+d*L*1.0-w*b0*.30,ro+d*L*.55-w*b0*1.12],.015,C,nrm,.002)
            m1=W2 if i%2==0 else K
            at=lambda x,y:ro+d*L*x+w*b0*y      # x along the blade, y across it
            for sdn in (1,-1):
                n_=nrm*sdn; up=lambda x,y,h:at(x,y)+n_*h
                def leaf(c,h,th,m,bv=.0015): poly([up(x,y,h) for x,y in c],th,m,nrm,bv)
                leaf([(.03,-.55),(.50,-.92),(.50,-.16),(.03,-.16)],.0068,.0045,W if i%2==0 else W2); leaf([(.515,-.92),(.90,-.34),(.90,-.10),(.515,-.16)],.0060,.004,m1)
                leaf([(.03,.16),(.45,.16),(.45,1.02),(.03,.62)],.0068,.0045,m1); leaf([(.465,.16),(.91,.20),(.91,.74),(.465,1.02)],.0060,.004,W if i%2==0 else W2)
                if HI[0]:
                    for q in range(7): x=.53+.05*q; leaf([(x,.30),(x+.022,.30),(x+.030,.86-.03*q),(x+.008,.86-.03*q)],.0084,.0022,S,.0005)
                    for q in range(4): x=.10+.085*q; leaf([(x,.34),(x+.055,.34),(x+.055,.62+.05*q),(x,.56+.05*q)],.0094,.0014,K if i%2==0 else U,0)
                    for x,y in((.05,-.36),(.05,.40),(.47,-.55),(.43,.66),(.88,-.2),(.88,.5)): cyl(up(x,y,.008),up(x,y,.0105),.0042,.0042,S,n=12,bev=0)
            cyl(ro-nrm*.014,ro+nrm*.014,.026,.026,K); cyl(ro-nrm*.016,ro+nrm*.016,.016,.016,C)
            poly([ro+d*L*.14-w*.004,ro+d*L*.66-w*.004,ro+d*L*.66+w*.004,ro+d*L*.14+w*.004],.0145,G,nrm,0)

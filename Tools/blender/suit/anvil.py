"""Anvil: a walking machine you climb into, twice your height. You sit behind the slit in its chest. Rams on every joint, fists like
pile drivers, a box of tubes on each shoulder, and feet that crack the floor. Drawn half size on the same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    mat('white',(.30,.285,.245),.46,.25,wear=.95,scale=7,coat=.12,bump=.05); mat('char',(.030,.029,.028),.55,.5,wear=.7,scale=8,bump=.08); mat('copper',(.66,.28,.12),.26,1,scale=9,bump=.05); mat('under',(.014,.014,.015),.7,.3,bump=.3,scale=30)
    saltfire.mats(); W,K,C,U,G,H,VZ,S=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ','S')); fw=V((0,-1,0)); X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1)); at=lambda x,y,z:Matrix.Translation((x,y,z))
    def ram(a,b,r=.018):
        """a sleeve and the bright rod that slides in it"""
        a,b=V(a),V(b); m=a+(b-a)*.52; cyl(a,m,r,r,K,12); cyl(m,b,r*.62,r*.62,C,10); ball(a,r*1.25,S); ball(b,r*1.1,S)
    def bolts(pts,n,r=.009):
        n=V(n).normalized()
        for p in pts: cyl(V(p),V(p)+n*.010,r,r*.8,S,6,0)
    def slab(M,x,y,z,m=W,bev=.014,**k): return box(M,x,y,z,m,bev,**k)
    # ---- the hips: an axle across, with a heavy skirt hung on it
    hip=V(P['hip']); on('Hips',hip); cyl((-.185,0,.945),(.185,0,.945),.075,.075,K,18); box(at(0,0,1.0),.250,.215,.150,K,.012); slab(at(0,-.128,.955),.150,.040,.170,taper=1.25); slab(at(0,.125,.960),.190,.040,.160,taper=1.15); box(at(0,-.152,.955),.050,.010,.110,C,.002)
    bolts([(e*.055,-.147,z) for e in(1,-1) for z in(.905,1.005)],(0,-1,0)); cyl((0,0,1.06),(0,0,1.13),.135,.135,K,22); cyl((0,0,1.08),(0,0,1.10),.141,.141,C,22)
    # ---- the hull: a wide wedge, plates laid on plates, with the driver's slit across it
    on('Chest',(0,0,1.10)); T=Part((0,0,1.10),(0,.01,1.60),fw,[(0,.170,.140),(.22,.215,.170),(.55,.290,.215,0,.020),(.80,.305,.215,0,.012),(1,.215,.150)],3.6); T.shell(U,-.012,nt=20,na=44); F=dict(na=12,nt=9,bev=.008)
    for a0,a1 in((24,84),(96,156)): T.plate(W,a0,a1,.05,.46,d=.006,th=.030,bulge=.006,**F); T.plate(W,a0+4,a1-4,.13,.38,d=.030,th=.018,**F)
    T.plate(W,24,156,.70,.99,d=.010,th=.036,bulge=.006,na=24,nt=6,bev=.010); T.plate(K,86,94,.05,.46,d=.006,th=.022,na=3,nt=5,bev=.003); T.plate(K,18,162,.465,.70,d=-.004,th=.018,na=26,nt=4,bev=.004)
    T.plate(VZ,46,134,.525,.625,d=.014,th=.012,na=24,nt=3,bev=.002); T.plate(W,40,140,.635,.70,d=.012,th=.050,na=20,nt=1,bev=.008); T.plate(W,40,140,.462,.515,d=.012,th=.036,na=20,nt=1,bev=.006)
    for a in(43,137): T.plate(W,a-4,a+4,.47,.69,d=.010,th=.040,na=2,nt=3,bev=.006)
    for a0,a1 in((-34,18),(162,214)): T.plate(W,a0,a1,.10,.56,d=.006,th=.024,**F); T.plate(K,a0+6,a1-6,.60,.92,d=.004,th=.018,**F)
    for i in range(5):
        for a0,a1 in((-22,8),(172,202)): T.plate(C if i%2 else K,a0,a1,.64+.050*i,.665+.050*i,d=.018,th=.018,na=8,nt=1,bev=.002)
    bolts([T.pt(t,a,.046) for t in(.75,.94) for a in(34,62,90,118,146)],(0,-1,.1)); bolts([T.pt(t,a,.048) for t in(.17,.34) for a in(36,72,108,144)],(0,-1,-.15))
    for e in(1,-1): cyl((e*.115,-.250,1.545),(e*.115,-.285,1.540),.030,.034,K,14); cyl((e*.115,-.286,1.540),(e*.115,-.290,1.540),.027,.027,G,14,0)
    # ---- the head: a low turret between the shoulders
    nk=V(P['neck']); on('Head',nk); cyl(nk-Z*.02,nk+Z*.045,.112,.105,K,22); cyl(nk+Z*.045,nk+Z*.056,.110,.110,C,22); c=nk+V((0,-.040,.120)); slab(at(*c),.190,.215,.125,taper=.80); box(at(*(c+V((0,-.098,-.004)))),.168,.030,.044,K,.004); box(at(*(c+V((0,-.110,-.004)))),.150,.018,.024,VZ,.002); box(at(*(c+V((0,-.106,.030)))),.186,.052,.022,W,.005); box(at(*(c+V((0,-.096,-.044)))),.110,.030,.030,K,.004)
    for e in(1,-1): cyl(c+V((e*.082,0,-.01)),c+V((e*.108,0,-.01)),.040,.034,K,14); cyl(c+V((e*.108,0,-.01)),c+V((e*.113,0,-.01)),.020,.020,C,10); box(at(*(c+V((e*.050,.02,.070)))),.020,.120,.020,K,.003)
    cyl(c+V((.070,.075,.04)),c+V((.072,.10,.24)),.005,.003,S,6)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd])
        on('UpperArm'+sd,sh); cyl(sh-X*sg*.110,sh+X*sg*.070,.088,.088,K,20); cyl(sh+X*sg*.070,sh+X*sg*.082,.052,.052,C,14); ua=Part(sh,el,fw,[(0,.070,.080),(.5,.074,.084),(1,.058,.066)],3.2); ua.shell(K); ua.plate(W,20,160,.24,.84,d=.004,th=.022,**F); ua.plate(W,-50,14,.24,.80,d=.004,th=.020,**F) if sg>0 else ua.plate(W,166,230,.24,.80,d=.004,th=.020,**F)
        ram(sh+V((0,.098,-.06)),el+V((0,.090,.0)),.020); ram(sh+V((-sg*.075,-.02,-.10)),el+V((-sg*.068,-.02,.02)),.014)
        # forearms: a square casing, a driver down the middle of it, rods out to the wrist
        on('ForeArm'+sd,el); cyl(el-X*.090,el+X*.090,.066,.066,K,18); cyl(el-X*.099,el+X*.099,.034,.034,C,14); u=(wr-el).normalized(); fa=Part(el+u*.02,wr-u*.01,fw,[(0,.074,.080),(.22,.112,.118),(.75,.116,.122),(1,.090,.096)],4.2); fa.shell(K,nt=16,na=36)
        for a0,a1 in((30,150),(210,330),(-32,24),(156,212)): fa.plate(W,a0,a1,.12,.74,d=.004,th=.022,**F)
        fa.plate(C,0,359.9,.78,.83,d=.006,th=.010,na=36,nt=1,bev=.002); fa.plate(K,0,359.9,.85,.97,d=.0,th=.022,na=36,nt=1,bev=.005); bolts([fa.pt(t,a,.024) for t in(.20,.66) for a in(48,132)],(0,-1,0)); sx=lambda a:fa.pt(.45,a,.026)
        for i in range(4): q=fa.pt(.24+.13*i,0 if sg>0 else 180,.026); box(at(*q),.014,.120,.018,C if i%2 else K,.003)
        # the hand: a block with three fingers and a thumb, each as thick as a wrist
        c=wr+u*.055; M=lambda o,x=u:frame(o,x,fw); hs=X*sg; cyl(wr-u*.01,wr+u*.03,.062,.062,K,16); box(M(c+u*.010),.130,.120,.090,K,.012); box(M(c+u*.010+hs*.064),.018,.100,.076,W,.006)
        for i in(-1,0,1):
            k0=c+fw*(i*.046)+u*.066+hs*.022; cyl(k0-fw*.020,k0+fw*.020,.026,.026,C,12); box(frame(k0+u*.036+hs*.006,u,fw),.044,.038,.068,W,.006); k1=k0+u*.074; cyl(k1-fw*.019,k1+fw*.019,.021,.021,K,12); box(frame(k1+u*.018-hs*.026,(u*.75-hs*.65),fw),.036,.036,.066,K,.006)
        t0=c-hs*.070+u*.036-fw*.0; cyl(t0-fw*.026,t0+fw*.026,.024,.024,C,12); box(frame(t0+u*.032-hs*.004,u,fw),.040,.050,.060,W,.006); box(frame(t0+u*.078+hs*.010,(u*.85+hs*.5),fw),.034,.044,.052,K,.006)
        # shoulders: a slab as thick as a safe door, with the tubes on top of it
        on('Shoulder'+sd,sh); q=lambda a,y,z:sh+V((sg*a,y,z)); tilt=Matrix.Rotation(R(sg*10),4,'Y'); B=at(*q(.022,0,.086))@tilt; slab(B,.265,.300,.070,bev=.018); slab(at(*q(.150,0,-.010))@Matrix.Rotation(R(sg*6),4,'Y'),.052,.290,.200,bev=.016); box(at(*q(.180,0,-.015))@Matrix.Rotation(R(sg*6),4,'Y'),.012,.200,.110,K,.004); box(at(*q(.045,0,-.004)),.180,.180,.110,K,.008)
        for y in(-.125,.125): bolts([q(.178,y,z) for z in(-.08,.06)],(sg,0,0),.011)
        R0=at(*q(-.010,.010,.196)); slab(R0,.230,.250,.150,K,.010); slab(R0@at(0,.004,.080),.240,.258,.018,W,.006); slab(R0@at(sg*.120,.004,0),.016,.250,.140,W,.006)
        for i in range(4):
            for j in range(3): o=R0@V(((i-1.5)*.052,-.124,(j-1)*.045)); cyl(o,o-Y*.012,.0205,.0205,C,10,.0); cyl(o-Y*.0122,o-Y*.013,.015,.015,U,10,0); 
        # legs
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd])
        on('Thigh'+sd,hp); cyl(hp-X*.085,hp+X*.095,.098,.098,K,20); cyl(hp+X*sg*.095,hp+X*sg*.108,.056,.056,C,14); tl=Part(hp,kn,fw,[(0,.082,.096),(.3,.104,.122),(.75,.098,.112),(1,.078,.086)],3.6); tl.shell(K); tl.plate(W,24,156,.10,.80,d=.006,th=.026,**F); tl.plate(W,40,140,.22,.66,d=.030,th=.014,**F)
        tl.plate(W,-44,18,.24,.78,d=.004,th=.022,**F) if sg>0 else tl.plate(W,162,224,.24,.78,d=.004,th=.022,**F); ram(hp+V((-.030,.120,-.05)),kn+V((-.030,.115,.02)),.021); ram(hp+V((.030,.120,-.05)),kn+V((.030,.115,.02)),.021); bolts([tl.pt(t,a,.046) for t in(.28,.60) for a in(52,128)],(0,-1,0))
        on('Shin'+sd,kn); cyl(kn-X*.105,kn+X*.105,.076,.076,K,18); cyl(kn-X*.114,kn+X*.114,.040,.040,C,14); slab(at(*(kn+V((0,-.098,.010)))),.150,.050,.150,bev=.014); box(at(*(kn+V((0,-.126,.010)))),.080,.012,.090,K,.004)
        sl=Part(kn-Z*.02,an+Z*.02,fw,[(0,.076,.084),(.25,.116,.130,0,-.010),(.70,.124,.138,0,-.008),(1,.096,.104)],4.0); sl.shell(K)
        for a0,a1,m in((28,152,W),(-34,20,W),(160,214,W),(222,318,K)): sl.plate(m,a0,a1,.16,.90,d=.004,th=.026,**F)
        sl.plate(W,46,134,.30,.76,d=.028,th=.016,**F); bolts([sl.pt(t,a,.030) for t in(.24,.82) for a in(38,142)],(0,-1,0))
        for i in range(5): sl.plate(C if i%2==0 else K,236,304,.26+.075*i,.30+.075*i,d=.026,th=.016,na=8,nt=1,bev=.002)
        qv=sl.pt(.86,270,.020); cyl(qv+Z*.040,qv-Z*.050,.040,.054,K,16); cyl(qv-Z*.051,qv-Z*.056,.044,.044,H,16,0)
        # feet: a wedge with two toes in front, one behind and jacks at the ankle
        on('Foot'+sd,an); cyl(an-X*.092,an+X*.092,.056,.056,K,16); cyl(an-X*.100,an+X*.100,.028,.028,C,12); b=V((an.x,an.y,0)); slab(at(*(b+V((0,-.020,.060)))),.205,.260,.075,bev=.014,taper=.80); box(at(*(b+V((0,-.020,.012)))),.225,.300,.024,K,.005)
        for e in(1,-1): slab(at(*(b+V((e*.062,-.205,.040))))@Matrix.Rotation(R(10),4,'X'),.092,.140,.056,bev=.012); box(at(*(b+V((e*.062,-.225,.012)))),.088,.170,.024,K,.005); cyl(b+V((e*.062,-.140,.058)),b+V((e*.062,-.150,.058)),.030,.030,C,10); ram(an+V((e*.066,-.050,.03)),b+V((e*.066,-.150,.080)),.012)
        slab(at(*(b+V((0,.150,.036)))),.110,.090,.052,bev=.010); box(at(*(b+V((0,.150,.012)))),.120,.110,.024,K,.005)
        # ---- short stiff paddles on the back in place of wings: they steer a jump and shed heat
        root=V((sg*.200,.265,1.470)); W0=V(P['wing'+sd]).normalized(); nrm=V((0,1,.0)); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch; on('Chest'); cyl(root-X*sg*.07-Y*.03,root+W0*.04,.050,.046,K,12); on('Wing'+sd,root); ep=root+W0*.30; ball(root,.056,K); cyl(root,ep,.040,.030,W,12); cyl(root+W0*.12,root+W0*.15,.044,.043,C,12)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.12+.84*f)+nrm*(.014*i); d=(W0*(.10+.90*f)+ch*(1-.45*f)).normalized(); L=.34+.20*f; w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.058; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.6,ro+d*L*.86-w*b0,ro+d*L-w*b0*.5,ro+d*L+w*b0*.5,ro+d*L*.86+w*b0,ro+w*b0*.6],.020,W if i%2==0 else K,nrm,.004)
            for t in(.36,.52,.68): poly([ro+d*L*t-w*b0*.7,ro+d*L*(t+.05)-w*b0*.7,ro+d*L*(t+.05)+w*b0*.7,ro+d*L*t+w*b0*.7],.028,C,nrm,0)
    # ---- the shield on the left arm: five thick leaves
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=X; sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.165; on('ForeArmL'); cyl(mid-ax*.05,mid+ax*.016,.044,.038,K,14); cyl(mid+ax*.016,mid+ax*.026,.022,.018,C,10)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.007*i-.014)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.05),r(-38,.46),r(-34,.56),r(34,.56),r(38,.46),r(60,.05)],.020,W if i%2==0 else K,ax,.005); poly([r(-26,.40),r(-24,.48),r(24,.48),r(26,.40)],.028,C,ax,.002)
    # ---- the cell: three drums side by side behind bars
    on('Chest'); box(at(0,.215,1.380),.340,.120,.330,K,.014); box(at(0,.290,1.560),.330,.090,.030,W,.008); box(at(0,.290,1.205),.330,.090,.030,W,.008)
    for x in(-.105,0,.105):
        cyl((x,.290,1.225),(x,.290,1.540),.046,.046,G,14)
        for z in(1.27,1.38,1.49): cyl((x,.290,z-.010),(x,.290,z+.010),.053,.053,K,14)
    for x in(-.1575,-.0525,.0525,.1575): box(at(x,.325,1.38),.014,.030,.330,S,.003)
    for sg in(1,-1): a=V((sg*.200,.235,1.235)); cyl(a+Z*.05,a-Z*.055,.044,.060,K,16); cyl(a-Z*.056,a-Z*.061,.050,.050,H,16,0); tube([(sg*.175,.23,1.52),(sg*.24,.26,1.60),(sg*.25,.16,1.63),(sg*.20,.06,1.60)],.016,C) if False else None

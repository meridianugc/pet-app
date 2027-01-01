"""Frostline: made for the snow. Thick rounded plates over a quilted suit, a deep hood, stacks of copper fins that throw heat away
wherever there's room for them, an ice pick on the arm and spikes under the boots. Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    # Its own paint under the names the game knows: the plates, the trim and the metal.
    mat('white',(.50,.62,.70),.40,.12,wear=.75,scale=9,coat=.30); mat('char',(.022,.040,.066),.55,.35,wear=.4,scale=9); mat('copper',(.74,.30,.12),.28,1,scale=9,bump=.05); mat('under',(.016,.024,.036),.80,.1,bump=.4,scale=40)
    saltfire.mats(); W,K,C,U,G,H,VZ,S=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ','S')); fw=V((0,-1,0)); F=dict(na=9,nt=8,bev=.006)
    def fins(o,u,f,n,step,w,d,h=.006,m=C,shrink=0):
        """a stack of thin plates along u, standing out along f"""
        u=V(u).normalized(); f=V(f).normalized()
        for i in range(n):
            q=1-shrink*abs(2*i/(n-1)-1) if n>1 else 1; box(frame(V(o)+u*step*(i-(n-1)/2)+f*d*q/2,u,f),w*q,d*q,h,m,0)
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.148,.108),(.12,.164,.120),(.30,.142,.108),(.45,.156,.116),(.62,.202,.146,0,.004),(.80,.224,.150),(.92,.176,.118),(1,.082,.082)],2.5)
    T.shell(U,-.006,t0=.10,nt=30,na=48); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=48); on('Chest')
    # The front: a broad yoke over two thick shells, split down the middle, with fins showing in the gap below.
    T.plate(W,22,158,.76,.93,d=.016,th=.022,bulge=.010,**F)
    for a0,a1 in((8,86),(94,172)): T.plate(W,a0,a1,lambda v:.50+.03*abs(2*v-1),.745,d=.012,th=.022,bulge=.014,**F)
    T.plate(K,86.5,93.5,.50,.745,d=.006,th=.010,na=3,nt=4,bev=.002); T.plate(C,20,160,.747,.758,d=.012,th=.016,na=16,nt=1,bev=.002)
    for i in range(6): T.plate(C if i%2 else K,38,142,.312+.028*i,.324+.028*i,d=.004,th=.020 if i%2 else .012,na=16,nt=1,bev=.002)
    for a0,a1 in((-26,34),(146,206)): T.plate(W,a0,a1,.30,.48,d=.008,th=.018,bulge=.008,**F)
    T.plate(W,204,336,.44,.62,d=.010,th=.016,bulge=.006,**F); T.plate(K,200,340,.64,.88,d=.006,th=.014,**F); T.plate(K,-20,200,.16,.29,d=.004,th=.014,na=18,nt=3,bev=.004)
    on('Hips'); T.plate(W,lambda w:58+10*w,lambda w:122-10*w,-.12,.125,d=.012,th=.020,bulge=.010,**F)
    for a0,a1 in((-40,46),(134,220)): T.plate(W,a0,a1,-.05,.13,d=.012,th=.020,bulge=.012,**F)
    T.plate(K,222,318,-.06,.14,d=.010,th=.014,**F); T.plate(C,20,160,.140,.153,d=.014,th=.014,na=16,nt=1,bev=.002)
    # ---- the hood: a thick rolled rim round the face and a shell that comes down onto the shoulders
    nk=V(P['neck']); hd=V(P['head']); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    on('Chest'); T.plate(W,150,390,.90,.985,d=.030,th=.030,na=22,nt=4,bev=.006); T.plate(K,-18,198,.90,.975,d=.018,th=.018,na=18,nt=3,bev=.004)
    # a deep standing collar, rolled at the top, open under the chin
    NC=Part(nk-up*.045,nk+up*.105,fw,[(0,.128,.112),(.5,.122,.116),(1,.132,.128)],2.3); NC.plate(W,120,420,0,.92,d=.0,th=.022,na=26,nt=4,bev=.006); NC.plate(K,118,422,.90,1.06,d=-.004,th=.034,na=26,nt=1,bev=.006); NC.plate(K,64,116,0,.40,d=-.004,th=.018,na=8,nt=2,bev=.004)
    on('Head',nk); Part(nk-up*.03,hd-up*.03,hf,[(0,.062,.064),(1,.056,.060)]).shell(U)
    for i in range(3): Part(nk+(hd-nk)*(.22*i),nk+(hd-nk)*(.10+.22*i),hf,[(0,.068,.070),(1,.068,.070)]).shell(K,bev=.004,nt=2)
    HP=Part(hd-up*.135,hd+up*.135,hf,[(0,.040,.050,0,.022),(.10,.066,.082,0,.014),(.30,.086,.106,0,.004),(.52,.094,.118,0,-.002),(.72,.092,.120,0,-.008),(.88,.070,.098,0,-.014),(.97,.040,.062,0,-.018),(1,.014,.030,0,-.020)],2.3); HP.shell(U,-.006,nt=30,na=48)
    HP.plate(W,40,140,lambda v:.02+.03*abs(2*v-1),.36,d=.006,th=.018,bulge=.010,**F)
    for i in range(4): HP.plate(C,68,112,.085+.055*i,.105+.055*i,d=.026,th=.008,na=8,nt=1,bev=.001)
    HP.plate(VZ,4,176,lambda v:.40+.02*abs(2*v-1),lambda v:.60-.02*abs(2*v-1),d=.002,th=.011,na=40,nt=6,bev=.003); HP.plate(G,52,128,.386,.394,d=.004,th=.013,na=22,nt=1,bev=0)
    HP.plate(W,lambda w:150-10*w,lambda w:390+10*w,.06,.80,d=.014,th=.020,na=26,nt=9,bev=.006); HP.plate(W,-4,184,.66,.93,d=.014,th=.022,na=20,nt=6,bev=.006); HP.plate(W,180,360,.78,.96,d=.012,th=.018,na=16,nt=4,bev=.005)
    rim=[HP.pt(.10,18,.030),HP.pt(.34,8,.036)+hf*.012,HP.pt(.56,14,.036)+hf*.020,HP.pt(.72,40,.034)+hf*.020,HP.pt(.75,90,.034)+hf*.016,HP.pt(.72,140,.034)+hf*.020,HP.pt(.56,166,.036)+hf*.020,HP.pt(.34,172,.036)+hf*.012,HP.pt(.10,162,.030)]
    for a,b in zip(rim,rim[1:]): cyl(a,b,.021,.021,K,8)
    fins(HP.pt(.86,90,.020)-hf*.075,hf,up,7,.020,.034,.036,.005,C,.5)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        on('UpperArm'+sd,sh); ball(sh,.078,U); ua=Part(sh,el,af,[(0,.066,.070),(.35,.072,.076),(.8,.056,.058),(1,.050,.052)]); ua.shell(U)
        for i in range(4): ua.plate(U,0,359,.30+.13*i,.40+.13*i,d=.002,th=.010,bulge=0,na=16,nt=2,bev=0)
        ua.plate(W,-36,132,.30,.86,d=.012,th=.016,bulge=.008,**F)
        on('ForeArm'+sd,el); ball(el,.056,U); ax=ua.s; cyl(el-ax*.066,el+ax*.066,.036,.036,K,12); cyl(el-ax*.073,el+ax*.073,.017,.017,C,10)
        fa=Part(el,wr,af,[(0,.052,.054),(.25,.078,.078),(.55,.074,.074),(.9,.054,.054),(1,.046,.046)],2.5); fa.shell(U)
        fa.plate(W,-70,96,.06,.92,d=.008,th=.018,bulge=.008,**F); fa.plate(K,102,284,.12,.92,d=.006,th=.012,**F); fins((el+wr)/2-fa.f*.066,fa.u,-fa.f,8,.022,.062,.034,.005,C,.35)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.052; box(M(c),.088,.052,.086,K,.008); box(M(c)@Matrix.Translation((0,.030,0)),.076,.012,.070,W,.004)
        for i in range(4):
            o=(i-1.5)*.0215; k0=c+hs*o+u*.052; box(M(k0+hf_*.011),.0200,.034,.038,K,.005); box(M(k0+hf_*-.020+u*.004),.0190,.040,.028,K,.005); box(M(k0+hf_*-.037-u*.024),.0180,.020,.041,K,.005)
        th=c-hs*sg*.048-hf_*.011; box(M(th+u*.01),.024,.026,.056,K,.006); box(M(th+u*.034-hf_*.022+hs*sg*.015),.032,.022,.022,K,.005)
        # shoulders: one deep round shell with a lip, and a comb of fins standing on it
        on('Shoulder'+sd,sh); q=lambda a,y,z:sh+V((sg*a,y,z)); SP=Part(q(-.050,0,.105),q(.115,0,-.085),fw,[(0,.050,.075),(.25,.090,.112),(.6,.098,.118),(1,.080,.100)],2.6); lo,hi=(-78,78)
        SP.plate(W,-150,150,0,.84,d=.004,th=.022,na=24,nt=8,bev=.006) if sg<0 else SP.plate(W,30,330,0,.84,d=.004,th=.022,na=24,nt=8,bev=.006)
        SP.plate(K,-140,140,.86,.96,d=.002,th=.018,na=22,nt=2,bev=.004) if sg<0 else SP.plate(K,40,320,.86,.96,d=.002,th=.018,na=22,nt=2,bev=.004); SP.shell(U,-.010,t1=.8,nt=8,na=20); fins(q(.042,0,.098),(0,1,0),(sg*.62,0,1),7,.024,.070,.040,.006,C,.45)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.092,U); tl=Part(hp,kn,lf,[(0,.090,.100),(.25,.098,.110),(.7,.080,.086),(1,.060,.064)],2.4); tl.shell(U)
        for i in range(5): tl.plate(U,0,359,.16+.135*i,.27+.135*i,d=.001,th=.010,na=18,nt=2,bev=0)
        tl.plate(W,22,158,lambda v:.12-.05*math.sin(math.pi*v),lambda v:.82+.05*math.sin(math.pi*v),d=.013,th=.018,bulge=.010,**F); tl.plate(W,170,370,.30,.74,d=.013,th=.014,bulge=.006,**F)
        on('Shin'+sd,kn); ball(kn,.062,U); KP=Part(kn+tl.u*.0-tl.u*.095,kn+tl.u*.090,lf,[(0,.040,.066),(.5,.062,.086),(1,.044,.070)],2.4); KP.plate(W,24,156,0,1,d=.004,th=.020,bulge=.010,**F); cyl(kn-tl.s*.074,kn+tl.s*.074,.038,.038,K,12); cyl(kn-tl.s*.081,kn+tl.s*.081,.018,.018,C,10)
        sl=Part(kn,an,lf,[(0,.058,.062),(.25,.078,.094,0,-.014),(.55,.074,.088,0,-.012),(.9,.062,.068),(1,.060,.066)],2.5); sl.shell(U)
        sl.plate(W,14,166,.20,.95,d=.008,th=.020,bulge=.010,**F); sl.plate(K,172,368,.16,.94,d=.006,th=.012,**F); fins(sl.pt(.56,90,.0)*0+sl.pt(.44,270,.012),sl.u,-sl.f,9,.020,.074,.040,.005,C,.4)
        for a in(20,160): p0=sl.pt(.72,a,.020); box(frame(p0,sl.u,p0-(kn+sl.u*sl.L*.72)),.044,.030,.120,K,.006); 
        qv=sl.pt(.80,270,.012); d=(sl.u*.96-sl.f*.28).normalized(); cyl(qv-d*.030,qv+d*.040,.030,.042,K,14); cyl(qv+d*.041,qv+d*.045,.034,.034,H,14,0)
        # boots: big soles with four spikes and two more at the toe
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.095+sl.u*.040,an+td*.215+sl.u*.058,-sl.u,[(0,.050,.056),(.2,.064,.072,0,.010),(.45,.068,.064),(.8,.064,.044,0,-.014),(1,.044,.028,0,-.022)],2.8); BT.shell(K,0,bev=.004,na=20)
        BT.plate(W,14,166,.36,.96,d=.004,th=.014,bulge=.006,**F); ss=BT.s; base=an+sl.u*.098
        box(frame(base+td*.060,-sl.u,td),.132,.300,.020,K,.004)
        for y in(-.060,.040,.130):
            for e in(1,-1): cyl(base+td*y+ss*e*.048+sl.u*.004,base+td*y+ss*e*.050+sl.u*.026,.010,.001,S,8,0)
        for e in(1,-1): cyl(base+td*.205+ss*e*.030-sl.u*.010,base+td*.262+ss*e*.030+sl.u*.014,.012,.001,S,8,0)
    # ---- the pick on the right arm, folded back along it
    el,wr=V(P['elR']),V(P['wrR']); u=(wr-el).normalized(); on('ForeArmR'); c=(el+wr)/2+V((-.092,0,0)); box(frame(c,u,fw),.026,.052,.150,K,.006); ptz=lambda a,b:c+u*a+fw*b+V((-.012,0,0)); poly([ptz(-.110,-.018),ptz(.10,-.024),ptz(.215,.030),ptz(.10,.012),ptz(-.110,.020)],.012,S,(1,0,0),.002); cyl(c-u*.06+V((-.024,0,0)),c-u*.06+V((.01,0,0)),.018,.018,C,10)
    # ---- the shield: five broad petals with a frosted edge
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.108; on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.016,.030,.026,K,12); cyl(mid+ax*.016,mid+ax*.024,.014,.012,C,8)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.04),r(-40,.42),r(-26,.55),r(-9,.61),r(9,.61),r(26,.55),r(40,.42),r(60,.04)],.012,W if i%2==0 else K,ax,.004); poly([r(-24,.42),r(-14,.53),r(14,.53),r(24,.42)],.016,C,ax,.002)
    # ---- the cell stands in the open here, a fat drum in a cage, with fins all the way down both sides
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.178; on('Chest'); fr=frame(cc,ub,bk); box(frame(cc-bk*.020,ub,bk),.230,.070,.400,K,.012,taper=.9); cyl(cc-ub*.165+bk*.030,cc+ub*.165+bk*.030,.060,.060,G,16); 
    for z in(-.175,-.06,.06,.175): cyl(cc+ub*(z-.012)+bk*.030,cc+ub*(z+.012)+bk*.030,.073,.073,K,16)
    for a in range(5): d=(T.s*math.cos(R(30*a+30))+bk*math.sin(R(30*a+30))); cyl(cc-ub*.18+bk*.030+d*.070,cc+ub*.18+bk*.030+d*.070,.007,.007,S,6)
    for sg in(1,-1):
        on('Chest'); fins(cc+T.s*sg*.088+bk*.004,ub,(T.s*sg+bk*.55),13,.026,.080,.060,.006,C,.3); a=cc+T.s*sg*.062-ub*.225+bk*.010; cyl(a+ub*.03,a-ub*.040,.032,.044,K,14); cyl(a-ub*.041,a-ub*.045,.036,.036,H,14,0)
        # ---- the wings: short and stiff for thin gusty air, ribbed like the fins
        sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.135+ub*.10; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.044,.040,K,12); ball(root+W0*.05,.046,K)
        on('Wing'+sd,root); ep=root+W0*.56-ch*.02; cyl(root+W0*.03,ep,.034,.022,W,10); 
        for t in(.25,.5,.75): cyl(root+(ep-root)*(t-.02),root+(ep-root)*(t+.02),.037-.006*t,.036-.006*t,C,10)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.08+.90*f)+nrm*(.010*i); d=(W0*(.16+.80*f)+ch*(1.0-.40*f)).normalized(); L=.66+.52*f; w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.066; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.6,ro+d*L*.80-w*b0*.85,ro+d*L-w*b0*.10,ro+d*L*.96+w*b0*.45,ro+d*L*.80+w*b0*.95,ro+w*b0*.6],.012,W if i%2==0 else K,nrm,.003); poly([ro+d*.05-w*.010,ro+d*L*.90-w*.007,ro+d*L*.90+w*.007,ro+d*.05+w*.010],.019,S,nrm,.002)
            for t in(.30,.46,.62): poly([ro+d*L*t-w*b0*.66,ro+d*L*(t+.018)-w*b0*.66,ro+d*L*(t+.018)+w*b0*.74,ro+d*L*t+w*b0*.74],.016,C,nrm,0)

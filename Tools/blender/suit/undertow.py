"""Undertow: the one for deep water. Everything on it is round, because the sea pushes from all sides: a glass bowl of a helmet in a
ring of bolts, tanks down the back, fins that beat where the others have wings, and two torpedoes under each arm. Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    mat('white',(.52,.50,.42),.36,.12,wear=.7,scale=9,coat=.5); mat('char',(.014,.040,.046),.50,.35,wear=.45,scale=9,coat=.2); mat('copper',(.62,.36,.13),.24,1,scale=9,bump=.05); mat('under',(.010,.018,.020),.7,.1,bump=.4,scale=40)
    saltfire.mats(); W,K,C,U,G,H,VZ,S=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ','S')); fw=V((0,-1,0)); F=dict(na=10,nt=8,bev=.006)
    def hoop(o,ax,r,t,m,n=20,a0=0,a1=360):
        """a round bar bent into a ring"""
        ax=V(ax).normalized(); M=frame(o,ax,(0,1,.01) if abs(ax.y)<.9 else (1,0,.01)); n=few(n,.7,10); p=[M@V((math.cos(R(a0+(a1-a0)*i/n))*r,math.sin(R(a0+(a1-a0)*i/n))*r,0)) for i in range(n+1)]
        for a,b in zip(p,p[1:]): cyl(a,b,t,t,m,8,0)
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.152,.116),(.12,.170,.130),(.30,.156,.122),(.45,.172,.134),(.62,.206,.158,0,.004),(.80,.218,.156),(.92,.186,.130),(1,.120,.110)],2.15)
    T.shell(U,-.006,t0=.10,nt=30,na=48); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=48); on('Chest')
    # a barrel of a chest in one casting, with hoops round it and a row of bolts
    T.plate(W,14,166,.50,.88,d=.012,th=.022,bulge=.016,na=16,nt=10,bev=.006); T.plate(W,196,344,.42,.60,d=.010,th=.018,bulge=.006,**F); T.plate(K,190,350,.62,.88,d=.008,th=.014,**F)
    for t in(.485,.895): T.plate(C,-4,184,t-.012,t+.012,d=.012,th=.030,na=26,nt=1,bev=.003)
    for i in range(9): a=T.pt(.895,18+18*i,.040); b=T.pt(.895,18+18*i,.052); cyl(a,b,.009,.008,K,8,0)
    for e in(1,-1): p=T.pt(.70,90-e*38,.034); q=T.pt(.70,90-e*38,.052); cyl(p,q,.036,.032,K,14); cyl(q,q+(q-p)*.12,.024,.024,G,12,0); hoop(q,q-p,.031,.004,C,14)
    for i in range(5): T.plate(K if i%2 else U,-20,200,.165+.062*i,.215+.062*i,d=.004,th=.020 if i%2 else .012,na=20,nt=2,bev=.004)
    on('Hips'); T.plate(W,lambda w:54+12*w,lambda w:126-12*w,-.13,.125,d=.014,th=.020,bulge=.012,**F)
    for a0,a1 in((-44,44),(136,224)): T.plate(W,a0,a1,-.05,.13,d=.014,th=.020,bulge=.014,**F)
    T.plate(K,226,314,-.06,.14,d=.012,th=.014,**F); T.plate(C,0,360,.138,.152,d=.014,th=.016,na=30,nt=1,bev=.002)
    # ---- the helmet: a dome with one great round window, bolted down to the shoulders
    nk=V(P['neck']); hd=V(P['head']); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    on('Chest'); NR=Part(nk-up*.050,nk+up*.050,fw,[(0,.170,.150),(.5,.158,.146),(1,.150,.142)],2.0); NR.plate(C,0,360,.30,.62,d=0,th=.020,na=34,nt=1,bev=.003); NR.plate(K,0,360,-.05,.28,d=0,th=.012,na=34,nt=1,bev=.003)
    for i in range(12): d=NR.pt(.46,30*i,.020); e=NR.pt(.46,30*i,.033); cyl(d,e,.010,.009,K,8,0)
    on('Head',nk); HP=Part(nk+up*.020,hd+up*.150,hf,[(0,.128,.128),(.18,.140,.142),(.42,.146,.150),(.66,.132,.138),(.84,.096,.104),(.95,.052,.060),(1,.014,.018)],2.0); HP.shell(U,-.008,nt=24,na=40)
    HP.plate(W,150,390,.0,.90,d=.0,th=.014,na=30,nt=12,bev=.004); HP.plate(W,28,152,.70,.96,d=.0,th=.014,na=20,nt=5,bev=.004); HP.plate(W,28,152,.0,.12,d=.0,th=.014,na=20,nt=2,bev=.003)
    HP.plate(VZ,34,146,.13,.69,d=-.002,th=.010,na=36,nt=14,bev=.002)
    c=(HP.pt(.13,90,.004)+HP.pt(.69,90,.004))/2; ring=[(34,.13),(34,.41),(34,.69),(52,.70),(71,.70),(90,.70),(109,.70),(128,.70),(146,.69),(146,.41),(146,.13),(128,.12),(109,.12),(90,.12),(71,.12),(52,.12),(34,.13)]; rp=[HP.pt(t,a,.014) for a,t in ring]
    for a,b in zip(rp,rp[1:]): cyl(a,b,.0125,.0125,C,8,0); ball(a,.0135,C)
    for a in(62,118): 
        g=[HP.pt(.13+.56*i/6,a,.020+.010*math.sin(math.pi*i/6)) for i in range(7)]
        for x,y in zip(g,g[1:]): cyl(x,y,.0055,.0055,C,6,0)
    for e in(1,-1): o=HP.pt(.62,90-e*78,.030); cyl(o-hf*.045,o+hf*.040,.026,.032,K,14); cyl(o+hf*.040,o+hf*.046,.026,.026,G,14,0); hoop(o+hf*.042,hf,.031,.004,C,14)
    fin=[HP.pt(.80,90,.010),HP.pt(.98,90,.030),hd+up*.205-hf*.070,HP.pt(.80,270,.034),HP.pt(.60,270,.010)]; poly(fin,.014,C,V((1,0,0)),.004)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        on('UpperArm'+sd,sh); ball(sh,.082,U); ua=Part(sh,el,af,[(0,.072,.076),(.35,.074,.078),(.8,.060,.062),(1,.054,.056)],2.1); ua.shell(U)
        for i in range(5): ua.plate(K if i%2 else C,0,359,.26+.12*i,.33+.12*i,d=.002,th=.014 if i%2 else .009,na=18,nt=1,bev=.003)
        on('ForeArm'+sd,el); ball(el,.062,K); ax=ua.s; cyl(el-ax*.070,el+ax*.070,.034,.034,C,14)
        fa=Part(el,wr,af,[(0,.056,.058),(.25,.082,.082),(.55,.080,.080),(.9,.060,.060),(1,.052,.052)],2.1); fa.shell(U); fa.plate(W,-80,170,.10,.90,d=.006,th=.018,bulge=.006,na=22,nt=8,bev=.005); fa.plate(C,0,359,.90,.97,d=.004,th=.016,na=20,nt=1,bev=.003)
        # a fin down the back of the arm, and two torpedoes in their tubes underneath
        a=fa.pt(.10,270,.004); b=fa.pt(.92,270,.004); poly([a,b,b-fa.f*.030,(a+b)/2-fa.f*.085,a-fa.f*.070+fa.u*.02],.009,C,fa.s,.002)
        for e in(1,-1):
            o=fa.pt(.30,180 if sg>0 else 0,.034)+fa.f*e*.026; 
            if sg<0 or e<0 or True: cyl(o-fa.u*.050,o+fa.u*.120,.021,.021,K,12); cyl(o+fa.u*.120,o+fa.u*.150,.016,.004,W,10,0); hoop(o+fa.u*.112,fa.u,.022,.004,C,12)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.054; box(M(c),.088,.054,.086,K,.010)
        for i in range(4):
            o=(i-1.5)*.0215; k0=c+hs*o+u*.052; box(M(k0+hf_*.011),.0200,.034,.038,K,.006); box(M(k0+hf_*-.020+u*.004),.0190,.040,.028,K,.006); box(M(k0+hf_*-.037-u*.024),.0180,.020,.041,K,.005)
        th=c-hs*sg*.048-hf_*.011; box(M(th+u*.01),.024,.026,.056,K,.006); box(M(th+u*.034-hf_*.022+hs*sg*.015),.032,.022,.022,K,.005)
        # shoulders: a ball in a ring
        on('Shoulder'+sd,sh); ctr=sh+V((sg*.030,0,.018)); ball(ctr,.112,W,(1.0,1.05,.96)); hoop(ctr+V((sg*.004,0,-.010)),(0,0,1),.116,.011,C,22); hoop(ctr,(sg,0,.0),.112,.007,K,20)
        for i in range(8): d=V((math.cos(R(45*i+22)),math.sin(R(45*i+22)),0)); cyl(ctr+d*.118+V((0,0,-.01)),ctr+d*.130+V((0,0,-.01)),.008,.007,K,6,0)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.094,U); tl=Part(hp,kn,lf,[(0,.094,.104),(.25,.100,.112),(.7,.084,.090),(1,.066,.070)],2.1); tl.shell(U)
        tl.plate(W,-30,210,.22,.80,d=.008,th=.020,bulge=.010,na=22,nt=8,bev=.006); tl.plate(C,0,359,.14,.19,d=.006,th=.016,na=22,nt=1,bev=.003); tl.plate(C,0,359,.83,.88,d=.006,th=.016,na=22,nt=1,bev=.003)
        on('Shin'+sd,kn); ball(kn,.070,K); cyl(kn-tl.s*.078,kn+tl.s*.078,.036,.036,C,14); KP=Part(kn-tl.u*.080,kn+tl.u*.080,lf,[(0,.040,.070),(.5,.060,.092),(1,.040,.070)],2.0); KP.plate(W,34,146,0,1,d=.004,th=.018,bulge=.012,**F)
        sl=Part(kn,an,lf,[(0,.062,.066),(.25,.084,.096,0,-.010),(.55,.082,.092,0,-.008),(.9,.070,.074),(1,.066,.070)],2.1); sl.shell(U); sl.plate(W,-40,220,.18,.88,d=.006,th=.020,bulge=.008,na=22,nt=8,bev=.006); sl.plate(C,0,359,.90,.96,d=.006,th=.016,na=22,nt=1,bev=.003)
        # a screw in a ring on each calf
        qv=sl.pt(.40,270,.040); d=(sl.u*.985-sl.f*.17).normalized(); hoop(qv,d,.060,.010,C,18); hoop(qv+d*.05,d,.057,.007,K,18); cyl(qv-d*.040,qv+d*.070,.017,.010,K,10); cyl(qv+d*.071,qv+d*.074,.008,.008,H,8,0)
        for i in range(5): e=frame(qv,d,sl.f); a=R(72*i); r=e@V((math.cos(a),math.sin(a),0))-e@V((0,0,0)); t=d.cross(r); poly([qv+r*.012+d*.012,qv+r*.054+d*.018+t*.014,qv+r*.054-d*.006-t*.014,qv+r*.012-d*.008],.004,C,d+t*.5,0)
        # boots, with a fin that folds out in front
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.095+sl.u*.040,an+td*.200+sl.u*.058,-sl.u,[(0,.054,.058),(.2,.066,.074,0,.010),(.45,.068,.064),(.8,.062,.044,0,-.014),(1,.044,.028,0,-.022)],2.2); BT.shell(K,0,bev=.004,na=20); BT.plate(W,14,166,.30,.92,d=.004,th=.014,bulge=.006,**F)
        ss=sl.s; o=an+td*.190+sl.u*.068
        for i in range(-2,3): dd=(td+ss*.24*i).normalized(); poly([o+ss*.016*i-ss*.012,o+dd*.17-ss*.020,o+dd*.185,o+dd*.17+ss*.020,o+ss*.016*i+ss*.012],.010,K if i%2 else C,sl.u,.002)
    # ---- the shield: five scallops
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.116; on('ForeArmL'); cyl(mid-ax*.050,mid+ax*.016,.032,.028,K,14); cyl(mid+ax*.016,mid+ax*.024,.015,.013,C,10)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.04),r(-39,.40),r(-30,.52),r(-15,.60),r(0,.625),r(15,.60),r(30,.52),r(39,.40),r(60,.04)],.012,W if i%2==0 else K,ax,.004)
        for a in(-20,0,20): poly([r(a*.4-3,.12),r(a-.9,.53),r(a+.9,.53),r(a*.4+3,.12)],.016,C,ax,0)
    # ---- the cell between two tanks, all of it strapped down
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.180; on('Chest'); cyl(cc-ub*.170+bk*.020,cc+ub*.170+bk*.020,.052,.052,G,16); box(frame(cc-bk*.030,ub,bk),.240,.060,.400,K,.012)
    for a in(45,90,135): d=(T.s*math.cos(R(a))+bk*math.sin(R(a))); cyl(cc-ub*.18+bk*.020+d*.060,cc+ub*.18+bk*.020+d*.060,.006,.006,C,6,0)
    for z in(-.18,0,.18): cyl(cc+ub*(z-.012)+bk*.020,cc+ub*(z+.012)+bk*.020,.063,.063,K,16)
    for sg in(1,-1):
        on('Chest'); o=cc+T.s*sg*.112+bk*.016; cyl(o-ub*.200,o+ub*.170,.054,.054,W,18); ball(o+ub*.170,.054,W,(1,1,.8)); ball(o-ub*.200,.054,K,(1,1,.7)); cyl(o+ub*.205,o+ub*.235,.014,.018,C,10)
        for z in(-.12,.09): hoop(o+ub*z,ub,.057,.006,C,16)
        # ---- fins for wings: a stiff leading spar and six soft-edged blades, like the wing of a ray
        sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.165+ub*.10; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.08,root+W0*.05,.044,.040,K,12); ball(root+W0*.05,.046,C)
        on('Wing'+sd,root); ep=root+W0*.50-ch*.01; cyl(root+W0*.03,ep,.032,.022,W,12); ball(ep,.024,C)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.06+.92*f)+nrm*(.010*i); d=(W0*(.12+.80*f)+ch*(1.02-.46*f)).normalized(); L=.56+.30*math.sin(math.pi*(.15+.7*f)); w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.076; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.5,ro+d*L*.40-w*b0*.92,ro+d*L*.78-w*b0*.80,ro+d*L*.96-w*b0*.30,ro+d*L+w*b0*.15,ro+d*L*.93+w*b0*.62,ro+d*L*.72+w*b0*1.0,ro+d*L*.35+w*b0*.96,ro+w*b0*.5],.009,K if i%2 else W,nrm,.003); cyl(ro+d*.02,ro+d*L*.92,.012,.005,C,8,0)
            for e in(1,-1): cyl(ro+d*L*.16,ro+d*L*.84+w*b0*.55*e,.006,.003,C,6,0)

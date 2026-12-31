"""Sunchaser: made for speed and long dives. Thin plates over an open frame, a long swept helmet, narrow wings that reach
further back, a ram intake on each side of the chest and three nozzles down each calf. Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    saltfire.mats(); W,K,C,U,G,H,VZ=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ')); fw=V((0,-1,0))
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.128,.092),(.12,.140,.100),(.30,.108,.086),(.45,.118,.092),(.62,.166,.126,0,.004),(.80,.194,.128),(.92,.150,.098),(1,.066,.068)],2.3)
    T.shell(U,-.006,t0=.10,nt=36,na=64); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=64); on('Chest')
    # One long breastbone, cut to a point, and thin plates swept up and back from it.
    T.plate(W,lambda w:80-9*w,lambda w:100+9*w,lambda v:.43+.05*abs(2*v-1),.90,d=.026,th=.014,na=10,nt=16,bev=.005)
    T.plate(G,88,92,.52,.86,d=.0425,th=.004,na=2,nt=6,bev=0)
    for i in range(3):
        lo=.565+.105*i; T.plate(W,lambda w:113+3*w,lambda w:176+6*w,lambda v,lo=lo:lo+.060*v,lambda v,lo=lo:lo+.078+.055*v,d=.012,th=.010,na=18,nt=5,bev=.004); T.plate(W,lambda w:4-6*w,lambda w:67-3*w,lambda v,lo=lo:lo+.060*(1-v),lambda v,lo=lo:lo+.078+.055*(1-v),d=.012,th=.010,na=18,nt=5,bev=.004)
        T.plate(C,114,176,lambda v,lo=lo:lo-.013+.060*v,lambda v,lo=lo:lo-.004+.060*v,d=.008,th=.010,na=18,nt=1,bev=.001); T.plate(C,4,66,lambda v,lo=lo:lo-.013+.060*(1-v),lambda v,lo=lo:lo-.004+.060*(1-v),d=.008,th=.010,na=18,nt=1,bev=.001)
    # the waist is nearly bare: a spine of rings, and the frame showing
    for i in range(5): T.plate(K,-20,200,.17+.058*i,.205+.058*i,d=.002,th=.012,na=30,nt=2,bev=.003)
    for a in(38,142): T.plate(C,a-3,a+3,.16,.46,d=.012,th=.008,na=2,nt=10,bev=.001)
    T.plate(W,200,340,.50,.60,d=.010,th=.010,na=20,nt=3); T.plate(K,200,340,.62,.88,d=.008,th=.012,na=20,nt=8)
    # ram intakes under the arms
    for sg in(1,-1):
        a=T.pt(.80,0 if sg>0 else 180,.020)+T.f*.035; b=a-T.u*.21-T.f*.075; cyl(a,b,.046,.034,K); cyl(a,a+T.u*.030+T.f*.010,.046,.054,C,cap=False); cyl(a-T.u*.004,a+T.u*.003,.040,.040,H)
    on('Hips'); T.plate(W,lambda w:64+16*w,lambda w:116-16*w,-.09,lambda v:.125-.05*(1-abs(2*v-1)),d=.010,th=.012,na=12,nt=8,bev=.004)
    for a0,a1 in((-34,40),(140,214)): T.plate(K,a0,a1,-.02,.13,d=.008,th=.010); T.plate(W,a0+16,a1-16,.01,.10,d=.018,th=.006,na=10,nt=4,bev=.003)
    T.plate(K,218,322,-.05,.14,d=.010,th=.012); T.plate(C,24,156,.146,.158,d=.010,th=.010,na=24,nt=1,bev=.002)
    on('Chest'); T.plate(K,-20,200,.90,.985,d=.014,th=.012,na=30,nt=4,bev=.004); T.plate(C,-20,200,.988,.998,d=.016,th=.010,na=30,nt=1,bev=.002)
    # neck, and a helmet drawn out behind like a drop of water
    on('Head',P['neck']); hd=V(P['head']); nk=V(P['neck']); hf=V(P.get('face',(0,-1,0))); up=(V(P.get('hup',(0,0,1)))).normalized()
    Part(nk-up*.03,hd-up*.03,hf,[(0,.060,.062),(1,.054,.058)]).shell(U)
    for i in range(3): Part(nk+(hd-nk)*(.22*i),nk+(hd-nk)*(.10+.22*i),hf,[(0,.065,.067),(1,.065,.067)]).shell(K,bev=.004,nt=2)
    HP=Part(hd-up*.135,hd+up*.125,hf,[(0,.034,.048,0,.034),(.10,.054,.078,0,.022),(.30,.076,.108,0,.006),(.52,.086,.124,0,-.006),(.72,.082,.126,0,-.018),(.88,.058,.104,0,-.034),(.97,.030,.062,0,-.048),(1,.010,.030,0,-.054)],2.2); HP.shell(U,-.006,nt=36,na=56)
    HP.plate(W,lambda w:97+8*w,205,lambda v:.03+.13*v,lambda v:.40+.05*v,d=.004,th=.010,na=16,nt=9,bev=.003); HP.plate(W,-25,lambda w:83-8*w,lambda v:.16-.13*v,lambda v:.45-.05*v,d=.004,th=.010,na=16,nt=9,bev=.003)
    HP.plate(C,lambda w:85-6*w,lambda w:95+6*w,.0,.38,d=.008,th=.010,na=4,nt=8,bev=.003)
    HP.plate(VZ,-16,196,lambda v:.43+.075*abs(2*v-1)**1.4,lambda v:.66+.025*abs(2*v-1),d=.001,th=.010,na=52,nt=9,bev=.003)
    HP.plate(G,20,160,lambda v:.421+.075*abs((20+140*v-90)/106)**1.4,lambda v:.429+.075*abs((20+140*v-90)/106)**1.4,d=.002,th=.0115,na=34,nt=1,bev=0)
    HP.plate(W,99,215,lambda v:.68+.02*v,.975,d=.004,th=.011,na=24,nt=12,bev=.004); HP.plate(W,-35,81,lambda v:.70-.02*v,.975,d=.004,th=.011,na=24,nt=12,bev=.004); HP.plate(K,219,321,.10,.95,d=.004,th=.010,na=20,nt=12)
    # the crest: a blade along the top that runs on past the back of the head
    s=HP.s; c0=HP.pt(.70,90,.002); c1=HP.pt(1,90,.0); c2=HP.pt(.88,270,.0); tail=hd-hf*.255+up*.085
    poly([c0,c0+(c1-c0)*.55+up*.022,c1+up*.024,tail+up*.012,tail,c2+up*.01,c1-up*.03],.014,C,s,.003)
    for sg in(1,-1):
        a=HP.pt(.52,0 if sg>0 else 180,.006); q=a-hf*.17+up*.045; poly([a+up*.028,a-up*.028,q-up*.004,q+up*.012],.010,K,s,.003); cyl(a-s*sg*.012,a+s*sg*.014,.026,.022,K); cyl(a+s*sg*.012,a+s*sg*.018,.014,.012,C)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        on('UpperArm'+sd,sh); ball(sh,.070,U); ua=Part(sh,el,af,[(0,.058,.062),(.35,.060,.064),(.8,.047,.050),(1,.044,.046)]); ua.shell(U)
        ua.plate(W,-20,120,lambda v:.24+.10*v,.82,d=.006,th=.009,na=22,nt=8,bev=.004); ua.plate(K,128,332,.30,.82,d=.004,th=.009,na=26); ua.plate(C,-20,200,.84,.858,d=.006,th=.008,na=24,nt=1,bev=.001)
        on('ForeArm'+sd,el); ball(el,.050,U); ax=ua.s; cyl(el-ax*.060,el+ax*.060,.030,.030,K); cyl(el-ax*.066,el+ax*.066,.015,.015,C)
        fa=Part(el,wr,af,[(0,.046,.048),(.25,.066,.066),(.55,.060,.060),(.9,.044,.044),(1,.040,.040)],2.4); fa.shell(U)
        fa.plate(W,-60,94,lambda v:.06+.12*v,.90,d=.007,th=.010,na=20,nt=14,bev=.004); fa.plate(K,100,292,.14,.90,d=.005,th=.010,na=26,nt=10); fa.plate(G,95,98.5,.22,.84,d=.004,th=.008,na=1,nt=8,bev=0)
        oa=0 if sg>0 else 180; a=fa.pt(.12,oa,.022); b=fa.pt(.98,oa,.028); cyl(a,b,.017,.014,K); cyl(b,b+(b-a).normalized()*.03,.013,.010,C); cyl(b+(b-a).normalized()*.027,b+(b-a).normalized()*.032,.007,.007,H)
        # a thin fin off the elbow
        f0=fa.pt(.16,270,.004); f1=fa.pt(.62,270,.004); poly([f0,f1,f0-fa.u*.10-fa.f*.085,f0-fa.u*.13-fa.f*.080],.008,W,fa.s,.002)
        fa.plate(C,-60,230,.915,.935,d=.007,th=.010,na=30,nt=1,bev=.002)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.052; box(M(c),.080,.046,.084,K,.009); box(M(c)@Matrix.Translation((0,.027,0)),.070,.010,.066,W,.004)
        for i in range(4):
            o=(i-1.5)*.0208; k0=c+hs*o+u*.052; box(M(k0+hf_*.011),.0185,.030,.038,K,.004); box(M(k0+hf_*-.020+u*.004),.0175,.037,.028,K,.004); box(M(k0+hf_*-.037-u*.024),.0165,.018,.041,K,.004)
        th=c-hs*sg*.046-hf_*.011; box(M(th+u*.01),.022,.024,.056,K,.006); box(M(th+u*.034-hf_*.022+hs*sg*.015),.031,.020,.020,K,.005)
        # shoulders: two thin shells laid back like a swimmer's
        on('Shoulder'+sd,sh); SP=Part(sh-V((sg*.012,0,-.100)),sh+V((sg*.092,0,-.100)),fw,[(0,.062,.080),(.2,.090,.112),(.55,.098,.120),(.85,.086,.108),(1,.074,.092)],2.5)
        ups=max(range(0,360,15),key=lambda q:(SP.pt(.4,q)-SP.pt(.4,q+180)).dot(V((sg*.75,0,.66))))
        SP.plate(W,ups-84,ups+84,.02,.62,d=.004,th=.012,na=26,nt=10,bev=.005,bulge=.004); SP.plate(C,ups-80,ups+80,.63,.655,d=.004,th=.010,na=26,nt=1,bev=.001); SP.plate(K,ups-76,ups+76,.67,.98,d=-.002,th=.012,na=26,nt=6,bev=.004)
        poly([sh+V((sg*.02,.07,.10)),sh+V((sg*.02,.02,.125)),sh+V((sg*.055,.21,.165)),sh+V((sg*.055,.225,.150))],.010,W,V((sg*.95,0,-.25)),.003)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.084,U); tl=Part(hp,kn,lf,[(0,.080,.088),(.25,.086,.096),(.7,.066,.072),(1,.053,.056)],2.3); tl.shell(U)
        tl.plate(W,lambda w:36-14*w,lambda w:144+14*w,lambda v:.10+.10*abs(2*v-1),lambda v:.86-.10*(1-abs(2*v-1)),d=.007,th=.011,na=24,nt=14,bev=.005,bulge=.004); tl.plate(K,170,370,.18,.84,d=.004,th=.010,na=30,nt=10,bev=.004)
        for q in(.30,.44,.58): tl.plate(C,176,364,q,q+.012,d=.012,th=.005,na=20,nt=1,bev=0)
        on('Shin'+sd,kn); ball(kn,.057,U); kc=kn+tl.f*.050; poly([kc-tl.s*.038+tl.u*.050,kc-tl.s*.020-tl.u*.085,kc+tl.s*.020-tl.u*.085,kc+tl.s*.038+tl.u*.050,kc+tl.u*.090],.026,W,tl.f,.006); cyl(kn-tl.s*.066,kn+tl.s*.066,.032,.032,K); cyl(kn-tl.s*.072,kn+tl.s*.072,.016,.016,C)
        sl=Part(kn,an,lf,[(0,.052,.056),(.25,.066,.082,0,-.014),(.55,.060,.074,0,-.012),(.9,.046,.052),(1,.046,.052)],2.4); sl.shell(U)
        sl.plate(W,lambda w:38-4*w,87,lambda v:.18-.09*v,.95,d=.007,th=.012,na=12,nt=14,bev=.005); sl.plate(W,93,lambda w:142+4*w,lambda v:.09+.09*v,.95,d=.007,th=.012,na=12,nt=14,bev=.005); sl.plate(G,88.5,91.5,.18,.86,d=.004,th=.008,na=1,nt=10,bev=0); sl.plate(K,158,382,.14,.93,d=.005,th=.010,na=30,nt=12,bev=.004)
        # three nozzles in a row down the calf, each a little smaller
        for i,(t,r) in enumerate(((.26,.033),(.47,.028),(.66,.023))):
            q=sl.pt(t,270,.012); d=(sl.u*.80-sl.f*.60).normalized(); cyl(q-d*.03,q+d*.055,r*.92,r*.80,K); cyl(q+d*.055,q+d*.092,r*.76,r,C,cap=False); cyl(q+d*.060,q+d*.066,r*.70,r*.70,H)
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.080+sl.u*.045,an+td*.235+sl.u*.066,-sl.u,[(0,.038,.046),(.2,.049,.062,0,.010),(.45,.050,.054),(.8,.044,.032,0,-.018),(1,.024,.016,0,-.028)],2.6); BT.shell(K,0,bev=.004)
        BT.plate(W,10,170,.44,.98,d=.002,th=.008,na=18,nt=8,bev=.003); BT.plate(C,10,170,.40,.425,d=.004,th=.008,na=18,nt=1,bev=.001); f0=BT.pt(.06,90,0); poly([f0,f0+td*.07,f0-td*.085-sl.u*.055,f0-td*.105-sl.u*.050],.008,W,BT.s,.002)
    # the shield, thinner and narrower than the Saltfire's
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.098
    on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.014,.024,.021,K); cyl(mid+ax*.014,mid+ax*.021,.012,.010,C)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.04),r(-37,.34),r(-22,.54),r(0,.60),r(22,.54),r(37,.34),r(60,.04)],.009,W if i%2==0 else K,ax,.003); poly([r(-21,.555),r(0,.615),r(21,.555),r(20,.53),r(0,.585),r(-20,.53)],.014,C,ax,.002); poly([r(-6,.14),r(-1.6,.50),r(1.6,.50),r(6,.14)],.0125,G,ax,0)
    # one long slim cell, the Lance beside the spine, and the wings
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.155; lo=cc-ub*.20+bk*.052; hi=cc+ub*.25+bk*.052; on('Chest')
    for q in(.10,.34): cyl(lo+ub*q-bk*.05,lo+ub*q+bk*.010,.024,.024,K)
    on('Lance',lo); cyl(lo,hi,.032,.032,W)
    for q in(.03,.20,.40): cyl(lo+ub*q,lo+ub*(q+.014),.035,.035,C)
    cyl(lo-ub*.012,lo,.024,.030,K); cyl(hi+ub*.0,hi+ub*.085,.027,.004,C)
    for sg in(1,-1):
        on('Chest'); a=cc+T.s*sg*.056-ub*.20; b=cc+T.s*sg*.050+ub*.17; cyl(a,b,.040,.036,K); cyl(a+ub*.03,b-ub*.03,.042,.039,G)
        for i in range(9): p=a+(b-a)*(.06+.098*i); cyl(p,p+ub*.020,.047-.0006*i,.047-.0006*i,K)
        cyl(b,b+ub*.05,.036,.010,C); sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.12+ub*.07; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.040,.036,K); ball(root+W0*.05,.042,C)
        # two slim turbines, one over the other
        for k in(0,1):
            ta=root+ch*(.01+.03*k)+W0*(.02+.085*k)+bk*.034; tb=ta+ch*(.32-.05*k); cyl(ta-ch*.02,ta,.036,.046,C); cyl(ta,tb,.046,.038,W); cyl(tb,tb+ch*.05,.034,.045,C,cap=False); cyl(tb+ch*.004,tb+ch*.012,.032,.032,H)
        on('Wing'+sd,root); ep=root+W0*.56-ch*.03; cyl(root+W0*.03,ep,.026,.014,K); poly([root+W0*.04-ch*.030,ep-ch*.018,ep+ch*.014,root+W0*.04+ch*.040],.012,W,nrm,.003)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.10+.88*f)+nrm*(.008*i); d=(W0*(.16+.74*f)+ch*(1.02-.30*f)).normalized(); L=.92+.66*f; w=(d.cross(nrm)).normalized(); w=w if w.dot(ch)>0 else -w; b0=.036; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.7,ro+d*L*.40-w*b0*1.15,ro+d*L,ro+d*L*.80+w*b0*.75,ro+d*L*.35+w*b0*1.25,ro+w*b0*.8],.008,W if i%2==0 else K,nrm,.002); poly([ro+d*L*.06-w*b0*.85,ro+d*L*.40-w*b0*1.30,ro+d*L*1.005-w*b0*.06,ro+d*L*.40-w*b0*1.02],.0115,C,nrm,.001)
            poly([ro+d*L*.10-w*.003,ro+d*L*.58-w*.003,ro+d*L*.58+w*.003,ro+d*L*.10+w*.003],.0110,G,nrm,0)

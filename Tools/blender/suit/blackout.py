"""Blackout: made not to be noticed. Flat facets that throw light away, a cowl over the helmet, wide wings that glide without a
sound, and shutters over the salt cell so hardly any of it shows. Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    # Its own dark paint under the names the game knows: the plates, the trim and the metal.
    mat('white',(.030,.034,.043),.58,.25,wear=.45,scale=9,coat=.08); mat('char',(.012,.013,.016),.70,.3,wear=.3,scale=9); mat('copper',(.17,.075,.036),.42,1,scale=9,bump=.05); mat('under',(.006,.006,.007),.75,.2,bump=.3,scale=60)
    saltfire.mats(); W,K,C,U,G,H,VZ=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ')); fw=V((0,-1,0)); F=dict(smooth=False,na=5,nt=7,bev=.004)
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.136,.096),(.12,.150,.106),(.30,.122,.092),(.45,.134,.098),(.62,.182,.130,0,.004),(.80,.208,.134),(.92,.162,.104),(1,.070,.070)],2.6)
    T.shell(U,-.006,t0=.10,nt=30,na=48); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=48); on('Chest')
    # Three arrowheads down the front, one over the other, each a pair of flat panels meeting at a ridge.
    for i,(top,h,w) in enumerate(((1.545,.155,.195),(1.425,.130,.165),(1.325,.105,.125))):
        for sg in(1,-1):
            n=V((sg*.50,-1,.12)).normalized(); m=lambda a,z,o=0: V((sg*a,-.196+.022*i+a*.47+(z-1.40)*.10,z))+n*o
            poly([m(.000,top-.030),m(w*.62,top),m(w,top-h*.34),m(w*.86,top-h*.72),m(.000,top-h-.030)],.020,W,n,.005); poly([m(.000,top-h-.030,-.006),m(w*.86,top-h*.72,-.006),m(w*.86,top-h*.72-.012,-.006),m(.000,top-h-.044,-.006)],.012,C,n,0)
    for i in range(4): T.plate(K,-20,200,.17+.062*i,.215+.062*i,d=.002,th=.012,na=18,nt=2,bev=.003,smooth=False)
    T.plate(W,202,338,.44,.60,d=.010,th=.012,**F); T.plate(K,200,340,.62,.88,d=.006,th=.012,**F)
    for sg in(1,-1): T.plate(W,(-24 if sg>0 else 148),(32 if sg>0 else 204),.46,.72,d=.010,th=.012,**F)
    on('Hips'); T.plate(W,lambda w:62+16*w,lambda w:118-16*w,-.10,lambda v:.125-.05*(1-abs(2*v-1)),d=.012,th=.012,**F)
    for a0,a1 in((-36,42),(138,216)): T.plate(W,a0,a1,-.03,.13,d=.010,th=.012,**F)
    T.plate(K,218,322,-.05,.14,d=.010,th=.012,**F); T.plate(K,24,156,.146,.160,d=.010,th=.010,na=16,nt=1,bev=.002)
    # a high collar the cowl sits down into
    on('Chest'); T.plate(K,-20,200,.90,.99,d=.014,th=.012,na=18,nt=4,bev=.004,smooth=False)
    nk=V(P['neck']); hd=V(P['head']); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    for sg in(1,-1): poly([nk+V((sg*.020,.098,-.055)),nk+V((sg*.105,.062,-.050)),nk+V((sg*.118,-.010,.010)),nk+V((sg*.085,.066,.062)),nk+V((sg*.020,.092,.072))],.012,W,V((sg*.8,.8,.1)),.004)
    # ---- the cowl: facets, a sharp brow, one wide dark visor
    on('Head',nk); Part(nk-up*.03,hd-up*.03,hf,[(0,.060,.062),(1,.054,.058)]).shell(U)
    for i in range(3): Part(nk+(hd-nk)*(.22*i),nk+(hd-nk)*(.10+.22*i),hf,[(0,.065,.067),(1,.065,.067)]).shell(K,bev=.004,nt=2)
    HP=Part(hd-up*.135,hd+up*.130,hf,[(0,.036,.052,0,.030),(.10,.060,.084,0,.020),(.30,.080,.108,0,.006),(.52,.090,.122,0,-.004),(.72,.086,.122,0,-.012),(.88,.062,.098,0,-.024),(.97,.034,.060,0,-.034),(1,.012,.030,0,-.040)],2.2); HP.shell(U,-.006,nt=30,na=48)
    HP.plate(W,92,206,lambda v:.02+.12*v,lambda v:.41+.04*v,d=.006,th=.012,**F); HP.plate(W,-26,88,lambda v:.14-.12*v,lambda v:.45-.04*v,d=.006,th=.012,**F)
    HP.plate(VZ,-14,194,lambda v:.44+.070*abs(2*v-1)**1.4,lambda v:.60+.055*abs(2*v-1),d=.001,th=.010,na=40,nt=6,bev=.003)
    HP.plate(G,48,132,lambda v:.434+.070*abs((48+84*v-90)/104)**1.4,lambda v:.4385+.070*abs((48+84*v-90)/104)**1.4,d=.002,th=.0112,na=22,nt=1,bev=0)
    s=HP.s
    for sg in(1,-1):
        a=lambda t,d,o=.016,sg=sg:HP.pt(t,d if sg>0 else 180-d,o)
        # brow, crown and side of the cowl, running back to a point behind the head
        back=hd-hf*.205+up*.020+s*sg*.012; top=HP.pt(1,90,.016)-hf*.03
        poly([HP.pt(.655,90,.034)+hf*.010,a(.70,28,.022),a(.78,-8,.022),top+s*sg*.004],.012,W,(hf+up*1.2+s*sg*.5),.003); poly([a(.78,-8,.022),a(.40,-20,.020),back-up*.055,back+up*.045,top+s*sg*.004],.012,W,(s*sg+up*.35-hf*.3),.003)
        poly([a(.40,-20,.020),a(.16,-30,.018),back-up*.115+hf*.045,back-up*.055],.012,K,(s*sg-hf*.4),.003)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        on('UpperArm'+sd,sh); ball(sh,.072,U); ua=Part(sh,el,af,[(0,.060,.064),(.35,.064,.068),(.8,.049,.052),(1,.046,.048)]); ua.shell(U)
        ua.plate(W,-30,126,lambda v:.24+.10*v,.84,d=.006,th=.011,**F); ua.plate(K,134,322,.30,.84,d=.004,th=.010,**F)
        on('ForeArm'+sd,el); ball(el,.052,U); ax=ua.s; cyl(el-ax*.060,el+ax*.060,.032,.032,K,10); cyl(el-ax*.066,el+ax*.066,.015,.015,C,8)
        fa=Part(el,wr,af,[(0,.048,.050),(.25,.070,.070),(.55,.064,.064),(.9,.046,.046),(1,.042,.042)],2.6); fa.shell(U)
        fa.plate(W,-64,92,lambda v:.04+.14*v,.92,d=.007,th=.012,**F); fa.plate(K,98,290,.12,.92,d=.005,th=.011,**F); f0=fa.pt(.10,270,.004); f1=fa.pt(.70,270,.004); poly([f0,f1,f0+fa.u*.02-fa.f*.055,f0-fa.u*.08-fa.f*.062],.010,W,fa.s,.003)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.052; box(M(c),.082,.046,.084,K,.006); box(M(c)@Matrix.Translation((0,.027,0)),.072,.010,.068,W,.003)
        for i in range(4):
            o=(i-1.5)*.0208; k0=c+hs*o+u*.052; box(M(k0+hf_*.011),.0185,.030,.038,K,.004); box(M(k0+hf_*-.020+u*.004),.0175,.037,.028,K,.004); box(M(k0+hf_*-.037-u*.024),.0165,.018,.041,K,.004)
        th=c-hs*sg*.046-hf_*.011; box(M(th+u*.01),.022,.024,.056,K,.006); box(M(th+u*.034-hf_*.022+hs*sg*.015),.031,.020,.020,K,.005)
        # shoulders: three slates laid like a roof, falling away from the neck
        on('Shoulder'+sd,sh); q=lambda a,y,z:sh+V((sg*a,y,z))
        for i in range(3):
            a0=-.058+.040*i; z0=.120-.044*i; g=.072+.012*i; n=V((sg*(.55+.30*i),0,1-.30*i)); poly([q(a0,-g*1.25,z0),q(a0+.062,-g*1.45,z0-.055-.012*i),q(a0+.078,0,z0-.060-.014*i),q(a0+.062,g*1.45,z0-.055-.012*i),q(a0,g*1.25,z0),q(a0-.004,0,z0+.008)],.016,W if i!=1 else K,n,.004)
        poly([q(.092,-.090,-.020),q(.108,-.055,-.115),q(.112,0,-.150),q(.108,.055,-.115),q(.092,.090,-.020)],.014,W,V((sg,0,.12)),.004); box(frame(q(.020,0,.040),(0,0,1),(sg,0,0)),.110,.110,.090,U,.010)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.086,U); tl=Part(hp,kn,lf,[(0,.084,.092),(.25,.090,.100),(.7,.070,.076),(1,.056,.058)],2.5); tl.shell(U)
        tl.plate(W,lambda w:30-8*w,88,lambda v:.18-.10*v,lambda v:.80+.10*v,d=.007,th=.013,**F); tl.plate(W,92,lambda w:150+8*w,lambda v:.08+.10*v,lambda v:.90-.10*v,d=.007,th=.013,**F); tl.plate(K,166,374,.16,.86,d=.004,th=.011,**F)
        on('Shin'+sd,kn); ball(kn,.058,U); kc=kn+tl.f*.052
        for e in(1,-1): poly([kc+tl.f*.018+tl.u*.092,kc+tl.s*e*.046+tl.u*.040,kc+tl.s*e*.040-tl.u*.060,kc+tl.f*.018-tl.u*.095],.020,W,tl.f+tl.s*e*.45,.004)
        cyl(kn-tl.s*.068,kn+tl.s*.068,.034,.034,K,10); cyl(kn-tl.s*.074,kn+tl.s*.074,.016,.016,C,8)
        sl=Part(kn,an,lf,[(0,.054,.058),(.25,.070,.086,0,-.014),(.55,.064,.078,0,-.012),(.9,.050,.056),(1,.050,.056)],2.6); sl.shell(U)
        sl.plate(W,lambda w:30-4*w,88,lambda v:.22-.12*v,.96,d=.007,th=.013,**F); sl.plate(W,92,lambda w:150+4*w,lambda v:.10+.12*v,.96,d=.007,th=.013,**F); sl.plate(K,158,382,.14,.94,d=.005,th=.011,**F)
        # one flat slot for a jet, with a lip that hides it from below
        qv=sl.pt(.40,270,.010); d=(sl.u*.97-sl.f*.20).normalized(); box(frame(qv+d*.02,d,sl.f),.072,.034,.130,K,.006); box(frame(qv+d*.088,d,sl.f),.060,.018,.010,H,0); box(frame(qv+d*.075-sl.f*.022,d,sl.f),.080,.008,.080,W,.003)
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.082+sl.u*.045,an+td*.222+sl.u*.064,-sl.u,[(0,.042,.048),(.2,.053,.064,0,.010),(.45,.055,.058),(.8,.050,.036,0,-.017),(1,.030,.020,0,-.027)],2.8); BT.shell(K,0,bev=.004,na=20,smooth=False)
        BT.plate(W,14,166,.42,.98,d=.002,th=.010,**F)
    # ---- the shield: dark slates
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.102
    on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.014,.026,.023,K,10); cyl(mid+ax*.014,mid+ax*.021,.012,.010,C,8)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.04),r(-38,.40),r(-14,.60),r(14,.60),r(38,.40),r(60,.04)],.010,W if i%2==0 else K,ax,.003); poly([r(-14.4,.585),r(-14,.612),r(14,.612),r(14.4,.585)],.014,C,ax,.002)
    # ---- the cell, shut in a box with slats, and two flat jets below it
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.165; on('Chest'); fr=frame(cc,ub,bk); box(fr,.215,.105,.400,K,.012,taper=.78); box(frame(cc+bk*.030,ub,bk),.120,.050,.300,G,0)
    for i in range(8):
        z=-.135+.040*i; n=(bk+ub*.75).normalized(); c=cc+bk*.062+ub*z; w=.092-.0022*i; poly([c+T.s*w+ub*.020-bk*.010,c-T.s*w+ub*.020-bk*.010,c-T.s*w*1.03-ub*.020+bk*.012,c+T.s*w*1.03-ub*.020+bk*.012],.007,W,n,.002)
    for sg in(1,-1):
        poly([cc+T.s*sg*.108-ub*.21+bk*.045,cc+T.s*sg*.084+ub*.21+bk*.045,cc+T.s*sg*.075+ub*.17+bk*.074,cc+T.s*sg*.098-ub*.17+bk*.074],.012,W,(T.s*sg*.9+bk*.5),.003)
        a=cc+T.s*sg*.055-ub*.215+bk*.010; box(frame(a,ub,bk),.082,.060,.060,K,.006); box(frame(a-ub*.032,ub,bk),.066,.030,.008,H,0); poly([a+T.s*.044+bk*.034+ub*.03,a-T.s*.044+bk*.034+ub*.03,a-T.s*.036+bk*.040-ub*.065,a+T.s*.036+bk*.040-ub*.065],.008,W,bk,.002)
        # ---- the wings: broad flat blades that lie edge to edge like a sail, saw-toothed behind, with nothing lit on them
        sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.125+ub*.10; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.038,.034,K,10); ball(root+W0*.05,.040,K)
        on('Wing'+sd,root); ep=root+W0*.62-ch*.02; cyl(root+W0*.03,ep,.026,.016,K,8); poly([root+W0*.02-ch*.050,ep-ch*.026,ep+ch*.018,root+W0*.04+ch*.060],.014,W,nrm,.004)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.08+.90*f)+nrm*(.009*i); d=(W0*(.10+.80*f)+ch*(1.02-.42*f)).normalized(); L=.80+.62*f; w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.070; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.55,ro+d*L*.55-w*b0*.95,ro+d*L-w*b0*.35,ro+d*L*.93+w*b0*.45,ro+d*L*.78+w*b0*.55,ro+d*L*.70+w*b0*1.30,ro+d*L*.40+w*b0*1.20,ro+w*b0*.55],.008,W if i%2==0 else K,nrm,.002)
            for t in(.24,.50): poly([ro+d*L*t-w*b0*.72,ro+d*L*(t+.012)-w*b0*.72,ro+d*L*(t+.055)+w*b0*.98,ro+d*L*(t+.043)+w*b0*.98],.0105,C if i%2==0 else U,nrm,0)

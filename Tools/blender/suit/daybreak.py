"""Daybreak: the last one, built out of all the others. Pale plates with the light showing between them, wings with a second row of
feathers over the first, a fan of rays behind the helmet. And the keepsakes, left as they were: a riveted plate off the Mule on the
right shoulder, the Blackout's dark sleeve, the Frostline's fins down the calves, the Anvil's soles, one of the Hollow's ribs, straightened.
Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    mat('white',(.80,.765,.70),.26,.18,wear=.45,scale=9,coat=.6); mat('char',(.030,.036,.052),.36,.6,wear=.45,scale=9,coat=.2); mat('copper',(.78,.36,.16),.20,1,scale=9,bump=.04)
    saltfire.mats(); W,K,C,U,G,H,VZ,S=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ','S')); fw=V((0,-1,0)); F=dict(na=10,nt=8,bev=.005)
    IR=mat('rusty',(.20,.175,.15),.62,.55,wear=.9,rust=.75,scale=7,bump=.5); DK=mat('dark',(.014,.015,.018),.72,.2,wear=.25,scale=12); BL=mat('hull',(.40,.52,.60),.30,.3,wear=.6,scale=9)
    def bend(pts,r0,r1,m,n=8):
        for i,(a,b) in enumerate(zip(pts,pts[1:])): t=i/(len(pts)-1); q=(i+1)/(len(pts)-1); cyl(a,b,r0+(r1-r0)*t,r0+(r1-r0)*q,m,n,0)
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.136,.100),(.12,.150,.108),(.30,.120,.094),(.45,.132,.102),(.62,.182,.138,0,.004),(.80,.208,.140),(.92,.166,.108),(1,.078,.076)],2.3)
    T.shell(U,-.006,t0=.10,nt=30,na=52); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=52); on('Chest')
    # light under everything, and over it the plates: five long ones a side, opening upward from the belt like rays from a low sun
    T.plate(G,16,164,.44,.90,d=.002,th=.004,na=26,nt=12,bev=0)
    for sg in(1,-1):
        for i in range(5):
            a0,a1=4+16.6*i,18+16.6*i; lo,hi=.50-.035*i,.80+.028*i; x0,x1=(a0,a1) if sg>0 else (180-a1,180-a0); s=lambda w,i=i,sg=sg:sg*(-1+2*w)*(1.5+.4*i)
            T.plate(W if i!=1 else K,lambda w,x0=x0:x0+3.2*(1-w)*1.0,lambda w,x1=x1:x1-3.2*(1-w)*1.0,lo,hi,d=.014+.003*i,th=.014,bulge=.004,na=6,nt=14,bev=.004)
        T.plate(C,(4 if sg>0 else 96),(84 if sg>0 else 176),lambda v,sg=sg:.905+.018*(v if sg>0 else 1-v),lambda v,sg=sg:.922+.018*(v if sg>0 else 1-v),d=.018,th=.012,na=18,nt=1,bev=.002)
    T.plate(W,lambda w:86.5-3*w,lambda w:93.5+3*w,.40,.935,d=.030,th=.014,na=4,nt=16,bev=.004)
    for i in range(4): T.plate(K if i%2 else C,-20,200,.17+.066*i,(.21 if i%2 else .185)+.066*i,d=.004,th=.014 if i%2 else .010,na=26,nt=2,bev=.003)
    T.plate(W,202,338,.46,.60,d=.012,th=.014,bulge=.004,**F); T.plate(K,196,344,.62,.88,d=.008,th=.012,**F)
    # one of the Hollow's ribs, straightened, down the left side
    bend([T.pt(.30,12,.030),T.pt(.44,8,.034),T.pt(.58,6,.034),T.pt(.70,8,.030)],.013,.007,BL)
    for t in(.34,.62): p=T.pt(t,9,.030); q=T.pt(t,9,.046); cyl(p,q,.011,.009,C,8,0)
    on('Hips'); T.plate(W,lambda w:60+16*w,lambda w:120-16*w,-.13,.125,d=.014,th=.016,bulge=.008,**F); T.plate(G,58,122,.128,.134,d=.012,th=.010,na=10,nt=1,bev=0)
    for a0,a1 in((-42,42),(138,222)): T.plate(W,a0,a1,-.05,.13,d=.012,th=.014,bulge=.006,**F); T.plate(C,a0+6,a1-6,-.075,-.055,d=.014,th=.010,na=10,nt=1,bev=.002)
    T.plate(K,224,316,-.06,.14,d=.012,th=.014,**F); T.plate(C,0,360,.140,.153,d=.013,th=.012,na=30,nt=1,bev=.002)
    # ---- the helmet: the first one's dark visor, wider, under a brow with rays behind it
    nk=V(P['neck']); hd=V(P['head']); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    on('Chest'); NR=Part(nk-up*.050,nk+up*.030,fw,[(0,.128,.114),(1,.098,.092)],2.1); NR.plate(W,120,420,.0,.90,d=0,th=.014,na=26,nt=4,bev=.004); NR.plate(C,116,424,.92,1.0,d=.002,th=.012,na=26,nt=1,bev=.002)
    on('Head',nk); Part(nk-up*.03,hd-up*.03,hf,[(0,.062,.064),(1,.056,.060)]).shell(U)
    for i in range(3): Part(nk+(hd-nk)*(.24*i),nk+(hd-nk)*(.11+.24*i),hf,[(0,.069,.071),(1,.069,.071)]).shell(K,bev=.003,nt=2,na=20)
    HP=Part(hd-up*.140,hd+up*.130,hf,[(0,.036,.052,0,.030),(.10,.058,.082,0,.018),(.30,.080,.110,0,.004),(.52,.090,.124,0,-.006),(.72,.086,.124,0,-.014),(.88,.062,.100,0,-.022),(.97,.034,.060,0,-.030),(1,.012,.030,0,-.034)],2.3); HP.shell(U,-.006,nt=28,na=44)
    HP.plate(VZ,-14,194,lambda v:.42+.05*abs(2*v-1)**1.6,lambda v:.67+.015*abs(2*v-1),d=.001,th=.011,na=44,nt=9,bev=.003)
    HP.plate(G,14,166,lambda v:.408+.045*abs((14+152*v-90)/104)**1.6,lambda v:.416+.045*abs((14+152*v-90)/104)**1.6,d=.004,th=.010,na=30,nt=1,bev=0)
    HP.plate(W,lambda w:98+7*w,212,lambda v:.03+.12*v,lambda v:.395+.045*v,d=.006,th=.012,na=16,nt=9,bev=.004); HP.plate(W,-32,lambda w:82-7*w,lambda v:.15-.12*v,lambda v:.44-.045*v,d=.006,th=.012,na=16,nt=9,bev=.004); HP.plate(C,lambda w:84-6*w,lambda w:96+6*w,.0,.38,d=.010,th=.010,na=4,nt=8,bev=.003)
    HP.plate(W,-34,214,.69,.80,d=.010,th=.014,na=40,nt=4,bev=.004); HP.plate(K,-30,210,.815,.985,d=.003,th=.010,na=30,nt=6,bev=.003); HP.plate(K,216,324,.10,.95,d=.004,th=.010,na=18,nt=12)
    for i in range(9):
        a=8+20.5*i; r=math.sin(R(a)); b=HP.pt(.80,a,.010)-hf*.03; d=(HP.s*math.cos(R(a))*.42+up*(.10+.26*r)-hf*1.5).normalized(); L=.150+.095*r; w=d.cross(hf).normalized(); poly([b-w*.011,b+d*L*.62-w*.008,b+d*L,b+d*L*.62+w*.008,b+w*.011],.007,C if i%2==0 else W,(d.cross(w)).normalized(),.001)
    for sg in(1,-1): o=HP.pt(.52,0 if sg>0 else 180,.004); cyl(o-HP.s*sg*.010,o+HP.s*sg*.016,.029,.025,K,16); cyl(o+HP.s*sg*.014,o+HP.s*sg*.021,.015,.013,C,12)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0))); dark=sd=='L'; A=DK if dark else W; oa=0 if sg>0 else 180
        on('UpperArm'+sd,sh); ball(sh,.072,U); ua=Part(sh,el,af,[(0,.060,.064),(.35,.062,.066),(.8,.049,.052),(1,.046,.048)]); ua.shell(U)
        ua.plate(A,-20,200,lambda v:.22+.06*abs(2*v-1),.80,d=.007,th=.011,na=26,nt=8,bev=.004,bulge=.004); ua.plate(K,206,334,.28,.80,d=.004,th=.010,na=14); ua.plate(C,-20,200,.83,.855,d=.007,th=.010,na=24,nt=1,bev=.001)
        # the left arm wears the Blackout's sleeve: facets, no shine, no light
        on('ForeArm'+sd,el); ball(el,.052,U); ax=ua.s; cyl(el-ax*.062,el+ax*.062,.032,.032,K,14); cyl(el-ax*.068,el+ax*.068,.016,.016,C,10)
        fa=Part(el,wr,af,[(0,.048,.050),(.25,.070,.070),(.55,.064,.064),(.9,.047,.047),(1,.043,.043)],2.4); fa.shell(U)
        if dark:
            for i in range(5): fa.plate(DK,-60+58*i,-6+58*i,lambda v:.05+.06*abs(2*v-1),lambda v:.92-.05*abs(2*v-1),d=.009+.003*(i%2),th=.010,na=4,nt=10,bev=.003)
        else:
            fa.plate(W,-64,96,lambda v:.05+.10*v,.90,d=.008,th=.012,bulge=.004,na=20,nt=12,bev=.004); fa.plate(K,102,290,.12,.90,d=.005,th=.010,na=22,nt=10); fa.plate(G,97,100.5,.18,.84,d=.005,th=.009,na=1,nt=8,bev=0)
        fa.plate(C,-60,240,.915,.940,d=.008,th=.012,na=26,nt=1,bev=.002)
        # a small feather off each elbow
        for k in range(3): f0=fa.pt(.12+.10*k,270,.004); poly([f0,f0+fa.u*-.070,f0-fa.f*(.120-.025*k)+fa.u*(.10-.02*k)],.007,C if k==1 else A,fa.s,.002)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.053; box(M(c),.082,.048,.084,K,.008); box(M(c)@Matrix.Translation((0,.028,0)),.072,.010,.066,A,.004)
        for i in range(4):
            o=(i-1.5)*.0210; k0=c+hs*o+u*.052; box(M(k0+hf_*.011),.0190,.031,.038,K,.004); box(M(k0+hf_*-.020+u*.004),.0180,.037,.028,K,.004); box(M(k0+hf_*-.037-u*.024),.0170,.019,.041,K,.004)
        th=c-hs*sg*.047-hf_*.011; box(M(th+u*.01),.023,.025,.056,K,.006); box(M(th+u*.034-hf_*.022+hs*sg*.015),.031,.021,.021,K,.005)
        on('Shoulder'+sd,sh); q=lambda a,y,z:sh+V((sg*a,y,z)); SP=Part(sh-V((sg*.010,0,-.112)),sh+V((sg*.105,0,-.105)),fw,[(0,.072,.092),(.2,.102,.124),(.55,.108,.130),(.85,.094,.116),(1,.080,.098)],2.4)
        ups=max(range(0,360,15),key=lambda a:(SP.pt(.4,a)-SP.pt(.4,a+180)).dot(V((sg*.75,0,.66))))
        if sd=='R':
            # beaten out of a mine door, in the dark, by three people. It stays the way it is.
            SP.plate(IR,ups-92,ups+92,.0,.72,d=.006,th=.024,na=22,nt=8,bev=.004,bulge=.006); SP.plate(IR,ups-70,ups+70,.76,1.0,d=.002,th=.018,na=18,nt=4,bev=.004)
            for a in range(-75,76,30): 
                for t in(.08,.64): p=SP.pt(t,ups+a,.030); r=SP.pt(t,ups+a,.042); cyl(p,r,.0095,.007,S,8,0)
        else:
            for k in range(3): SP.plate(W if k!=1 else K,ups-88+6*k,ups+88-6*k,.02+.31*k,.30+.31*k,d=.012-.004*k,th=.014,na=24,nt=5,bev=.005,bulge=.003); SP.plate(C,ups-84+6*k,ups+84-6*k,.302+.31*k,.322+.31*k,d=.008-.003*k,th=.010,na=22,nt=1,bev=.001)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.086,U); tl=Part(hp,kn,lf,[(0,.084,.092),(.25,.090,.100),(.7,.070,.076),(1,.056,.059)],2.3); tl.shell(U)
        tl.plate(W,34,88,lambda v:.20-.12*v,.86,d=.009,th=.013,bulge=.004,na=12,nt=12,bev=.005); tl.plate(W,92,146,lambda v:.08+.12*v,.86,d=.009,th=.013,bulge=.004,na=12,nt=12,bev=.005); tl.plate(G,88.6,91.4,.12,.84,d=.005,th=.008,na=1,nt=8,bev=0); tl.plate(K,152,388,.18,.84,d=.005,th=.011,na=30,nt=10,bev=.004)
        for t in(.34,.52,.70): tl.plate(C,-30,28,t,t+.014,d=.014,th=.006,na=8,nt=1,bev=0); tl.plate(C,152,210,t,t+.014,d=.014,th=.006,na=8,nt=1,bev=0)
        on('Shin'+sd,kn); ball(kn,.060,U); kc=kn+tl.f*.052; poly([kc-tl.s*.042+tl.u*.045,kc-tl.s*.022-tl.u*.090,kc+tl.s*.022-tl.u*.090,kc+tl.s*.042+tl.u*.045,kc+tl.u*.100],.028,W,tl.f,.006); cyl(kn-tl.s*.070,kn+tl.s*.070,.033,.033,K,14); cyl(kn-tl.s*.076,kn+tl.s*.076,.017,.017,C,10)
        sl=Part(kn,an,lf,[(0,.054,.058),(.25,.070,.086,0,-.014),(.55,.064,.078,0,-.012),(.9,.052,.057),(1,.052,.057)],2.4); sl.shell(U)
        sl.plate(W,36,88,lambda v:.18-.09*v,.94,d=.008,th=.013,na=12,nt=12,bev=.005); sl.plate(W,92,144,lambda v:.09+.09*v,.94,d=.008,th=.013,na=12,nt=12,bev=.005); sl.plate(G,88.6,91.4,.18,.86,d=.004,th=.008,na=1,nt=10,bev=0); sl.plate(K,150,390,.14,.92,d=.005,th=.011,na=30,nt=12,bev=.004)
        # the Frostline's cooling fins, down the outside of the calves, and two nozzles behind
        ob=max((0,180),key=lambda a:(sl.pt(.4,a)-an).x*sg); oc=1 if (sl.pt(.4,ob)-sl.pt(.4,ob+180)).dot(sl.s)>0 else -1
        for i in range(6):
            c0=sl.pt(.20+.10*i,ob,.012); poly([c0-sl.f*.036,c0+sl.f*.030,c0+sl.f*.018+sl.s*oc*.034,c0-sl.f*.034+sl.s*oc*.040],.007,BL,sl.u,.001)
        for t,r in((.28,.036),(.54,.030)): qv=sl.pt(t,270,.012); d=(sl.u*.82-sl.f*.57).normalized(); cyl(qv-d*.03,qv+d*.060,r*.95,r*.82,K,14); cyl(qv+d*.060,qv+d*.100,r*.78,r*1.04,C,14,cap=False); cyl(qv+d*.064,qv+d*.070,r*.72,r*.72,H,12,0)
        # the Anvil's soles, cut down
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.088+sl.u*.040,an+td*.215+sl.u*.060,-sl.u,[(0,.046,.052),(.2,.057,.068,0,.010),(.45,.058,.058),(.8,.052,.038,0,-.016),(1,.034,.022,0,-.024)],2.4); BT.shell(K,0,bev=.004); BT.plate(W,12,168,.40,.97,d=.003,th=.010,na=16,nt=8,bev=.003); BT.plate(C,12,168,.355,.385,d=.005,th=.010,na=16,nt=1,bev=.001)
        box(frame(an+sl.u*.098+td*.055,-sl.u,td),.108,.255,.024,BL,.005)
        for k in(-1,0,1): box(frame(an+sl.u*.112+td*(.055+.082*k),-sl.u,td),.100,.030,.012,K,.003)
    # ---- the shield: five rays, long and pointed
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.104; on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.014,.026,.022,K,14); cyl(mid+ax*.014,mid+ax*.022,.013,.011,C,10)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-62,.04),r(-37,.36),r(-20,.50),r(0,.68),r(20,.50),r(37,.36),r(62,.04)],.010,W if i%2==0 else K,ax,.003); poly([r(-20,.515),r(0,.695),r(20,.515),r(18,.49),r(0,.655),r(-18,.49)],.015,C,ax,.001); poly([r(-6,.14),r(-1.4,.56),r(1.4,.56),r(6,.14)],.013,G,ax,0)
    # ---- the cell, long and bright, in a cage of rays; and the wings, two rows of feathers
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.160; on('Chest'); box(frame(cc-bk*.030,ub,bk),.170,.060,.380,K,.012); cyl(cc-ub*.190+bk*.018,cc+ub*.190+bk*.018,.048,.048,G,16)
    for z in(-.200,.200): cyl(cc+ub*(z-.018)+bk*.018,cc+ub*(z+.018)+bk*.018,.064,.058,W,16)
    for a in range(7): d=(T.s*math.cos(R(30*a))+bk*math.sin(R(30*a))); cyl(cc+bk*.018-ub*.19+d*.059,cc+bk*.018+ub*.19+d*.059,.0055,.0055,C,6,0)
    for sg in(1,-1):
        on('Chest'); a=cc+T.s*sg*.082-ub*.215; cyl(a+ub*.05,a-ub*.05,.030,.040,K,14); cyl(a-ub*.05,a-ub*.075,.038,.046,C,14,cap=False); cyl(a-ub*.051,a-ub*.056,.034,.034,H,12,0)
        sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.130+ub*.10; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.07,root+W0*.05,.042,.038,K,14); ball(root+W0*.05,.044,C); on('Wing'+sd,root); ep=root+W0*.68-ch*.05; mid_=root+W0*.34-ch*.055; cyl(root+W0*.03,mid_,.032,.025,W,12); cyl(mid_,ep,.025,.013,W,12); ball(mid_,.031,C)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.07+.91*f)-ch*.05*math.sin(math.pi*(.08+.86*f))+nrm*(.010*i); d=(W0*(.05+.82*f)+ch*(1.04-.40*f)).normalized(); L=.94+.72*f; w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.052; on('Blade'+sd+str(i),ro)
            # the long feather: a rounded leaf, copper down one edge, light along the quill
            poly([ro-w*b0*.45,ro+d*L*.30-w*b0*1.0,ro+d*L*.62-w*b0*1.06,ro+d*L*.86-w*b0*.66,ro+d*L+w*b0*.10,ro+d*L*.90+w*b0*.66,ro+d*L*.62+w*b0*.96,ro+d*L*.30+w*b0*.90,ro+w*b0*.45],.008,W,nrm,.002)
            poly([ro+d*L*.28-w*b0*1.06,ro+d*L*.62-w*b0*1.14,ro+d*L*.87-w*b0*.74,ro+d*L*1.008+w*b0*.08,ro+d*L*.86-w*b0*.52,ro+d*L*.62-w*b0*.90,ro+d*L*.28-w*b0*.84],.0115,C,nrm,.001); poly([ro+d*L*.05-w*.0045,ro+d*L*.80-w*.001,ro+d*L*.80+w*.001,ro+d*L*.05+w*.0045],.0125,G,nrm,0)
            # and a short dark one lying over its root
            l=L*.44; o=ro+nrm*-.010; e=(d+W0*.10).normalized(); poly([o-w*b0*.42,o+e*l*.45-w*b0*.86,o+e*l*.82-w*b0*.60,o+e*l,o+e*l*.82+w*b0*.60,o+e*l*.45+w*b0*.86,o+w*b0*.42],.006,K if i%2 else BL,nrm,.001)

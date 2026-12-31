from suitlib import *
def mats():
    g=globals()
    g['W']=mat('white',(.74,.71,.65),.33,.15,wear=.8,scale=9,coat=.35)
    g['K']=mat('char',(.035,.037,.042),.42,.65,wear=.5,scale=9)
    g['C']=mat('copper',(.72,.27,.10),.26,1,scale=9,bump=.05)
    g['U']=mat('under',(.012,.012,.014),.6,.4,bump=.3,scale=60)
    g['G']=mat('glow',(1,.4,.08),.5,0,(1,.22,.025),4.5)
    g['H']=mat('hot',(1,.6,.2),.5,0,(1,.42,.10),16)
    g['VZ']=mat('visor',(.006,.007,.010),.06,.2,coat=1)
    g['S']=mat('steel',(.32,.32,.33),.3,1,scale=12,bump=.05)
def limb(A,B,front,secs,n=2.5): return Part(A,B,front,secs,n)
def build(P):
    """P: joints. L = +x side"""
    mats(); fw=V((0,-1,0))
    # torso, bottom to top
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.150,.105),(.12,.165,.115),(.30,.135,.100),(.45,.145,.105),(.62,.190,.135,0,.004),(.80,.215,.140,0,.0),(.92,.170,.110),(1,.075,.075)],2.5)
    T.shell(U,-.006,t0=.10,nt=36,na=64); on('Hips',P['hip']); T.shell(U,-.010,t1=.24,nt=12,na=64); on('Chest')
    # note: s axis = u x f ; for up & -y front => s=+x
    for lo,hi in((0,180),):
        # pecs, big angular, split by a sternum keel
        T.plate(W,lambda w:98+2*w,lambda w:172-6*w,lambda v:.56-.055*(1-v)+.02*v,lambda v:.885-.05*v,d=.014,th=.016,na=20,nt=14,bev=.006,bulge=.012)
        T.plate(W,lambda w:8+6*w,lambda w:82-2*w,lambda v:.56-.055*v+.02*(1-v),lambda v:.885-.05*(1-v),d=.014,th=.016,na=20,nt=14,bev=.006,bulge=.012)
        T.plate(K,lambda w:84.5-1*w,lambda w:95.5+1*w,.47,.90,d=.022,th=.020,na=6,nt=14,bev=.005)
        for i in range(4): T.plate(G,86.5,93.5,.60+.055*i,.622+.055*i,d=.030,th=.0145,na=3,nt=2,bev=.001)
        # copper line under the pecs
        T.plate(C,lambda w:99,lambda w:170,lambda v:.535-.055*(1-v)+.02*v,lambda v:.552-.055*(1-v)+.02*v,d=.010,th=.016,na=20,nt=2,bev=.002)
        T.plate(C,lambda w:10,lambda w:81,lambda v:.535-.055*v+.02*(1-v),lambda v:.552-.055*v+.02*(1-v),d=.010,th=.016,na=20,nt=2,bev=.002)
        # belly: stacked V plates
        for i in range(4):
            z=.20+.074*i; vv=lambda v,z=z:z-.045*(1-abs(2*v-1)); 
            T.plate(K if i%2 else W,48-3*i,132+3*i,vv,lambda v,vv=vv:vv(v)+.062,d=.006+.001*i,th=.012,na=18,nt=5,bev=.004)
        for a0,a1 in((-14,42),(138,194)):
            for i in range(3): T.plate(K,a0,a1,.20+.095*i,.282+.095*i,d=.006,th=.012,na=10,nt=5)
        T.plate(W,198,262,.52,.88,d=.012,th=.014,bev=.006); T.plate(W,278,342,.52,.88,d=.012,th=.014,bev=.006)
        # hips
        on('Hips')
        T.plate(W,lambda w:58+10*w,lambda w:122-10*w,-.10,lambda v:.135-.04*(1-abs(2*v-1)),d=.010,th=.014,na=14,nt=8,bev=.005)
        T.plate(K,-30,50,-.03,.15,d=.012,th=.014); T.plate(K,130,210,-.03,.15,d=.012,th=.014); T.plate(K,215,325,-.05,.15,d=.012,th=.014)
        T.plate(C,20,160,.155,.172,d=.012,th=.012,na=24,nt=2,bev=.002)
        # collar
        on('Chest')
        T.plate(K,-20,200,.895,.985,d=.020,th=.016,na=30,nt=5,bev=.005); T.plate(C,-20,200,.988,1.0,d=.022,th=.012,na=30,nt=2,bev=.002)
    # neck + helmet
    on('Head',P['neck']); hd=V(P['head']); nk=V(P['neck']); hf=V(P.get('face',(0,-1,0))); up=(V(P.get('hup',(0,0,1)))).normalized()
    Part(nk-up*.03,hd-up*.03,hf,[(0,.068,.070),(1,.062,.066)]).shell(U)
    for i in range(3): Part(nk+(hd-nk)*(.0+.22*i),nk+(hd-nk)*(.10+.22*i),hf,[(0,.073,.075),(1,.073,.075)]).shell(K,bev=.004,nt=2)
    HP=Part(hd-up*.135,hd+up*.140,hf,[(0,.040,.052,0,.030),(.10,.062,.082,0,.018),(.30,.084,.106,0,.004),(.52,.094,.116),(.72,.090,.112,0,-.004),(.88,.066,.084,0,-.010),(.97,.034,.044,0,-.014),(1,.012,.016,0,-.016)],2.35)
    HP.shell(U,-.006,nt=36,na=56)
    # jaw: two angular guards and a chin
    HP.plate(W,lambda w:100+5*w,lambda w:192,lambda v:.02+.12*v,lambda v:.43+.03*v,d=.004,th=.012,na=16,nt=10,bev=.004)
    HP.plate(W,lambda w:-12,lambda w:80-5*w,lambda v:.14-.12*v,lambda v:.46-.03*v,d=.004,th=.012,na=16,nt=10,bev=.004)
    HP.plate(K,lambda w:82-5*w,lambda w:98+5*w,-.01,.43,d=.007,th=.014,na=6,nt=10,bev=.004)
    for i in range(3): HP.plate(C,84,96,.10+.085*i,.125+.085*i,d=.018,th=.006,na=3,nt=2,bev=.001)
    # wide wraparound visor that dips to the middle
    HP.plate(VZ,-4,184,lambda v:.455+.025*abs(2*v-1),lambda v:.625+.045*abs(2*v-1)**1.5,d=.001,th=.010,na=48,nt=8,bev=.003)
    HP.plate(G,30,150,lambda v:.447+.025*abs((30+120*v-90)/94),lambda v:.455+.025*abs((30+120*v-90)/94),d=.002,th=.0115,na=30,nt=1,bev=0)
    # brow, crown plates and the keel fin
    HP.plate(W,lambda w:97,lambda w:200,lambda v:.645+.05*max(0,(v*103+7)/94)**1.5,.97,d=.004,th=.013,na=22,nt=14,bev=.004)
    HP.plate(W,lambda w:-20,lambda w:83,lambda v:.645+.05*max(0,((1-v)*103+7)/94)**1.5,.97,d=.004,th=.013,na=22,nt=14,bev=.004)
    HP.plate(K,84.5,95.5,.64,.985,d=.012,th=.014,na=5,nt=14,bev=.003); HP.plate(K,203,337,.10,.95,d=.004,th=.012,na=22,nt=14)
    for sg,a in((1,0),(-1,180)):
        c=HP.pt(.50,a,.010); ax=(HP.pt(.5,a,.03)-c).normalized(); cyl(c-ax*.01,c+ax*.016,.036,.030,K); cyl(c+ax*.012,c+ax*.020,.020,.018,C)
    # arms
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        on('UpperArm'+sd,sh); ball(sh,.082,U); 
        ua=Part(sh,el,af,[(0,.070,.074),(.35,.072,.078),(.8,.056,.060),(1,.052,.054)]); ua.shell(U)
        ua.plate(W,-35,215,.30,.80,d=.006,th=.012,na=30,nt=8,bev=.005); ua.plate(K,220,320,.30,.80,d=.004,th=.010); ua.plate(C,-35,215,.815,.84,d=.006,th=.009,na=30,nt=2,bev=.002)
        on('ForeArm'+sd,el); ball(el,.060,U); ax=ua.s; cyl(el-ax*.072,el+ax*.072,.036,.036,K); cyl(el-ax*.078,el+ax*.078,.018,.018,C)
        fa=Part(el,wr,af,[(0,.054,.056),(.25,.080,.080),(.55,.076,.074),(.9,.052,.050),(1,.046,.044)],2.7); fa.shell(U)
        fa.plate(W,-50,95,lambda v:.10+.06*v,.90,d=.008,th=.014,na=20,nt=14,bev=.006,bulge=.004); fa.plate(W,103,230,lambda v:.16-.06*v,.90,d=.008,th=.014,na=20,nt=14,bev=.006,bulge=.004); fa.plate(K,236,304,.14,.90,d=.006,th=.012)
        fa.plate(G,97,101,.24,.82,d=.004,th=.008,na=2,nt=10,bev=0)
        # torch housing on the outside of the forearm
        oa=0 if sg>0 else 180; a=fa.pt(.18,oa,.030); b=fa.pt(.98,oa,.036); cyl(a,b,.022,.019,K); cyl(b,b+(b-a).normalized()*.03,.016,.012,C); cyl(b+(b-a).normalized()*.027,b+(b-a).normalized()*.032,.009,.009,H)
        fa.plate(C,-50,230,.915,.945,d=.008,th=.012,na=30,nt=2,bev=.002)
        # fist
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f
        c=wr+u*.055; box(M(c),.088,.052,.09,K,.010); box(M(c)@Matrix.Translation((0,.030,0)),.080,.014,.075,W,.005)
        for i in range(4):
            o=(i-1.5)*.0225; k0=c+hs*o+u*.055
            box(M(k0+hf_*.012),.020,.032,.040,K,.005); box(M(k0+hf_*-.022+u*.004),.019,.040,.030,K,.005); box(M(k0+hf_*-.040-u*.025),.018,.020,.044,K,.005); box(M(k0+hf_*.026+u*.012),.017,.008,.026,C,.002)
        th=c-hs*sg*.050-hf_*.012; box(M(th+u*.01),.024,.026,.060,K,.007); box(M(th+u*.036-hf_*.024+hs*sg*.016),.034,.022,.022,K,.006)
        # pauldron: layered, missile hatch on top
        on('Shoulder'+sd,sh); out=V((sg,0,0)) if 'out'+sd not in P else V(P['out'+sd]); uz=V((0,0,1))
        pu=(V((sg*.62,0,.78))).normalized(); 
        SP=Part(sh-V((sg*.012,0,-.115)),sh+V((sg*.112,0,-.115)),fw,[(0,.075,.090),(.2,.108,.126),(.55,.118,.132),(.85,.104,.118),(1,.092,.104)],2.9)
        am=180 if sg>0 else 0  # find the outer/up side
        ups=max(range(0,360,15),key=lambda q:(SP.pt(.4,q)-SP.pt(.4,q+180)).dot(V((sg*.75,0,.66))))
        SP.plate(W,ups-92,ups+92,.02,.50,d=.006,th=.018,na=26,nt=10,bev=.007,bulge=.006); SP.plate(K,ups-86,ups+86,.53,.74,d=.000,th=.016,na=26,nt=6,bev=.005); SP.plate(W,ups-80,ups+80,.77,.98,d=-.002,th=.016,na=26,nt=6,bev=.005)
        SP.plate(C,ups-86,ups+86,.505,.525,d=.004,th=.014,na=26,nt=2,bev=.001)
        if P.get('open'):
            q=SP.pt(.16,ups+(8 if sg>0 else -8),.02)+V((-sg*.02,.02,.03)); Mx=frame(q,(0,-1,.18),(0,0,1)); box(Mx,.120,.078,.13,K,.006)
            for i in range(3):
                for j in range(2):
                    p=Mx@V(((i-1)*.036,(j-.5)*.036,.062)); d=(Mx.to_3x3()@V((0,0,1))); cyl(p,p+d*.008,.0145,.0145,C); cyl(p+d*.004,p+d*.030,.011,.002,W)
        # legs
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.098,U)
        tl=Part(hp,kn,lf,[(0,.095,.100),(.25,.102,.108),(.7,.078,.082),(1,.062,.064)],2.5); tl.shell(U)
        ina=180 if sg>0 else 0
        tl.plate(W,18,162,lambda v:.14+.05*abs(2*v-1),lambda v:.84-.06*(1-abs(2*v-1)),d=.008,th=.016,na=26,nt=14,bev=.006,bulge=.006); tl.plate(K,168,372,.16,.84,d=.004,th=.012,na=30,nt=10,bev=.005)
        tl.plate(C,20,160,lambda v:.865-.06*(1-abs(2*v-1)),lambda v:.885-.06*(1-abs(2*v-1)),d=.006,th=.012,na=26,nt=2,bev=.002)
        on('Shin'+sd,kn); ball(kn,.068,U); kc=kn+tl.f*.055; box(frame(kc,-tl.u,tl.f),.092,.045,.135,W,.018); box(frame(kc+tl.f*.022,-tl.u,tl.f),.040,.016,.10,K,.006); 
        cyl(kn-tl.s*.080,kn+tl.s*.080,.040,.040,K); cyl(kn-tl.s*.086,kn+tl.s*.086,.020,.020,C)
        sl=Part(kn,an,lf,[(0,.062,.066),(.25,.080,.092,0,-.012),(.55,.072,.080,0,-.008),(.9,.054,.060),(1,.054,.060)],2.6); sl.shell(U)
        sl.plate(W,22,86,lambda v:.14-.03*v,.95,d=.008,th=.016,na=12,nt=14,bev=.006); sl.plate(W,94,158,lambda v:.11+.03*v,.95,d=.008,th=.016,na=12,nt=14,bev=.006); sl.plate(G,88,92,.22,.80,d=.004,th=.008,na=2,nt=10,bev=0)
        sl.plate(K,164,376,.12,.93,d=.006,th=.012,na=30,nt=12,bev=.005)
        # calf nozzle
        q=sl.pt(.42,270,.022); e=sl.pt(.80,270,.040); cyl(q,e,.036,.030,K); cyl(e,e+sl.u*.045,.026,.036,C,cap=False); cyl(e+sl.u*.006,e+sl.u*.012,.024,.024,H)
        # boot
        on('Foot'+sd,an)
        td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); BT=Part(an-td*.085+sl.u*.045,an+td*.215+sl.u*.062,-sl.u,[(0,.046,.050,0,0),(.2,.058,.068,0,.010),(.45,.060,.062,0,.0),(.8,.058,.040,0,-.016),(1,.042,.024,0,-.026)],3); BT.shell(K,0,bev=.004)
        BT.plate(W,10,170,.52,.98,d=.002,th=.010,na=18,nt=8,bev=.004); BT.plate(W,10,170,.20,.49,d=.004,th=.010,na=18,nt=6,bev=.004)
    # the shield: five blades stacked on the left forearm that swing out into a disc. Modeled open.
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.115
    on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.018,.030,.026,K); cyl(mid+ax*.018,mid+ax*.026,.015,.013,C)
    for i in range(5):
        on('Fan'+str(i),mid); a=R(72*i); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-60,.05),r(-39,.40),r(-34,.56),r(-12,.64),r(12,.64),r(34,.56),r(39,.40),r(60,.05)],.012,W if i%2==0 else K,ax,.003)
        poly([r(-33,.575),r(-12,.655),r(12,.655),r(33,.575),r(32,.545),r(12,.62),r(-12,.62),r(-32,.545)],.018,C,ax,.002)
        poly([r(-8,.16),r(-2.2,.56),r(2.2,.56),r(8,.16)],.0165,G,ax,0)
    # back: salt cell + wings
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.185
    # the Lance: one long missile in a tube down the spine, between the two halves of the cell
    lo=cc-ub*.20+bk*.052; hi=cc+ub*.25+bk*.052; on('Chest'); 
    for q in(.10,.34): cyl(lo+ub*q-bk*.05,lo+ub*q+bk*.012,.030,.030,K)
    on('Lance',lo); cyl(lo,hi,.040,.040,W); 
    for q in(.03,.20,.40): cyl(lo+ub*q,lo+ub*(q+.018),.044,.044,C)
    cyl(lo-ub*.012,lo,.030,.038,K); cyl(hi,hi+ub*.008,.038,.034,K); cyl(hi+ub*.004,hi+ub*.075,.031,.006,C)
    for sg in(1,-1):
        sd='L' if sg>0 else 'R'; on('Chest'); a=cc+T.s*sg*.058-ub*.15; b=cc+T.s*sg*.058+ub*.15; cyl(a,b,.052,.052,K); cyl(a+ub*.03,b-ub*.03,.054,.054,G); 
        for i in range(6): p=a+ub*(.035+.046*i); cyl(p,p+ub*.026,.060,.060,K)
        root=cc+T.s*sg*.12+ub*.07; W0=V(P['wing'+('L' if sg>0 else 'R')]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized()
        ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.050,.046,K); ball(root+W0*.05,.052,C)
        # turbine at the root
        ta=root+ch*.02+W0*.03+bk*.04; tb=ta+ch*.26; cyl(ta,tb,.066,.058,W); cyl(tb,tb+ch*.05,.052,.064,C,cap=False); cyl(tb+ch*.004,tb+ch*.012,.050,.050,H); cyl(ta-ch*.02,ta,.050,.066,K)
        # arm and five blades
        on('Wing'+sd,root); ep=root+W0*.62-ch*.05; cyl(root+W0*.03,ep,.034,.020,K); 
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.10+.88*f)+nrm*(.010*i); d=(W0*(.35+1.0*f)+ch*(1.02-.62*f)).normalized(); L=.70+.62*f; w=(d.cross(nrm)).normalized(); w=w if w.dot(ch)>0 else -w; b0=.052; on('Blade'+sd+str(i),ro)
            pts=[ro-w*b0*.7,ro+d*L*.55-w*b0*1.15,ro+d*L-w*b0*.2,ro+d*L*.93+w*b0*.95,ro+d*L*.45+w*b0*1.35,ro+w*b0*.8]
            poly(pts,.011,W if i%2==0 else K,nrm,.003); poly([ro+d*L*.10-w*b0*.92,ro+d*L*.55-w*b0*1.30,ro+d*L*1.0-w*b0*.30,ro+d*L*.55-w*b0*1.12],.015,C,nrm,.002)
            poly([ro+d*L*.14-w*.004,ro+d*L*.66-w*.004,ro+d*L*.66+w*.004,ro+d*L*.14+w*.004],.0145,G,nrm,0)

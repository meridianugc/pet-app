"The Mule: the first suit, made in the mine out of plate cut from wrecked tanks. Arms and legs turn at their joints; the Plate pieces are what falls off in a fight."
from suitlib import *
rnd=random.Random(5)
def mm():
    g=globals()
    g['OL']=mat('olive',(.105,.11,.062),.6,.5,wear=1,rust=.05,scale=5,bump=.25)
    g['TN']=mat('tan',(.33,.26,.16),.62,.35,wear=1,rust=-.05,scale=4.5,bump=.25)
    g['GY']=mat('grey',(.12,.125,.13),.5,.8,wear=1,rust=.0,scale=6,bump=.25)
    g['RS']=mat('rusty',(.20,.075,.03),.8,.4,rust=1.2,scale=7,bump=.4)
    g['DK']=mat('dark',(.018,.017,.016),.7,.4,bump=.3,scale=40)
    g['ST']=mat('steel',(.36,.35,.34),.32,1,rust=.35,scale=11,bump=.1)
    g['G']=mat('glow',(1,.4,.08),.5,0,(1,.20,.02),7); g['H']=mat('hot',(1,.6,.2),.5,0,(1,.5,.16),30); g['LM']=mat('lamp',(1,.9,.7),.3,0,(1,.82,.55),60)
    g['WD']=mat('weld',(.30,.27,.25),.45,1,scale=80,bump=1)
    g['RB']=mat('rubber',(.02,.02,.02),.75,0,bump=.2)
def bolts(P,pts,d,r=.009):
    for t,a in pts:
        p=P.pt(t,a,d); q=(P.pt(t,a,d+.02)-p).normalized(); cyl(p-q*.004,p+q*.008,r,r*.85,ST,n=6,bev=.001)
def slab(P,m,a0,a1,t0,t1,d,th=.018,b=1,**k):
    j=lambda s:rnd.uniform(-s,s); A0,A1,T0,T1=a0+j(1.5),a1+j(1.5),t0+j(.008),t1+j(.008); s1,s2=j(.02),j(.02)
    P.plate(m,A0,A1,lambda v:T0+s1*(v-.5),lambda v:T1+s2*(v-.5),d=d,th=th,bev=.003,**k)
    if b:
        w=A1-A0
        for u in(.07,.36,.64,.93):
            for t in(T0+.10*(T1-T0),T1-.10*(T1-T0)): bolts(P,[(t,A0+w*u)],d+th)
    # weld bead round the edge
    pts=[P.pt(T0-.002,A0+(A1-A0)*i/14,d+th*.55) for i in range(15)]; tube(pts,.006,WD)
def build(P):
    on('Chest',P['hip']); mm(); fw=(0,-1,0); sgs=(('L',1),('R',-1))
    T=Part(P['hip'],P['neck'],fw,[(0,.20,.17),(.2,.22,.19),(.45,.265,.235,0,.01),(.72,.315,.265,0,.01),(.92,.285,.235),(1,.20,.18)],3.0); T.shell(DK,-.01,nt=30,na=60)
    slab(T,OL,97,178,.46,.93,.006,.022); slab(T,TN,2,83,.44,.95,.006,.022); on('PlateChest',P['hip']); slab(T,GY,64,116,.40,.80,.034,.022); on('Chest',P['hip'])
    slab(T,OL,40,140,.235,.40,.004,.020); slab(T,GY,34,146,.05,.215,.004,.020); slab(T,RS,150,214,.05,.42,.004,.018); slab(T,TN,-34,30,.05,.42,.004,.018)
    slab(T,GY,184,250,.46,.93,.004,.018,0); slab(T,OL,290,356,.46,.93,.004,.018,0)
    # stencilled number, hatch handle, glow through the gaps
    a=T.pt(.70,80,.062); b=T.pt(.70,100,.062); tube([T.pt(.70,80,.055),T.pt(.70,81,.085),T.pt(.70,99,.085),T.pt(.70,100,.055)],.008,ST)
    for t in(.425,.225): T.plate(G,44,136,t-.004,t+.008,d=.0,th=.012,na=24,nt=1,bev=0)
    txt=bpy.data.curves.new('n','FONT'); txt.body='41'; txt.size=.15; txt.extrude=.0015; txt.align_x='CENTER'; o=bpy.data.objects.new('n',txt); coll().objects.link(o); p=T.pt(.50,90,.078); u=T.u; o.matrix_world=Matrix(((T.s.x,u.x,T.f.x,p.x),(T.s.y,u.y,T.f.y,p.y),(T.s.z,u.z,T.f.z,p.z),(0,0,0,1))); txt.materials.append(mat('paint',(.62,.58,.50),.8,bump=.3,scale=30))
    on('Head',P['neck'])
    # helmet: a welded box with a slit, sunk between the shoulders
    hd=V(P['head']); hf=V(P['face']).normalized(); up=V((0,0,1)); HP=Part(hd-up*.17,hd+up*.155,hf,[(0,.110,.125),(.5,.120,.140),(.85,.112,.128),(1,.090,.100)],4.2); HP.shell(DK,-.004)
    HP.plate(GY,18,162,-.02,.50,d=.004,th=.014,na=30,bev=.004); HP.plate(OL,18,162,.605,.98,d=.004,th=.014,na=30,bev=.004); HP.plate(TN,166,374,-.02,.99,d=.004,th=.012,na=40,bev=.004)
    HP.plate(DK,14,166,.50,.60,d=-.012,th=.004,na=30,nt=2,bev=0); HP.plate(G,28,152,.535,.562,d=-.006,th=.004,na=30,nt=1,bev=0)
    bolts(HP,[(t,a) for t in(.05,.43,.68,.92) for a in(26,52,128,154)],.018,.007)
    for a in range(60,121,12): HP.plate(DK,a-2.2,a+2.2,.12,.36,d=.012,th=.008,na=2,nt=3,bev=0)
    HP.shell(RS,.0,t0=1,t1=1.02,nt=1,bev=.004)
    for sd,sg in sgs:
        on('Upper'+sd,P['sh'+sd])
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,fw)); big=1.18 if sg<0 else 1
        ball(sh,.13,DK); SP=Part(sh+V((-sg*.02,0,-.13)),sh+V((sg*.20,0,-.13)),fw,[(0,.14,.17),(.4,.185,.195),(1,.150,.165)],3.4)
        ups=max(range(0,360,10),key=lambda q:(SP.pt(.4,q)-SP.pt(.4,q+180)).dot(V((sg*.6,0,.8)))); on('PlateShoulder'+sd,P['sh'+sd]); slab(SP,TN if sg<0 else OL,ups-98,ups+98,.02,.62,.0,.024,na=30); on('Upper'+sd,P['sh'+sd]); slab(SP,GY,ups-84,ups+84,.66,1.0,-.006,.022,na=30)
        ua=Part(sh,el,af,[(0,.095,.10),(.5,.10,.105),(1,.08,.085)],3); ua.shell(DK); slab(ua,GY if sg>0 else RS,-40,200,.42,.90,.002,.016,na=26)
        ball(el,.09,DK); cyl(el-ua.s*.115,el+ua.s*.115,.052,.052,ST); cyl(el-ua.s*.125,el+ua.s*.125,.022,.022,RS,n=6)
        on('Fore'+sd,P['el'+sd])
        fa=Part(el,wr,af,[(0,.09*big,.095*big),(.3,.128*big,.128*big),(.8,.115*big,.112*big),(1,.10*big,.098*big)],3.2); fa.shell(DK)
        on('PlateFore'+sd,P['el'+sd]); slab(fa,OL if sg<0 else TN,-46,92,.12,.95,.004,.020,na=24); on('Fore'+sd,P['el'+sd]); slab(fa,GY,99,226,.12,.95,.004,.020,na=24); slab(fa,RS,234,306,.12,.95,.002,.016,0); fa.plate(G,94,97,.2,.9,d=.002,th=.010,na=1,nt=8,bev=0)
        # pistons
        for q in(20,160): p0=ua.pt(.45,q,.035); p1=fa.pt(.30,q,.045); m_=p0.lerp(p1,.5); cyl(p0,m_,.020,.020,RS); cyl(m_,p1,.011,.011,ST)
        u=fa.u; s,f=fa.s,fa.f
        if sg<0: # the big right hand: a digger claw
            c=wr+u*.04; cyl(wr-u*.02,c+u*.05,.092,.082,ST); box(frame(c+u*.09,u,f),.20,.14,.10,GY,.012)
            for k,(dx,dy,t) in enumerate(((-.07,-.055,1),(0,-.062,1),(.07,-.055,1),(0,.075,-1))):
                a=c+u*.13+s*dx-f*dy; b=a+u*.105+f*(.045*t); e=b+u*.085-f*(.050*t); cyl(a-s*.028,a+s*.028,.026,.026,ST)
                box(frame((a+b)/2,b-a,f),.046,.044,.135,OL if k%2 else TN,.006); cyl(b-s*.027,b+s*.027,.022,.022,ST); box(frame((b+e)/2,e-b,f),.042,.036,.12,ST,.006,taper=.35)
        else: # left: glove with a cutting torch strapped above it
            c=wr+u*.055; box(frame(c,u,f),.115,.075,.11,DK,.014); box(frame(c+f*.042,u,f),.105,.016,.09,GY,.004)
            for i in range(4):
                k0=c+s*((i-1.5)*.029)+u*.066; box(frame(k0+f*.012,u,f),.026,.040,.050,GY,.006); box(frame(k0-f*.026+u*.004,u,f),.025,.050,.036,DK,.006); box(frame(k0-f*.048-u*.03,u,f),.024,.024,.05,GY,.005)
            box(frame(c-s*sg*.066-f*.02+u*.02,u,f),.03,.034,.08,GY,.008)
            a=fa.pt(.35,60,.055); b=fa.pt(1.25,60,.050); cyl(a,b,.026,.022,ST); cyl(b,b+u*.05,.018,.010,RS); cyl(b+u*.048,b+u*.056,.009,.009,H); tube([a,a-u*.05+f*.05,el+f*.17+V((0,0,.08)),sh+f*.18+V((0,0,.02)),T.pt(.85,60 if 0 else 20,.08)],.012,RB)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); on('Thigh'+sd,hp); lf=V(P.get('lf'+sd,fw)); ball(hp,.13,DK)
        tl=Part(hp,kn,lf,[(0,.125,.135),(.4,.145,.15),(1,.10,.105)],3.2); tl.shell(DK); on('PlateThigh'+sd,hp); slab(tl,TN if sg>0 else GY,14,166,.14,.80,.004,.022,na=26); on('Thigh'+sd,hp); slab(tl,RS if sg>0 else OL,172,368,.18,.80,.002,.016,0,na=26)
        ball(kn,.10,DK); cyl(kn-tl.s*.125,kn+tl.s*.125,.055,.055,ST); kc=kn+tl.f*.10; box(frame(kc,-tl.u,tl.f),.17,.05,.19,OL if sg>0 else TN,.012); 
        for q in((-.06,.07),(.06,.07),(-.06,-.07),(.06,-.07)): p=kc+tl.s*q[0]-tl.u*q[1]+tl.f*.024; cyl(p,p+tl.f*.012,.010,.009,ST,n=6,bev=.001)
        on('Shin'+sd,kn)
        sl=Part(kn,an,lf,[(0,.10,.105),(.3,.135,.145),(.85,.115,.12),(1,.115,.12)],3.4); sl.shell(DK); on('PlateShin'+sd,kn); slab(sl,OL if sg<0 else GY,12,168,.16,.98,.004,.024,na=26); on('Shin'+sd,kn); slab(sl,TN if sg<0 else OL,174,366,.16,.98,.002,.018,0,na=26)
        on('Thigh'+sd,hp)
        for q in(8,172): p0=tl.pt(.55,q,.035); p1=sl.pt(.45,q,.040); m_=p0.lerp(p1,.72); cyl(p0,m_,.022,.022,RS)
        on('Shin'+sd,kn)
        for q in(8,172): p0=tl.pt(.55,q,.035); p1=sl.pt(.45,q,.040); m_=p0.lerp(p1,.6); cyl(m_,p1,.012,.012,ST)
        on('Foot'+sd,an); fz=V(P.get('toe'+sd,fw)); M=frame(an+fz*.06+V((0,0,-.055)),(0,0,1),fz); box(M,.27,.42,.13,GY,.014,taper=.86); box(M@Matrix.Translation((0,.17,-.01)),.28,.10,.12,RS,.01); box(M@Matrix.Translation((0,0,-.07)),.29,.44,.03,DK,.004)
    on('Back',P['hip'])
    # back: the salt tank, taller than the shoulders
    bk=-T.f; c=T.A+T.u*T.L*.70+bk*.36
    for sg in(1,-1):
        a=c+T.s*sg*.135-T.u*.30; b=c+T.s*sg*.135+T.u*.34; cyl(a,b,.118,.118,G); 
        for i in range(8): p=a+T.u*(.01+.080*i); cyl(p,p+T.u*.050,.126,.126,GY if i%2 else RS)
        cyl(b,b+T.u*.05,.10,.05,ST); tube([b+T.u*.03,b+T.u*.16+T.f*.04,b+T.u*.10+T.f*.22+T.s*sg*.06,T.pt(.93,60 if sg>0 else 120,.03)],.020,RB); cyl(b+T.s*sg*.06,b+T.s*sg*.06+T.u*.20,.022,.028,RS,cap=False)
    on('Lamp',P['shL'])
    # work lamp on the left shoulder
    p=V(P['shL'])+V((.02,-.06,.17)); cyl(p+V((0,.06,0)),p-V((0,.05,0)),.045,.065,GY); cyl(p-V((0,.05,0)),p-V((0,.056,0)),.056,.056,LM); tube([p+V((0,.06,0)),p+V((-.06,.12,.02)),p+V((-.12,.14,-.08))],.008,RB)

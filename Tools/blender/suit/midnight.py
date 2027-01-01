"""The hundred and first: the piece that isn't in a case. Nine metres of it, and Casimir Dray inside. No legs, because it never means to
stand anywhere: a skirt of ten long blades where they'd be, four arms, a blank face as tall as a door under a crown, and two shutters on
its chest with everything he took burning behind them. Faces -y; its middle is at z = 6."""
from suitlib import *
def build():
    W=mat('plate',(.045,.050,.062),.30,.75,wear=.7,scale=1.4,coat=.3); K=mat('black',(.012,.013,.016),.6,.4,wear=.4,scale=2.5); C=mat('worn',(.52,.44,.32),.24,1,scale=2,bump=.05); U=mat('hull',(.10,.115,.14),.46,.5,wear=.7,scale=1.6)
    G=mat('glow',(.5,.8,1),.5,0,(.4,.75,1),5); H=mat('hot',(.6,.9,1),.5,0,(.5,.85,1),16); fw=V((0,-1,0)); X,Y,Z=V((1,0,0)),V((0,1,0)),V((0,0,1)); F=dict(na=16,nt=12,bev=.015)
    def rib(pts,r0,r1,m=W,n=10):
        for i,(a,b) in enumerate(zip(pts,pts[1:])): t=i/(len(pts)-1); q=(i+1)/(len(pts)-1); cyl(V(a),V(b),r0+(r1-r0)*t,r0+(r1-r0)*q,m,n,0)
    def leaf(o,d,w,n,L,b,m,edge=C,th=.05):
        """a long blade from o along d, w its width's way"""
        d,w,n=V(d).normalized(),V(w).normalized(),V(n).normalized(); poly([o-w*b*.35,o+d*L*.22-w*b*.9,o+d*L*.55-w*b*1.0,o+d*L*.82-w*b*.55,o+d*L,o+d*L*.80+w*b*.45,o+d*L*.50+w*b*.80,o+d*L*.2+w*b*.75,o+w*b*.35],th,m,n,.012)
        poly([o+d*L*.20-w*b*.98,o+d*L*.55-w*b*1.10,o+d*L*.83-w*b*.64,o+d*L*1.01,o+d*L*.82-w*b*.44,o+d*L*.55-w*b*.88,o+d*L*.22-w*b*.78],th*1.35,edge,n,.004); poly([o+d*L*.06-w*.022,o+d*L*.70-w*.008,o+d*L*.70+w*.008,o+d*L*.06+w*.022],th*1.5,G,n,0)
    on('Core',(0,0,6))
    T=Part((0,.10,3.9),(0,0,8.6),fw,[(0,.55,.50),(.10,.62,.55),(.28,.46,.42),(.42,.66,.56),(.62,1.25,.95,0,.05),(.80,1.55,1.05),(.93,1.10,.78),(1,.42,.40)],2.3)
    core=Part((0,.10,3.9),(0,0,8.6),fw,[(0,.46,.42),(.28,.34,.30),(.42,.46,.40),(.62,.86,.60),(.80,1.05,.66),(.93,.85,.55),(1,.36,.34)],2.2); core.shell(K,0,nt=30,na=48)
    # the back: overlapping plates like a beetle's, and a spine
    for i in range(6): T.plate(W if i%2==0 else U,196+3*i,344-3*i,.40+.085*i,.50+.085*i,d=.05-.004*i,th=.05,bulge=.02,**F)
    for i in range(11): p=T.pt(.06+.085*i,270,.10); box(frame(p,T.u,-T.f),.20,.26,.17,C if i%3==0 else K,.03); cyl(p-T.f*.10,p-T.f*.24,.055,.02,C,8)
    # ribs round from the spine to the shutters, with light between
    for sg in(1,-1):
        for i in range(5):
            t=.44+.095*i; rib([T.pt(t+.035*math.sin(R(k*22)),270-sg*(30+k*21),.05+.05*math.sin(math.pi*(i+1)/6)) for k in range(6)],.075,.045,W if i%2==0 else C)
        rib([T.pt(.915,90-sg*6,.06),T.pt(.925,90-sg*40,.10),T.pt(.91,90-sg*80,.12)],.06,.10,C); T.plate(U,(8 if sg>0 else 126),(54 if sg>0 else 172),.905,1.0,d=.02,th=.05,**F)
        # thrusters on its shoulder blades, and hoses down into them
        for k in(0,1): a=T.pt(.74-.13*k,270-sg*42,.10); d=(-Z*.9-T.f*.30+X*sg*.15).normalized(); cyl(a-d*.35,a+d*.35,.20,.25,W,20); cyl(a+d*.35,a+d*.60,.20,.28,C,20,cap=False); cyl(a+d*.38,a+d*.42,.21,.21,H,18,0); rib([a-d*.35,a-d*.55-T.f*.05,T.pt(.94,270-sg*24,.08)],.05,.05,K,8)
    T.plate(C,0,360,.385,.415,d=.03,th=.05,na=44,nt=1,bev=.006); T.plate(C,0,360,.075,.11,d=.03,th=.06,na=44,nt=1,bev=.006)
    for i in range(5): T.plate(K if i%2 else U,-30,210,.13+.05*i,.17+.05*i,d=.015,th=.05,na=32,nt=2,bev=.008)
    # the cell he made out of three: a lantern in a cage
    on('Cell',T.pt(.70,90,-.30)); c=T.pt(.70,90,-.26); cyl(c-Z*.72,c+Z*.72,.26,.26,G,20); ball(c,.42,H,(1,1,1.15))
    for a in range(8): d=X*math.cos(R(45*a))+Y*math.sin(R(45*a)); rib([c-Z*.80+d*.22,c-Z*.45+d*.44,c+d*.52,c+Z*.45+d*.44,c+Z*.80+d*.22],.035,.035,C,8)
    # shutters: five slats each, hinged at the side of the chest
    for sd,sg in(('L',1),('R',-1)):
        on('Door'+sd,T.pt(.70,90-sg*70,.04))
        for i in range(5):
            lo=.49+.082*i; a0,a1=(24,89.2) if sg>0 else (90.8,156); T.plate(W if i%2==0 else U,a0,a1,lambda v,lo=lo,sg=sg:lo+.03*(v if sg<0 else 1-v),lambda v,lo=lo,sg=sg:lo+.074+.03*(v if sg<0 else 1-v),d=.10,th=.05,bulge=.02,na=14,nt=6,bev=.012); T.plate(C,a0+2,a1-1,lambda v,lo=lo,sg=sg:lo-.006+.03*(v if sg<0 else 1-v),lambda v,lo=lo,sg=sg:lo+.004+.03*(v if sg<0 else 1-v),d=.10,th=.045,na=14,nt=1,bev=.003)
        for t in(.52,.70,.86): p=T.pt(t,90-sg*68,.08); cyl(p-T.u*.09,p+T.u*.09,.07,.07,K,12)
    # ---- the head: one tall blank plate, a row of lights down the middle of it, and the crown
    on('Head',(0,-.02,8.55)); hd=V((0,-.10,9.35)); Part((0,0,8.45),(0,-.05,9.0),fw,[(0,.26,.26),(1,.22,.24)]).shell(K); [cyl(V((s*.17,.10,8.45)),V((s*.13,.14,9.05)),.045,.045,C,8) for s in(1,-1)]
    HP=Part(hd-Z*.80,hd+Z*.72,fw,[(0,.10,.22,0,.24),(.10,.24,.40,0,.14),(.30,.38,.56,0,.05),(.52,.46,.64,0,-.02),(.72,.45,.64,0,-.06),(.88,.34,.52,0,-.12),(.97,.18,.32,0,-.16),(1,.06,.14,0,-.18)],2.1); HP.shell(K,-.03,nt=26,na=44)
    HP.plate(W,8,89.4,lambda v:.01+.12*abs(2*v-1),lambda v:.93-.16*(1-v),d=.03,th=.06,na=20,nt=22,bev=.012); HP.plate(W,90.6,172,lambda v:.01+.12*abs(2*v-1),lambda v:.93-.16*v,d=.03,th=.06,na=20,nt=22,bev=.012); HP.plate(U,178,362,.30,.95,d=.01,th=.05,**F)
    for i in range(8): a=90; p=HP.pt(.16+.095*i if i<4 else .20+.095*i,a,.10); o=(p-hd).normalized(); cyl(p-o*.03,p+o*.014,.040-.003*abs(i-3.5),.040-.003*abs(i-3.5),H,10,0)
    for sg in(1,-1): poly([HP.pt(.60,90-sg*14,.11),HP.pt(.655,90-sg*50,.10),HP.pt(.63,90-sg*54,.10),HP.pt(.585,90-sg*16,.11)],.02,H,-Y,0)
    for i in range(9):
        a=R(-8+24.5*i); d=(X*math.cos(a)*.62+Z*(.62+.55*max(0,math.sin(a)))+Y*(.42-.12*math.sin(a))).normalized(); o=hd+Z*.34+Y*.20+X*math.cos(a)*.34+Z*.20*math.sin(a); leaf(o,d,d.cross(Y).normalized(),Y,.80+.75*max(0,math.sin(a)),.085,W if i%2==0 else C,C,.030)
    # ---- shoulders and arms: two that cut, two that burn
    for n,sg,sh,el,wr in((1,1,(1.55,.10,7.95),(3.25,.75,8.55),(4.35,-1.55,7.05)),(2,-1,(-1.55,.10,7.95),(-3.25,.75,8.55),(-4.35,-1.55,7.05)),(3,1,(1.15,.05,6.55),(2.55,.65,5.55),(2.75,-1.45,5.15)),(4,-1,(-1.15,.05,6.55),(-2.55,.65,5.55),(-2.75,-1.45,5.15))):
        sh,el,wr=V(sh),V(el),V(wr); big=1 if n<3 else .74; q=str(n); u=(el-sh).normalized(); f=(wr-el).normalized(); s=u.cross(f).normalized()
        on('Upper'+q,sh); ball(sh,.40*big,K); ball(sh,.31*big,C,(1.35,1.1,1.1)); ua=Part(sh,el,-Y,[(0,.20*big,.22*big),(.4,.17*big,.19*big),(1,.14*big,.16*big)]); ua.shell(K)
        for a in(45,135,225,315): cyl(ua.pt(.10,a,.05),ua.pt(.95,a,.03),.045*big,.035*big,W,8,0)
        if n<3:        # three hoods laid one over another
            for k in range(3): o=sh+u*(.10+.34*k)+Z*(.10); hp=Part(o-Y*.62*(1-.16*k),o+Y*.62*(1-.16*k),Z,[(0,.30,.26),(.5,.46-.05*k,.42-.05*k),(1,.30,.26)],2.1); hp.plate(W if k!=1 else U,10,170,.0,1.0,d=.03*k*0,th=.06,**F); hp.plate(C,6,14,.02,.98,d=.0,th=.075,na=3,nt=12,bev=.004); hp.plate(C,166,174,.02,.98,d=.0,th=.075,na=3,nt=12,bev=.004)
        else: ua.plate(W,20,160,.05,.70,d=.06,th=.05,bulge=.03,**F)
        on('Fore'+q,el); ball(el,.24*big,K); cyl(el-s*.30*big,el+s*.30*big,.17*big,.17*big,C,20); fa=Part(el,wr,Z,[(0,.17*big,.19*big),(.25,.26*big,.30*big),(.6,.22*big,.24*big),(1,.15*big,.15*big)],2.3); fa.shell(K)
        fa.plate(W,15,165,lambda v:.02+.10*abs(2*v-1),.94,d=.03,th=.06,bulge=.03,**F); fa.plate(U,195,345,.12,.90,d=.02,th=.05,**F); fa.plate(G,171,177,.12,.86,d=.02,th=.03,na=1,nt=8,bev=0); fa.plate(G,3,9,.12,.86,d=.02,th=.03,na=1,nt=8,bev=0); poly([el+Z*.12-f*.05,el+Z*.16-f*.75*big,el-Z*.10-f*.05],.09,W,s,.02)
        on('Hand'+q,wr); ball(wr,.17*big,C)
        if n<3:        # three hooked fingers and a thumb, each as long as you are
            for k in range(4):
                a=(k-1)*.42 if k<3 else 0; side=s*math.sin(a)+Z.cross(s).normalized()*0; d0=(f*math.cos(a)+s*math.sin(a)).normalized(); dn=-Z if k<3 else Z*.35; o=wr+d0*.12+(V((0,0,0)) if k<3 else -Z*.26); m=o+d0*.62+(Z*.10 if k<3 else -Z*.20); rib([o,m],.095,.075,W); ball(m,.10,C); tip=m+d0*(.62 if k<3 else .5)+(-Z*.62 if k<3 else -Z*.05); leaf(m,(tip-m),s.cross(tip-m) if k<3 else s,s,1.15 if k<3 else .8,.12,U,C,.045)
        else:          # a lamp with petals
            cyl(wr,wr+f*.55,.20,.26,K,20); cyl(wr+f*.55,wr+f*.60,.21,.21,H,20,0); 
            for k in range(6): a=R(60*k); r=s*math.cos(a)+f.cross(s).normalized()*math.sin(a); leaf(wr+f*.30+r*.24,(f*1.0+r*.34),f.cross(r),r,.78,.13,W if k%2 else C,C,.03)
    # ---- where legs would be: a collar of jets, and ten blades
    on('Core'); cyl(V((0,.10,3.95)),V((0,.10,3.60)),.52,.40,K,28); cyl(V((0,.10,3.60)),V((0,.10,3.42)),.34,.42,C,28,cap=False); cyl(V((0,.10,3.57)),V((0,.10,3.53)),.33,.33,H,24,0)
    for i in range(10):
        a=R(36*i+18); r=X*math.cos(a)+Y*math.sin(a); o=V((0,.10,4.05))+r*.62; on('Veil'+str(i),o); ball(o,.10,C); leaf(o,(-Z+r*.20),r.cross(Z),r,3.55 if i%2 else 3.05,.31,W if i%2 else U,C,.05); poly([o+r*.03+Z*.16-r.cross(Z)*.20,o+r*.05-Z*.62-r.cross(Z)*.10,o+r*.05-Z*.62+r.cross(Z)*.10,o+r*.03+Z*.16+r.cross(Z)*.20],.07,C,r,.01)

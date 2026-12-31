"""The Hollow: the other man's suit, built from the drawings you left in the mine by somebody who thought you'd put too much on them.
No plates where a rib will do, so you can see the cell burning inside it. A blank face with a row of holes. Long hooked blades.
Same bones as the Saltfire."""
from suitlib import *
import saltfire
def build(P):
    mat('white',(.115,.120,.132),.34,.70,wear=.9,scale=9,coat=.2); mat('char',(.012,.012,.014),.62,.4,wear=.5,scale=9); mat('copper',(.46,.40,.31),.26,1,scale=9,bump=.05); mat('under',(.006,.006,.007),.8,.1,bump=.3,scale=60)
    saltfire.mats(); W,K,C,U,G,H,VZ,S=(getattr(saltfire,k) for k in('W','K','C','U','G','H','VZ','S')); fw=V((0,-1,0)); F=dict(na=7,nt=6,bev=.003)
    def rib(pts,r0,r1,m=W,n=8):
        """a bent bar, thick at one end"""
        for i,(a,b) in enumerate(zip(pts,pts[1:])):
            t=i/(len(pts)-1); u=(i+1)/(len(pts)-1); cyl(a,b,r0+(r1-r0)*t,r0+(r1-r0)*u,m,n,0)
    on('Chest',V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16)
    T=Part(P['hip'],P['neck'],fw,[(0,.128,.092),(.12,.136,.098),(.30,.104,.080),(.45,.124,.092),(.62,.178,.128,0,.004),(.80,.206,.132),(.92,.156,.100),(1,.066,.066)],2.4)
    core=Part(P['hip'],P['neck'],fw,[(0,.110,.076),(.12,.114,.078),(.30,.074,.056),(.45,.080,.056),(.62,.104,.066),(.80,.128,.078),(.92,.120,.078),(1,.060,.060)],2.2); core.shell(U,0,t0=.10,nt=24,na=36); on('Hips',P['hip']); core.shell(U,0,t1=.24,nt=10,na=36); on('Chest')
    # what burns in there, seen between the ribs
    for sg in(1,-1):
        a=core.pt(.48,90-sg*34,.006); b=core.pt(.80,90-sg*30,.006); cyl(a,b,.013,.016,G,8,0)
        for i in range(6):
            t=.44+.070*i; w=.018+.012*math.sin(math.pi*(i+1)/7); arc=[T.pt(t+.050*math.sin(R(k*25)),270-sg*(14+k*25),w) for k in range(7)]; rib(arc,.017,.0075,W if i%2==0 else K)
        # collar bones, and a strap of plate over each shoulder blade
        rib([T.pt(.90,90-sg*8,.020),T.pt(.90,90-sg*45,.030),T.pt(.90,90-sg*80,.034)],.012,.018,C); T.plate(W,(270-sg*62 if sg>0 else 270+8),(270-8 if sg>0 else 270+62),.60,.88,d=.012,th=.012,**F)
    rib([T.pt(.46,90,.020),T.pt(.62,90,.028),T.pt(.78,90,.026),T.pt(.90,90,.020)],.010,.016,C)
    for i in range(7): on('Chest'); cyl(core.pt(.17+.04*i,270,.016)-T.s*.030,core.pt(.17+.04*i,270,.016)+T.s*.030,.015,.015,K,8,0)
    for i in range(3): T.plate(K,30,150,.185+.055*i,.215+.055*i,d=-.008,th=.012,na=14,nt=1,bev=.002)
    on('Hips'); T.plate(W,lambda w:66+18*w,lambda w:114-18*w,-.12,.10,d=.014,th=.014,**F); T.plate(C,28,152,.112,.124,d=.010,th=.012,na=16,nt=1,bev=0)
    for sg in(1,-1): rib([T.pt(.11,90-sg*62,.014),T.pt(.02,90-sg*80,.030),T.pt(-.02,90-sg*112,.034),T.pt(.04,90-sg*150,.022)],.016,.012,W)
    # ---- the face: one smooth plate from brow to chin, and nothing on it but a row of holes
    nk=V(P['neck']); hd=V(P['head']); hf=V(P.get('face',(0,-1,0))); up=V(P.get('hup',(0,0,1))).normalized()
    on('Head',nk); Part(nk-up*.03,hd-up*.03,hf,[(0,.050,.052),(1,.046,.050)]).shell(U)
    for e in(1,-1): cyl(nk+V((e*.045,.030,-.030)),hd-up*.070+V((e*.036,.040,0)),.010,.010,C,8)
    HP=Part(hd-up*.150,hd+up*.128,hf,[(0,.020,.040,0,.050),(.10,.044,.074,0,.030),(.30,.070,.104,0,.010),(.52,.084,.120,0,-.004),(.72,.082,.120,0,-.012),(.88,.062,.098,0,-.022),(.97,.034,.060,0,-.030),(1,.012,.030,0,-.034)],2.1); HP.shell(U,-.006,nt=26,na=40)
    HP.plate(W,8,172,lambda v:.01+.10*abs(2*v-1),lambda v:.90-.16*abs(2*v-1),d=.004,th=.013,na=36,nt=22,bev=.003); HP.plate(K,178,362,.34,.94,d=.002,th=.010,**F); HP.plate(VZ,20,160,.555,.605,d=.012,th=.010,na=28,nt=1,bev=.002)
    for i in range(9):
        a=34+14*i; c=HP.pt(.58,a,.022); o=(c-(hd+up*.01)).normalized(); cyl(c-o*.006,c+o*.004,.0075,.0075,G,8,0)
    rib([HP.pt(.90,90,.018),HP.pt(.99,90,.020)-hf*.02,HP.pt(.94,270,.018),HP.pt(.70,270,.022),HP.pt(.42,270,.022)],.010,.014,C)
    for sd,sg in(('L',1),('R',-1)):
        sh,el,wr=V(P['sh'+sd]),V(P['el'+sd]),V(P['wr'+sd]); af=V(P.get('af'+sd,(0,-1,0)))
        # arms: two bones and a cable, a blade of plate down the outside
        on('UpperArm'+sd,sh); ball(sh,.062,U); ball(sh,.050,C,(1.25,1.02,1.02)); ua=Part(sh,el,af,[(0,.044,.046),(.4,.038,.042),(1,.036,.038)]); ua.shell(U)
        for e in(1,-1): cyl(ua.pt(.12,90*e,.016),ua.pt(.94,90*e,.010),.011,.009,W,8,0)
        ua.plate(W,(-40 if sg<0 else 140),(40 if sg<0 else 220),lambda v:.16+.10*abs(2*v-1),lambda v:.90-.12*abs(2*v-1),d=.018,th=.012,**F)
        on('ForeArm'+sd,el); ball(el,.044,U); ax=ua.s; cyl(el-ax*.056,el+ax*.056,.030,.030,K,12); cyl(el-ax*.062,el+ax*.062,.014,.014,C,8)
        fa=Part(el,wr,af,[(0,.038,.040),(.25,.044,.046),(.6,.040,.042),(1,.036,.036)],2.4); fa.shell(U); cyl(fa.pt(.08,270,.012),fa.pt(.92,270,.008),.012,.009,W,8,0); cyl(fa.pt(.10,90,.008),fa.pt(.90,90,.006),.006,.006,G,6,0)
        fa.plate(W,(-62 if sg<0 else 118),(62 if sg<0 else 242),lambda v:.04+.06*abs(2*v-1),lambda v:.98-.10*abs(2*v-1),d=.022,th=.013,**F); p=fa.pt(.02,0 if sg<0 else 180,.030); q0=p-fa.u*.085; poly([p-fa.f*.022,p+fa.f*.022,q0],.010,C,fa.s,0)
        u=fa.u; M=lambda o,x=u,y=af:frame(o,x,y); hs=fa.s; hf_=fa.f; c=wr+u*.050; box(M(c),.072,.034,.080,K,.005)
        for i in range(4):
            o=(i-1.5)*.0195; k0=c+hs*o+u*.050; box(M(k0+hf_*.009),.0150,.024,.040,W,.003); box(M(k0+hf_*-.016+u*.006),.0140,.032,.022,K,.003); box(M(k0+hf_*-.032-u*.024),.0130,.014,.044,W,.003); 
        th=c-hs*sg*.042-hf_*.010; box(M(th+u*.01),.018,.020,.054,K,.004); box(M(th+u*.034-hf_*.022+hs*sg*.015),.028,.016,.018,W,.003)
        # shoulders: three hoops, one over the other, open between
        on('Shoulder'+sd,sh); q=lambda a,y,z:sh+V((sg*a,y,z))
        for i,(a,w,h,d) in enumerate(((-.030,.062,.120,.088),(.030,.082,.108,.106),(.080,.078,.070,.100))): rib([q(a,-d,-.030-.02*i),q(a+.010,-d*.72,h*.72),q(a+.004,0,h),q(a+.010,d*.72,h*.72),q(a,d,-.030-.02*i)],.013,.013,W if i!=1 else C)
        poly([q(-.050,-.040,.122),q(.120,-.012,.070),q(.200,0,.026),q(.120,.012,.070),q(-.050,.040,.122)],.012,W,V((-.35*-sg*-1,0,1)),.003)
        hp,kn,an=V(P['hp'+sd]),V(P['kn'+sd]),V(P['an'+sd]); lf=V(P.get('lf'+sd,(0,-1,0)))
        on('Thigh'+sd,hp); ball(hp,.074,U); ball(hp,.052,C,(1.5,1,1)); tl=Part(hp,kn,lf,[(0,.062,.068),(.25,.060,.068),(.7,.048,.052),(1,.044,.046)],2.3); tl.shell(U)
        for a in(20,90,160,270): cyl(tl.pt(.10,a,.016),tl.pt(.93,a,.010),.012,.010,W if a!=90 else C,8,0)
        tl.plate(W,48,132,lambda v:.10+.12*abs(2*v-1),lambda v:.72-.16*abs(2*v-1),d=.026,th=.013,**F); tl.plate(W,(-34 if sg<0 else 146),(34 if sg<0 else 214),.22,.80,d=.024,th=.012,**F)
        on('Shin'+sd,kn); ball(kn,.050,U); cyl(kn-tl.s*.064,kn+tl.s*.064,.034,.034,K,12); cyl(kn-tl.s*.072,kn+tl.s*.072,.016,.016,C,8); kc=kn+tl.f*.050; poly([kc+tl.u*.110+tl.f*.02,kc+tl.s*.034,kc-tl.u*.070,kc-tl.s*.034],.014,W,tl.f,.003)
        sl=Part(kn,an,lf,[(0,.044,.048),(.25,.050,.062,0,-.012),(.55,.046,.056,0,-.010),(.9,.040,.044),(1,.040,.044)],2.4); sl.shell(U); cyl(sl.pt(.06,90,.014),sl.pt(.97,90,.012),.013,.010,W,8,0)
        for a in(0,180): sl.plate(W,a-38,a+38,lambda v:.12+.08*abs(2*v-1),lambda v:.94-.10*abs(2*v-1),d=.018,th=.012,**F)
        qv=sl.pt(.34,270,.010); d=(sl.u*.97-sl.f*.20).normalized(); cyl(qv-d*.05,qv+d*.150,.036,.026,K,12); cyl(qv+d*.150,qv+d*.156,.022,.022,H,12,0); cyl(qv+d*.02,qv+d*.045,.040,.038,C,12)
        # feet: a split toe and a spur
        on('Foot'+sd,an); td=V(P.get('toe'+sd,(0,-1,-.05))).normalized(); ss=sl.s; base=an+sl.u*.086; ball(an,.040,U); cyl(an-ss*.046,an+ss*.046,.024,.024,C,10); cyl(an,base,.030,.036,K,12); box(frame(base+td*.02,-sl.u,td),.082,.165,.050,K,.006); BT=Part(an-td*.03+sl.u*.02,base+td*.15,-sl.u,[(0,.040,.030),(1,.050,.022)],2.4); BT.plate(W,20,160,0,1,d=.004,th=.014,**F); 
        for e in(1,-1): poly([base+td*.08+ss*e*.008-sl.u*.012,base+td*.08+ss*e*.052-sl.u*.012,base+td*.235+ss*e*.048+sl.u*.018,base+td*.250+ss*e*.018+sl.u*.020],.036,W,sl.u,.005)
        poly([base-td*.040-ss*.014,base-td*.040+ss*.014,base-td*.150+sl.u*.018],.020,W,sl.u,.003)
    # ---- the shield: five hooked slats
    el,wr=V(P['elL']),V(P['wrL']); u=(el-wr).normalized(); ax=V((1,0,0)); sh=u.cross(ax).normalized(); mid=(el+wr)/2+ax*.100; on('ForeArmL'); cyl(mid-ax*.045,mid+ax*.014,.024,.021,K,12); cyl(mid+ax*.014,mid+ax*.021,.011,.010,C,8)
    for i in range(5):
        on('Fan'+str(i),mid); r=lambda d,rad,i=i:mid+ax*(.004*i-.008)+(u*math.cos(R(72*i+d))+sh*math.sin(R(72*i+d)))*rad
        poly([r(-50,.04),r(-30,.36),r(-20,.58),r(10,.66),r(20,.52),r(34,.36),r(50,.04)],.010,W if i%2==0 else K,ax,.003); poly([r(-6,.16),r(-5,.50),r(1,.50),r(2,.16)],.014,C,ax,0)
    # ---- the cell, held in five claws on its back and burning in the open
    ub=T.u; bk=-T.f; cc=T.A+T.u*(T.L*.70)+bk*.158; on('Chest'); cyl(cc-ub*.150,cc+ub*.150,.054,.054,G,14); 
    for z in(-.165,.165): cyl(cc+ub*(z-.018),cc+ub*(z+.018),.066,.060,K,14)
    for a in range(5): d=(T.s*math.cos(R(36*a+18))+bk*math.sin(R(36*a+18))); rib([cc-ub*.20+d*.040,cc-ub*.12+d*.082,cc+d*.088,cc+ub*.12+d*.082,cc+ub*.20+d*.040],.010,.007,W)
    for sg in(1,-1):
        on('Chest'); a=cc+T.s*sg*.075-ub*.205; cyl(a+ub*.03,a-ub*.05,.026,.036,K,12); cyl(a-ub*.051,a-ub*.056,.030,.030,H,12,0)
        # ---- the wings: long arms, and six hooked blades that never quite touch
        sd='L' if sg>0 else 'R'; root=cc+T.s*sg*.115+ub*.10; W0=V(P['wing'+sd]).normalized(); nrm=V(P.get('wn',(0,1,.1))).normalized(); ch=nrm.cross(W0).normalized(); ch=ch if ch.z<0 else -ch
        cyl(root-T.s*sg*.06,root+W0*.05,.034,.030,K,12); ball(root+W0*.05,.036,C)
        on('Wing'+sd,root); ep=root+W0*.66-ch*.05; mid_=root+W0*.34-ch*.075; cyl(root+W0*.03,mid_,.022,.018,W,10); cyl(mid_,ep,.018,.011,W,10); ball(mid_,.026,C)
        for i in range(6):
            f=i/5; ro=root+(ep-root)*(.08+.90*f)-ch*.075*math.sin(math.pi*(.08+.86*f))+nrm*(.009*i); d=(W0*(.06+.84*f)+ch*(1.04-.46*f)).normalized(); L=.84+.66*f; w=d.cross(nrm).normalized(); w=w if w.dot(ch)>0 else -w; b0=.040; on('Blade'+sd+str(i),ro)
            poly([ro-w*b0*.6,ro+d*L*.35-w*b0*1.10,ro+d*L*.72-w*b0*.70,ro+d*L+w*b0*1.30,ro+d*L*.80+w*b0*.55,ro+d*L*.45+w*b0*.50,ro+w*b0*.6],.008,W if i%2==0 else K,nrm,.002); poly([ro+d*L*.06-w*.006,ro+d*L*.70-w*b0*.30,ro+d*L*.70-w*b0*.05,ro+d*L*.06+w*.006],.013,C,nrm,0)

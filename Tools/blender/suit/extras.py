"""Parts you can bolt onto a suit, on the same bones: a second pair of salt cells for the hips, missile racks for the
shoulders, thick plates for the chest and thighs, and burners for the calves. python3 export.py OUT --extras"""
from suitlib import *
import saltfire

def build(P):
    saltfire.mats(); W,K,C,U,G,H=(getattr(saltfire,k) for k in("W","K","C","U","G","H")); PIVOT['Chest']=V(P['hip'])+(V(P['neck'])-V(P['hip']))*.16
    for sg in(1,-1):
        sd='L' if sg>0 else 'R'; x=lambda a,b,c: V((sg*a,b,c))
        # ---- a salt cell on each hip, in a cage, with a copper pipe up to the back
        on('Cell'+sd,P['hp'+sd]); a=x(.232,.030,.640); b=x(.222,.022,.850); u=(b-a).normalized(); cyl(a,b,.034,.034,G,28)
        for i in range(7): p=a+(b-a)*(.02+.155*i); cyl(p,p+u*.013,.043,.043,K,28)
        cyl(a-u*.050,a,.020,.041,K); cyl(a-u*.060,a-u*.048,.012,.022,C); cyl(b,b+u*.030,.041,.034,K); cyl(b+u*.030,b+u*.052,.026,.018,C)
        for ang in(20,110,200,290):
            o=V((math.cos(R(ang))*.045,math.sin(R(ang))*.045,0)); cyl(a+o-u*.012,b+o+u*.012,.0055,.0055,W,10)
        box(frame(x(.196,.022,.800),(0,0,1),(sg,0,0)),.060,.045,.050,K,.006); box(frame(x(.198,.024,.690),(0,0,1),(sg,0,0)),.060,.040,.040,K,.006); poly([x(.272,-.012,.700),x(.272,.060,.700),x(.268,.052,.800),x(.268,-.002,.800)],.006,W,(sg,0,.02),.002)
        tube([b+u*.045,x(.215,.075,.915),x(.170,.130,.950),x(.120,.150,.960)],.009,C)
        # ---- six missiles over each shoulder, tipped down at the back
        sh=V(P['sh'+sd]); on('Rack'+sd,sh); fw=V((0,-1,.10)).normalized(); up=V((sg*.10,.10,1)).normalized(); rt=fw.cross(up).normalized(); up=rt.cross(fw).normalized(); c=sh+x(.055,.030,.205); M=frame(c,fw,up)
        box(M,.150,.108,.240,K,.010); box(frame(c+up*.057,fw,up),.156,.010,.216,W,.004); box(frame(c-up*.055,fw,up),.120,.012,.200,U,.003)
        for e in(-1,1): box(frame(c+rt*e*.077-fw*.004,fw,up),.010,.092,.190,W,.004); cyl(c+rt*e*.080-up*.030-fw*.02,c+rt*e*.090-up*.030-fw*.02,.018,.016,C,16)
        for i in range(3):
            for j in range(2):
                q=c+rt*(i-1)*.045+up*(j-.5)*.046+fw*.118; cyl(q,q+fw*.012,.0205,.0190,C,18); cyl(q+fw*.002,q+fw*.013,.0165,.0165,U,18); cyl(q-fw*.01,q+fw*.030,.0125,.002,W,14); cyl(q+fw*.006,q+fw*.0135,.0135,.0135,H,14)
        for i in range(4): p=c-fw*(.05+.018*i)+up*.063; box(frame(p,fw,up),.110,.004,.006,K,0)
        cyl(sh+x(.035,.035,.080),c-up*.050,.022,.026,K,18); cyl(sh+x(.035,.035,.110),sh+x(.036,.035,.122),.030,.030,C,18); tube([c-fw*.115-up*.02,c-fw*.165-up*.05,sh+x(-.02,.115,.10),sh+x(-.06,.120,.03)],.008,C)
        # ---- burners on the calves: two bells each side, their plumbing and a heat shield
        kn,an=V(P['kn'+sd]),V(P['an'+sd]); on('Burn'+sd,kn); d=(an-kn).normalized()
        for k,(y,z) in enumerate(((.052,.40),(-.012,.375))):
            p=V((kn.x+sg*(.098-.004*k),y,z)); q=p+d*.105; cyl(p-d*.045,p,.016,.030,K,20); cyl(p,q,.030,.034,W,20); cyl(p+d*.022,p+d*.034,.0365,.0365,C,20); cyl(p+d*.066,p+d*.078,.0375,.0375,K,20); cyl(q,q+d*.058,.024,.043,C,22,cap=False); cyl(q+d*.004,q+d*.014,.022,.024,H,18); cyl(p-d*.075,p-d*.045,.008,.010,C,12)
        box(frame(V((kn.x+sg*.074,.020,.385)),d,(sg,0,0)),.120,.030,.070,K,.006); poly([V((kn.x+sg*.142,.086,.425)),V((kn.x+sg*.140,-.045,.405)),V((kn.x+sg*.140,-.040,.315)),V((kn.x+sg*.142,.020,.285)),V((kn.x+sg*.142,.080,.310))],.007,W,(sg,0,0),.002)
        tube([V((kn.x+sg*.094,.052,.475)),V((kn.x+sg*.080,.085,.500)),V((kn.x+sg*.030,.095,.505))],.007,C)
        # ---- thick plates: thighs
        hp=V(P['hp'+sd]); on('Slab'+sd,hp); n=V((sg*.30,-1,.06)).normalized(); m=lambda a,z,o=0: V((hp.x+sg*a,-.146+abs(a-.02)*.35,z))+n*o
        poly([m(-.062,.835),m(.062,.850),m(.088,.760),m(.062,.640),m(.010,.600),m(-.050,.640)],.022,W,n,.006); poly([m(-.066,.838,-.012),m(.068,.854,-.012),m(.095,.760,-.012),m(.066,.632,-.012),m(.010,.590,-.012),m(-.056,.632,-.012)],.012,K,n,.003)
        poly([m(-.040,.750,.012),m(.070,.762,.012),m(.074,.752,.012),m(-.042,.740,.012)],.006,C,n,0)
        for a,z in((-.040,.815),(.046,.826),(.052,.655),(-.036,.652)): q=m(a,z,.008); cyl(q,q+n*.010,.0085,.0070,C,12)
    # ---- and the chest: two slabs that meet at a ridge, a collar and a belt of small ones
    on('Slab',PIVOT['Chest'])
    for sg in(1,-1):
        n=V((sg*.36,-1,.16)).normalized(); m=lambda a,z,o=0: V((sg*a,-.196+a*.40+(z-1.40)*.16,z))+n*o
        poly([m(.006,1.525),m(.090,1.545),m(.185,1.480),m(.178,1.365),m(.110,1.290),m(.006,1.262)],.026,W,n,.007); poly([m(.000,1.532,-.014),m(.092,1.554,-.014),m(.194,1.485,-.014),m(.187,1.358,-.014),m(.113,1.280,-.014),m(.000,1.250,-.014)],.014,K,n,.003)
        poly([m(.030,1.470,.014),m(.165,1.452,.014),m(.164,1.440,.014),m(.030,1.456,.014)],.007,C,n,0); poly([m(.030,1.330,.014),m(.128,1.345,.014),m(.120,1.333,.014),m(.030,1.316,.014)],.007,C,n,0)
        for a,z in((.026,1.505),(.092,1.522),(.165,1.470),(.158,1.375),(.104,1.310),(.026,1.285)): q=m(a,z,.011); cyl(q,q+n*.010,.0090,.0072,C,12)
        for i in range(3):
            z=1.215-i*.052; w=.092-.010*i; k=lambda a,zz,o=0: V((sg*a,-.150+a*.42+(1.2-zz)*.03,zz))+n*o; poly([k(.004,z+.022),k(w,z+.018),k(w-.006,z-.022),k(.004,z-.026)],.016,W if i%2==0 else K,n,.004)

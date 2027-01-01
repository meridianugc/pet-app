import bpy,bmesh,math,random
from mathutils import Vector as V,Matrix,noise
R=math.radians
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def coll(): return bpy.context.scene.collection
MATS={}
def mat(name,col,rough=.4,metal=0,emit=None,es=0,wear=0,rust=0,scale=6,coat=0,bump=0):
    if name in MATS: return MATS[name]
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; n=nt.nodes; l=nt.links; b=n['Principled BSDF']
    c=(*col,1); b.inputs['Base Color'].default_value=c; b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat
    if emit: b.inputs['Emission Color'].default_value=(*emit,1); b.inputs['Emission Strength'].default_value=es
    if wear or rust or bump:
        tc=n.new('ShaderNodeTexCoord'); no=n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=9; no.inputs['Roughness'].default_value=.68
        l.new(tc.outputs['Object'],no.inputs['Vector'])
        if bump:
            bp=n.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.01; l.new(no.outputs['Fac'],bp.inputs['Height']); l.new(bp.outputs['Normal'],b.inputs['Normal'])
        rr=n.new('ShaderNodeMapRange'); rr.inputs['From Min'].default_value=.3; rr.inputs['From Max'].default_value=.7; rr.inputs['To Min'].default_value=max(.05,rough-.12); rr.inputs['To Max'].default_value=min(1,rough+.2); l.new(no.outputs['Fac'],rr.inputs['Value']); l.new(rr.outputs['Result'],b.inputs['Roughness'])
        if rust:
            cr=n.new('ShaderNodeValToRGB'); e=cr.color_ramp.elements; e[0].position=.5-rust*.2; e[0].color=c; e[1].position=.5-rust*.2+.12; e[1].color=(.20,.065,.022,1); x=e.new(.78); x.color=(.07,.03,.018,1)
            l.new(no.outputs['Fac'],cr.inputs['Fac']); l.new(cr.outputs['Color'],b.inputs['Base Color'])
        if wear:
            be=n.new('ShaderNodeBevel'); be.inputs['Radius'].default_value=.012; be.samples=4
            g=n.new('ShaderNodeNewGeometry'); d=n.new('ShaderNodeVectorMath'); d.operation='DOT_PRODUCT'; l.new(be.outputs['Normal'],d.inputs[0]); l.new(g.outputs['Normal'],d.inputs[1])
            a=n.new('ShaderNodeMath'); a.operation='SUBTRACT'; a.inputs[0].default_value=1; l.new(d.outputs['Value'],a.inputs[1])
            k=n.new('ShaderNodeMath'); k.operation='MULTIPLY'; l.new(a.outputs[0],k.inputs[0]); l.new(no.outputs['Fac'],k.inputs[1])
            mr=n.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=.02; mr.inputs['From Max'].default_value=.09; mr.inputs['To Max'].default_value=wear; l.new(k.outputs[0],mr.inputs['Value'])
            mx=n.new('ShaderNodeMix'); mx.data_type='RGBA'; l.new(mr.outputs['Result'],mx.inputs['Factor'])
            src=b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].links else None
            if src: l.new(src,mx.inputs[6])
            else: mx.inputs[6].default_value=c
            mx.inputs[7].default_value=(.42,.40,.38,1); l.new(mx.outputs[2],b.inputs['Base Color']); 
    MATS[name]=m; return m
ROOT=[None]
BONE=['Hips']; PARTS={}; PIVOT={}; OPEN=[False]; LIGHT=[False]          # LIGHT: the game's version, with far fewer triangles
def on(bone,pivot=None):
    BONE[0]=bone
    if pivot is not None: PIVOT[bone]=V(pivot)
def few(n,k,lo): return max(lo,int(round(n*k))) if LIGHT[0] else n
FLAT=[1.0]       # how much room a piece gets on the painted sheet
def lay(bm,faces,f):
    """lay faces out flat on the sheet, in meters: f(face, corner) gives the place"""
    uv=bm.loops.layers.uv.verify()
    for q in faces:
        for l in q.loops: x,y=f(q,l.vert); l[uv].uv=(x*FLAT[0],y*FLAT[0])
AT=[0]
def spot():
    """somewhere no other piece has been laid"""
    AT[0]+=1; return (AT[0]%60)*4.0,(AT[0]//60)*4.0
def flatly(bm,faces,x,y):
    ox,oy=spot(); lay(bm,faces,lambda q,v:(ox+v.co.dot(x),oy+v.co.dot(y)))
def obj(bm,m,smooth=True,bev=0,solid=0,sub=0,seg=2,name='p'):
    if LIGHT[0]: seg=1; bev=bev if bev>=.004 else 0
    me=bpy.data.meshes.new(name); bm.normal_update(); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); coll().objects.link(o); me.materials.append(m)
    if solid: s=o.modifiers.new('s','SOLIDIFY'); s.thickness=solid; s.offset=1; s.use_even_offset=True
    if bev: b=o.modifiers.new('b','BEVEL'); b.width=bev; b.segments=seg; b.limit_method='ANGLE'; b.angle_limit=R(32); b.harden_normals=False
    if sub: s=o.modifiers.new('u','SUBSURF'); s.levels=sub; s.render_levels=sub
    if smooth:
        for p in me.polygons: p.use_smooth=True
        w=o.modifiers.new('w','WEIGHTED_NORMAL'); w.keep_sharp=True
    if ROOT[0]: o.parent=ROOT[0]
    PARTS.setdefault(BONE[0],[]).append(o)
    return o
def grid(rows):
    """a curved sheet of points flattened: each row keeps its length"""
    n=len(rows[0]); c=n//2; y=0; out=[]
    for i,r in enumerate(rows):
        if i: y+=sum((r[j].co-rows[i-1][j].co).length for j in(0,c,n-1))/3
        x=[0]
        for j in range(1,n): x.append(x[-1]+(r[j].co-r[j-1].co).length)
        out.append([(q-x[-1]/2,y) for q in x])
    return out
class Part:
    """loft from A to B. secs=[(t,rx,ry,ox,oy)], ang 90=front, 0=side s, n=superellipse"""
    def __init__(s,A,B,front,secs,n=2.4):
        s.A=V(A); s.B=V(B); s.u=(s.B-s.A); s.L=s.u.length; s.u.normalize(); s.s=s.u.cross(V(front)).normalized(); s.f=s.s.cross(s.u).normalized(); s.secs=[tuple(q)+(0,)*(5-len(q)) for q in secs]; s.n=n
    def prof(s,t):
        q=s.secs
        if t<=q[0][0]: return q[0][1:]
        for a,b in zip(q,q[1:]):
            if t<=b[0]:
                k=(t-a[0])/(b[0]-a[0]); k=k*k*(3-2*k)*.6+k*.4; return [a[i]+(b[i]-a[i])*k for i in range(1,5)]
        return q[-1][1:]
    def pt(s,t,deg,d=0):
        rx,ry,ox,oy=s.prof(t); a=R(deg); c,q=math.cos(a),math.sin(a); e=2/s.n; f=lambda x:math.copysign(abs(x)**e,x)
        return s.A+s.u*(s.L*t)+s.s*(f(c)*(rx+d)+ox)+s.f*(f(q)*(ry+d)+oy)
    def shell(s,m,d=0,t0=0,t1=1,nt=24,na=40,cap=True,**k):
        nt=few(nt,.36,2); na=few(na,.34,10)
        bm=bmesh.new(); rows=[[bm.verts.new(s.pt(t0+(t1-t0)*i/nt,360*j/na,d)) for j in range(na)] for i in range(nt+1)]
        for i in range(nt):
            for j in range(na): bm.faces.new((rows[i][j],rows[i][(j+1)%na],rows[i+1][(j+1)%na],rows[i+1][j]))
        g=grid([r+r[:1] for r in rows]); ox,oy=spot(); uv=bm.loops.layers.uv.verify(); bm.faces.ensure_lookup_table()
        for i in range(nt):
            for j in range(na):
                for l in bm.faces[i*na+j].loops:
                    a,b=next((a,b) for a,b in((i,j),(i,j+1),(i+1,j+1),(i+1,j)) if rows[a][b%na] is l.vert); x,y=g[a][b]; l[uv].uv=(ox+x*FLAT[0]*.6,oy+y*FLAT[0]*.6)
        if cap:
            for r in(rows[0],rows[-1]): f=bm.faces.new(r); flatly(bm,[f],s.s*.5,s.f*.5)
        return obj(bm,m,**k)
    def plate(s,m,a0,a1,t0,t1,d=.006,th=.010,na=14,nt=10,bev=.004,bulge=0,**k):
        na=few(na,.5,2); nt=few(nt,.36,1)
        F=lambda x:x if callable(x) else (lambda v:x)
        t0,t1,a0,a1=F(t0),F(t1),F(a0),F(a1); bm=bmesh.new(); rows=[]
        for i in range(nt+1):
            w=i/nt; r=[]
            for j in range(na+1):
                v=j/na; t=t0(v)+(t1(v)-t0(v))*w; a=a0(w)+(a1(w)-a0(w))*v
                r.append(bm.verts.new(s.pt(t,a,d+th+bulge*math.sin(math.pi*v)*math.sin(math.pi*w))))
            rows.append(r)
        # inner layer for real thickness
        inn=[]
        for i in range(nt+1):
            w=i/nt; r=[]
            for j in range(na+1):
                v=j/na; t=t0(v)+(t1(v)-t0(v))*w; a=a0(w)+(a1(w)-a0(w))*v; r.append(bm.verts.new(s.pt(t,a,d-.012)))
            inn.append(r)
        g=grid(rows); ox,oy=spot(); uv=bm.loops.layers.uv.verify(); deep=abs(th+.012)
        def face(*c):
            f=bm.faces.new([q[0] for q in c])
            for l,q in zip(f.loops,c): l[uv].uv=(ox+q[1]*FLAT[0],oy+q[2]*FLAT[0])
        T_=lambda i,j:(rows[i][j],*g[i][j]); N_=lambda i,j,x,y:(inn[i][j],g[i][j][0]+x*deep,g[i][j][1]+y*deep)
        for i in range(nt):
            for j in range(na):
                face(T_(i,j),T_(i,j+1),T_(i+1,j+1),T_(i+1,j))
                if not LIGHT[0] or not OPEN[0]: bm.faces.new((inn[i][j],inn[i+1][j],inn[i+1][j+1],inn[i][j+1]))
        for j in range(na): face(T_(0,j),N_(0,j,0,-1),N_(0,j+1,0,-1),T_(0,j+1)); face(T_(nt,j),T_(nt,j+1),N_(nt,j+1,0,1),N_(nt,j,0,1))
        for i in range(nt): face(T_(i,0),T_(i+1,0),N_(i+1,0,-1,0),N_(i,0,-1,0)); face(T_(i,na),N_(i,na,1,0),N_(i+1,na,1,0),T_(i+1,na))
        return obj(bm,m,bev=bev,**k)
def frame(o,u,f):
    u=V(u).normalized(); s=u.cross(V(f)).normalized(); f=s.cross(u).normalized(); return Matrix((( s.x,f.x,u.x,o[0]),(s.y,f.y,u.y,o[1]),(s.z,f.z,u.z,o[2]),(0,0,0,1)))
def box(M,sx,sy,sz,m,bev=.004,taper=1,**k):
    bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1)
    for v in bm.verts:
        q=taper if v.co.z>0 else 1; v.co=V((v.co.x*sx*q,v.co.y*sy*q,v.co.z*sz))
    for f in bm.faces: n=f.normal; x=n.orthogonal().normalized(); flatly(bm,[f],x,n.cross(x))
    bm.transform(M); return obj(bm,m,bev=bev,**k)
def cyl(a,b,r0,r1,m,n=28,bev=.003,cap=True):
    n=few(n,.45,8); a,b=V(a),V(b); u=b-a; f=V((0,1,.01)) if abs(u.normalized().y)<.9 else V((1,0,.01)); M=frame((a+b)/2,u,f); bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=cap,segments=n,radius1=r0,radius2=r1,depth=u.length); ox,oy=spot(); rm=(r0+r1)/2
    def side(f,v):
        c=f.calc_center_median(); a=math.atan2(c.y,c.x)%math.tau; q=v.co if v.co.xy.length>1e-5 else c; d=(math.atan2(q.y,q.x)-a+math.pi)%math.tau-math.pi; return ox+(a+d)*rm,oy+v.co.z
    lay(bm,[f for f in bm.faces if abs(f.calc_center_median().xy.length)>1e-4],side)
    for f in bm.faces:
        if f.calc_center_median().xy.length<=1e-4: flatly(bm,[f],V((1,0,0)),V((0,1,0)))
    bm.transform(M); return obj(bm,m,bev=bev)
def ball(c,r,m,sc=(1,1,1),sub=0):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=few(36,.4,8),v_segments=few(20,.4,6),radius=r); ox,oy=spot(); lay(bm,bm.faces,lambda f,v:(ox+r*.5*((lambda a:a+((math.atan2(v.co.y,v.co.x)-a+math.pi)%math.tau-math.pi if v.co.xy.length>1e-5 else 0))(math.atan2(f.calc_center_median().y,f.calc_center_median().x)%math.tau)),oy+r*.5*math.asin(max(-1,min(1,v.co.z/r))))); bm.transform(Matrix.Translation(V(c))@Matrix.Diagonal((*sc,1))); return obj(bm,m)
def poly(pts,th,m,nrm,bev=.004):
    bm=bmesh.new(); n=V(nrm).normalized()*th/2; a=[bm.verts.new(V(p)+n) for p in pts]; b=[bm.verts.new(V(p)-n) for p in pts]; bm.faces.new(a); bm.faces.new(b[::-1])
    z=V(nrm).normalized(); x=z.orthogonal().normalized(); y=z.cross(x); mid=sum((V(p) for p in pts),V((0,0,0)))/len(pts); up=list(bm.faces); flatly(bm,[up[0]],x,y); flatly(bm,[up[1]],x,y); uv=bm.loops.layers.uv.verify(); at={l.vert:l[uv].uv.copy() for l in up[0].loops}
    for i in range(len(a)):
        j=(i+1)%len(a); f=bm.faces.new((a[i],b[i],b[j],a[j])); p,q=at[a[i]],at[a[j]]; e=(q-p).normalized() if (q-p).length>1e-6 else V((1,0)); o=V((e.y,-e.x)); c=sum(at.values(),V((0,0)))/len(at); o=o if o.dot((p+q)/2-c)>0 else -o
        for l,w in zip(f.loops,(p,p+o*th*FLAT[0],q+o*th*FLAT[0],q)): l[uv].uv=w
    return obj(bm,m,smooth=False,bev=bev)
def tube(pts,r,m):
    cu=bpy.data.curves.new('t','CURVE'); cu.dimensions='3D'; s=cu.splines.new('NURBS'); s.points.add(len(pts)-1)
    for p,q in zip(s.points,pts): p.co=(*q,1)
    s.use_endpoint_u=True; s.order_u=3; cu.bevel_depth=r; cu.bevel_resolution=4; o=bpy.data.objects.new('t',cu); coll().objects.link(o); cu.materials.append(m)
    if ROOT[0]: o.parent=ROOT[0]
    return o
def light(kind,loc,e,col=(1,1,1),size=1,tgt=None,spot=60):
    d=bpy.data.lights.new('l',kind); d.energy=e; d.color=col
    if kind=='AREA': d.size=size
    elif kind=='SUN': d.angle=size
    else: d.shadow_soft_size=size
    if kind=='SPOT': d.spot_size=R(spot); d.spot_blend=.6
    o=bpy.data.objects.new('l',d); coll().objects.link(o); o.location=loc
    if tgt is not None: o.rotation_euler=(V(tgt)-V(loc)).to_track_quat('-Z','Y').to_euler()
    return o
def cam(loc,tgt,lens,fs=None,foc=None,roll=0):
    d=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',d); coll().objects.link(o); o.location=loc; q=(V(tgt)-V(loc)).to_track_quat('-Z','Y'); o.rotation_euler=(q.to_matrix()@Matrix.Rotation(R(roll),3,'Z')).to_euler(); d.lens=lens; d.clip_end=20000
    if fs: d.dof.use_dof=True; d.dof.aperture_fstop=fs; d.dof.focus_distance=foc or (V(tgt)-V(loc)).length
    bpy.context.scene.camera=o
def render(path,w,h,n,expo=0,look='AgX - Medium High Contrast'):
    s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles; c.device='CPU'; c.samples=n; c.use_denoising=True; c.denoiser='OPENIMAGEDENOISE'; c.use_adaptive_sampling=True; c.adaptive_threshold=.03; c.max_bounces=6; c.volume_bounces=0; c.sample_clamp_indirect=4
    s.render.resolution_x=w; s.render.resolution_y=h; s.view_settings.view_transform='AgX'; s.view_settings.look=look; s.view_settings.exposure=expo; s.render.filepath=path; s.render.threads_mode='AUTO'; bpy.ops.render.render(write_still=True)

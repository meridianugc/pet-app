import sys; sys.path.insert(0,'/tmp/w/pe')
import numpy as np, mh2, glob
V=mh2.body(gender=1.0); Vb=mh2.to_blender(V); g=Vb[np.unique(mh2.FACES[mh2.FGROUP==0])][:,2].min()
def islands(p):
    n=len(p.uv); par=list(range(n))
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for q in p.fuv:
        for k in range(1,4): par[f(int(q[k]))]=f(int(q[0]))
    return np.array([f(int(q[0])) for q in p.fuv])
if __name__=='__main__':
  for d in sorted(glob.glob(mh2.D+'clothes/*suit*/*.mhclo'))+sorted(glob.glob(mh2.D+'clothes/shoes0*/*.mhclo')):
    p=mh2.Proxy(d[len(mh2.D):-6]); P=mh2.to_blender(p.fit(V)); P[:,2]-=g; I=islands(p)
    print(d.split('/')[-1], 'faces',len(p.f),'cut',len(p.cut))
    for i in np.unique(I):
        fs=I==i; c=P[p.f[fs]].reshape(-1,3); u=p.uv[p.fuv[fs]].reshape(-1,2)
        if fs.sum()>30: print('   n%5d z %.2f-%.2f x %.2f..%.2f y %.2f..%.2f uv %.2f-%.2f %.2f-%.2f'%(fs.sum(),c[:,2].min(),c[:,2].max(),c[:,0].min(),c[:,0].max(),c[:,1].min(),c[:,1].max(),u[:,0].min(),u[:,0].max(),u[:,1].min(),u[:,1].max()))

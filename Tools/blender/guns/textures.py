"""Grey detail maps multiplied over each gun surface's color: walnut grain, brushed steel, moulded polymer."""
import numpy as np, os
from PIL import Image, ImageFilter
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "tex"); os.makedirs(out, exist_ok=True)
N = 512; rng = np.random.default_rng(7)
def noise(sx, sy, seed):
    """Tileable smooth noise with sx by sy cells."""
    g = np.random.default_rng(seed).random((sy, sx)); g = np.pad(g, ((0, 1), (0, 1)), mode='wrap')
    y = np.linspace(0, sy, N, endpoint=False); x = np.linspace(0, sx, N, endpoint=False)
    yi, xi = y.astype(int), x.astype(int); fy, fx = (y - yi)[:, None], (x - xi)[None]; fy = fy*fy*(3-2*fy); fx = fx*fx*(3-2*fx)
    return (g[yi][:, xi]*(1-fx) + g[yi][:, xi+1]*fx)*(1-fy) + (g[yi+1][:, xi]*(1-fx) + g[yi+1][:, xi+1]*fx)*fy
def save(a, name): Image.fromarray((np.clip(a, 0, 1)*255).astype(np.uint8)).convert("RGB").save(f"{out}/{name}.png")
y = np.arange(N)[:, None] / N
warp = noise(2, 5, 1)*0.22 + noise(5, 9, 2)*0.05
rings = 0.5 + 0.5*np.sin((y + warp)*2*np.pi*9)
fine = noise(8, 220, 3)
save(0.72 + 0.13*rings**1.5 + 0.34*(fine - 0.5) + 0.2*noise(3, 5, 4), "wood")
save(0.9 + 0.07*(noise(5, 256, 5) - 0.5) + 0.12*(noise(9, 9, 6) - 0.4) + 0.05*(rng.random((N, N)) - 0.5), "metal")
save(0.9 + 0.22*(np.asarray(Image.fromarray((rng.random((N, N))*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.1)))/255.0 - 0.5)*2, "polymer")

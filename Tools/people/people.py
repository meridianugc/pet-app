import sys; sys.path.insert(0, '/root/rh')
import bpy, os, build, outfits

M = dict(gender=1.0, muscle=0.6, weight=0.45, height=0.55, proportions=0.9)
Fm = dict(gender=0.0, muscle=0.5, weight=0.42, height=0.5, proportions=0.9)
def b(base, **kw): d = dict(base); d.update(kw); return d
tee = ('tee', {}); jeans = ('pants', {}); sh = ('shoes', {})
hoodie = ('tee', dict(sleeve=0.95, off=0.017, drop=0.14)); joggers = ('pants', dict(tex='knit.png', off=0.011))
LOOKS = {
 'Casual2_Female': dict(src='Casual2_Female', body=b(Fm, race={'caucasian': 0.5, 'asian': 0.2, 'african': 0.3}), male=False, hair='long', wear=[tee, jeans, sh]),
 'Casual2_Male': dict(src='Casual2_Male', body=b(M), male=True, stubble=0.45, hair='short', wear=[tee, jeans, sh]),
 'Casual3_Female': dict(src='Casual3_Female', body=b(Fm, muscle=0.6, race={'african': 0.5, 'caucasian': 0.3, 'asian': 0.2}), male=False, hair='bun', wear=[hoodie, joggers, sh]),
 'Casual3_Male': dict(src='Casual3_Male', body=b(M, muscle=0.7, race={'african': 0.6, 'caucasian': 0.2, 'asian': 0.2}), male=True, stubble=0.6, hair='buzz', wear=[hoodie, joggers, sh]),
 'Casual_Male': dict(src='Casual_Male', body=b(M, weight=0.55, race={'caucasian': 0.5, 'asian': 0.1, 'african': 0.4}), male=True, stubble=0.3, hair='short', wear=[tee, ('pants', dict(length=0.45, tex='canvas.png', off=0.01)), sh]),
 'Suit_Female': dict(src='Suit_Female', body=b(Fm, race={'asian': 0.5, 'caucasian': 0.4, 'african': 0.1}), male=False, hair='mid', wear=[('shirt', {}), ('jacket', dict(drop=0.16, vneck=0.08)), ('pants', dict(tex='wool.png')), sh]),
 'Suit_Male': dict(src='Suit_Male', body=b(M, height=0.6), male=True, stubble=0.15, hair='short', wear=[('shirt', {}), ('jacket', dict(drop=0.2, vneck=0.07)), ('pants', dict(tex='wool.png')), sh]),
 'OldClassy_Female': dict(src='OldClassy_Female', body=b(Fm, age=0.8, weight=0.55), male=False, hair='bun', wear=[('tee', dict(sleeve=0.95, off=0.013, tex='wool.png', drop=0.12)), ('skirt', dict(below_knee=-0.12)), sh]),
 'Worker_Female': dict(src='Worker_Female', body=b(Fm, muscle=0.65), male=False, hair='bun', wear=[('tee', dict(sleeve=0.95, off=0.012, tex='canvas.png')), ('pants', dict(tex='canvas.png', off=0.01)), ('shoes', dict(boot=True))]),
 'Casual_Bald': dict(src='Casual_Bald', body=b(M, weight=0.5, muscle=0.65, race={'african': 0.4, 'caucasian': 0.4, 'asian': 0.2}), male=True, stubble=0.7, hair='bald', wear=[tee, jeans, sh]),
 'Chef_Female': dict(src='Chef_Female', body=b(Fm), male=False, hair='bun', wear=[('tee', dict(sleeve=0.95, off=0.015, tex='canvas.png', drop=0.22)), ('pants', dict(tex='canvas.png')), sh]),
 'Doctor_Female_Young': dict(src='Doctor_Female_Young', body=b(Fm, race={'asian': 0.3, 'caucasian': 0.4, 'african': 0.3}), male=False, hair='long', wear=[('shirt', {}), ('jacket', dict(drop=0.2, vneck=0.08, tex='canvas.png', off=0.02)), ('coatskirt', {}), ('pants', dict(tex='wool.png')), sh]),
}

def run(name, blend=None):
    lk = dict(LOOKS[name]); lk['name'] = name
    cfg = dict(source=lk['src'], body=lk['body'], dress=outfits.make(lk))
    build.build(cfg)
    if blend: bpy.ops.wm.save_as_mainfile(filepath=blend)

if __name__ == '__main__':
    argv = sys.argv[sys.argv.index('--') + 1:]
    run(argv[0], argv[1] if len(argv) > 1 and argv[1] != 'export' else None)

TEXMAP = {'knit.png': 'knit', 'denim.png': 'denim', 'wool.png': 'wool', 'canvas.png': 'canvas', 'leather.png': 'leather'}
DEST = os.environ.get('PEOPLE_DEST', '/home/user/pet-app/Unity/PocketPetWorld/Assets/Resources/Packs/People/')

def export(name):
    import shutil, os
    arm = bpy.data.objects['CharacterArmature']
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent == arm]
    for o in list(bpy.data.objects):
        if o.type == 'MESH' and o not in meshes: bpy.data.objects.remove(o)
    ratio = {'Body': 0.45, 'Top': 0.55, 'Under': 0.55, 'Pants': 0.55, 'Shoes': 0.4, 'HairCap': 0.5, 'HairBun': 0.6}
    for o in meshes:
        r = next((v for k, v in ratio.items() if o.name.startswith(k)), None)
        if r is None: continue
        bpy.context.view_layer.objects.active = o
        m = o.modifiers.new('dec', 'DECIMATE'); m.ratio = r; m.use_symmetry = True; m.symmetry_axis = 'X'
        bpy.ops.object.modifier_move_to_index(modifier='dec', index=0)
        bpy.ops.object.modifier_apply(modifier='dec')
    # material names carry the zone and the texture: Top_knit, Pants_denim, Skin, Hair...
    for m in bpy.data.materials:
        tex = None
        if m.use_nodes:
            for n in m.node_tree.nodes:
                if n.type == 'TEX_IMAGE' and n.image: tex = os.path.basename(n.image.filepath)
        if m.name in ('Top', 'Under', 'Pants', 'Shoes', 'Sole') and tex in TEXMAP: m.name = m.name + '_' + TEXMAP[tex]
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    print('EXPORT', name, 'tris', tris, [o.name for o in meshes], [m.name for m in bpy.data.materials if m.users])
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.export_scene.fbx(filepath=DEST + name + '.fbx', use_selection=True, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
                             bake_anim_simplify_factor=0.5, path_mode='STRIP', mesh_smooth_type='FACE', use_armature_deform_only=True)
    os.makedirs(DEST + 'Tex', exist_ok=True)
    shutil.copy('/root/rh/out/%s_skin.png' % name, DEST + 'Tex/%s_skin.png' % name)

if __name__ == '__main__' and len(sys.argv) > sys.argv.index('--') + 2 and sys.argv[-1] == 'export':
    export(sys.argv[sys.argv.index('--') + 1])

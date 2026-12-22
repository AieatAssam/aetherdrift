"""Quick studies of Art/Models/*.bin in Blender with a stand-in for the hull shader. Not used by the game.
Blender -b --factory-startup -P Art/look.py -- OUT.png COLS W H "Name:yaw:pitch:dist[:x:y:z[:light]]" ...   light: key, back, rim"""
import bpy, sys, os, struct, math, numpy as np, json, re
from mathutils import Vector, Matrix
H = os.path.dirname(os.path.abspath(__file__)); a = sys.argv[sys.argv.index('--') + 1:]; out, cols, W, Hh = a[0], int(a[1]), int(a[2]), int(a[3])
cs = open(H + '/../Assets/Aetherdrift/Editor/ArtTwo.cs').read(); num = lambda s: [float(x) for x in re.findall(r'-?\d*\.?\d+(?=f)', s)]
LOOK = {m[1]: dict(hull=num(m[2])[:3], trim=num(m[2])[3:6], paint=num(m[2])[6:9], glow=(num(m[2].split('Glow')[1]) if 'Color.black' not in m[2].split('Glow')[1] else [0, 0, 0])[:3], scale=num(m[2].split('Scale')[1])[0], gloss=num(m[2].split('Gloss')[1])[0], tex=re.search(r'Detail = "(\w+)"', m[2])[1]) for m in re.finditer(r'\["(\w+)"\] = new Look \{(.*?)\},\n', cs)}
PARTS = {m[1]: re.findall(r'\("(\w+)", "(\w+)"\)', m[2]) for m in re.finditer(r'\["(\w+)"\] = new\[\] \{(.*?)\},\n', cs)}
LOOK['VesperHull'] = dict(hull=(.021, .027, .035), trim=(.27, .18, .105), paint=(.30, .31, .31), glow=(11, 4.6, 1.2), scale=.4, gloss=1, tex='HullDetail'); LOOK['LanternHull'] = dict(hull=(.26, .27, .28), trim=(.52, .38, .20), paint=(.62, .60, .55), glow=(7, 8.5, 11), scale=.5, gloss=1, tex='HullDetail'); PARTS['Vesper'] = [('Vesper', 'VesperHull')]
SURF = np.array([(0, .30, 1, 1), (.85, .46, .85, .25), (1, .56, .35, .3), (.95, .5, .25, 0), (0, .42, .75, 1), (0, .5, 1, .35), (0, .9, 0, 0), (0, .1, 1, 0), (0, .4, .1, .15)])
sc = bpy.context.scene
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
def tex(n): return bpy.data.images.load(f'{H}/../Assets/Aetherdrift/Textures/{n}.png', check_existing=True)
def material(name):
    if name in bpy.data.materials: return bpy.data.materials[name]
    k = LOOK[name]; m = bpy.data.materials.new(name); m.use_nodes = True; T = m.node_tree; N, L = T.nodes, T.links; P = next(n for n in N if n.type == 'BSDF_PRINCIPLED')
    at = lambda n: (lambda q: (setattr(q, 'attribute_name', n), q)[1])(N.new('ShaderNodeAttribute')); uv = at('uvs'); mp = N.new('ShaderNodeVectorMath'); mp.operation = 'SCALE'; mp.inputs[3].default_value = k['scale']; L.new(uv.outputs['Vector'], mp.inputs[0])
    im = {}
    for t in ('Normal', 'Mask'): q = N.new('ShaderNodeTexImage'); q.image = tex(k['tex'] + t); q.image.colorspace_settings.name = 'Non-Color'; L.new(mp.outputs[0], q.inputs[0]); im[t] = q
    col, pbr, gl = at('col'), at('pbr'), at('glo'); sep = N.new('ShaderNodeSeparateColor'); L.new(im['Mask'].outputs[0], sep.inputs[0]); sp = N.new('ShaderNodeSeparateColor'); L.new(pbr.outputs['Color'], sp.inputs[0])
    dirt = N.new('ShaderNodeMath'); dirt.operation = 'MULTIPLY_ADD'; dirt.inputs[1].default_value = .55; dirt.inputs[2].default_value = .45; L.new(im['Normal'].outputs[1], dirt.inputs[0]); mul = N.new('ShaderNodeVectorMath'); mul.operation = 'SCALE'; L.new(col.outputs['Color'], mul.inputs[0]); L.new(dirt.outputs[0], mul.inputs[3]); L.new(mul.outputs[0], P.inputs['Base Color'])
    L.new(sp.outputs[0], P.inputs['Metallic']); L.new(sp.outputs[1], P.inputs['Roughness']); bump = N.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = .5; bump.inputs['Distance'].default_value = .012; L.new(im['Normal'].outputs[1], bump.inputs['Height']); L.new(bump.outputs[0], P.inputs['Normal']); L.new(gl.outputs['Color'], P.inputs['Emission Color']); P.inputs['Emission Strength'].default_value = 1; return m
def load(file, look):
    b = open(f'{H}/Models/{file}.bin', 'rb').read(); nv, nt, ns = struct.unpack('<III', b[4:16]); o = 16; take = lambda n, d: np.frombuffer(b, d, n, o); v = take(nv * 3, '<f4').reshape(-1, 3); o += nv * 12; n = take(nv * 3, '<f4').reshape(-1, 3); o += nv * 12; c = take(nv * 4, 'u1').reshape(-1, 4) / 255.; o += nv * 4; t = take(nt * 3, '<u4').reshape(-1, 3); o += nt * 12; o += ns * 32 + 4; uv = take(nv * 2, '<f4').reshape(-1, 2); o += nv * 8; x = take(nv * 4, 'u1').reshape(-1, 4) / 255.
    k = LOOK[look]; i = np.clip(np.round(x[:, 0] * 255 / 16).astype(int), 0, 8); s = SURF[i]; ao, tone, wear, glow = c.T; hull, trim, paint = (np.array(k[q]) for q in ('hull', 'trim', 'paint')); shade = .55 + .9 * tone[:, None]
    base = np.where((i == 1)[:, None], (.105, .112, .125), np.where((i == 2)[:, None], trim, np.where((i == 3)[:, None], (.24, .215, .2), np.where((i == 6)[:, None], (.012, .013, .016), hull)))) * shade; base = np.where((i == 4)[:, None], paint * (.08 + .92 * np.clip(tone * 1.1, 0, 1))[:, None], base)
    bare = np.clip((wear - .72) / .2, 0, 1) * s[:, 3] * np.clip(ao * 1.6, 0, 1) * .8; base = base * (1 - bare[:, None]) + .36 * bare[:, None]; h = x[:, 1:2]; base = np.where(h > .1, base * (1 - h * .5) + np.array((.17, .10, .13)) * h * .5, base); soot = x[:, 2]; base = base * (1 - .64 * soot)[:, None] * (.35 + .65 * ao)[:, None]
    me = bpy.data.meshes.new(file); me.vertices.add(nv); me.vertices.foreach_set('co', np.stack((v[:, 0], v[:, 2], v[:, 1]), 1).ravel()); me.loops.add(nt * 3); tt = t[:, [0, 2, 1]]; me.loops.foreach_set('vertex_index', tt.ravel().astype('i4')); me.polygons.add(nt); me.polygons.foreach_set('loop_start', np.arange(nt, dtype='i4') * 3); me.update(calc_edges=True)
    def attr(nm, a, kind='FLOAT_COLOR'): A = me.attributes.new(nm, kind, 'POINT'); A.data.foreach_set('color' if kind == 'FLOAT_COLOR' else 'vector', a.astype('f4').ravel())
    one = np.ones(nv); attr('col', np.column_stack((base, one))); attr('uvs', np.column_stack((uv, 0 * one)), 'FLOAT_VECTOR'); attr('pbr', np.column_stack((s[:, 0], 1 - s[:, 1] * k['gloss'] + .2 * soot, 0 * one, one))); attr('glo', np.column_stack((glow[:, None] * np.array(k['glow']) * .75 * (glow > .02)[:, None], one)))
    me.normals_split_custom_set_from_vertices(np.stack((n[:, 0], n[:, 2], n[:, 1]), 1).tolist()); me.materials.append(material(look)); ob = bpy.data.objects.new(file, me); bpy.context.collection.objects.link(ob); return ob
wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True; bg = next(n for n in wd.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.055, .045, .040, 1); bg.inputs[1].default_value = .8
def sun(e, col): l = bpy.data.lights.new('s', 'SUN'); l.energy = e; l.color = col; l.angle = .004; o = bpy.data.objects.new('s', l); bpy.context.collection.objects.link(o); return o
K, F = sun(7, (1, .87, .72)), sun(.9, (.45, .62, .75)); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); bpy.context.collection.objects.link(cam); sc.camera = cam; cam.data.angle = math.radians(46); cam.data.clip_start = .02; cam.data.clip_end = 900
try: sc.render.engine = 'BLENDER_EEVEE'
except TypeError: sc.render.engine = 'BLENDER_EEVEE_NEXT'
sc.eevee.taa_render_samples = 24
for q in ('use_shadows', 'use_raytracing'):
    if hasattr(sc.eevee, q): setattr(sc.eevee, q, q == 'use_shadows')
sc.render.resolution_x, sc.render.resolution_y = W, Hh; sc.view_settings.view_transform = 'AgX'; sc.render.film_transparent = False; tiles = []; cache = {}
for i, s in enumerate(a[4:]):
    f = s.split(':'); names = f[0].split('+'); G = lambda j, d: float(f[j]) if len(f) > j and f[j] else d; objs = []
    for nm in names:
        lite = nm.endswith('_Lite'); nm = nm[:-5] if lite else nm
        for file, look in PARTS.get(nm, []):
            file += '_Lite' if lite else ''
            if not os.path.exists(f'{H}/Models/{file}.bin'): continue
            if file not in cache: cache[file] = load(file, look)
            objs.append(cache[file])
    for o in cache.values(): o.hide_render = o not in objs
    y, p, d = math.radians(G(1, 40)), math.radians(G(2, 10)), G(3, 10); t = Vector((G(4, 0), G(6, 0), G(5, 0))); e = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), math.sin(p))); cam.location = t + e * d; cam.rotation_euler = (-e).to_track_quat('-Z', 'Y').to_euler(); light = f[7] if len(f) > 7 else 'key'; r = Matrix.Rotation(math.radians({'key': 62, 'back': 160, 'rim': 80}[light]), 3, 'Z') @ e; u = Vector((r.x, r.y, .45 if light != 'back' else .3)); K.rotation_euler = (-u).to_track_quat('-Z', 'Y').to_euler(); F.rotation_euler = (Vector((r.x, r.y, .3))).to_track_quat('-Z', 'Y').to_euler(); bg.inputs[1].default_value = .8 if light == 'key' else .25
    tiles.append(f'{out}.{i}.png'); sc.render.filepath = tiles[-1]; bpy.ops.render.render(write_still=True)
import subprocess
n = len(tiles); ins = sum((['-i', t] for t in tiles), []); lay = '|'.join(f'{(i % cols) * W}_{(i // cols) * Hh}' for i in range(n))
if n == 1: os.replace(tiles[0], out)
else: subprocess.run(['/opt/homebrew/bin/ffmpeg', '-loglevel', 'error', '-y', *ins, '-filter_complex', ''.join(f'[{i}]' for i in range(n)) + f'xstack=inputs={n}:layout={lay}:fill=black', '-frames:v', '1', out]); [os.remove(t) for t in tiles]
print('LOOK', out)

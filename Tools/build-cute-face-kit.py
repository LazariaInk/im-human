"""Build the original Cute Mini face kit: modular eyes, lids, lashes, brows, mouths, lips and anime effects.

Run from anywhere (Blender 5.3):
  blender -b --factory-startup --python Tools/build-cute-face-kit.py -- [--no-render]

Inputs (read-only): Assets/Resources/CuteMini/Meshes/Heads/Head.fbx and Textures_4.png.
Outputs (overwritten):
  ArtSource/Characters/CuteMini/FaceKit/CuteMini_FaceKit.blend      editable source, packed texture
  ArtSource/Characters/CuteMini/FaceKit/contact-sheet-*.png         Blender renders
  Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit/CuteFaceKit.fbx
  Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit/catalog.json

Every part is a separate object whose pivot is the centre of the sphere fitted to the front of
Head.fbx. Parts are drawn on that sphere, so rotating a part about its pivot slides it over the
face without sinking into the head: the Unity side poses brows, lids and pupils that way.
"""
import bpy, bmesh, json, math, sys
from pathlib import Path
from mathutils import Vector, Matrix, Quaternion
from mathutils.geometry import tessellate_polygon

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / 'Assets/Resources/CuteMini'
OUT_BLEND = ROOT / 'ArtSource/Characters/CuteMini/FaceKit'
OUT_UNITY = ROOT / 'Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit'
RENDER = '--no-render' not in sys.argv

# Sphere fitted to the face area of Head.fbx (mesh space: +Y up, +Z forward). Residual ±4.3 mm.
C = Vector((0.0, 0.874, -0.0673))
R = 0.315

# Height above the sphere per layer (metres, head space). Head surface stays within 4.3 mm.
H = dict(blush=.0052, base=.0060, lips=.0058, iris=.0066, inner=.0066, pupil=.0072, teeth=.0072,
         shade=.0055, glint=.0078, ink=.0080, lash=.0094, lid=.0112, lidline=.0118, brow=.0124, tear=.0128, top=.0134, fx=.0070,
         sweat_line=.0080, sweat=.0086, sweat_glint=.0092)   # sweat drop sits above the shock lines (fx)
# Lids blend linearly between their open and closed shape, which cuts through the sphere by up to
# ~2.3 mm mid-way; they sit that much above the glint so the glint never shows through.

INK = (.045, .035, .07)
MATERIALS = {
    'FK_Ink': INK, 'FK_Iris': (.10, .42, .85), 'FK_Glint': (1, 1, 1), 'FK_EyeWhite': (.97, .98, 1),
    'FK_Brow': (.16, .09, .06), 'FK_Lips': (.86, .33, .38), 'FK_MouthInner': (.42, .06, .12),
    'FK_Teeth': (.98, .97, .95), 'FK_Tongue': (.98, .45, .52), 'FK_Skin': (1, .78, .62),
    'FK_Blush': (1, .45, .52), 'FK_BlushLine': (.92, .28, .38), 'FK_Tear': (.42, .78, 1),
    'FK_TearLight': (.86, .96, 1), 'FK_Anger': (.95, .12, .16), 'FK_Shock': (.25, .30, .62),
    'FK_Spark': (1, .86, .25), 'FK_Glow': (1, .70, .12), 'FK_Shade': (.23, .08, .38), 'FK_Gloom': (.36, .22, .58),
}
MATERIAL_ALPHA = {}   # FK_Shade is opaque now; Unity still draws it alpha-blended so it can fade in

# ---------------------------------------------------------------- catalog (single source of truth)
EYE_SHAPES = {  # id: width, height, default upper-lid closure
    'round': (.064, .070, 0.0),
    'oval': (.056, .080, 0.0),
    'sleepy': (.066, .068, .38),
}
EYE_X, EYE_Y = .078, .800
IRIS_COLORS = {'blue': '#2F7FE0', 'green': '#2E9E58', 'brown': '#7A4A26', 'amber': '#D8901E',
               'gray': '#8A97A6', 'violet': '#8B55D6'}
LASHES = ['none', 'soft', 'bold']
BROW_STYLES = ['thin', 'thick', 'arched', 'straight', 'short', 'fluffy', 'quirky', 'bold']
BROW_X, BROW_Y = .080, .868
BROW_COLORS = {'hair': None, 'black': '#1E1A1C', 'dark_brown': '#4A2C1C', 'brown': '#7A4E2C',
               'blond': '#C9963F', 'ginger': '#B5502A', 'gray': '#A7AAB0'}
LIP_SIZES = {'none': 0, 'thin': .0028, 'medium': .0050, 'full': .0078}
LIP_COLORS = {'natural': '#D98A80', 'rose': '#DB5A6B', 'red': '#D3313F', 'berry': '#8E2C55', 'coral': '#F07A5A'}
MOUTH_SIZES = {'small': .86, 'regular': 1.0, 'comic': 1.2}
MOUTH_Y = .728
LOOK = .0055   # metres of pupil travel for lookX/lookY = 1
LID_ROLL_FULL = 20.   # lidRoll degrees that give a full TiltOuter/TiltInner key
MOUTHS = ['line', 'smile', 'grin', 'laugh', 'o_small', 'o_big', 'wavy', 'frown', 'wail', 'grit',
          'smirk', 'squiggle', 'flat_down', 'panic', 'evil_grin', 'shout', 'pout', 'cheeky', 'dismay']
# Lips are drawn only on the calm, regular mouths; on the comic shapes (zig-zag, grin full of teeth,
# yell...) a lip outline reads as a glitch, so those mouths have none.
LIP_MOUTHS = ('line', 'smile', 'grin', 'laugh', 'o_small', 'o_big', 'frown', 'flat_down', 'cheeky')
OPEN_MOUTHS = ('grin', 'laugh', 'o_small', 'o_big', 'wail', 'grit', 'panic', 'evil_grin', 'shout', 'cheeky', 'dismay')
EFFECTS = ['sweat', 'anger_mark', 'shock_lines', 'tears', 'blush', 'sparkles', 'shade', 'burst', 'gloom', 'wink_star']

def motion(mouth=0., brows=0., freq=0.):
    """Small repeating movement during the first seconds of the hold (chuckle, shaking anger, sigh)."""
    return {'mouth': mouth, 'brows': brows, 'freq': freq}

def brow(raise_=0., roll=0., inward=0.):
    return {'raise': raise_, 'roll': roll, 'inward': inward}

def eye(state='open', lid=0., lidRoll=0., scale=1., pupil=1., lookX=0., lookY=0.):
    return {'state': state, 'lid': lid, 'lidRoll': lidRoll, 'scale': scale, 'pupil': pupil, 'lookX': lookX, 'lookY': lookY}

# Sides are the character's own left/right. roll > 0 lifts the inner end (worried), < 0 drops it (angry).
# lidRoll > 0 drops the lid's outer corner (sad), < 0 drops the inner corner (angry).
# Emotions only pose the parts the player chose; they never change the permanent look.
EMOTIONS = {
    'neutral':      dict(eyes=[eye(), eye()], brows=[brow(), brow()], mouth='line', effects=[]),
    'happy':        dict(eyes=[eye(lid=.08), eye(lid=.08)], brows=[brow(.004, 5), brow(.004, 5)], mouth='grin', effects=[]),
    'laugh':        dict(eyes=[eye('closed_happy'), eye('closed_happy')], brows=[brow(.007, 8), brow(.007, 8)], mouth='laugh', effects=['sparkles']),
    'surprised':    dict(eyes=[eye(scale=1.1, pupil=.85), eye(scale=1.1, pupil=.85)], brows=[brow(.014, 4), brow(.014, 4)], mouth='o_small', effects=[]),
    'shocked':      dict(eyes=[eye('shock', scale=1.12), eye('shock', scale=1.12)], brows=[brow(.018, 10), brow(.018, 10)], mouth='o_big', effects=['shock_lines', 'sweat']),
    'confused':     dict(eyes=[eye(lookX=.4), eye(lid=.18, lookX=.4)], brows=[brow(.012, 8), brow(-.002, -8)], mouth='wavy', effects=['sweat']),
    'suspicious':   dict(eyes=[eye(lid=.46, lookX=-.7), eye(lid=.40, lookX=-.7)], brows=[brow(-.004, -12), brow(.006, 3)], mouth='flat_down', effects=[]),
    'comic_angry':  dict(eyes=[eye(lid=.24, lidRoll=-16), eye(lid=.24, lidRoll=-16)], brows=[brow(-.006, -24, .004), brow(-.006, -24, .004)], mouth='grit', effects=['anger_mark']),
    'sad':          dict(eyes=[eye(lid=.22, lidRoll=12, lookY=-.5), eye(lid=.22, lidRoll=12, lookY=-.5)], brows=[brow(.006, 20), brow(.006, 20)], mouth='frown', effects=[]),
    'crying':       dict(eyes=[eye('squeeze'), eye('squeeze')], brows=[brow(.008, 24), brow(.008, 24)], mouth='wail', effects=['tears']),
    'embarrassed':  dict(eyes=[eye(lid=.16, lookX=.6, lookY=-.5), eye(lid=.16, lookX=.6, lookY=-.5)], brows=[brow(.006, 12), brow(.006, 12)], mouth='squiggle', effects=['blush', 'sweat']),
    'smug':         dict(eyes=[eye(lid=.36, lidRoll=-5), eye(lid=.30, lidRoll=-5)], brows=[brow(.009, 2), brow(-.002, -8)], mouth='smirk', effects=[]),
    'panicked':     dict(eyes=[eye('shock', scale=1.06), eye('shock', scale=1.06)], brows=[brow(.016, 18), brow(.016, 18)], mouth='panic', effects=['sweat', 'shock_lines']),
    'disappointed': dict(eyes=[eye(lid=.52, lookY=-.6), eye(lid=.52, lookY=-.6)], brows=[brow(-.002, 7), brow(-.002, 7)], mouth='flat_down', effects=[]),
    # Reveal reactions: escaped (not caught) / busted (caught).
    'relieved':     dict(eyes=[eye('closed_happy'), eye('closed_happy')], brows=[brow(.006, 14), brow(.006, 14)], mouth='laugh', effects=['blush', 'sweat'], motion=motion(.05, .0012, 2.6)),
    'evil_happy':   dict(eyes=[eye('evil'), eye('evil')], brows=[brow(-.004, -20, .003), brow(-.004, -20, .003)], mouth='evil_grin', effects=['shade'], motion=motion(.045, .0008, 6.5)),
    'busted_angry': dict(eyes=[eye(lid=.30, lidRoll=-18, pupil=.72), eye(lid=.30, lidRoll=-18, pupil=.72)], brows=[brow(-.007, -26, .005), brow(-.007, -26, .005)], mouth='shout', effects=['anger_mark', 'burst'], motion=motion(.035, .0016, 11)),
    'busted_gloom': dict(eyes=[eye(lid=.56, lidRoll=8, lookY=-.5, pupil=.85), eye(lid=.56, lidRoll=8, lookY=-.5, pupil=.85)], brows=[brow(.004, 18), brow(.004, 18)], mouth='dismay', effects=['gloom'], motion=motion(.03, .0012, 1.6)),
    'wink':         dict(eyes=[eye(scale=1.04, lookX=.25), eye('wink')], brows=[brow(.008, 4), brow(-.002, -4)], mouth='cheeky', effects=['wink_star'], motion=motion(.03, 0, 3)),
}
for _e in EMOTIONS.values(): _e.setdefault('motion', motion())
PRESETS = {
    'sample_male':   dict(eyeShape='round', iris='blue', lashes='none', brows='thick', browColor='hair',
                          lips='none', lipColor='natural', mouthSize='regular'),
    'sample_female': dict(eyeShape='oval', iris='green', lashes='soft', brows='arched', browColor='hair',
                          lips='medium', lipColor='rose', mouthSize='regular'),
}

# ---------------------------------------------------------------- 2D helpers (head space, metres)
def ellipse(cx, cy, w, h, n=40, a0=0., a1=math.tau):
    full = abs(a1 - a0 - math.tau) < 1e-6
    count = n if full else n + 1
    return [(cx + math.cos(a0 + (a1 - a0) * i / n) * w / 2, cy + math.sin(a0 + (a1 - a0) * i / n) * h / 2) for i in range(count)]

def area(poly):
    return sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly))) / 2

def ccw(poly):
    return poly if area(poly) > 0 else poly[::-1]

def offset(poly, d, bottom_bias=1.):
    """Miter offset of a CCW polygon; bottom_bias > 1 grows the lower half more (fuller lower lip)."""
    poly = ccw(poly); n = len(poly); out = []
    cy = sum(p[1] for p in poly) / n
    for i in range(n):
        p0, p1, p2 = Vector((*poly[i - 1], 0)), Vector((*poly[i], 0)), Vector((*poly[(i + 1) % n], 0))
        def nrm(a, b):
            e = (b - a).normalized(); return Vector((e.y, -e.x, 0))
        m = (nrm(p0, p1) + nrm(p1, p2))
        if m.length < 1e-9: m = nrm(p1, p2)
        m.normalize()
        cos = max(.35, m.dot(nrm(p1, p2)))
        k = d * (bottom_bias if p1.y < cy else 1.) / cos
        out.append((p1.x + m.x * k, p1.y + m.y * k))
    return out

def stroke(points, widths, cap=8):
    """Outline polygon of a polyline with per-point width and round caps."""
    if not isinstance(widths, (list, tuple)): widths = [widths] * len(points)
    P = [Vector(p) for p in points]; L = []; Rt = []
    for i, p in enumerate(P):
        a = P[max(i - 1, 0)]; b = P[min(i + 1, len(P) - 1)]
        t = (b - a).normalized(); n = Vector((-t.y, t.x)); w = widths[i] / 2
        L.append(p + n * w); Rt.append(p - n * w)
    def capf(center, direction, w):
        ang = math.atan2(direction.y, direction.x)
        return [center + Vector((math.cos(ang + math.pi / 2 - math.pi * k / cap), math.sin(ang + math.pi / 2 - math.pi * k / cap))) * w for k in range(1, cap)]
    end = capf(P[-1], (P[-1] - P[-2]).normalized(), widths[-1] / 2)
    start = capf(P[0], (P[0] - P[1]).normalized(), widths[0] / 2)
    poly = L + end + Rt[::-1] + start
    return ccw([tuple(p) for p in poly])

def curve(f, x0, x1, n=24):
    return [(x0 + (x1 - x0) * i / n, f(x0 + (x1 - x0) * i / n)) for i in range(n + 1)]

def mirror(poly):
    return ccw([(-x, y) for x, y in poly])

def shift(poly, dx, dy):
    return [(x + dx, y + dy) for x, y in poly]

def star(cx, cy, r, inner=.32, points=4, rot=0.):
    return ccw([(cx + math.cos(rot + math.pi * k / points) * (r if k % 2 == 0 else r * inner),
                 cy + math.sin(rot + math.pi * k / points) * (r if k % 2 == 0 else r * inner)) for k in range(points * 2)])

# ---------------------------------------------------------------- mesh building
def sphere_point(x, y, h):
    dy = y - C.y; z2 = R * R - x * x - dy * dy
    d = Vector((x, dy, math.sqrt(max(z2, 1e-6)))).normalized()
    return d * (R + h)            # relative to the pivot C

def polygon_mesh(name, polys, h, max_edge=.010, uv=None):
    bm = bmesh.new()
    for poly in polys:   # each polygon separately: overlapping puffs/strokes stay whole
        loop = [Vector((x, y, 0)) for x, y in poly]
        verts = [bm.verts.new(p) for p in loop]
        for tri in tessellate_polygon([loop]):
            try: bm.faces.new([verts[i] for i in tri])
            except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-7)
    for _ in range(4):
        long = [e for e in bm.edges if e.calc_length() > max_edge]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=False)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for v in bm.verts:
        v.co = sphere_point(v.co.x, v.co.y, h)
    bm.normal_update()
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median()) < 0: f.normal_flip()
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    uvl = me.uv_layers.new(name='UV')
    if uv:
        for loop in uvl.data: loop.uv = uv
    for p in me.polygons: p.use_smooth = True
    return me

ROOT_OBJ = None; MATS = {}; COLL = {}
PARTS = []   # catalog of exported objects

def part(name, polys, layer, mat, coll, uv=None, meta=None):
    me = polygon_mesh(name, polys if isinstance(polys[0], list) else [polys], H[layer], uv=uv)
    me.materials.append(MATS[mat])
    ob = bpy.data.objects.new(name, me)
    COLL[coll].objects.link(ob)
    ob.parent = ROOT_OBJ; ob.matrix_parent_inverse.identity(); ob.location = C
    PARTS.append({'name': name, 'material': mat, 'group': coll, **(meta or {})})
    return ob

def sides(fn, base, coll, mat, layer, meta=None, uv=None):
    """fn(sign) -> polygon(s) for the side at x = sign * |x|. L = character's left = +X in head space."""
    for side, sign in (('L', 1), ('R', -1)):
        part(f'{base}_{side}', fn(sign), layer, mat, coll, uv, {**(meta or {}), 'side': side})

# ---------------------------------------------------------------- eyes
def eye_layers(shape, sign):
    w, h, _ = EYE_SHAPES[shape]; cx = sign * EYE_X; cy = EYE_Y
    base = ellipse(cx, cy, w, h, 48)
    rim = stroke(ellipse(cx, cy + .001, w * 1.04, h * 1.02, 24, math.radians(168), math.radians(12)), .0075, cap=4)
    iris = ellipse(cx, cy - h * .05, w * .80, h * .80, 40)
    pupil = ellipse(cx, cy - h * .08, w * .40, h * .46, 32)
    glint = ellipse(cx - w * .19, cy + h * .19, w * .30, w * .30, 20)
    glint2 = ellipse(cx + w * .17, cy - h * .25, w * .13, w * .13, 14)
    return base, rim, iris, pupil, [glint, glint2]

def build_eyes():
    for shape in EYE_SHAPES:
        w, h, _ = EYE_SHAPES[shape]
        meta = {'shape': shape}
        sides(lambda s: eye_layers(shape, s)[0], f'Eye_{shape}_Base', 'Eyes', 'FK_Ink', 'base', meta)
        sides(lambda s: eye_layers(shape, s)[1], f'Eye_{shape}_Rim', 'Eyes', 'FK_Ink', 'ink', meta)
        sides(lambda s: eye_layers(shape, s)[2], f'Eye_{shape}_Iris', 'Eyes', 'FK_Iris', 'iris', meta)
        sides(lambda s: eye_layers(shape, s)[3], f'Eye_{shape}_Pupil', 'Eyes', 'FK_Ink', 'pupil', meta)
        sides(lambda s: eye_layers(shape, s)[4], f'Eye_{shape}_Glint', 'Eyes', 'FK_Glint', 'glint', meta)
        # Upper lid: lives only inside the eye outline and closes through shape keys (Close, TiltOuter,
        # TiltInner), so it never lies on top of the skin around the eye.
        for lr, sign in (('L', 1), ('R', -1)):
            lid_meshes(shape, lr, sign, w, h, meta)
        # Lashes on the outer upper corner.
        for style, flicks in (('soft', 2), ('bold', 3)):
            def lash(sign, flicks=flicks):
                cx = sign * EYE_X; polys = []
                for k in range(flicks):
                    a = math.radians(28 - k * 17)
                    px = cx + sign * math.cos(a) * w * .52; py = EYE_Y + math.sin(a) * h * .50
                    tip = (px + sign * (.010 + .002 * k), py + .006 - .003 * k)
                    polys.append(stroke([(px - sign * .0015, py - .001), ((px + tip[0]) / 2, (py + tip[1]) / 2 + .0015), tip], [.0050, .0035, .0012] if style == 'soft' else [.0062, .0045, .0016], cap=3))
                return polys
            sides(lash, f'Lash_{style}_{shape}', 'Lids', 'FK_Ink', 'lash', {'shape': shape, 'lashes': style})
    # Emotion-only eye states share one size; the Unity side scales them to the chosen shape.
    w, h = .064, .070
    sides(lambda s: [ellipse(s * EYE_X, EYE_Y, w * 1.02, h * 1.02, 48)], 'EyeState_shock_White', 'Eyes', 'FK_EyeWhite', 'iris', {'state': 'shock'})
    sides(lambda s: [ccw(ellipse(s * EYE_X, EYE_Y, w * 1.12, h * 1.12, 48))] , 'EyeState_shock_Outline', 'Eyes', 'FK_Ink', 'base', {'state': 'shock'})
    sides(lambda s: [ellipse(s * EYE_X, EYE_Y - .002, .011, .012, 16)], 'EyeState_shock_Pupil', 'Eyes', 'FK_Ink', 'pupil', {'state': 'shock'})
    sides(lambda s: stroke(curve(lambda x: EYE_Y - .006 + .022 * (1 - ((x - s * EYE_X) / .031) ** 2), s * EYE_X - .031, s * EYE_X + .031, 20), [.006] + [.0095] * 19 + [.006], cap=6),
          'EyeState_closed_happy', 'Eyes', 'FK_Ink', 'ink', {'state': 'closed_happy'})
    def squeeze(sign):   # ">" on the character's right eye, "<" on the left: both point to the nose
        cx = sign * EYE_X; tip = cx - sign * .022
        return stroke([(cx + sign * .020, EYE_Y + .020), (tip, EYE_Y), (cx + sign * .020, EYE_Y - .020)], .0095, cap=6)
    sides(squeeze, 'EyeState_squeeze', 'Eyes', 'FK_Ink', 'ink', {'state': 'squeeze'})
    # Evil glee: narrowed glowing eyes, top edge slanting down to the nose, slit pupil.
    def evil(sign, inset=0.):
        cx = sign * EYE_X; hw = .034 - inset
        top = [(cx + sign * hw * (1 - 2 * i / 12), EYE_Y + .012 - inset - .018 * i / 12) for i in range(13)]
        bottom = [(cx - sign * hw * math.cos(a), EYE_Y - .006 - (.022 - inset) * math.sin(a) + .010 * (1 - math.cos(a)) / 2 * 0) for a in [math.pi * k / 16 for k in range(1, 16)]]
        return [ccw(top + bottom)]
    sides(lambda s: evil(s), 'EyeState_evil_Shape', 'Eyes', 'FK_Ink', 'base', {'state': 'evil'})
    sides(lambda s: evil(s, .0048), 'EyeState_evil_Glow', 'Eyes', 'FK_Glow', 'iris', {'state': 'evil'})
    sides(lambda s: [ellipse(s * (EYE_X - .004), EYE_Y - .008, .0075, .020, 16)], 'EyeState_evil_Pupil', 'Eyes', 'FK_Ink', 'pupil', {'state': 'evil'})
    sides(lambda s: [ellipse(s * (EYE_X + .011), EYE_Y - .004, .006, .006, 10)], 'EyeState_evil_Glint', 'Eyes', 'FK_Glint', 'glint', {'state': 'evil'})
    # Wink: a closed arc with a lash flick at the outer corner.
    def wink(sign):
        cx = sign * EYE_X
        arc = stroke(curve(lambda x: EYE_Y - .004 + .016 * (1 - ((x - cx) / .030) ** 2), cx - .030, cx + .030, 20), [.006] + [.0090] * 19 + [.006], cap=6)
        lash = stroke([(cx + sign * .027, EYE_Y - .001), (cx + sign * .037, EYE_Y + .006), (cx + sign * .043, EYE_Y + .007)], [.0058, .0040, .0016], cap=3)
        return [arc, lash]
    sides(wink, 'EyeState_wink', 'Eyes', 'FK_Ink', 'ink', {'state': 'wink'})

LID_COLS, LID_ROWS, LID_TILT = 16, 6, .34   # tilt: fraction of eye height at the far corner, for weight 1

def lid_meshes(shape, lr, sign, w, h, meta):
    cx, cy = sign * EYE_X, EYE_Y
    W, Hh = w * 1.18, h * 1.12                      # covers the outline and the upper rim
    xs = [-W / 2 + W * i / LID_COLS for i in range(LID_COLS + 1)]
    def top(x): return cy + Hh / 2 * math.sqrt(max(0, 1 - (x / (W / 2)) ** 2)) + .0045
    def bottom(x): return cy - Hh / 2 * math.sqrt(max(0, 1 - (x / (W / 2)) ** 2)) - .0010
    def edge(x, close, tilt_outer, tilt_inner):
        u = x * sign / (W / 2)                          # +1 outer corner, -1 inner corner
        y = top(x) - close * (top(x) - bottom(x)) - tilt_outer * LID_TILT * Hh * (u + 1) / 2 - tilt_inner * LID_TILT * Hh * (1 - u) / 2
        return min(top(x), max(bottom(x), y))
    keys = {'Basis': (0, 0, 0), 'Close': (1, 0, 0), 'TiltOuter': (0, 1, 0), 'TiltInner': (0, 0, 1)}
    def skin(k):
        return [(cx + x, top(x) - (j / LID_ROWS) * (top(x) - edge(x, *k))) for j in range(LID_ROWS + 1) for x in xs]
    def line(k, half=.0030):
        return [(cx + x, edge(x, *k) + d) for d in (half, -half) for x in xs[1:-1]]
    n = LID_COLS + 1
    skin_faces = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(LID_ROWS) for i in range(LID_COLS)]
    m = LID_COLS - 1
    line_faces = [(i, i + 1, m + i + 1, m + i) for i in range(m - 1)]
    for name, layout, faces, mat, layer in ((f'Lid_{shape}_Skin_{lr}', skin, skin_faces, 'FK_Skin', 'lid'),
                                            (f'Lid_{shape}_Line_{lr}', line, line_faces, 'FK_Ink', 'lidline')):
        # With a pure tilt the closed part sits at the corner; keys combine linearly in Unity.
        me = bpy.data.meshes.new(name)
        base = [sphere_point(x, y, H[layer]) for x, y in layout(keys['Basis'])]
        # The basis is collapsed (zero area), so orient faces on the closed shape.
        closed = [sphere_point(x, y, H[layer]) for x, y in layout(keys['Close'])]
        a, b, c = (closed[i] for i in faces[len(faces) // 2][:3])
        if (b - a).cross(c - a).dot(a) < 0: faces = [f[::-1] for f in faces]
        me.from_pydata(base, [], faces); me.update()
        me.uv_layers.new(name='UV'); me.materials.append(MATS[mat])
        for p in me.polygons: p.use_smooth = True
        ob = bpy.data.objects.new(name, me); COLL['Lids'].objects.link(ob)
        ob.parent = ROOT_OBJ; ob.matrix_parent_inverse.identity(); ob.location = C
        ob.shape_key_add(name='Basis')
        for key, k in keys.items():
            if key == 'Basis': continue
            sk = ob.shape_key_add(name=key)
            for i, (x, y) in enumerate(layout(k)): sk.data[i].co = sphere_point(x, y, H[layer])
        PARTS.append({'name': name, 'material': mat, 'group': 'Lids', **meta, 'side': lr})

# ---------------------------------------------------------------- brows (drawn for +X, mirrored)
def brow_shape(style, sign, lr):
    x0, x1 = BROW_X - .032, BROW_X + .032   # inner -> outer on the +X side
    y = BROW_Y
    def arc(L, arch, peak=.6, slope=0.):
        a, b = BROW_X - L / 2, BROW_X + L / 2
        def f(x):
            t = (x - a) / (b - a); s = t / peak * .5 if t < peak else .5 + (t - peak) / (1 - peak) * .5
            return y + slope * (x - BROW_X) + arch * math.sin(math.pi * s)
        return curve(f, a, b, 22)
    def taper(n, w0, w1, w2=None):
        return [w0 + (w1 - w0) * i / (n - 1) if w2 is None else (w0 + (w1 - w0) * (i / ((n - 1) / 2)) if i <= (n - 1) / 2 else w1 + (w2 - w1) * ((i - (n - 1) / 2) / ((n - 1) / 2))) for i in range(n)]
    if style == 'thin':
        pts = arc(.062, .006); poly = stroke(pts, taper(len(pts), .0050, .0045, .0022))
    elif style == 'thick':
        pts = arc(.066, .004); poly = stroke(pts, taper(len(pts), .0130, .0120, .0080))
    elif style == 'arched':
        pts = arc(.064, .016, .55); poly = stroke(pts, taper(len(pts), .0072, .0068, .0034))
    elif style == 'straight':
        pts = curve(lambda x: y + .002, BROW_X - .031, BROW_X + .031, 16); poly = stroke(pts, .0080)
    elif style == 'short':
        pts = curve(lambda x: y + .002 + .002 * math.sin((x - BROW_X + .018) / .036 * math.pi), BROW_X - .018, BROW_X + .018, 10); poly = stroke(pts, .0105, cap=10)
    elif style == 'fluffy':   # chain of overlapping puffs
        polys = []
        for k in range(5):
            t = k / 4; px = BROW_X - .028 + .056 * t; py = y + .007 * math.sin(math.pi * (t * .8 + .1))
            r = .0080 - .0022 * t
            polys.append(ellipse(px, py, r * 2.1, r * 1.8, 16))
        poly = polys
    elif style == 'quirky':   # each side different
        if lr == 'L':
            pts = arc(.060, .018, .45); poly = stroke(pts, taper(len(pts), .0085, .0080, .0040))
        else:
            pts = [(BROW_X - .030, y + .001), (BROW_X + .004, y + .004), (BROW_X + .014, y + .009), (BROW_X + .031, y + .006)]
            poly = stroke(pts, [.0085, .0085, .0080, .0045])
    elif style == 'bold':
        pts = arc(.070, .013, .5); poly = stroke(pts, taper(len(pts), .0140, .0100, .0026))
    polys = poly if isinstance(poly[0], list) else [poly]
    return [p if sign > 0 else mirror(p) for p in polys]

def build_brows():
    for style in BROW_STYLES:
        for lr, sign in (('L', 1), ('R', -1)):
            part(f'Brow_{style}_{lr}', brow_shape(style, sign, lr), 'brow', 'FK_Brow', 'Brows', meta={'style': style, 'side': lr})

# ---------------------------------------------------------------- mouths and lips
def mouth_layers(mid):
    """Returns dict layer -> list of polygons, and the lip base polygon (or None for no lips)."""
    y = MOUTH_Y; L = {}
    def put(layer, *polys): L.setdefault(layer, []).extend(polys)
    def open_shape(w, top, depth, top_curve=.0):
        upper = curve(lambda x: y + top + top_curve * (x / (w / 2)) ** 2, -w / 2, w / 2, 20)
        lower = [(math.cos(a) * w / 2, y + top - math.sin(a) * depth) for a in [math.pi * k / 24 for k in range(1, 24)]]
        return ccw(upper + lower)
    lip = None
    if mid == 'line':
        pts = curve(lambda x: y + .0016 * (x / .021) ** 2, -.021, .021, 12); put('ink', stroke(pts, .0058)); lip = stroke(pts, .0058)
    elif mid == 'smile':
        pts = curve(lambda x: y - .004 + .009 * (x / .027) ** 2, -.027, .027, 16); put('ink', stroke(pts, .0062)); lip = stroke(pts, .0062)
    elif mid in ('grin', 'laugh'):
        w, d = (.050, .030) if mid == 'grin' else (.060, .042)
        shape = open_shape(w, .006, d, -.002)
        put('inner', shape); lip = shape
        top = lambda x: y + .0056 - .0021 * (x / (w / 2)) ** 2
        put('teeth', ccw(curve(top, -w * .40, w * .40, 12) + curve(lambda x: top(x) - .0062, w * .40, -w * .40, 12)))
        put('pupil', ellipse(0, y + .006 - d * .76, w * .44, d * .30, 24))   # tongue
        put('ink', ccw(offset(shape, .0028)))
    elif mid == 'o_small':
        shape = ellipse(0, y - .002, .017, .021, 28); put('inner', shape); lip = shape; put('ink', offset(shape, .0026))
    elif mid == 'o_big':
        shape = ellipse(0, y - .008, .030, .045, 36); put('inner', shape); lip = shape; put('ink', offset(shape, .0030))
        put('pupil', ellipse(0, y - .008 - .045 * .30, .020, .012, 20))
    elif mid == 'wavy':
        pts = curve(lambda x: y + .0035 * math.sin(x / .025 * 2.2 * math.pi), -.025, .025, 30); put('ink', stroke(pts, .0058)); lip = stroke(pts, .0058)
    elif mid == 'frown':
        pts = curve(lambda x: y + .002 - .008 * (x / .024) ** 2, -.024, .024, 16); put('ink', stroke(pts, .0062)); lip = stroke(pts, .0062)
    elif mid == 'wail':
        top = curve(lambda x: y + .004 - .006 * (x / .026) ** 2, -.026, .026, 18)
        bottom = [(math.cos(a) * .023, y - .006 - math.sin(a) * .028) for a in [math.pi * k / 20 for k in range(1, 20)]]
        shape = ccw(top[::-1] + bottom[::-1])
        put('inner', shape); lip = shape; put('ink', offset(shape, .0028)); put('pupil', ellipse(0, y - .026, .024, .011, 20))
    elif mid == 'grit':
        w, h = .052, .022
        se = lambda c: math.copysign(abs(c) ** (2 / 6), c)
        shape = ccw([(w / 2 * se(math.cos(t)), y + h / 2 * se(math.sin(t))) for t in [math.tau * k / 64 for k in range(64)]])
        put('teeth', shape); lip = shape; put('ink', offset(shape, .0026))
        put('lidline', stroke([(-w * .46, y), (w * .46, y)], .0026))
        for k in (-1.5, -.5, .5, 1.5):
            put('lidline', stroke([(k * w * .19, y + h * .44), (k * w * .19, y - h * .44)], .0024, cap=3))
    elif mid == 'smirk':
        pts = [(-.020, y - .001), (-.008, y - .002), (.006, y), (.016, y + .004), (.024, y + .009)]
        put('ink', stroke(pts, [.0050, .0060, .0062, .0060, .0050])); lip = stroke(pts, .0058)
    elif mid == 'squiggle':
        pts = curve(lambda x: y - .002 + .0028 * math.sin(x / .016 * 2 * math.pi + .6), -.016, .016, 24); put('ink', stroke(pts, .0050)); lip = stroke(pts, .0050)
    elif mid == 'flat_down':
        pts = curve(lambda x: y - .0035 * (x / .018) ** 2 + .001, -.018, .018, 12); put('ink', stroke(pts, .0058)); lip = stroke(pts, .0058)
    elif mid == 'panic':
        # Tall screaming mouth: rounded box, one band of upper teeth, tongue with an arched top.
        w, top, bot, rt, rb = .042, y + .008, y - .034, .0045, .008
        def box(x0, x1, y1, arc_top=None, inset=0.):
            x0 += inset; x1 -= inset; y0 = bot + inset; pts = []
            for k in range(9):    # bottom-right corner
                a = -math.pi / 2 + math.pi / 2 * k / 8; pts.append((x1 - rb + math.cos(a) * (rb - inset), y0 + rb - inset + math.sin(a) * (rb - inset)))
            if arc_top is None:
                for k in range(9):
                    a = math.pi / 2 * k / 8; pts.append((x1 - rt + math.cos(a) * (rt - inset), y1 - rt + math.sin(a) * (rt - inset)))
                for k in range(9):
                    a = math.pi / 2 + math.pi / 2 * k / 8; pts.append((x0 + rt + math.cos(a) * (rt - inset), y1 - rt + math.sin(a) * (rt - inset)))
            else:
                pts += curve(arc_top, x1, x0, 20)
            for k in range(9):    # bottom-left corner
                a = math.pi + math.pi / 2 * k / 8; pts.append((x0 + rb - inset + math.cos(a) * (rb - inset), y0 + rb - inset + math.sin(a) * (rb - inset)))
            return ccw(pts)
        shape = box(-w / 2, w / 2, top); put('inner', shape); lip = shape; put('ink', offset(shape, .0026))
        teeth_low = top - .0065
        put('teeth', ccw([(x, max(min(yy, top - .0004), teeth_low)) for x, yy in box(-w / 2, w / 2, top, inset=.0004) if yy >= teeth_low - 1e-9]
                         + [(w / 2 - .0004, teeth_low), (-w / 2 + .0004, teeth_low)]))
        put('pupil', box(-w / 2, w / 2, None, arc_top=lambda x: bot + .010 + .004 * (1 - (x / (w / 2)) ** 2), inset=.0004))
    elif mid == 'evil_grin':
        # Sly grin: a wide smile band with ROUNDED corners (sharp tips made the outline balloon into black
        # wedges), a thin row split and three thin tooth lines.
        hw, cr = .033, .0034
        up = lambda x: y + .001 + .007 * (x / hw) ** 2
        low = lambda x: y - .013 + .013 * (x / hw) ** 2
        mid_r = (up(hw) + low(hw)) / 2 - (up(hw) - low(hw)) / 2 + cr   # corner cap centre height
        upper = curve(up, -hw, hw, 24)
        right = [(hw + cr * math.sin(a), (up(hw) + low(hw)) / 2 + (up(hw) - low(hw)) / 2 * math.cos(a)) for a in [math.pi * k / 10 for k in range(1, 10)]]
        lower = curve(low, hw, -hw, 24)
        left = [(-hw - cr * math.sin(a), (up(hw) + low(hw)) / 2 - (up(hw) - low(hw)) / 2 * math.cos(a)) for a in [math.pi * k / 10 for k in range(1, 10)]]
        shape = ccw(upper + right + lower + left); put('teeth', shape); lip = shape; put('ink', offset(shape, .0022))
        put('lidline', stroke(curve(lambda x: (up(x) + low(x)) / 2, -hw * .80, hw * .80, 16), .0016))
        for k in (-1, 0, 1):
            x = k * hw * .42; put('lidline', stroke([(x, up(x) - .0006), (x, low(x) + .0006)], .0015, cap=3))
    elif mid == 'shout':
        w = .060   # angry yell: arched top, flat bottom (a frown held open), one small fang from the top
        dome_h = .030; base = y - .017
        arch = lambda x: base + dome_h * math.sqrt(max(0., 1 - (x / (w / 2)) ** 2)) ** .8
        upper = [(-math.cos(a) * w / 2, base + dome_h * math.sin(a) ** .8) for a in [math.pi * k / 32 for k in range(33)]]
        lower = curve(lambda x: base - .002 * (1 - (x / (w / 2)) ** 2), w / 2, -w / 2, 16)[1:-1]
        shape = ccw(upper + lower); put('inner', shape); lip = shape; put('ink', offset(shape, .0028))
        fx0 = -.010; put('teeth', ccw([(fx0 - .0055, arch(fx0 - .0055) - .0004), (fx0 + .0055, arch(fx0 + .0055) - .0004), (fx0, arch(fx0) - .0105)]))
        put('pupil', ccw([(x, max(yy, base - .0016 * (1 - (x / (w / 2)) ** 2) + .0004)) for x, yy in ellipse(0, base + .001, w * .62, .016, 28, math.pi, math.tau)] + curve(lambda x: base + .001 + .006 * (1 - (x / (w * .31)) ** 2) ** .5, w * .31, -w * .31, 14)[1:-1]))
    elif mid == 'pout':
        pts = curve(lambda x: y - .001 + .0022 * math.sin(x / .014 * math.pi * 1.5) - .0040 * (x / .014) ** 2, -.014, .014, 20)
        put('ink', stroke(pts, .0056)); lip = stroke(pts, .0056)
    elif mid == 'cheeky':
        w, d = .044, .024   # small open smile with the tongue showing
        shape = open_shape(w, .005, d, .003); put('inner', shape); lip = shape; put('ink', offset(shape, .0026))
        put('pupil', ellipse(.003, y + .005 - d * .62, w * .50, d * .52, 24))
    elif mid == 'dismay':
        w = .050   # "D:" upside-down open grin: round top, flat bottom with the lower teeth
        dome = [(-math.cos(a) * w / 2, y - .012 + math.sin(a) * .030) for a in [math.pi * k / 28 for k in range(29)]]
        bottom = curve(lambda x: y - .012 - .0015 * (1 - (x / (w / 2)) ** 2), w / 2, -w / 2, 16)[1:-1]
        shape = ccw(dome + bottom); put('inner', shape); lip = shape; put('ink', offset(shape, .0028))
        put('teeth', ccw(curve(lambda x: y - .012 - .0015 * (1 - (x / (w / 2)) ** 2) + .0002, -w * .40, w * .40, 12)[::-1]
                         + curve(lambda x: y - .0055 - .0010 * (1 - (x / (w * .40)) ** 2), -w * .40, w * .40, 12)))
    return L, lip

MOUTH_SCALE = 1.25   # all mouths are drawn this much bigger than the shapes above (around MOUTH_Y)

def scaled(poly, k, cx, cy):
    return [(cx + (x - cx) * k, cy + (y - cy) * k) for x, y in poly]

def build_mouths():
    names = {'inner': 'FK_MouthInner', 'teeth': 'FK_Teeth', 'pupil': 'FK_Tongue', 'ink': 'FK_Ink', 'lidline': 'FK_Ink'}
    layers = {'inner': 'inner', 'teeth': 'teeth', 'pupil': 'teeth', 'ink': 'ink', 'lidline': 'glint'}
    suffix = {'inner': 'Inner', 'teeth': 'Teeth', 'pupil': 'Tongue', 'ink': 'Ink', 'lidline': 'Lines'}
    for mid in MOUTHS:
        L, lip = mouth_layers(mid)
        L = {k: [scaled(p, MOUTH_SCALE, 0, MOUTH_Y) for p in v] for k, v in L.items()}
        lip = scaled(lip, MOUTH_SCALE, 0, MOUTH_Y) if lip else None
        for key, polys in L.items():
            if key == 'ink' and mid in OPEN_MOUTHS:
                # outline ring = offset polygon with the opening as a hole
                inner = L.get('inner', L.get('teeth'))[0]
                ring_mesh(f'Mouth_{mid}_Ink', ccw(polys[0]), ccw(inner), H['ink'], mid)
                continue
            part(f'Mouth_{mid}_{suffix[key]}', polys, layers[key], names[key], 'Mouths', meta={'mouth': mid})
        for size, d in LIP_SIZES.items():
            if d == 0 or lip is None or mid not in LIP_MOUTHS: continue
            part(f'Lips_{mid}_{size}', [ccw(offset(lip, d + (.0012 if mid in OPEN_MOUTHS else 0), 1.45))], 'lips', 'FK_Lips', 'Lips', meta={'mouth': mid, 'lips': size})

def ring_mesh(name, outer, inner, h, mouth):
    """Outline between two CCW loops; resampled to the same count, then quads."""
    def resample(poly, n):
        pts = [Vector(p) for p in poly] + [Vector(poly[0])]
        seg = [(pts[i + 1] - pts[i]).length for i in range(len(pts) - 1)]; total = sum(seg); out = []
        for k in range(n):
            t = total * k / n; i = 0
            while t > seg[i]: t -= seg[i]; i += 1
            out.append(pts[i].lerp(pts[i + 1], t / max(seg[i], 1e-9)))
        return out
    n = 96
    o = resample(outer, n); c = Vector((sum(p.x for p in o) / n, sum(p.y for p in o) / n))
    inn = resample(inner, n)
    # align start points by nearest angle
    ang = lambda p: math.atan2(p.y - c.y, p.x - c.x)
    shift_i = min(range(n), key=lambda k: abs((ang(inn[k]) - ang(o[0]) + math.pi) % math.tau - math.pi))
    inn = inn[shift_i:] + inn[:shift_i]
    bm = bmesh.new()
    vo = [bm.verts.new((p.x, p.y, 0)) for p in o]; vi = [bm.verts.new((p.x, p.y, 0)) for p in inn]
    for k in range(n):
        bm.faces.new((vo[k], vo[(k + 1) % n], vi[(k + 1) % n], vi[k]))
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    for v in bm.verts: v.co = sphere_point(v.co.x, v.co.y, h)
    bm.normal_update()
    for f in bm.faces:
        if f.normal.dot(f.calc_center_median()) < 0: f.normal_flip()
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.uv_layers.new(name='UV')
    for p in me.polygons: p.use_smooth = True
    me.materials.append(MATS['FK_Ink'])
    ob = bpy.data.objects.new(name, me); COLL['Mouths'].objects.link(ob)
    ob.parent = ROOT_OBJ; ob.matrix_parent_inverse.identity(); ob.location = C
    PARTS.append({'name': name, 'material': 'FK_Ink', 'group': 'Mouths', 'mouth': mouth})
    return ob

# ---------------------------------------------------------------- anime effects (decals on the head)
def build_effects():
    def fx(name, polys, mat, eff, layer='fx', grow=1.0, about=None):
        if grow != 1.0:
            cx, cy = about
            polys = [scaled(p, grow, cx, cy) for p in polys]
        part(f'Fx_{eff}_{name}', polys, layer, mat, 'Effects', meta={'effect': eff})
    # sweat drop on the character's left temple
    sx, sy = .198, .872   # lower than before, so it is not lost under the hair; clear of wide shocked eyes
    drop = ccw([(sx + math.sin(t) * .0145 * (1 - .55 * max(0, math.cos(t)) ** 2), sy + .012 - (1 - math.cos(t)) * .0145 + .018 * max(0, math.cos(t)) ** 6) for t in [math.tau * k / 40 for k in range(40)]])
    g = dict(grow=2.05, about=(sx, sy))
    fx('Drop', [drop], 'FK_Tear', 'sweat', 'sweat', **g)
    fx('Shine', [ellipse(sx - .004, sy - .004, .005, .008, 12)], 'FK_TearLight', 'sweat', 'sweat_glint', **g)
    fx('Outline', [ccw(offset(drop, .0018))], 'FK_Shock', 'sweat', 'sweat_line', **g)
    # comic anger mark (four bent strokes) on the character's right temple
    ax, ay = -.168, .884   # below the hairline, above the brow end
    marks = []
    # classic cross-popping vein: four arcs (top, right, bottom, left) bowing in toward the centre, ends flaring out
    for q in range(4):
        a = math.pi / 2 + q * math.pi / 2 - math.radians(6)
        d = Vector((math.cos(a), math.sin(a))); t = Vector((-d.y, d.x))
        pts = [tuple(Vector((ax, ay)) + d * (.0068 + .0068 * s * s) + t * (.0074 * s)) for s in [-1 + 2 * i / 14 for i in range(15)]]
        marks.append(stroke(pts, .0044, cap=2))
    fx('Mark', marks, 'FK_Anger', 'anger_mark', grow=3.0, about=(ax, ay))
    # shock lines: three radial dashes beside each eye
    lines = []
    for sign in (1, -1):
        for k in range(3):
            a = math.radians(-22 + k * 22)
            d = Vector((sign * math.cos(a), math.sin(a)))
            p = Vector((sign * .150, .826)) + d * .010   # kept under the sweat drop
            lines.append(stroke([tuple(p), tuple(p + d * .034)], [.0080, .0036], cap=4))
    fx('Lines', lines, 'FK_Shock', 'shock_lines')
    # tears: streams from the eyes down the cheeks
    for lr, sign in (('L', 1), ('R', -1)):
        x0 = sign * (EYE_X + .004)
        pts = [(x0 + sign * .003 * math.sin(i / 10 * math.pi * 1.5), EYE_Y - .036 - i * .0062) for i in range(11)]
        fx(f'Stream_{lr}', [stroke(pts, [.013 + .005 * (i / 10) for i in range(11)], cap=8)], 'FK_Tear', 'tears', 'tear')
        fx(f'Shine_{lr}', [stroke([(x0 - sign * .002, EYE_Y - .040), (x0 - sign * .0015, EYE_Y - .060)], .0028, cap=4)], 'FK_TearLight', 'tears', 'top')
    # blush with hatching
    for lr, sign in (('L', 1), ('R', -1)):
        bx, by = sign * .118, .762
        fx(f'Cheek_{lr}', [ellipse(bx, by, .046, .024, 32)], 'FK_Blush', 'blush', 'blush')
        fx(f'Hatch_{lr}', [stroke([(bx - .011 + k * .011 + .004, by + .006), (bx - .011 + k * .011 - .004, by - .006)], .0028, cap=3) for k in range(3)], 'FK_BlushLine', 'blush', 'base')
    # joy sparkles around the head sides
    fx('Stars', [star(.190, .862, .024), star(.168, .950, .015), star(-.196, .884, .021), star(-.160, .962, .014)], 'FK_Spark', 'sparkles')
    # evil glee: shadow over the upper face, under eyes and brows
    # (shade is a shell over the upper half of the head; see head_shade)
    # busted anger: radial strokes around the upper face
    rays = []
    for k in range(13):
        a = math.radians(-25 + k * (230 / 12)); d = Vector((math.cos(a), math.sin(a)))
        if 128 < math.degrees(a) < 160: continue   # leave room for the anger mark
        p = Vector((0, .80)) + d * (.168 + .008 * (k % 2))
        rays.append(stroke([tuple(p), tuple(p + d * (.044 - .012 * (k % 2)))], [.0110, .0026], cap=4))
    fx('Rays', rays, 'FK_Shock', 'burst')
    # gloom: wavy vertical lines on the forehead
    waves = []
    for k in range(6):
        x0 = -.105 + k * .042; top = 1.0 - .014 * abs(k - 2.5)
        waves.append(stroke([(x0 + .0065 * math.sin(i / 17 * math.pi * 3), top - i * .0068) for i in range(18)], [.0040] + [.0068] * 16 + [.0040], cap=3))
    fx('Waves', waves, 'FK_Gloom', 'gloom')
    # wink: one star by the winking (right) eye
    fx('Star', [star(-.162, .752, .027, inner=.34), star(-.190, .790, .012)], 'FK_Spark', 'wink_star', 'top')

SHADE_CUT, SHADE_LIFT = .758, .0045   # head-space height of the shadow's lower edge; distance above the skin

def shade_alpha(v):   # v: 0 at the shade's lower edge (under the eyes), 1 at the crown
    sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / (b - a))))
    return sm(0, .10, v) * (.30 + .70 * sm(.05, .65, v))

def shade_gradient_material():
    """Writes Resources/CuteFaceKit/ShadeGradient.png and shows FK_Shade flat (emission) with that alpha."""
    img = bpy.data.images.new('ShadeGradient', 4, 256, alpha=True)
    img.pixels = [c for y in range(256) for c in [1, 1, 1, shade_alpha((y + .5) / 256)] * 4]
    img.alpha_mode = 'STRAIGHT'; img.filepath_raw = str(OUT_UNITY / 'ShadeGradient.png'); img.file_format = 'PNG'
    img.save(); img.pack()
    m = MATS['FK_Shade']; nt = m.node_tree; m.surface_render_method = 'BLENDED'
    out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    em = nt.nodes.new('ShaderNodeEmission'); em.name = 'Flat'; em.inputs['Color'].default_value = nt.nodes['Principled BSDF'].inputs['Base Color'].default_value
    tx = nt.nodes.new('ShaderNodeTexImage'); tx.name = 'Gradient'; tx.image = img; tx.extension = 'EXTEND'
    tr = nt.nodes.new('ShaderNodeBsdfTransparent'); tr.name = 'Clear'
    mx = nt.nodes.new('ShaderNodeMixShader'); mx.name = 'Fade'
    nt.links.new(tx.outputs['Alpha'], mx.inputs[0]); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(em.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], out.inputs['Surface'])

def head_shade(head):
    """Evil glee shadow: one even translucent layer over the whole upper half of the head (top and back too),
    built from the head mesh itself so it hugs the skull where the face sphere does not reach."""
    bm = bmesh.new(); bm.from_mesh(head.data)
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=(0, SHADE_CUT, 0), plane_no=(0, 1, 0), clear_inner=True)
    bm.normal_update()
    for v in bm.verts: v.co = v.co + v.normal * SHADE_LIFT - C
    me = bpy.data.meshes.new('Fx_shade_Shell'); bm.to_mesh(me); bm.free()
    me.materials.clear(); me.materials.append(MATS['FK_Shade'])
    if not me.uv_layers: me.uv_layers.new(name='UV')
    for p in me.polygons: p.use_smooth = True
    # V runs 0 at the lower edge to 1 at the crown; the ShadeGradient texture fades the violet out downwards
    lo = min(v.co.y for v in me.vertices); hi = max(v.co.y for v in me.vertices)
    for uv in me.uv_layers:
        for l in me.loops: uv.data[l.index].uv = (.5, .02 + .96 * (me.vertices[l.vertex_index].co.y - lo) / (hi - lo))
    shade_gradient_material()
    ob = bpy.data.objects.new('Fx_shade_Shell', me); COLL['Effects'].objects.link(ob)
    ob.parent = ROOT_OBJ; ob.matrix_parent_inverse.identity(); ob.location = C
    PARTS.append({'name': 'Fx_shade_Shell', 'material': 'FK_Shade', 'group': 'Effects', 'effect': 'shade'})

def skin_uvs(head):
    """Lids copy the head's UVs and normals where they sit, so they shade exactly like the skin around the eye."""
    from mathutils.bvhtree import BVHTree
    from mathutils.interpolate import poly_3d_calc
    me = head.data; uv = me.uv_layers.active.data
    tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices[:] for p in me.polygons])
    for ob in ROOT_OBJ.children:
        if not (ob.name.startswith('Lid_') and '_Skin_' in ob.name): continue
        luv = ob.data.uv_layers['UV'].data
        normals = []
        # Sample where the lid is when closed: the basis is collapsed onto the top edge.
        closed = ob.data.shape_keys.key_blocks['Close'].data if ob.data.shape_keys else None
        where = [(closed[i].co if closed else v.co) for i, v in enumerate(ob.data.vertices)]
        for v in ob.data.vertices:
            hit, _, index, _ = tree.find_nearest(where[v.index] + C)
            poly = me.polygons[index]
            weights = poly_3d_calc([me.vertices[i].co for i in poly.vertices], hit)
            normals.append(sum((me.vertices[i].normal * w for i, w in zip(poly.vertices, weights)), Vector()).normalized())
        for loop in ob.data.loops:
            p = where[loop.vertex_index] + C
            hit, _, index, _ = tree.find_nearest(p)
            poly = me.polygons[index]
            weights = poly_3d_calc([me.vertices[i].co for i in poly.vertices], hit)
            luv[loop.index].uv = sum((uv[li].uv * w for li, w in zip(poly.loop_indices, weights)), Vector((0, 0)))
        ob.data.normals_split_custom_set_from_vertices(normals)

# ---------------------------------------------------------------- scene, export, preview
def make_materials():
    for name, col in MATERIALS.items():
        m = bpy.data.materials.new(name); m.diffuse_color = (*col, MATERIAL_ALPHA.get(name, 1)); m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (*col, 1)
        if name in MATERIAL_ALPHA:
            b.inputs['Alpha'].default_value = MATERIAL_ALPHA[name]; m.surface_render_method = 'BLENDED'
        b.inputs['Roughness'].default_value = .22 if name in ('FK_Glint', 'FK_Iris', 'FK_Tear', 'FK_EyeWhite') else .6
        MATS[name] = m
    tex = bpy.data.images.load(str(SRC / 'Textures/Textures_4.png'), check_existing=True); tex.pack()
    m = MATS['FK_Skin']; nodes = m.node_tree.nodes
    t = nodes.new('ShaderNodeTexImage'); t.image = tex
    m.node_tree.links.new(t.outputs['Color'], nodes['Principled BSDF'].inputs['Base Color'])
    return tex

def hexcol(h):
    h = h.lstrip('#'); return tuple(((int(h[i:i + 2], 16) / 255) ** 2.2) for i in (0, 2, 4))

def main():
    global ROOT_OBJ
    if (OUT_BLEND / 'CuteMini_FaceKit.blend').exists() and '--force' not in sys.argv:
        print('FACEKIT REFUSED: CuteMini_FaceKit.blend is the source now; hand edits would be lost. '
              'Export from Blender instead, or pass --force to rebuild from scratch.')
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    tex = make_materials()
    for name in ['00 Reference', 'Eyes', 'Lids', 'Brows', 'Mouths', 'Lips', 'Effects', '90 Preview']:
        c = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(c); COLL[name] = c
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=str(SRC / 'Meshes/Heads/Head.fbx'))
    ref = [o for o in bpy.data.objects if o not in before]
    head = next(o for o in ref if o.type == 'MESH')
    for o in ref:
        for c in list(o.users_collection): c.objects.unlink(o)
        COLL['00 Reference'].objects.link(o)
    for slot in head.material_slots:
        for n in slot.material.node_tree.nodes:
            if n.type == 'TEX_IMAGE': n.image = tex
    ROOT_OBJ = bpy.data.objects.new('CuteFaceKit', None)
    bpy.context.scene.collection.objects.link(ROOT_OBJ)
    ROOT_OBJ.matrix_world = head.matrix_world.copy()
    ROOT_OBJ['Pivot'] = 'Every child pivots at the face-sphere centre; see catalog.json'
    build_eyes(); build_brows(); build_mouths(); build_effects(); head_shade(head)
    skin_uvs(head)

    OUT_UNITY.mkdir(parents=True, exist_ok=True); OUT_BLEND.mkdir(parents=True, exist_ok=True)
    # Part metadata travels with the objects, so hand edits in the .blend keep it.
    for p in PARTS:
        ob = bpy.data.objects[p['name']]
        for key, value in p.items():
            if key not in ('name', 'material'): ob[key] = value
    settings = {
        'version': 1, 'note': 'Stable ids. Exported from CuteMini_FaceKit.blend (Export to Unity); edit there, not here.',
        'pivot': {'center': list(C), 'radius': R, 'space': 'Head.fbx mesh space, +Y up, +Z forward'},
        'eyeShapes': [{'id': k, 'width': v[0], 'height': v[1], 'defaultLid': v[2]} for k, v in EYE_SHAPES.items()],
        'irisColors': [{'id': k, 'color': v} for k, v in IRIS_COLORS.items()],
        'lashes': LASHES, 'browStyles': BROW_STYLES,
        'browColors': [{'id': k, 'color': v} for k, v in BROW_COLORS.items()],
        'lipSizes': list(LIP_SIZES), 'lipColors': [{'id': k, 'color': v} for k, v in LIP_COLORS.items()],
        'mouthSizes': [{'id': k, 'scale': v} for k, v in MOUTH_SIZES.items()],
        'emotions': [{'id': k, **v} for k, v in EMOTIONS.items()],
        'femaleOnly': {'brows': ['thin', 'arched'], 'lips': [l for l in LIP_SIZES if l != 'none']},
        'effects': EFFECTS, 'presets': [{'id': k, **v} for k, v in PRESETS.items()],
        'lookTravel': LOOK, 'lidRollFull': LID_ROLL_FULL, 'stateEyeWidth': .064,
    }
    bpy.data.texts.new('catalog_settings.json').write(json.dumps(settings, indent=1))
    exporter = bpy.data.texts.new('export_to_unity.py')
    exporter.write((ROOT / 'Tools/cute-face-kit-export.py').read_text(encoding='utf-8'))
    exporter.use_module = True   # registers the panel on load when the user allows scripts
    scope = {'__name__': 'cute_face_kit_export'}
    exec(compile(exporter.as_string(), 'export_to_unity.py', 'exec'), scope)
    print('FACEKIT', scope['export_kit'](out_root=OUT_UNITY, save=False))
    bpy.data.texts.new('START_HERE').write(
        'CUTE MINI FACE KIT (original parts) - THIS FILE IS THE SOURCE\n'
        '\n'
        'Edit here, then export:\n'
        ' 1. Scripting tab > export_to_unity.py > Run Script (once per Blender session).\n'
        ' 2. 3D View > sidebar (N) > Cute Face Kit > Export to Unity. It writes the FBX and catalog.json\n'
        '    into the Unity project and saves this file.\n'
        ' 3. Unity > I\'m Human > Fete > Refa materialele si scena kitului.\n'
        '\n'
        'Free to change: shapes (Edit Mode), positions/sizes of parts (moves are baked on export),\n'
        'FK_* material colours, numbers in catalog_settings.json (emotions, colour lists, presets).\n'
        'Keep: part names, the collections Eyes/Lids/Brows/Mouths/Lips/Effects, custom properties.\n'
        'Lids (Lid_*) close through shape keys Close/TiltOuter/TiltInner: edit the Basis and the keys together.\n'
        '90 Preview holds sample heads that share the part meshes; it is only for looking.\n'
        'Tools/build-cute-face-kit.py would rebuild from scratch and refuses to overwrite this file without --force.\n')
    build_preview(head)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND / 'CuteMini_FaceKit.blend'))
    print('FACEKIT parts', len(PARTS))
    print('FACEKIT_COMPLETE')

# ---------------------------------------------------------------- Blender preview (same posing rules as Unity)
def pose_matrix(anchor, dx=0., dy=0., roll=0., side_sign=1, scale=1.):
    """Same rules as CuteFaceKit.cs. Rotations about the pivot slide a part over the face sphere.
    dx/dy: metres toward +X / up. roll > 0 lifts the inner end (toward the nose)."""
    a = anchor.normalized()
    m = Matrix.Identity(4)
    if scale != 1:
        T = Matrix.Translation(anchor); m = T @ Matrix.Scale(scale, 4) @ T.inverted()
    if roll: m = Matrix.Rotation(-math.radians(roll) * side_sign, 4, a) @ m
    if dy: m = Matrix.Rotation(dy / R, 4, a.cross(Vector((0, 1, 0))).normalized()) @ m
    if dx: m = Matrix.Rotation(dx / R, 4, a.cross(Vector((1, 0, 0))).normalized()) @ m
    return m

def anchor_of(ob):
    vs = [v.co for v in ob.data.vertices]
    return sum(vs, Vector()) / len(vs)

def build_preview(head):
    """Assembles sample heads per emotion in the 90 Preview collection and renders contact sheets."""
    objs = {o.name: o for o in ROOT_OBJ.children}
    coll = COLL['90 Preview']
    def place(name, root, matrix, color=None):
        src = objs[name]; ob = bpy.data.objects.new(name + '.pv', src.data); coll.objects.link(ob); ob.visible_shadow = False
        ob.parent = root; ob.matrix_parent_inverse.identity(); ob.matrix_basis = Matrix.Translation(C) @ matrix
        if color is not None:
            m = src.data.materials[0].copy(); m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*color, 1)
            m.diffuse_color = (*color, 1); ob.material_slots[0].link = 'OBJECT'; ob.material_slots[0].material = m
        return ob
    def assemble(look, emo, offset_xy, hair_color=(.10, .07, .05)):
        root = bpy.data.objects.new('Preview', None); coll.objects.link(root)
        root.matrix_world = Matrix.Translation((offset_xy[0], 0, offset_xy[1])) @ head.matrix_world
        h = bpy.data.objects.new('Head.pv', head.data); coll.objects.link(h); h.parent = root; h.matrix_parent_inverse.identity()
        e = EMOTIONS[emo]; shape = look['eyeShape']; w, hh, default_lid = EYE_SHAPES[shape]
        iris = hexcol(IRIS_COLORS[look['iris']])
        for i, (lr, sign) in enumerate((('L', 1), ('R', -1))):
            ep = e['eyes'][i]; anchor = sphere_point(sign * EYE_X, EYE_Y, 0)
            sc = ep['scale']; m = pose_matrix(anchor, scale=sc)
            look_m = pose_matrix(anchor, dx=ep['lookX'] * LOOK, dy=ep['lookY'] * LOOK) @ m
            if ep['state'] == 'open':
                place(f'Eye_{shape}_Base_{lr}', root, m); place(f'Eye_{shape}_Rim_{lr}', root, m)
                pm = look_m @ pose_matrix(sphere_point(sign * EYE_X, EYE_Y - hh * .08, 0), scale=ep['pupil'])
                place(f'Eye_{shape}_Iris_{lr}', root, look_m, iris); place(f'Eye_{shape}_Pupil_{lr}', root, pm)
                place(f'Eye_{shape}_Glint_{lr}', root, m)
                lid = max(ep['lid'], default_lid) if ep['lid'] >= 0 else 0
                if lid > .02:
                    for part_name in (f'Lid_{shape}_Skin_{lr}', f'Lid_{shape}_Line_{lr}'):
                        ob = place(part_name, root, m)
                        ob.data = ob.data.copy(); ob.data.shape_keys.key_blocks  # own weights per preview copy
                        kb = ob.data.shape_keys.key_blocks
                        kb['Close'].value = lid
                        kb['TiltOuter'].value = max(0, ep['lidRoll']) / LID_ROLL_FULL
                        kb['TiltInner'].value = max(0, -ep['lidRoll']) / LID_ROLL_FULL
                if look['lashes'] != 'none' and lid < .25: place(f'Lash_{look["lashes"]}_{shape}_{lr}', root, m)
            else:
                st = ep['state']; sm = pose_matrix(anchor, scale=sc * (w / .064 if st == 'shock' else 1))
                for name in objs:
                    if name.startswith(f'EyeState_{st}_') and name.endswith(f'_{lr}'): place(name, root, sm)
            bp = e['brows'][i]; banchor = sphere_point(sign * BROW_X, BROW_Y, 0)
            place(f'Brow_{look["brows"]}_{lr}', root, pose_matrix(banchor, dx=-bp['inward'] * sign, dy=bp['raise'], roll=bp['roll'], side_sign=sign),
                  hair_color if look['browColor'] == 'hair' else hexcol(BROW_COLORS[look['browColor']]))
        mid = e['mouth']; s = MOUTH_SIZES[look['mouthSize']]; mm = pose_matrix(sphere_point(0, MOUTH_Y, 0), scale=s)
        for name in objs:
            if name.startswith(f'Mouth_{mid}_'): place(name, root, mm)
        if look['lips'] != 'none' and f'Lips_{mid}_{look["lips"]}' in objs:
            place(f'Lips_{mid}_{look["lips"]}', root, mm, hexcol(LIP_COLORS[look['lipColor']]))
        for fx in e['effects']:
            for name in objs:
                if name.startswith(f'Fx_{fx}_'): place(name, root, Matrix.Identity(4))
        return root
    scene = bpy.context.scene
    for name in ['00 Reference', 'Eyes', 'Lids', 'Brows', 'Mouths', 'Lips', 'Effects']:
        COLL[name].hide_render = True
    ROOT_OBJ.hide_render = True
    world = bpy.data.worlds.new('Studio'); world.use_nodes = True
    world.node_tree.nodes['Background'].inputs[0].default_value = (.16, .19, .26, 1); world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    scene.world = world
    for name, pos, power in [('Key', (-2, -3, 3), 260), ('Fill', (2, -2, 1.5), 140), ('Rim', (0, 2, 2.5), 160)]:
        d = bpy.data.lights.new(name, 'AREA'); d.energy = power; d.size = 3
        o = bpy.data.objects.new(name, d); coll.objects.link(o); o.location = pos
        o.rotation_euler = (Vector((0, 0, .9)) - o.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.engine = 'BLENDER_EEVEE'; scene.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('Sheet Camera', bpy.data.cameras.new('Sheet Camera')); coll.objects.link(cam); scene.camera = cam
    cam.data.type = 'ORTHO'; cam.rotation_euler = (math.pi / 2, 0, 0)
    # Sheet 1: both samples x all emotions
    emos = list(EMOTIONS)
    for row, pid in enumerate(PRESETS):
        for col, emo in enumerate(emos):
            assemble(PRESETS[pid], emo, ((col % 7) * .72, -(row * 3 + col // 7) * .78))
    if RENDER:
        cam.data.ortho_scale = 5.2; cam.location = (2.16, -5, .87 - .78 * 2.5)
        scene.render.resolution_x = 2100; scene.render.resolution_y = 2000
        scene.render.filepath = str(OUT_BLEND / 'contact-sheet-emotions.png'); bpy.ops.render.render(write_still=True)
    # Sheet 2: options on a neutral head (eyes x iris, brows, lips, lashes)
    for o in list(coll.objects):
        if o.type in ('EMPTY', 'MESH'): bpy.data.objects.remove(o)
    base = dict(PRESETS['sample_male'])
    variants = []
    for shape in EYE_SHAPES: variants.append(dict(base, eyeShape=shape, iris=list(IRIS_COLORS)[len(variants) % 6]))
    for iris in IRIS_COLORS: variants.append(dict(base, iris=iris))
    for b in BROW_STYLES: variants.append(dict(base, brows=b))
    for lips in ['thin', 'medium', 'full']: variants.append(dict(base, lips=lips, lipColor='rose', mouthSize='regular'))
    for lash in ['soft', 'bold']: variants.append(dict(base, lashes=lash, eyeShape='oval'))
    for size in MOUTH_SIZES: variants.append(dict(base, mouthSize=size, lips='medium'))
    for i, v in enumerate(variants):
        assemble(v, 'neutral' if i < len(variants) - 3 else 'happy', ((i % 8) * .72, -(i // 8) * .78))
    if RENDER:
        rows = (len(variants) + 7) // 8
        cam.data.ortho_scale = 5.9; cam.location = (2.52, -5, .87 - .78 * (rows - 1) / 2 - .1)
        scene.render.resolution_x = 2200; scene.render.resolution_y = int(2200 * (rows * .78 + .3) / 5.9)
        scene.render.filepath = str(OUT_BLEND / 'contact-sheet-options.png'); bpy.ops.render.render(write_still=True)
    for o in list(coll.objects):
        if o.type in ('EMPTY', 'MESH'): bpy.data.objects.remove(o)
    assemble(PRESETS['sample_male'], 'neutral', (-.4, 0)); assemble(PRESETS['sample_female'], 'neutral', (.4, 0))
    cam.data.ortho_scale = 1.7; cam.location = (0, -5, .87)

main()

# Cute Mini face kit: export from the .blend to Unity.
#
# The .blend (ArtSource/Characters/CuteMini/FaceKit/CuteMini_FaceKit.blend) is the source of the kit.
# This script lives inside it as the text "export_to_unity.py". Run it once (Scripting tab > Run Script)
# and a "Cute Face Kit" tab appears in the 3D View sidebar (N) with an "Export to Unity" button.
#
# The button:
#   1. bakes any move/rotate/scale you gave a part into its mesh and puts its origin back on the shared
#      pivot (Unity rotates parts about that point for emotions, so origins must not move);
#   2. writes CuteFaceKit.fbx and catalog.json into Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit;
#   3. saves the .blend.
# Part metadata comes from each object's custom properties, colours from the FK_* materials, and the rest
# of the catalog (emotions, colour lists, presets) from the text "catalog_settings.json".
import json
from pathlib import Path

import bpy
from mathutils import Matrix, Vector

ROOT_NAME = 'CuteFaceKit'
SETTINGS_TEXT = 'catalog_settings.json'
UNITY_FOLDER = 'Assets/Art/Characters/CuteFaceKit/Resources/CuteFaceKit'
GROUPS = ('Eyes', 'Lids', 'Brows', 'Mouths', 'Lips', 'Effects')
PART_KEYS = ('side', 'shape', 'state', 'style', 'mouth', 'lips', 'lashes', 'effect')
REQUIRED = ('Eye_round_Base_L', 'Eye_round_Base_R', 'Mouth_line_Ink', 'Brow_straight_L', 'Brow_straight_R')


def project_root():
    blend = Path(bpy.data.filepath)
    for parent in blend.parents:
        if (parent / 'Assets').is_dir() and (parent / 'ProjectSettings').is_dir():
            return parent
    raise RuntimeError('Save the .blend inside the Unity project (ArtSource/...) before exporting.')


def material_hex(material):
    node = material.node_tree.nodes.get('Principled BSDF') if material.use_nodes else None
    color = node.inputs['Base Color'].default_value if node else material.diffuse_color
    alpha = node.inputs['Alpha'].default_value if node else 1.0
    text = '#%02X%02X%02X' % tuple(round(max(0., min(1., c)) * 255) for c in color[:3])
    return text + ('%02X' % round(alpha * 255) if alpha < .999 else '')


def export_kit(out_root=None, save=True):
    """Returns a short report. Raises RuntimeError with a readable message on problems."""
    root = bpy.data.objects.get(ROOT_NAME)
    if root is None:
        raise RuntimeError(f'No "{ROOT_NAME}" empty in this file.')
    text = bpy.data.texts.get(SETTINGS_TEXT)
    if text is None:
        raise RuntimeError(f'Text "{SETTINGS_TEXT}" is missing.')
    try:
        settings = json.loads(text.as_string())
    except ValueError as error:
        raise RuntimeError(f'{SETTINGS_TEXT} is not valid JSON: {error}')
    pivot = Vector(settings['pivot']['center'])
    if bpy.context.mode != 'OBJECT':
        bpy.ops.object.mode_set(mode='OBJECT')

    parts, names, baked = [], set(), 0
    home = Matrix.Translation(pivot)
    for ob in sorted(root.children, key=lambda o: o.name):
        if ob.type != 'MESH':
            continue
        if ob.matrix_basis != home:
            # Bake the user's move/rotate/scale into the mesh (and its shape keys), origin back on the pivot.
            ob.data.transform(home.inverted() @ ob.matrix_basis, shape_keys=True)
            ob.matrix_basis = home
            baked += 1
        if not ob.material_slots or ob.material_slots[0].material is None:
            raise RuntimeError(f'{ob.name} has no material.')
        group = next((c.name for c in ob.users_collection if c.name in GROUPS), ob.get('group'))
        if group is None:
            raise RuntimeError(f'{ob.name} is not in one of the collections {", ".join(GROUPS)}.')
        part = {'name': ob.name, 'material': ob.material_slots[0].material.name, 'group': group}
        for key in PART_KEYS:
            if key in ob:
                part[key] = ob[key]
        parts.append(part)
        names.add(ob.name)
    missing = [n for n in REQUIRED if n not in names]
    if missing:
        raise RuntimeError('Unity needs these parts, keep their names: ' + ', '.join(missing))

    materials = [{'name': m.name, 'color': material_hex(m)} for m in sorted(bpy.data.materials, key=lambda m: m.name)
                 if m.name.startswith('FK_') and '.' not in m.name]   # preview copies are FK_x.001
    catalog = dict(settings)
    catalog['materials'] = materials
    catalog['parts'] = parts

    out = Path(out_root) if out_root else project_root() / UNITY_FOLDER
    out.mkdir(parents=True, exist_ok=True)
    selected = [o for o in bpy.context.selected_objects]
    active = bpy.context.view_layer.objects.active
    bpy.ops.object.select_all(action='DESELECT')
    export = [root] + [o for o in root.children if o.type == 'MESH']
    for o in export:
        o.hide_select = False
        o.hide_set(False)
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out / 'CuteFaceKit.fbx'), use_selection=True, object_types={'EMPTY', 'MESH'},
                             apply_scale_options='FBX_SCALE_UNITS', mesh_smooth_type='FACE', add_leaf_bones=False,
                             bake_anim=False, path_mode='STRIP', axis_forward='-Z', axis_up='Y')
    (out / 'catalog.json').write_text(json.dumps(catalog, indent=1), encoding='utf-8')
    bpy.ops.object.select_all(action='DESELECT')
    for o in selected:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active
    if save and bpy.data.filepath:
        bpy.ops.wm.save_mainfile()
    return f'Exported {len(parts)} parts' + (f', fixed {baked} moved origin(s)' if baked else '') + '.'


class CUTEFACEKIT_OT_export(bpy.types.Operator):
    bl_idname = 'cutefacekit.export'
    bl_label = 'Export to Unity'
    bl_description = 'Write CuteFaceKit.fbx and catalog.json into the Unity project and save this file'

    def execute(self, context):
        try:
            report = export_kit()
        except RuntimeError as error:
            self.report({'ERROR'}, str(error))
            context.scene['cutefacekit_last'] = 'ERROR: ' + str(error)
            return {'CANCELLED'}
        self.report({'INFO'}, report)
        context.scene['cutefacekit_last'] = report
        return {'FINISHED'}


class CUTEFACEKIT_PT_panel(bpy.types.Panel):
    bl_label = 'Cute Face Kit'
    bl_space_type = 'VIEW_3D'
    bl_region_type = 'UI'
    bl_category = 'Cute Face Kit'

    def draw(self, context):
        col = self.layout.column()
        col.operator(CUTEFACEKIT_OT_export.bl_idname, icon='EXPORT')
        col.label(text=context.scene.get('cutefacekit_last', 'Not exported in this session.'))
        col.separator()
        col.label(text='Edit shapes in Edit Mode.')
        col.label(text='Keep part names.')
        col.label(text='Then: Unity > I\'m Human > Fețe >')
        col.label(text='Refă materialele și scena kitului')


CLASSES = (CUTEFACEKIT_OT_export, CUTEFACEKIT_PT_panel)


def register():
    for cls in CLASSES:
        if hasattr(bpy.types, cls.__name__):
            bpy.utils.unregister_class(getattr(bpy.types, cls.__name__))
        bpy.utils.register_class(cls)


if __name__ == '__main__':
    register()

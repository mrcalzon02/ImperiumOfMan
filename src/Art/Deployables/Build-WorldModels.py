"""Build deployed machine models with Blender. Run with --python script -- OUTPUT REVIEW."""
import math
import struct
import sys
from pathlib import Path

import bpy
import bmesh
from mathutils import Vector


class Machine:
    def __init__(self, name, palette):
        self.name = name
        self.parts = []
        self.palette = {key: tuple(int(hexcolor[n:n+2], 16) / 255 for n in (0, 2, 4))
                        for key, hexcolor in palette.items()}

    def add(self, name, skin):
        part = bpy.context.object
        part.name = name
        self.parts.append((part, skin))
        return part

    def box(self, name, skin, center, size, bevel=.04, rotation=0):
        bpy.ops.mesh.primitive_cube_add(size=1, location=center, rotation=(0, 0, rotation))
        obj = self.add(name, skin)
        obj.dimensions = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        self.bevel(obj, min(bevel, min(size) * .28))
        return obj

    def bevel(self, obj, width):
        if width:
            modifier = obj.modifiers.new("Machined edge", "BEVEL")
            modifier.width = width
            modifier.segments = 2

    def shell(self, name, skin, outline, bottom, top, crown=.82):
        count = len(outline)
        y_mid = sum(y for _,y in outline) / count
        points = [(x,y,bottom) for x,y in outline] + [(x,y,top-.045) for x,y in outline]
        points.extend((crown*x,y_mid+(y-y_mid)*crown,top) for x,y in outline)
        faces = [tuple(reversed(range(count))), tuple(range(count*2,count*3))]
        faces.extend((level+i,level+(i+1)%count,level+(i+1)%count+count,level+i+count)
                     for level in (0,count) for i in range(count))
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(points,[],faces)
        obj = bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        self.parts.append((obj,skin))

    def vents(self, x, y, z, count, pitch, depth):
        for i in range(count):
            self.box("Recessed cooling grille", "rubber",
                     (x+(i-(count-1)/2)*pitch,y,z), (pitch*.53,depth,.012), .003)

    def shaft(self, name, skin, a, b, radius, tip=None, sides=10, bevel=.012):
        direction = Vector(b) - Vector(a)
        bpy.ops.mesh.primitive_cone_add(vertices=sides, radius1=radius, radius2=radius if tip is None else tip,
                                      depth=direction.length, location=(Vector(a) + Vector(b)) / 2)
        obj = self.add(name, skin)
        obj.rotation_euler = direction.to_track_quat("Z", "Y").to_euler()
        self.bevel(obj, bevel)
        return obj

    def bolt(self, x, y, z):
        self.shaft("Captive fastener", "edge", (x, y, z), (x, y, z + .018), .032, sides=6, bevel=0)

    def coil(self, label, center, radius, skin, start, stop):
        points = [(center[0] + radius * math.cos(t), center[1], center[2] + radius * math.sin(t))
                  for t in [start + (stop - start) * i / 12 for i in range(13)]]
        ring = 10
        vertices = []
        for x,y,z in points:
            radial = Vector((x-center[0],0,z-center[2])).normalized()
            for side in range(ring):
                angle = math.tau*side/ring
                point = Vector((x,y,z)) + .074*(math.cos(angle)*radial + Vector((0,math.sin(angle),0)))
                vertices.append(tuple(point))
        faces = [tuple(reversed(range(ring))),tuple(range(len(vertices)-ring,len(vertices)))]
        faces.extend((level+i,level+(i+1)%ring,level+(i+1)%ring+ring,level+i+ring)
                     for level in range(0,len(vertices)-ring,ring) for i in range(ring))
        mesh = bpy.data.meshes.new(label)
        mesh.from_pydata(vertices,[],faces)
        editable = bmesh.new()
        editable.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(editable, faces=list(editable.faces))
        editable.to_mesh(mesh)
        editable.free()
        part = bpy.data.objects.new(label,mesh)
        bpy.context.collection.objects.link(part)
        self.parts.append((part,skin))


BASE = {"frame": "28313d", "edge": "a2a6a1", "rubber": "282a33", "glass": "52e7fa",
        "copper": "c87943", "joint": "46505a", "light": "eae2cd"}


def machine(name, **colors):
    return Machine(name, BASE | colors)


def arc_sentry():
    m = machine("arc_sentry", paint="344b75", copper="ed8844", glass="53e4ed")
    m.shaft("Octagonal armored base", "paint", (0, 0, .13), (0, 0, .37), .54, .49, sides=8)
    m.shaft("Traverse collar", "joint", (0, 0, .35), (0, 0, .49), .32)
    for i in range(4):
        angle = math.tau * i / 4 + math.pi / 4
        x, y = math.cos(angle), math.sin(angle)
        m.shaft("Outrigger", "paint", (.33*x,.33*y,.27), (.67*x,.67*y,.1), .09, .07, sides=6)
        m.box("Ground shoe", "joint", (.68*x,.68*y,.06), (.24,.15,.12), .027, angle)
        m.shaft("Oiled outrigger piston","edge",(.37*x,.37*y,.30),(.61*x,.61*y,.156),.044)
        m.box("Rubber shoe tread","rubber",(.68*x,.68*y,.018),(.21,.137,.036),.007,angle)
        m.bolt(.365*x, .365*y, .357)
    m.box("Emitter housing", "frame", (0,-.025,.59), (.33,.36,.28), .05)
    for x in (-.074,0,.074):
        m.box("Cyan discharge slit", "glass", (x,-.208,.61), (.037,.03,.14), .009)
    for y in (-.01,.15):
        m.coil("Arc winding", (0,y,.67), .29, "copper", .08,1.32)
        m.coil("Arc winding", (0,y,.67), .29, "copper", 1.82,3.06)
        for a in (.39,.65,.91,1.17,1.98,2.24,2.50,2.76):
            center = Vector((.29*math.cos(a),y,.67+.29*math.sin(a)))
            span = Vector((-math.sin(a),0,math.cos(a))) * .012
            m.shaft("Winding clamp","light",center-span,center+span,.082,sides=10,bevel=.003)
    for x in (-.28,.28):
        m.box("Insulated coil foot", "rubber", (x,.07,.53), (.17,.28,.12), .027)
    m.box("Rear service hatch", "edge", (0,.244,.54), (.24,.06,.15), .016)
    m.vents(0,.207,.752,4,.05,.07)
    m.shaft("Armored lower bumper","rubber",(0,0,.104),(0,0,.15),.529,.549,sides=8)
    return m


def lance_sentry():
    m = machine("lance_sentry", paint="424653", copper="c48f44", glass="ea9c3d", light="d1c5ad")
    for a in (math.pi/6, 5*math.pi/6, 3*math.pi/2):
        x,y=math.cos(a),math.sin(a)
        m.shaft("Tripod leg", "joint", (.14*x,.14*y,.58), (.54*x,.54*y,.08), .065, .056, sides=6)
        m.box("Tripod foot", "light", (.56*x,.56*y,.045), (.18,.11,.09), .019, a)
        m.shaft("Leg tension rod", "edge", (.09*x,.09*y,.33), (.31*x,.31*y,.33), .023, bevel=0)
    m.shaft("Pedestal", "frame", (0,0,.22),(0,0,.72),.135,.16)
    m.box("Cradle pivot", "light", (0,0,.73), (.45,.35,.15), .035)
    m.box("Energy receiver", "paint", (0,-.09,.88), (.42,.71,.27), .045)
    m.box("Insulated power cartridge", "light", (0,.31,.89), (.39,.26,.35), .055)
    m.shaft("Beam guide", "copper", (0,-.40,.88),(0,-.88,.88),.065,.046)
    m.shell("Tapered receiver shroud","paint",[(-.19,-.36),(-.11,-.55),(.11,-.55),(.19,-.36),
             (.19,.19),(-.19,.19)],.936,1.046)
    m.shaft("Emitter heat sleeve","joint",(0,-.49,.88),(0,-.71,.88),.079,.064,sides=12)
    for y in (-.51,-.56,-.61,-.66):
        m.shaft("Brass coolant ring","copper",(0,y,.88),(0,y+.023,.88),.078,sides=12)
    m.shaft("Emitter shroud", "frame",(0,-.87,.88),(0,-1.00,.88),.076,.06)
    m.shaft("Amber aperture", "glass", (0,-1.001,.88),(0,-1.013,.88),.04, bevel=0)
    for x in (-.12,.12):
        m.box("Receiver rail", "edge", (x,-.12,1.045), (.046,.49,.032), .009)
        for y in (-.28,.07):
            m.bolt(x,y,1.061)
    for y in (-.05,.04,.13,.22):
        m.box("Cooling fin", "joint", (.21,y,.91), (.037,.040,.14), .007)
    return m


def mule_drone():
    m = machine("mule_drone", paint="d99538", light="d9d0b7", glass="74bfd2")
    for x in (-.42,.42):
        m.box("Track belt", "rubber", (x,.01,.15), (.26,.95,.30), .09)
        for y in (-.34,-.19,-.03,.13,.29):
            m.shaft("Track road wheel", "joint", (x-.15,y,.15),(x+.15,y,.15), .1)
            m.shaft("Wheel hub", "edge", (x-.159,y,.15),(x+.159,y,.15), .045, sides=6)
    m.box("Tracked hull", "paint",(0,.015,.28),(.91,.93,.39),.095)
    m.shell("Pressed cargo deck","light",[(-.34,-.18),(-.23,-.28),(.23,-.28),(.34,-.18),(.34,.43),
            (.25,.5),(-.25,.5),(-.34,.43)],.444,.565)
    for x in (-.31,.31):
        m.box("Cargo rail", "joint",(x,.15,.575),(.055,.61,.045),.012)
        for y in (-.125,.125,.375):
            m.bolt(x,y,.599)
    for y in (-.15,0,.15,.30,.40):
        m.box("Deck load rib","joint",(0,y,.568),(.44,.022,.014),.005)
    m.box("Forward lift carriage", "joint",(0,-.456,.30),(.65,.15,.28),.04)
    for x in (-.215,.215):
        m.box("Lift fork heel", "edge", (x,-.535,.23),(.104,.11,.27),.014)
        m.box("Extended loading fork", "edge",(x,-.76,.12),(.105,.48,.074),.017)
        m.shaft("Lift cylinder","joint",(x,-.50,.357),(x,-.535,.173),.048)
        m.shaft("Lift rod","edge",(x,-.56,.198),(x,-.599,.113),.021)
    m.box("Forward rangefinder", "glass",(0,-.543,.35),(.16,.042,.07),.015)
    m.box("Rear battery panel", "frame",(0,.49,.29),(.51,.07,.17),.027)
    return m


def survey_drone():
    m = machine("survey_drone", paint="dcd7c8", copper="f7964d", glass="42d8f8", rubber="2e353b")
    m.shell("Aerodynamic scout fuselage","paint",[(-.20,-.36),(.20,-.36),(.29,-.19),(.26,.18),(.14,.39),
            (-.14,.39),(-.26,.18),(-.29,-.19)],.43,.72)
    m.shell("Lower avionics belly","joint",[(-.16,-.29),(.16,-.29),(.22,-.14),(.18,.23),(-.18,.23),(-.22,-.14)],.405,.48)
    m.box("Longitudinal navigation stripe", "copper",(0,.008,.712),(.135,.55,.035),.015)
    m.shaft("Gimballed camera housing", "joint",(0,-.31,.54),(0,-.47,.54),.145,.135)
    m.shaft("Lens bezel", "edge",(0,-.46,.54),(0,-.49,.54),.119)
    m.shaft("Cyan objective", "glass",(0,-.49,.54),(0,-.504,.54),.097)
    for x in (-1,1):
        for y in (-1,1):
            m.shaft("Diagonal rotor arm", "paint",(.18*x,.22*y,.59),(.62*x,.60*y,.66),.062,.051,sides=6)
            m.shaft("Rotor motor", "joint",(.62*x,.60*y,.60),(.62*x,.60*y,.73),.106)
            m.shaft("Orange rotor band","copper",(.62*x,.60*y,.667),(.62*x,.60*y,.701),.113)
            m.shaft("Rotor cap","light",(.62*x,.60*y,.728),(.62*x,.60*y,.766),.04)
            m.box("Rotor blade pair", "edge",(.62*x,.60*y,.744),(.38,.061,.028),.011,(x*y)*.6)
            m.box("Rotor orange tip", "copper",(.752*x,.687*y,.745),(.094,.063,.028),.01,(x*y)*.6)
    m.box("Pulse emitter pod", "frame",(.19,-.185,.44),(.13,.43,.12),.026)
    m.vents(0,.267,.725,4,.052,.080)
    m.shaft("Pulse aperture", "glass",(.19,-.394,.44),(.19,-.417,.44),.035,bevel=0)
    return m


def borehand_droid():
    m = machine("borehand_droid", paint="ed861e", frame="3b4042", glass="e7b563")
    m.box("Industrial torso shell", "frame",(0,0,.92),(.63,.50,.54),.07)
    m.box("Torso access lid", "edge",(0,.012,1.185),(.41,.38,.075),.026)
    m.vents(0,.012,1.224,5,.059,.18)
    m.box("Black visor", "rubber",(0,-.266,.96),(.41,.084,.14),.027)
    m.box("High visibility sensor", "glass",(0,-.314,.965),(.245,.025,.048),.009)
    for x in (-.38,.38):
        m.box("Orange rollover shoulder cage", "paint",(x,.02,1.065),(.24,.46,.34),.062)
        m.box("Rollover cage impact strip","joint",(x,-.219,1.043),(.172,.046,.152),.018)
        m.bolt(x,-.098,1.239)
    for x in (-.20,.20):
        m.shaft("Upper leg strut", "joint",(x,.019,.71),(x,-.07,.37),.094)
        m.shaft("Shin piston", "edge",(x,-.07,.37),(x,.03,.12),.074)
        m.shaft("Knee hinge","joint",(x-.104,-.067,.371),(x+.104,-.067,.371),.079)
        m.shaft("Knee bearing","edge",(x-.112,-.067,.371),(x+.112,-.067,.371),.042)
        m.box("Reinforced foot", "frame",(x,-.06,.071),(.24,.31,.142),.035)
        m.box("Toe bumper", "paint",(x,-.211,.087),(.20,.047,.095),.014)
    m.shaft("Left forearm", "frame",(-.38,0,1.0),(-.46,-.12,.61),.11)
    m.box("Gripper", "edge",(-.46,-.15,.56),(.17,.18,.1),.014)
    m.shaft("Drill arm pivot", "joint",(.38,0,1.03),(.49,-.14,.77),.13)
    m.shaft("Drill motor housing", "paint",(.49,-.07,.77),(.49,-.32,.74),.15)
    m.shaft("Tapered drill bit", "edge",(.49,-.30,.74),(.49,-.62,.61),.123,.017,sides=9)
    for i in range(3):
        m.shaft("Drill collar", "joint",(.49,-.35-.069*i,.72-.028*i),(.49,-.371-.069*i,.71-.028*i),
                .112-.022*i,sides=9,bevel=0)
    m.box("Rear power cassette", "joint",(0,.267,.91),(.36,.15,.36),.038)
    for x in (-.11,0,.11):
        m.box("Rear power cassette rail","edge",(x,.348,.909),(.052,.027,.261),.01)
    return m


def concierge_droid():
    m = machine("concierge_droid", paint="983454", light="e5d9bf", glass="f583b5", joint="5a4651")
    m.shaft("Waist collar", "joint",(0,0,.57),(0,0,.76),.14,.19,sides=10)
    m.shaft("Tapered ivory chest", "light",(0,0,.69),(0,0,1.01),.18,.265,sides=10)
    m.box("Wine enamel back shell", "paint",(0,.103,.85),(.41,.20,.43),.07)
    m.shaft("Neck swivel", "edge",(0,0,1.0),(0,0,1.08),.081)
    m.shaft("Face shell", "light",(0,0,1.075),(0,0,1.34),.147,.124,sides=12,bevel=.025)
    m.box("Wine brow guard", "paint",(0,-.115,1.27),(.225,.095,.08),.028)
    m.shaft("Rear enamel head shell","paint",(0,.049,1.10),(0,.039,1.33),.12,.109)
    m.box("Visor recess","frame",(0,-.148,1.218),(.178,.028,.046),.01)
    m.shell("Scalloped chest bib","paint",[(-.14,-.241),(0,-.287),(.14,-.241),(.105,-.175),(-.105,-.175)],
            .828,.944)
    m.box("Service badge","edge",(0,-.283,.887),(.062,.037,.046),.013)
    for x in (-.058,.058):
        m.box("Optical slit", "glass",(x,-.151,1.22),(.055,.023,.031),.008)
    for side in (-1,1):
        m.shaft("Shoulder articulation","joint",(.205*side,0,.953),(.292*side,0,.953),.09)
        m.shaft("Varnished upper arm", "paint",(.244*side,0,.95),(.322*side,-.025,.72),.079,.068)
        m.shaft("Elbow pin","edge",(.288*side,-.025,.723),(.352*side,-.025,.723),.058)
        m.shaft("Ivory forearm", "light",(.322*side,-.025,.72),(.332*side,-.09,.54),.061,.05)
        m.box("Hand shell", "joint",(.332*side,-.1,.5),(.095,.12,.107),.022)
        m.shaft("Thigh plate", "paint",(.106*side,0,.64),(.141*side,-.045,.36),.092,.073)
        m.shaft("Ivory shin shell", "light",(.141*side,-.045,.36),(.15*side,.015,.09),.076,.064)
        m.box("Wine knee guard","paint",(.141*side,-.107,.362),(.112,.057,.112),.022)
        m.box("Service boot", "paint",(.15*side,-.045,.05),(.166,.231,.10),.031)
    m.shaft("Shock wand handle", "frame",(.34,-.07,.50),(.34,-.295,.53),.028,bevel=.008)
    m.shaft("Shock wand electrode", "glass",(.34,-.295,.53),(.34,-.356,.538),.034,bevel=.008)
    m.box("Back service panel", "edge",(0,.207,.86),(.235,.047,.19),.018)
    return m


TILE = 24


def atlas_uv(m, folder):
    columns = 16
    width, height = columns * TILE, math.ceil(len(m.parts) / columns) * TILE
    image = bpy.data.images.new(m.name + " surface atlas", width=width, height=height, alpha=False)
    pixels = [0.0] * (width * height * 4)
    for i, (part, skin) in enumerate(m.parts):
        base = m.palette[skin]
        for y in range(TILE):
            for x in range(TILE):
                # Outer paint wears on the bevels. Bare collars show tool marks,
                # rubber remains matte, and optics stay clean.
                scratch = ((x * 7 + y * 13 + i * 11) % 31 == 0)
                edge = min(x, y, TILE-1-x, TILE-1-y)
                gain = (.92 + .12*y/(TILE-1))
                if skin == "rubber":
                    gain *= .79 + .15 * (x % 5 < 3)
                elif skin == "glass":
                    gain = .74 + .26 * math.sin(math.pi*x/(TILE-1)) + .09 * (y > 14)
                elif skin in {"copper", "edge", "joint"}:
                    gain *= (.99 + .065*(y % 7 == 0) + .09*(scratch and edge < 8))
                else:
                    gain *= (1.12 if edge < 2 else 1) + .15 * (scratch and edge < 5)
                p = 4 * ((i//columns*TILE+y)*width + i%columns*TILE+x)
                pixels[p:p+4] = (*(min(channel*gain, 1) for channel in base), 1)
    image.pixels.foreach_set(pixels)
    image.filepath_raw = str(folder / f"iom_{m.name}_world_model.png")
    image.file_format = "PNG"
    image.save()
    image.pack()
    material = bpy.data.materials.new(m.name + " baked surface")
    material.use_nodes = True
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = image
    node.interpolation = "Closest"
    material.node_tree.nodes.active = node
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Roughness"].default_value = .78
    material.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])
    return material, width, height, columns


def export(m, output, review):
    material, width, height, columns = atlas_uv(m, output)
    vertices, triangles = [], []
    for i, (part, _) in enumerate(m.parts):
        bpy.context.view_layer.objects.active = part
        for modifier in list(part.modifiers):
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        mesh = part.data
        mesh.materials.append(material)
        layer = mesh.uv_layers.new(name="Surface Atlas")
        lo = [min(v.co[k] for v in mesh.vertices) for k in range(3)]
        hi = [max(v.co[k] for v in mesh.vertices) for k in range(3)]
        for polygon in mesh.polygons:
            axis = max(range(3), key=lambda k: abs(polygon.normal[k]))
            a, b = [k for k in range(3) if k != axis]
            for li in polygon.loop_indices:
                v = mesh.vertices[mesh.loops[li].vertex_index].co
                u = (i%columns*TILE + 2 + (TILE-4)*(v[a]-lo[a])/max(.001,hi[a]-lo[a])) / width
                w = (i//columns*TILE + 2 + (TILE-4)*(v[b]-lo[b])/max(.001,hi[b]-lo[b])) / height
                layer.data[li].uv = (u,w)
        mesh.calc_loop_triangles()
        used = {}
        for triangle in mesh.loop_triangles:
            if triangle.area <= 1e-9:
                continue
            face = []
            for li in triangle.loops:
                point = part.matrix_world @ mesh.vertices[mesh.loops[li].vertex_index].co
                u, v = layer.data[li].uv
                key = (point.x, point.z, -point.y, u, v)
                if key not in used:
                    used[key] = len(vertices)
                    vertices.append(key)
                face.append(used[key])
            triangles.append((face[0],face[2],face[1]))
    path = output / f"iom_{m.name}_world.meshbytes"
    path.write_bytes(b"ICM1" + struct.pack("<II", len(vertices), len(triangles)) +
                     b"".join(struct.pack("<5f", *p) for p in vertices) +
                     b"".join(struct.pack("<3I", *t) for t in triangles))
    bpy.ops.wm.save_as_mainfile(filepath=str(review / f"{m.name}.blend"))
    return path


def review_model(path, review):
    blob = path.read_bytes()
    nv, nf = struct.unpack_from("<II", blob, 4)
    assert blob[:4] == b"ICM1" and len(blob) == 12+20*nv+12*nf and 150 < nf < 18000
    data = list(struct.iter_unpack("<5f", blob[12:12+20*nv]))
    vertices = [(x,-z,y) for x,y,z,_,_ in data]
    faces = [(a,c,b) for a,b,c in struct.iter_unpack("<3I",blob[12+20*nv:])]
    assert all(math.isfinite(f) for row in data for f in row)
    assert all(0<u<1 and 0<v<1 for *_,u,v in data)
    assert all(len(set(face))==3 and min(face)>=0 and max(face)<nv for face in faces)
    assert all(((Vector(vertices[b])-Vector(vertices[a])).cross(Vector(vertices[c])-Vector(vertices[a]))).length > 1e-9
               for a,b,c in faces)
    low = min(v[2] for v in vertices)
    assert abs(low) < .001 if "survey" not in path.stem else .34 < low < .44
    mesh = bpy.data.meshes.new(path.stem)
    mesh.from_pydata(vertices, [], faces)
    assert not mesh.validate()
    uv = mesh.uv_layers.new()
    for loop in mesh.loops:
        uv.data[loop.index].uv = data[loop.vertex_index][3:]
    actor = bpy.data.objects.new(path.stem, mesh)
    bpy.context.collection.objects.link(actor)
    material = bpy.data.materials.new("Reimported bake")
    material.use_nodes = True
    node = material.node_tree.nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(path.with_name(path.stem+"_model.png")))
    node.interpolation = "Closest"
    material.node_tree.nodes.active = node
    material.node_tree.links.new(node.outputs["Color"],material.node_tree.nodes.get("Principled BSDF").inputs["Base Color"])
    mesh.materials.append(material)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_shadows = True
    scene.display.shading.show_cavity = True
    scene.display.shading.background_type = "WORLD"
    scene.world = bpy.data.worlds.new("Preview backdrop")
    scene.world.color = (.052,.06,.071)
    scene.render.resolution_x = scene.render.resolution_y = 360
    scene.render.resolution_percentage = 100
    top = max(v[2] for v in vertices)
    for key, direction in (("front", (2,-3,2.25)),("rear",(-2,3,1.7)),("clay",(3,-2,1.5))):
        target = Vector((0,0,(top+low)/2))
        bpy.ops.object.camera_add(location=target + Vector(direction))
        camera = bpy.context.object
        camera.rotation_euler = (target-camera.location).to_track_quat("-Z","Y").to_euler()
        camera.data.type = "ORTHO"
        camera.data.ortho_scale = 2.25 if "survey" in path.stem else 1.96
        scene.camera = camera
        scene.display.shading.color_type = "SINGLE" if key == "clay" else "TEXTURE"
        scene.render.filepath = str(review / f"{path.stem}_{key}.png")
        bpy.ops.render.render(write_still=True)
    print(f"Reviewed {path.stem}: {nv} vertices, {nf} triangles, Z {low:.3f} to {top:.3f}")


if __name__ == "__main__":
    output, review = map(lambda arg: Path(arg).resolve(), sys.argv[sys.argv.index("--")+1:])
    output.mkdir(parents=True,exist_ok=True)
    review.mkdir(parents=True,exist_ok=True)
    for build in (arc_sentry,lance_sentry,mule_drone,survey_drone,borehand_droid,concierge_droid):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path = export(build(),output,review)
        bpy.ops.wm.read_factory_settings(use_empty=True)
        review_model(path,review)

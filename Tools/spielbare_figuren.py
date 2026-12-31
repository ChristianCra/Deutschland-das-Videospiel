import bpy
import math
import sys
from mathutils import Vector
from pathlib import Path

profiles = [
    # resource, jacket, accent, hair, width, height, complexion
    ("kevin_kleinanzeigen", "3158ae", "182957", "a35b29", .97, 1.00, "e59c70"),
    ("brigitte_buergeramt", "733471", "cca1d7", "55291e", 1.08, .94, "eda37c"),
    ("imbiss_ingo", "f7eae2", "df5418", "302025", 1.17, .96, "dc9065"),
    ("logistik_lars", "45434b", "b3abb2", "655047", 1.13, 1.03, "cb875c"),
    ("politesse_petra", "215044", "c3c4c6", "492a1c", .92, .98, "d7906d"),
    ("schaffnerin_sabine", "232c50", "b91c30", "ce873f", .97, 1.00, "ed9d75"),
    ("kurven_kalle", "28242a", "ffbc14", "472a20", 1.14, .98, "d78b62"),
    ("jungpolitiker_jonas", "303968", "b3c9f1", "55301e", .95, 1.03, "ecab81"),
]

def linear(value):
    value /= 255
    return value / 12.92 if value < .04045 else ((value + .055) / 1.055) ** 2.4

def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = tuple(linear(int(color[i:i + 2], 16)) for i in (0, 2, 4)) + (1,)
    mat.use_nodes = True
    surface = mat.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Base Color"].default_value = mat.diffuse_color
    surface.inputs["Roughness"].default_value = .66
    return mat

def build(profile, out, number):
    name, main, accent, hair, width, stature, complexion = profile
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    cloth = material("Oberbekleidung", main)
    trim = material("Akzent", accent)
    skin = material("Haut", complexion)
    hair_mat = material("Haar", hair)
    trousers = material("Hose", ["30354d", "43444d", "233944", "33433d"][number % 4])
    sole = material("Sohle", "22252d")
    white = material("Weiss", "f4e9dc")
    pupils = material("Pupillen", "251d23")
    muted = material("Lippen", "a33637" if number in (1,5) else "66342b")
    objects = []

    def finish(obj, label, mat, bone, smooth):
        obj.name = label
        obj.data.materials.append(mat)
        obj.vertex_groups.new(name=bone).add(range(len(obj.data.vertices)), 1.0, "REPLACE")
        if smooth:
            for poly in obj.data.polygons:
                poly.use_smooth = True
        objects.append(obj)

    def ball(label, loc, size, mat, bone, rotation=None):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, location=loc)
        obj = bpy.context.object
        obj.scale = size
        if rotation is not None:
            obj.rotation_euler = rotation
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        finish(obj, label, mat, bone, True)

    def box(label, loc, size, mat, bone, rounding=.015):
        bpy.ops.mesh.primitive_cube_add(size=1, location=loc)
        obj = bpy.context.object
        obj.scale = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bevel = obj.modifiers.new("Kanten", "BEVEL")
        bevel.width = rounding
        bevel.segments = 3
        bpy.ops.object.modifier_apply(modifier=bevel.name)
        finish(obj, label, mat, bone, False)

    def limb(label, a, b, radius, mat, bone):
        start, end = Vector(a), Vector(b)
        angle = (end - start).to_track_quat("Z", "Y").to_euler()
        ball(label, (start + end) / 2, (radius, radius, (end - start).length / 2 + radius * .53), mat, bone, angle)

    def garment(label, rings, mat, bones, weights=None):
        sides = 32
        points = []
        for x, y, z, rx, ry in rings:
            for i in range(sides):
                angle = i * 2 * math.pi / sides
                # A rounded rectangular cross-section gives fabric a flatter front.
                c, s = math.cos(angle), math.sin(angle)
                points.append((x + rx * math.copysign(abs(c) ** .76, c),
                               y + ry * math.copysign(abs(s) ** .76, s), z))
        faces = [tuple(reversed(range(sides)))]
        for row in range(len(rings) - 1):
            start = row * sides
            for i in range(sides):
                j = (i + 1) % sides
                faces.append((start + i, start + j, start + j + sides, start + i + sides))
        faces.append(tuple(range(len(points) - sides, len(points))))
        mesh = bpy.data.meshes.new(label)
        mesh.from_pydata(points, [], faces)
        mesh.update()
        obj = bpy.data.objects.new(label, mesh)
        bpy.context.collection.objects.link(obj)
        mesh.materials.append(mat)
        for poly in mesh.polygons[1:-1]:
            poly.use_smooth = True
        groups = [obj.vertex_groups.new(name=bone) for bone in bones]
        for row in range(len(rings)):
            weight = weights[row] if weights else 1.0
            indices = list(range(row * sides, (row + 1) * sides))
            if weight:
                groups[0].add(indices, weight, "REPLACE")
            if weight < 1:
                groups[1].add(indices, 1 - weight, "REPLACE")
        objects.append(obj)

    hip = (0, 0, .87)
    shoulder = (0, 0, 1.30)
    head = (0, -.015, 1.49)
    bones = [("Hips", hip, (0, 0, 1.02), None),
             ("Spine", (0, 0, 1.02), shoulder, "Hips"),
             ("Head", head, (0, -.015, 1.77), "Spine")]
    garment("Hosenbund", [(0, .008, .735, .187 * width, .104),
                          (0, .01, .80, .211 * width, .133),
                          (0, .01, .95, .206 * width, .136)],
            trousers, ("Hips",))
    garment("Jacke", [(0, .009, .855, .190 * width, .135),
                       (0, .008, .88, .213 * width, .145),
                       (0, .005, 1.032, .212 * width, .149),
                       (0, .003, 1.25, .250 * width, .152),
                       (0, .005, 1.32, .233 * width, .132),
                       (0, .005, 1.37, .125 * width, .093)],
            cloth, ("Spine", "Hips"), (0, .12, .78, 1, 1, 1))
    # Curved seams, frames and tapered locks, baked into the same skinned mesh.
    H, S = "Head", "Spine"
    def cord(points, radius, mat, bone=H, taper=False):
        curve = bpy.data.curves.new("Detail", "CURVE")
        curve.dimensions = "3D"
        curve.resolution_u = 4
        curve.bevel_depth = radius
        curve.bevel_resolution = 1
        curve.use_fill_caps = True
        path = curve.splines.new("BEZIER")
        path.bezier_points.add(len(points)-1)
        for i, (p, pos) in enumerate(zip(path.bezier_points, points)):
            p.co = pos
            p.handle_left_type = p.handle_right_type = "AUTO"
            if taper and i in (0, len(points)-1):
                p.radius = .12
        obj = bpy.data.objects.new("Detail", curve)
        bpy.context.collection.objects.link(obj)
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.convert(target="MESH")
        finish(bpy.context.object, "Detail", mat, bone, True)

    def band(z, height, rx, ry, mat, bone=H, y=-.015):
        garment("Bund", [(0,y,z,rx*.97,ry*.97), (0,y,z+.006,rx,ry),
                         (0,y,z+height-.006,rx,ry), (0,y,z+height,rx*.97,ry*.97)], mat, (bone,))

    n = number
    red = material("Karmin", "b52229") if n in (1,2) else trim
    gold = material("Messing", "f2ac33") if n in (0,1,5) else trim
    rose = material("Wangen", ["d67e59","dc805e","d37654","b9714a","c97757","e27b5a","c46a49","e18c65"][n])
    ball("Hals", (0, -.015, 1.405), (.092, .086, .11), skin, S)
    w = [.163,.181,.192,.183,.156,.168,.185,.158][n]
    jaw = [.72,.85,.86,.84,.71,.75,.91,.77][n]
    garment("Gesicht", [(0,-.045,1.399,w*.35,.063),(0,-.04,1.422,w*jaw*.84,.107),
                          (0,-.029,1.463,w*jaw,.131),(0,-.023,1.53,w,.146),
                          (0,-.02,1.588,w,.146),(0,-.018,1.665,w*.94,.142),
                          (0,-.01,1.73,w*.8,.117),(0,0,1.77,w*.5,.08)], skin,(H,))
    ball("Nasenrücken",(0,-.158,1.593),(.026,.028,.052),skin,H)
    ball("Nase",(0,-.184,1.566),([.037,.031,.05,.046,.03,.032,.048,.036][n],.036,.029),rose,H)
    smile = [.024,-.016,.009,.018,-.008,.021,.033,.016][n]
    span = [.087,.049,.072,.076,.047,.065,.091,.065][n]
    def lip(t):
        return (span*t,-.166+.014*t*t,1.498+smile*t*t)
    cord([lip(t/4) for t in range(-4,5)], .013 if n in (1,5) else .008, muted,H,True)
    if n in (0,6):
        ball("Mund",(0,-.165,1.501),(.082,.012,.023),pupils,H)
        for i in range(-3,4):
            box("Zahn",(i*.018,-.176+.001*i*i,1.505+.00045*i*i),(.0178,.012,.019),white,H,.005)
    if n == 0:
        ball("Kinnbart",(0,-.141,1.435),(.049,.016,.027),hair_mat,H)
    if n in (3,6):
        cord([(-w*.93,-.083,1.562),(-w*.70,-.121,1.461),(0,-.126,1.42),
              (w*.70,-.121,1.461),(w*.93,-.083,1.562)],.029,hair_mat,H,True)
    for sign, side in ((-1, "Left_"), (1, "Right_")):
        s = sign
        ball("Ohr",(s*w,.002,1.566),(.036,.039,.056),skin,H)
        ball("Ohrmuschel",(s*(w+.012),-.03,1.569),(.018,.012,.033),rose,H)
        if n in (1,4,6):
            ball("Ohrschmuck",(s*(w+.009),-.028,1.52),(.017,.016,.02),white if n!=6 else sole,H)
        if n in (2,3,6):
            cord([(0,-.187,1.534),(s*.045,-.181,1.54),(s*.086,-.158,1.532),
                  (s*.104,-.14,1.523 if n!=6 else 1.55)],.019 if n!=3 else .011,hair_mat,H,True)
        x = s*.066
        if n != 6:
            h = [.016,.019,.016,.014,.023,.024,0,.027][n]
            ball("Auge",(x,-.157,1.606),(.037,.016,h),white,H)
            ball("Iris",(x-.004,-.17,1.605),(.015,.008,h*.93),hair_mat,H)
            ball("Pupille",(x-.004,-.177,1.606),(.009,.005,h*.69),pupils,H)
            ball("Glanz",(x-.008,-.182,1.612),(.004,.003,.004),white,H)
        else:
            h = .007
        cord([(s*.03,-.171,1.604),(x,-.173,1.606+h),(s*.112,-.148,1.616)],.005,pupils,H,True)
        tilt = -.015 if n in (1,4,6) else .009
        cord([(s*.022,-.164,1.654+tilt),(x,-.16,1.661),(s*.124,-.124,1.646)],.013,hair_mat,H,True)
        if n in (1,4):
            frame = red if n==1 else sole
            cord([(s*a,b,c) for a,b,c in [(.012,-.19,1.623),(.068,-.19,1.642),
                  (.145,-.169,1.645),(.123,-.176,1.576),(.049,-.19,1.568),(.012,-.19,1.623)]],.008,frame)
            cord([(0,-.197,1.621),(s*.015,-.19,1.62)],.008,frame)
            cord([(s*.139,-.17,1.629),(s*w,-.08,1.626),(s*w,0,1.6)],.007,frame)
        arm, elbow, hand = (sign * .239 * width, 0, 1.302), (sign * .332 * width, 0, 1.063), (sign * .346 * width, -.042, .87)
        thigh, knee, foot = (sign * .116 * width, 0, .858), (sign * .132 * width, -.018, .493), (sign * .136 * width, 0, .11)
        upper_arm, lower_arm = side + "UpperArm", side + "LowerArm"
        upper_leg, lower_leg = side + "UpperLeg", side + "LowerLeg"
        bones += [(upper_arm, arm, elbow, "Spine"), (lower_arm, elbow, hand, upper_arm),
                  (upper_leg, thigh, knee, "Hips"), (lower_leg, knee, foot, upper_leg)]
        garment("Ärmel", [(hand[0], hand[1], .925, .060, .060),
                          (hand[0], -.028, .957, .067, .066),
                          (elbow[0], 0, 1.029, .074, .070),
                          (elbow[0], 0, 1.063, .077, .073),
                          (elbow[0] * .95, 0, 1.108, .081, .076),
                          (arm[0] * 1.10, 0, 1.238, .090, .085),
                          (arm[0], 0, 1.307, .071, .072)],
                cloth, (lower_arm, upper_arm), (1, 1, .84, .5, .15, 0, 0))
        box("Ärmelbund", (hand[0], hand[1], .924), (.124, .113, .035), trim, lower_arm, .014)
        ball("Hand", hand, (.053, .049, .072), skin, lower_arm)
        garment("Hosenbein", [(foot[0], 0, .132, .066, .068),
                              (foot[0], 0, .22, .074, .076),
                              (knee[0], -.012, .449, .083, .081),
                              (knee[0], knee[1], .493, .086, .087),
                              (knee[0] * .98, -.012, .545, .093, .091),
                              (thigh[0], 0, .79, .108, .108),
                              (thigh[0], 0, .855, .108, .108)],
                trousers, (lower_leg, upper_leg), (1, 1, .85, .5, .15, 0, 0))
        box("Schuh", (foot[0], -.053, .084), (.174, .276, .115), sole, lower_leg, .048)
        box("Schuhsohle", (foot[0], -.054, .026), (.169, .285, .05), white if number in (0,6) else pupils, lower_leg)

        ball("Schulter",(arm[0],0,1.274),(.091,.087,.07),cloth,upper_arm)
        ball("Daumen",(hand[0]-s*.036,-.076,.871),(.023,.026,.043),skin,lower_arm)
        for j in range(3):
            box("Schnürung",(foot[0],-.119+j*.027,.14),(.083,.012,.009),white,lower_leg,.004)
        if n in (3,4,6):
            box("Schulterstreifen",(s*.299*width,0,1.173),(.18,.175,.038),trim,upper_arm,.018)

    ball("Hinterkopf",(0,.068,1.635),(w*1.03,.099,.145),hair_mat,H)
    ball("Scheitel",(0,-.008,1.716),(w*1.04,.154,.088),hair_mat,H)
    for s in (-1,1):
        ball("Schläfe",(s*w*.92,.012,1.645),(.032,.096,.081),hair_mat,H)
        if n == 1:
            ball("Bob",(s*.159,.018,1.606),(.071,.138,.17),hair_mat,H,(0,-s*.2,0))
            for i in range(4):
                cord([(s*.04,-.048,1.793),(s*(.146+i*.011),-.098,1.695),
                      (s*(.165+i*.012),-.104,1.549),(s*.155,-.074,1.477)],.013,hair_mat,H,True)
        if n in (0,5):
            cord([(s*.117,-.098,1.72),(s*.16,-.086,1.651),(s*.149,-.1,1.595),
                  (s*.17,-.08,1.546)],.022,hair_mat,H,True)
    if n == 1:
        for i in range(-5,6):
            ball("Pony",(i*.022,-.143+.002*i*i,1.735),(.029,.031,.06),hair_mat,H,(.31,0,0))
    if n in (4,7,0):
        for i in range(-3,4):
            x = i*.039
            z = (1.744 if n==0 else 1.79)-.006*i*i
            cord([(x-.04,-.105,1.676),(x,-.128+.007*i*i,z-.032),
                  (x+.052,-.079,z),(x+.081,-.025,z-.014)],.047 if n!=0 else .03,hair_mat,H,True)
            if n==7:
                ball("Locke",(x,.006,z-.042),(.065,.127,.069),hair_mat,H,(.12,.4,0))
    if n in (0,3,5,6):
        cap = trim if n in (0,5) else cloth
        r = w+.022
        ball("Mütze",(0,.002,1.734),(r,.17,.121 if n==5 else .105),cap,H)
        band(1.682,.066,r,.169,cap)
        if n == 6:
            band(1.71,.026,r+.003,.172,trim)
            for i in range(24):
                a = i*math.pi/12
                cord([(.04*math.sin(a),.04*math.cos(a),1.835),
                      (.15*math.sin(a),.117*math.cos(a),1.807),
                      (r*math.sin(a),.168*math.cos(a),1.746)],.006,cloth)
        elif n == 0:
            ball("Schirm",(0,.164,1.675),(.161,.142,.019),cap,H,(-.16,0,0))
            for i in range(-1,2):
                cord([(i*.024,-.186,1.718),(i*.022,-.17,1.758),(i*.025+.035,-.14,1.789)],.014,hair_mat,H,True)
            box("Lasche",(0,-.186,1.704),(.134,.016,.024),cloth,H)
            for i in range(-2,3):
                ball("Öse",(i*.022,-.196,1.705),(.005,.003,.005),sole,H)
        else:
            ball("Schirm",(0,-.169,1.683),(.17,.117,.017),sole,H,(.1,0,0))
            if n==5:
                ball("Dutt",(-.124,.129,1.511),(.097,.097,.097),hair_mat,H)
                ball("Tellermütze",(0,-.015,1.786),(.223,.201,.078),trim,H,(.1,-.12,0))
                band(1.691,.021,r+.002,.172,sole)
                ball("Kokarde",(0,-.191,1.742),(.023,.009,.023),gold,H)
    if n==2:
        garment("Schiffchen",[(0,0,1.688,.206,.17),(0,0,1.798,.178,.156),
                               (0,0,1.846,.022,.13)],white,(H,))
        band(1.732,.014,.197,.167,red,H,0)
        cord([(0,-.168,1.694),(0,-.156,1.798),(0,-.123,1.845)],.006,red)

    # Torso details follow the spine, accessories in hand follow the forearm.
    if n==0:
        ball("Kapuze",(0,.085,1.368),(.236,.137,.116),cloth,S)
        box("Bauchtasche",(0,-.146,1.016),(.281,.034,.139),trim,S,.016)
        for s in (-1,1):
            cord([(s*.17,.08,1.434),(s*.165,-.077,1.367),(0,-.152,1.29)],.042,cloth,S)
            cord([(s*.115,-.152,1.341),(s*.13,-.166,1.24),(s*.103,-.164,1.14)],.008,white,S)
    if n in (0,1):
        for i in range(-10,11):
            ball("Kette",(i*.011,-.18+.00046*i*i,1.274+.00084*i*i),(.008,.007,.01),gold,S)
    if n==1:
        box("Bluse",(0,-.139,1.222),(.216,.04,.235),trim,S)
        ball("Stempelgriff",(-.346*width,-.093,.866),(.046,.044,.059),red,"Left_LowerArm")
        box("Stempel",(-.346*width,-.088,.798),(.137,.091,.044),red,"Left_LowerArm")
        box("Stempelplatte",(-.346*width,-.088,.772),(.131,.087,.015),sole,"Left_LowerArm")
    if n==2:
        box("Schürze",(0,-.144,1.042),(.414,.057,.369),trim,S,.025)
        for s in (-1,1):
            cord([(s*.16,-.175,1.197),(s*.146,-.125,1.315),(s*.117,0,1.361),
                  (s*.143,.138,1.226),(0,.164,1.066)],.023,trim,S)
        box("Tuch",(-.208,-.139,1.238),(.124,.086,.275),white,S,.039)
        for i in range(5):
            box("Karo",(-.208,-.182,1.129+i*.051),(.113,.007,.007),red,S)
        for x in (-.232,-.184):
            box("Karo",(x,-.182,1.238),(.007,.007,.25),red,S)
    if n in (3,4,6):
        band(1.31,.073,.167,.127,cloth,S)
        box("Reißverschluss",(0,-.146,1.113),(.017,.017,.472),sole,S)
        if n!=6:
            for s in (-1,1):
                box("Reflektor",(s*.137,-.143,1.218),(.188,.025,.037),trim,S)
                box("Brusttasche",(s*.137,-.145,1.137),(.144,.034,.109),cloth,S)
                box("Patte",(s*.137,-.164,1.176),(.151,.021,.036),sole,S)
        if n==4:
            box("Funkgerät",(.147,-.188,1.193),(.098,.053,.138),sole,S)
            box("Antenne",(.173,-.189,1.305),(.014,.014,.124),sole,S)
            for i in range(4):
                box("Lautsprecher",(.147,-.216,1.167+i*.013),(.069,.008,.005),trim,S)
    if n in (5,7,1):
        shirt = trim if n!=5 else white
        if n!=1:
            box("Hemd",(0,-.13,1.205),(.209,.05,.255),shirt,S)
        band(1.302,.056,.11,.112,shirt,S)
        for s in (-1,1):
            cord([(s*.144,-.066,1.355),(s*.119,-.164,1.272),(s*.122,-.161,1.233),
                  (0,-.17,1.048)],.032,cloth,S,True)
            cord([(s*.1,-.072,1.365),(s*.071,-.149,1.31),(s*.084,-.175,1.251)],.027,shirt,S,True)
            if n==5:
                cord([(s*.142,-.187,1.291),(s*.157,-.186,1.232),(0,-.177,1.046)],.005,trim,S)
        for z in (1.008,1.091,1.165,1.221):
            ball("Knopf",(0,-.161,z),(.011,.009,.011),white,S)
        if n==5:
            band(1.35,.04,.121,.113,trim,S)
            ball("Knoten",(0,-.185,1.315),(.039,.032,.039),trim,S)
            for s in (-1,1):
                limb("Halstuch",(0,-.18,1.315),(s*.062,-.193,1.199),.029,trim,S)
    if n==6:
        for i in range(16):
            a = math.pi*i/8
            ball("Schal",(.197*math.sin(a),-.16*math.cos(a),1.355-.024*math.cos(a)),
                 (.071,.061,.084),trim if i%2 else cloth,S,(0,0,a))
        for i in range(6):
            box("Schalende",(-.085,-.177,1.261-i*.054),(.127,.062,.064),trim if i%2 else cloth,S,.012)

    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    mesh = bpy.context.object
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for vertex in mesh.data.vertices:
        vertex.co.z *= stature
    mesh.name = "Figur"
    armature = bpy.data.armatures.new("Figurenskelett")
    rig = bpy.data.objects.new("Skelett", armature)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    for bone, start, end, parent in bones:
        joint = armature.edit_bones.new(bone)
        joint.head = (start[0], start[1], start[2] * stature)
        joint.tail = (end[0], end[1], end[2] * stature)
        if parent:
            joint.parent = armature.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    mesh.parent = rig
    skinning = mesh.modifiers.new("Skelett", "ARMATURE")
    skinning.object = rig
    bpy.ops.export_scene.fbx(filepath=str(out / (name + ".fbx")), object_types={"ARMATURE", "MESH"},
                             axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_UNITS",
                             add_leaf_bones=False, bake_anim=False)

stage = Path(sys.argv[-1])
stage.mkdir(exist_ok=True)
for index, character in enumerate(profiles):
    build(character, stage, index)
print("Exported", len(profiles), "player rigs")



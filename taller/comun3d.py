"""Lo común a los modelos: escena, luz, materiales y mallas hechas con números. 1 unidad de la app = 0,1 de Blender."""
import bpy, math, numpy as np

E = 0.1                                  # unidades de la app -> Blender
INCL = math.asin(0.2)                    # la vela se ve un poco desde arriba, como la dibuja la app
PX = 2                                   # píxeles por unidad


def escena(muestras):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    e = bpy.context.scene
    e.render.engine = 'CYCLES'
    p = bpy.context.preferences.addons['cycles'].preferences
    for tipo in ('OPTIX', 'CUDA'):
        try:
            p.compute_device_type = tipo
            p.get_devices()
            for d in p.devices: d.use = d.type == tipo
            if any(d.use for d in p.devices):
                e.cycles.device = 'GPU'
                break
        except TypeError: pass
    e.cycles.samples = muestras
    e.cycles.use_denoising = True
    e.cycles.transparent_max_bounces = 8
    e.cycles.film_transparent_glass = True
    e.render.film_transparent = True
    e.render.image_settings.file_format = 'PNG'
    e.render.image_settings.color_mode = 'RGBA'
    e.render.image_settings.color_depth = '8'
    e.view_settings.view_transform = 'Standard'
    entorno(e)
    return e


def entorno(e, fuerza=1.0):
    """Estudio de fotografía: una ventana grande a la izquierda, un filo a la derecha y mesa clara."""
    w, h = 512, 256
    lon = (np.arange(w) + 0.5) / w * 360 - 180          # 0 = de donde mira la cámara hacia atrás
    lat = (np.arange(h) + 0.5) / h * 180 - 90
    L, A = np.meshgrid(lon, lat)
    s = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
    caja = lambda c, an, lo, hi, bl: s(an + bl, an - bl, np.abs(L - c)) * s(lo - bl, lo + bl, A) * s(hi + bl, hi - bl, A)
    v = 0.17 + 0.20 * s(-10, 80, A) + 0.08 * s(0, -60, A)
    v = v + 3.5 * caja(-54, 19, -30, 62, 7) + 1.5 * caja(76, 7, -30, 60, 4) + 0.6 * caja(10, 40, 50, 86, 12)
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., 0] = v * 1.03; rgba[..., 1] = v * 0.985; rgba[..., 2] = v * 0.90
    im = bpy.data.images.new('estudio', w, h, float_buffer=True)
    im.colorspace_settings.name = 'Linear Rec.709'
    # Blender: el centro de la imagen es +X... se gira para que lon=0 quede detrás de la cámara (-Y)
    im.pixels.foreach_set(rgba.ravel())
    m = bpy.data.worlds.new('estudio'); e.world = m; m.use_nodes = True
    n = m.node_tree.nodes; l = m.node_tree.links; n.clear()
    co = n.new('ShaderNodeTexCoord'); mp = n.new('ShaderNodeMapping'); t = n.new('ShaderNodeTexEnvironment'); f = n.new('ShaderNodeBackground'); o = n.new('ShaderNodeOutputWorld')
    t.image = im; f.inputs['Strength'].default_value = fuerza
    mp.inputs['Rotation'].default_value = (0, 0, math.radians(180))
    l.new(co.outputs['Generated'], mp.inputs['Vector']); l.new(mp.outputs['Vector'], t.inputs['Vector']); l.new(t.outputs['Color'], f.inputs['Color']); l.new(f.outputs['Background'], o.inputs['Surface'])


def camara(e, ancho, arriba, abajo, x=0):
    """Encuadra 'ancho' unidades, desde 'arriba' por encima del origen hasta 'abajo' por debajo (en pantalla)."""
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); e.collection.objects.link(c)
    c.data.type = 'ORTHO'; c.data.sensor_fit = 'HORIZONTAL'; c.data.ortho_scale = ancho * E; c.data.clip_end = 1000
    v = (arriba - abajo) / 2 * E                       # centro del encuadre, medido en pantalla
    subir = np.array([0, math.sin(INCL), math.cos(INCL)]); mirar = np.array([0, math.cos(INCL), -math.sin(INCL)])
    c.location = subir * v - mirar * 200 + np.array([x * E, 0, 0])
    c.rotation_euler = (math.pi / 2 - INCL, 0, 0)
    e.camera = c
    e.render.resolution_x = int(round(ancho * PX)); e.render.resolution_y = int(round((arriba + abajo) * PX)); e.render.resolution_percentage = 100
    return c


def llama(e, z, fuerza=1.0, x=0, y=0):
    """La luz de la llama, a esa altura."""
    d = bpy.data.lights.new('llama', 'POINT'); d.energy = 7000 * fuerza; d.color = (1.0, 0.56, 0.17); d.shadow_soft_size = 0.9
    o = bpy.data.objects.new('llama', d); o.location = (x * E, y * E, z * E); e.collection.objects.link(o)
    return o


def lineal(hexa):
    c = [int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    return tuple(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4 for v in c)


def material(nombre, color=(0.8, 0.8, 0.8), vertices=False, **k):
    m = bpy.data.materials.new(nombre); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*color, 1)
    if vertices:
        a = m.node_tree.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'Tinte'
        m.node_tree.links.new(a.outputs['Color'], b.inputs['Base Color'])
    for clave, v in k.items():
        b.inputs[clave.replace('_', ' ')].default_value = v
    return m


def cera(nombre, color=(0.9, 0.85, 0.75), vertices=False, hondo=6.0, brillo=0.38, **k):
    """Cera: la luz entra y sale un poco más allá. 'hondo' es cuánto, en unidades."""
    return material(nombre, color, vertices, Roughness=brillo, Subsurface_Weight=1.0, Subsurface_Radius=(1.0, 0.80, 0.62),
                    Subsurface_Scale=hondo * E * 0.55, IOR=1.44, **k)


def malla(e, nombre, v, mat, cerrada=True, tinte=None, suave=True):
    """Una rejilla de puntos [filas, columnas, 3] en unidades de la app."""
    f, c, _ = v.shape
    i = np.arange(f * c).reshape(f, c)
    a = i[:-1, :]; b = i[1:, :]
    if cerrada: a2 = np.roll(a, -1, 1); b2 = np.roll(b, -1, 1)
    else: a2 = a[:, 1:]; b2 = b[:, 1:]; a = a[:, :-1]; b = b[:, :-1]
    caras = np.stack([a, b, b2, a2], -1).reshape(-1, 4)
    return desde(e, nombre, v.reshape(-1, 3), caras, mat, None if tinte is None else tinte.reshape(-1, 3), suave)


def desde(e, nombre, v, caras, mat, tinte=None, suave=True):
    m = bpy.data.meshes.new(nombre)
    m.vertices.add(len(v)); m.vertices.foreach_set('co', (np.asarray(v, np.float32) * E).ravel())
    m.loops.add(caras.size); m.loops.foreach_set('vertex_index', caras.astype(np.int32).ravel())
    m.polygons.add(len(caras)); m.polygons.foreach_set('loop_start', np.arange(0, caras.size, caras.shape[1], dtype=np.int32))
    m.update(calc_edges=True); m.validate()
    m.polygons.foreach_set('use_smooth', np.full(len(m.polygons), suave))
    if tinte is not None:
        t = m.color_attributes.new('Tinte', 'FLOAT_COLOR', 'POINT')
        t.data.foreach_set('color', np.concatenate([tinte, np.ones((len(tinte), 1))], 1).astype(np.float32).ravel())
    m.materials.append(mat)
    o = bpy.data.objects.new(nombre, m); e.collection.objects.link(o)
    return o


def perfil(puntos, paso=0.6):
    """Une los puntos (radio, altura) con tramos finos."""
    r, z = [puntos[0][0]], [puntos[0][1]]
    for (r0, z0), (r1, z1) in zip(puntos, puntos[1:]):
        n = max(1, int(math.hypot(r1 - r0, z1 - z0) / paso))
        for k in range(1, n + 1): r.append(r0 + (r1 - r0) * k / n); z.append(z0 + (z1 - z0) * k / n)
    return np.array(r), np.array(z)


def curva(puntos, n=80):
    """Curva suave que pasa por los puntos (Catmull-Rom)."""
    p = np.array([puntos[0]] + list(puntos) + [puntos[-1]], float); s = []
    for k in range(1, len(p) - 2):
        t = np.linspace(0, 1, max(3, n // (len(p) - 3)), endpoint=False)[:, None]
        a, b, c, d = p[k - 1], p[k], p[k + 1], p[k + 2]
        s.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t ** 2 + (-a + 3 * b - 3 * c + d) * t ** 3))
    return np.concatenate(s + [p[-2:-1]])


def torno(e, nombre, r, z, mat, n=224, radio=None, tinte=None, x=0, y=0, suave=True):
    """Hace girar un perfil. 'radio(giro, r, z)' puede deformarlo; giro 0 mira a la cámara."""
    g = np.linspace(-math.pi, math.pi, n, endpoint=False)
    G, R = np.meshgrid(g, r); Z = np.repeat(np.asarray(z)[:, None], n, 1)
    if radio: R = radio(G, R, Z)
    v = np.stack([R * np.sin(G) + x, -R * np.cos(G) + y, Z], -1)
    return malla(e, nombre, v[:, ::-1], mat, True, None if tinte is None else tinte(G, R, Z)[:, ::-1], suave)


def tubo(e, nombre, puntos, radio, mat, n=20):
    """Un tubo a lo largo de una línea."""
    p = np.asarray(puntos, float); t = np.gradient(p, axis=0); t /= np.linalg.norm(t, axis=1)[:, None]
    u = np.cross(t, [0.013, 0.021, 1.0]) if abs(t[0][2]) < 0.9 else np.cross(t, [1.0, 0.013, 0.021])
    u /= np.linalg.norm(u, axis=1)[:, None]; w = np.cross(t, u)
    a = np.linspace(0, 2 * math.pi, n, endpoint=False); r = np.broadcast_to(radio, len(p))[:, None, None]
    v = p[:, None] + r * (np.cos(a)[None, :, None] * u[:, None] + np.sin(a)[None, :, None] * w[:, None])
    v = np.concatenate([np.repeat(p[:1, None], n, 1), v, np.repeat(p[-1:, None], n, 1)])
    return malla(e, nombre, v, mat)


def esfera(e, nombre, x, y, z, r, mat, n=64, plano=1.0):
    a = np.linspace(0, math.pi, n); 
    return torno(e, nombre, r * np.sin(a), z + r * np.cos(a) * plano, mat, n=n * 2, x=x, y=y)


def caja(e, nombre, x0, x1, y0, y1, z0, z1, mat, bisel=0.8):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.object; o.name = nombre
    o.scale = ((x1 - x0) * E, (y1 - y0) * E, (z1 - z0) * E); o.location = ((x0 + x1) / 2 * E, (y0 + y1) / 2 * E, (z0 + z1) / 2 * E)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    b = o.modifiers.new('bisel', 'BEVEL'); b.width = bisel * E; b.segments = 4
    o.data.materials.append(mat); bpy.ops.object.shade_smooth()
    return o


def fotografiar(e, ruta):
    """Fotografía y revela: los brillos se comprimen conservando su color, en vez de quemarse a blanco."""
    cruda = ruta + '.exr'
    e.render.image_settings.file_format = 'OPEN_EXR'; e.render.image_settings.color_depth = '32'
    e.render.filepath = cruda
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(cruda, check_existing=False); w, h = im.size
    p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(p); p = p.reshape(h, w, 4)
    a = np.clip(p[..., 3:], 0, 1); c = 1.14 * np.maximum(p[..., :3], 0) / np.maximum(a, 1e-4)      # el EXR viene premultiplicado
    m = c.max(-1, keepdims=True)
    m2 = np.where(m < 0.62, m, 0.62 + 0.38 * (1 - np.exp(-(m - 0.62) / 0.75)))
    c = c * m2 / np.maximum(m, 1e-6)
    blanco = 0.55 * (1 - np.exp(-np.maximum(m - 1.6, 0) / 3.5))
    c = c + (m2 * np.array([1.0, 0.94, 0.74]) - c) * blanco
    c = np.where(c <= 0.0031308, 12.92 * c, 1.055 * np.maximum(c, 1e-8) ** (1 / 2.4) - 0.055)
    s = bpy.data.images.new('revelada', w, h, alpha=True, float_buffer=False); s.colorspace_settings.name = 'Non-Color'; s.alpha_mode = 'STRAIGHT'
    s.pixels.foreach_set(np.concatenate([np.clip(c, 0, 1), a], -1).astype(np.float32).ravel())
    s.filepath_raw = ruta; s.file_format = 'PNG'; s.save()
    import os; os.remove(cruda)

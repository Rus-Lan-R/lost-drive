import * as T from 'three'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'

// The rim is y=0. The two meshes share a pivot so the lenses sit flush
// on the tilted wreck. Only the glass needs a separate material at runtime.
export function saucer() {
  const hull: T.BufferGeometry[] = [],
    lights: T.BufferGeometry[] = []
  const ink = 0x112039,
    joint = 0x2b3551,
    alloy = 0x64789b,
    steel = 0xacc3d8,
    ice = 0xe3edff
  const purple = 0x7653d7,
    violet = 0x492898,
    orange = 0xff7627,
    gold = 0xffbf48
  const mint = 0x46ffdf,
    sky = 0x51d6ff,
    hot = 0xff6760
  const n = 24,
    arc = (2 * Math.PI) / n
  type Point = [number, number, number]
  function part(g: T.BufferGeometry, paint: number, glass = false) {
    const p = g.index ? g.toNonIndexed() : g
    p.deleteAttribute('uv')
    p.deleteAttribute('normal')
    const count = p.attributes.position.count
    const tint = new T.Color(paint),
      colors = new Float32Array(3 * count)
    for (let i = 0; i < count; i++) tint.toArray(colors, 3 * i)
    p.setAttribute('color', new T.BufferAttribute(colors, 3))
    ;(glass ? lights : hull).push(p)
  }
  function cyl(top: number, foot: number, y: number, h: number, c: number, segments = n) {
    part(new T.CylinderGeometry(top, foot, h, segments).translate(0, y, 0), c)
  }
  function bead(x: number, y: number, z: number, r: number, c: number, lit = false) {
    part(new T.IcosahedronGeometry(r, 1).translate(x, y, z), c, lit)
  }
  function rod(start: Point, end: Point, r: number, c: number) {
    const a = new T.Vector3(...start),
      b = new T.Vector3(...end),
      delta = b.clone().sub(a)
    const p = a.lerp(b, 0.5)
    part(
      new T.CylinderGeometry(r, r, delta.length(), 8)
        .applyQuaternion(new T.Quaternion().setFromUnitVectors(new T.Vector3(0, 1, 0), delta.normalize()))
        .translate(p.x, p.y, p.z),
      c,
    )
  }
  function tile(
    i: number,
    y: number,
    r: number,
    w: number,
    h: number,
    d: number,
    c: number,
    pitch = 0,
    lit = false,
  ) {
    part(
      new T.BoxGeometry(w, h, d)
        .rotateX(pitch)
        .translate(0, y, r)
        .rotateY(i * arc),
      c,
      lit,
    )
  }
  function ring(ri: number, yi: number, ro: number, yo: number, c: number, i = 0, length = n, lit = false) {
    const points: number[] = []
    function p(r: number, y: number, t: number): Point {
      return [r * Math.sin(t * arc), y, r * Math.cos(t * arc)]
    }
    for (let j = i; j < i + length - 0.0001; j++) {
      const end = Math.min(i + length, j + 1)
      const a = p(ri, yi, j),
        b = p(ro, yo, j),
        d = p(ri, yi, end),
        e = p(ro, yo, end)
      points.push(...a, ...b, ...e, ...e, ...d, ...a)
    }
    const g = new T.BufferGeometry()
    g.setAttribute('position', new T.Float32BufferAttribute(points, 3))
    part(g, c, lit)
  }

  // Reactor bell, belly and folded struts, initially sunk into the heap.
  cyl(0.92, 0.67, -1.27, 0.55, joint)
  cyl(1.14, 1.02, -1.06, 0.24, violet)
  cyl(1.25, 1.23, -0.92, 0.12, alloy)
  cyl(3.17, 1.24, -0.635, 0.51, joint)
  for (let i = 0; i < n; i += 2) {
    ring(3.22, -0.4, 1.26, -0.965, i % 6 ? alloy : purple, i + 0.045, 1.91)
    tile(i + 1, -0.745, 2, 0.22, 0.11, 0.7, ink, -0.275)
  }
  for (const side of [-1, 1])
    for (const fore of [-1, 1]) {
      const x = side * 1.18,
        z = fore * 1.07
      const hinge: Point = [x, -0.66, z],
        knee: Point = [x * 1.4, -1.3, z * 1.4]
      const foot: Point = [x * 1.27, -2.89, z * 1.27]
      rod(hinge, knee, 0.176, alloy)
      rod(knee, foot, 0.098, ink)
      rod(knee, [x * 1.35, -1.96, z * 1.35], 0.158, steel)
      bead(...knee, 0.228, joint)
      part(new T.CylinderGeometry(0.26, 0.44, 0.26, 8).translate(...foot), alloy)
    }
  // Heavy outer bumper with a dark recess for a travelling ring of lights.
  cyl(3.34, 3.16, -0.377, 0.13, alloy)
  cyl(3.416, 3.34, -0.292, 0.066, steel)
  cyl(3.32, 3.32, -0.065, 0.405, ink)
  cyl(3.45, 3.422, 0.136, 0.095, joint)
  cyl(3.374, 3.45, 0.215, 0.068, steel)
  ring(3.03, 0.335, 3.35, 0.231, alloy)
  ring(1.39, 0.88, 3.11, 0.29, joint)
  for (let i = 0; i < n; i++) {
    const slot = i + 0.5
    tile(slot, -0.073, 3.299, 0.715, 0.25, 0.099, joint)
    tile(slot, -0.067, 3.366, 0.586, 0.12, 0.048, i === 2 || i === 3 ? hot : i % 3 ? mint : sky, 0, true)
    tile(i, -0.077, 3.343, 0.096, 0.348, 0.078, alloy)
    const stripe = i % 6 === 0 || i % 6 === 5
    const body = stripe ? purple : i % 2 ? steel : ice
    const lip = stripe ? violet : alloy
    ring(3.08, 0.368, 3.354, 0.257, lip, i + 0.015, 0.97)
    if (i === 3 || i === 4) continue // Two plates torn off starboard, exposing insulated pipes.
    ring(1.43, 0.96, 2.89, 0.484, body, i + 0.015, 0.97)
    ring(2.89, 0.484, 3.09, 0.363, stripe ? violet : steel, i + 0.015, 0.97)
    if (i % 6 === 2) {
      for (let j = 0; j < 4; j++)
        tile(slot, 0.589 + j * 0.048, 2.624 - j * 0.145, 0.38, 0.039, 0.069, ink, 0.315)
    } else {
      tile(slot, 0.558, 2.745, 0.234, 0.067, 0.128, stripe ? gold : alloy, 0.315)
      if (stripe) tile(slot, 0.722, 2.27, 0.166, 0.06, 0.55, ice, 0.315)
    }
    if (i % 2 === 1) {
      tile(i, 0.79, 2.06, 0.17, 0.096, 0.249, joint, 0.315)
      tile(i, 0.842, 2.06, 0.118, 0.036, 0.153, mint, 0.315, true)
    }
  }
  for (let i = 0; i < 5; i++) {
    const a = 3.22 + i * 0.385
    tile(a, 0.621, 2.25, 0.127, 0.102, 1.45, [orange, alloy, sky, ink, gold][i], 0.335)
    tile(a, 0.524, 2.63, 0.151, 0.131, 0.125, joint, 0.335)
  }
  tile(4, 0.635, 2.338, 1.167, 0.098, 0.128, alloy, 0.33)
  tile(4.63, 0.577, 2.86, 0.57, 0.085, 0.44, steel, 0.63)
  // Annular collar leaves the centre of the cockpit open to the pilot.
  cyl(1.48, 1.58, 0.899, 0.137, ink)
  cyl(1.349, 1.507, 0.986, 0.079, violet)
  ring(1.193, 1.078, 1.403, 1.023, steel)
  ring(1.403, 1.023, 1.413, 0.956, mint, 0, n, true)
  cyl(1.19, 1.21, 1.02, 0.072, joint)
  for (const side of [-1, 1]) {
    tile(side * 4.4, 1.081, 1.372, 0.455, 0.221, 0.274, purple)
    tile(side * 4.4, 1.2, 1.372, 0.345, 0.041, 0.154, gold)
  }
  // A snapped radio mast leans out over the port wing.
  const base: Point = [-1.84, 0.765, -0.64],
    kink: Point = [-2.01, 1.62, -0.72],
    tip: Point = [-2.6, 2.08, -0.66]
  bead(...base, 0.243, joint)
  rod(base, kink, 0.084, ink)
  rod(kink, tip, 0.056, steel)
  bead(...kink, 0.112, orange)
  bead(...tip, 0.163, hot, true)
  // The canopy is a lightly tinted, faceted half ellipsoid.
  part(
    new T.SphereGeometry(1, 24, 10, 0, Math.PI * 2, 0, Math.PI / 2)
      .scale(1.226, 1.757, 1.226)
      .translate(0, 1.042, 0),
    0xffffff,
    true,
  )

  function merge(parts: T.BufferGeometry[]) {
    const g = mergeGeometries(parts)
    g.computeVertexNormals()
    g.computeBoundingBox()
    const mesh = new T.Mesh(g, new T.MeshLambertMaterial({ flatShading: true, vertexColors: true }))
    return new T.Group().add(mesh)
  }
  return { hull: merge(hull), glass: merge(lights) }
}

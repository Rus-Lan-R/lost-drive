// The static surfaces of each articulated part share one vertex-coloured mesh.
// Coordinates in metres, +Z is the local forward direction, Y is up.
import * as T from 'three'
import { RoundedBoxGeometry } from 'three/addons/geometries/RoundedBoxGeometry.js'

type Point = [number, number, number]
const paint = new T.MeshLambertMaterial({ vertexColors: true, flatShading: true })
const cube = new T.BoxGeometry()
const chamfer = new RoundedBoxGeometry(1, 1, 1, 1, 0.115)
const orb = new T.IcosahedronGeometry(1, 1)
const rod = new T.CylinderGeometry(1, 1, 1, 6)
const drum = new T.CylinderGeometry(1, 1, 1, 14)
const up = new T.Vector3(0, 1, 0)
const ink = 0x242439,
  rubber = 0x302c37,
  iron = 0x485063,
  steel = 0x879295
const white = 0xfff4cf,
  gold = 0xffbf23,
  orange = 0xe35117,
  wood = 0x9f5a31
const petrol = 0x137b80,
  teal = 0x1cafa8,
  rust = 0xa34221,
  skin = 0xffa770,
  hair = 0x50251c
const pair = [-1, 1]

class Parts {
  private positions: number[] = []
  private colors: number[] = []
  private add(shape: T.BufferGeometry, center: Point, size: Point, color: number, rotation: T.Quaternion) {
    const mat = new T.Matrix4().compose(new T.Vector3(...center), rotation, new T.Vector3(...size))
    const pos = shape.getAttribute('position'),
      index = shape.index,
      v = new T.Vector3()
    const tint = new T.Color(color)
    for (let i = 0, n = index?.count ?? pos.count; i < n; i++) {
      v.fromBufferAttribute(pos, index ? index.getX(i) : i).applyMatrix4(mat)
      this.positions.push(v.x, v.y, v.z)
      this.colors.push(tint.r, tint.g, tint.b)
    }
  }
  box(
    x: number,
    y: number,
    z: number,
    w: number,
    h: number,
    d: number,
    c: number,
    round = false,
    rx = 0,
    ry = 0,
    rz = 0,
  ) {
    this.add(
      round ? chamfer : cube,
      [x, y, z],
      [w, h, d],
      c,
      new T.Quaternion().setFromEuler(new T.Euler(rx, ry, rz)),
    )
  }
  ball(x: number, y: number, z: number, rx: number, ry: number, rz: number, c: number) {
    this.add(orb, [x, y, z], [rx, ry, rz], c, new T.Quaternion())
  }
  plate(outline: [number, number][], z: number, thickness: number, c: number) {
    const shape = new T.Shape(outline.map(([x, y]) => new T.Vector2(x, y)))
    const plate = new T.ExtrudeGeometry(shape, { depth: thickness, bevelEnabled: false })
    this.add(plate, [0, 0, z - thickness / 2], [1, 1, 1], c, new T.Quaternion())
    plate.dispose()
  }
  bar(a: Point, b: Point, r: number, c: number, smooth = false) {
    const p = new T.Vector3(...a),
      q = new T.Vector3(...b)
    const mid = p.clone().lerp(q, 0.5).toArray() as Point
    this.add(
      smooth ? drum : rod,
      mid,
      [r, p.distanceTo(q), r],
      c,
      new T.Quaternion().setFromUnitVectors(up, q.sub(p).normalize()),
    )
  }
  mesh(parent: T.Object3D, x = 0, y = 0, z = 0) {
    const g = new T.BufferGeometry()
    g.setAttribute('position', new T.Float32BufferAttribute(this.positions, 3))
    g.setAttribute('color', new T.Float32BufferAttribute(this.colors, 3))
    g.computeVertexNormals()
    const m = new T.Mesh(g, paint)
    m.position.set(x, y, z)
    m.castShadow = m.receiveShadow = true
    parent.add(m)
    return m
  }
}

function pivot(parent: T.Object3D, x: number, y: number, z: number) {
  const g = new T.Group()
  g.position.set(x, y, z)
  parent.add(g)
  return g
}

function starterShovel() {
  const shovel = new Parts()
  shovel.bar([0, 0.465, 0], [0, -0.62, 0], 0.035, wood)
  shovel.bar([0, -0.49, 0], [0, -0.68, 0], 0.046, iron)
  shovel.bar([-0.11, 0.64, 0], [0.11, 0.64, 0], 0.044, rubber)
  for (const s of pair) {
    shovel.bar([s * 0.11, 0.64, 0], [0, 0.425, 0], 0.029, iron)
    shovel.box(s * 0.176, -0.725, -0.022, 0.06, 0.3, 0.075, steel, true, 0, 0, s * 0.13)
  }
  shovel.box(0, -0.75, 0, 0.353, 0.34, 0.065, 0x606877, true)
  shovel.box(0, -0.89, 0, 0.29, 0.11, 0.065, 0x899492, true)
  shovel.box(0, -0.93, 0, 0.18, 0.086, 0.065, steel, true)
  shovel.box(0.085, -0.717, 0.034, 0.094, 0.11, 0.014, rust, true)
  shovel.box(0, -0.6, 0, 0.446, 0.054, 0.097, iron, true)
  return shovel
}

function upgradedShovel(level: number) {
  const m = new Parts()
  const paint = level === 2 ? gold : level === 3 ? teal : orange
  const polished = 0xd5e3ec
  m.bar([0, 0.471, 0], [0, -0.632, 0], 0.043, level === 4 ? iron : paint)
  m.bar([0, 0.15, 0], [0, -0.13, 0], 0.049, rubber)
  m.bar([-0.139, 0.636, 0], [0.139, 0.636, 0], 0.046, ink)
  for (const s of pair) m.bar([s * 0.123, 0.636, 0], [0, 0.422, 0], 0.033, paint)

  if (level === 2) {
    // Stamped steel with an exposed cutting edge and central strengthening rib.
    m.plate([
      [-0.239, -0.566], [0.239, -0.566], [0.215, -0.826],
      [0.141, -0.927], [0, -1.007], [-0.141, -0.927], [-0.215, -0.826],
    ], 0, 0.043, polished)
    m.plate([
      [-0.217, -0.572], [0.217, -0.572], [0.192, -0.8],
      [0, -0.945], [-0.192, -0.8],
    ], 0, 0.057, 0x889cb1)
    m.bar([0, -0.431, 0], [0, -0.837, 0], 0.058, polished)
    m.box(0, -0.575, 0, 0.495, 0.046, 0.095, iron)
  } else if (level === 3) {
    // Raised sides and a wide wear strip distinguish the scoop from the spade.
    m.box(0, -0.754, 0.031, 0.583, 0.406, 0.072, petrol, true)
    m.box(0, -0.553, -0.034, 0.565, 0.071, 0.162, teal, false, -0.31)
    for (const s of pair) {
      m.box(s * 0.282, -0.75, -0.028, 0.055, 0.408, 0.177, teal, true, 0.119, -s * 0.188)
      m.box(s * 0.128, -0.75, 0.035, 0.031, 0.328, 0.089, teal)
    }
    m.box(0, -0.951, 0.019, 0.612, 0.071, 0.128, polished, false, 0.317)
    m.bar([0, -0.397, 0], [0, -0.695, 0], 0.062, iron)
  } else {
    // The motor and battery sit near the grip, clear of the replaceable teeth.
    m.box(0, -0.325, 0, 0.243, 0.238, 0.185, orange, true)
    m.box(0, -0.298, 0, 0.265, 0.087, 0.201, ink)
    m.box(0, -0.292, 0, 0.164, 0.039, 0.21, 0x86ffe1)
    for (const s of pair) {
      m.bar([s * 0.073, -0.384, 0], [s * 0.164, -0.658, 0], 0.031, polished)
      m.box(s * 0.27, -0.719, 0, 0.069, 0.326, 0.14, orange, true, 0, 0, -s * 0.13)
    }
    m.box(0, -0.722, 0, 0.532, 0.295, 0.097, iron, true)
    m.box(0, -0.594, 0, 0.593, 0.083, 0.141, gold)
    m.box(0, -0.856, 0, 0.627, 0.082, 0.126, ink)
    for (let i = -2; i <= 2; i++) {
      const x = i * 0.123
      m.plate([
        [x - 0.049, -0.846], [x + 0.049, -0.846],
        [x + 0.024, -1.014], [x - 0.031, -1.014],
      ], 0, 0.136, polished)
    }
  }
  return m
}

function makeHandTools(parent: T.Object3D) {
  const shovel = starterShovel()
  const detector = new Parts()
  detector.bar([0, 0.26, 0], [0, -0.85, 0], 0.033, iron)
  detector.box(0, 0.22, 0, 0.24, 0.21, 0.15, rubber, true, 0.34)
  detector.box(0, 0.23, -0.08, 0.18, 0.107, 0.03, 0x74ffb6, false, 0.34)
  detector.bar([0, -0.85, 0], [0, -0.91, 0], 0.273, ink, true)
  detector.bar([0, -0.904, 0], [0, -0.932, 0], 0.246, teal, true)
  detector.bar([0, -0.815, 0], [0, -0.85, 0], 0.19, petrol, true)
  const magnet = new Parts()
  magnet.bar([0, 0.28, 0], [0, -0.53, 0], 0.051, rubber)
  magnet.box(0, -0.5, 0, 0.43, 0.185, 0.18, 0xde3128, true)
  for (const d of pair) {
    magnet.box(0.152 * d, -0.655, 0, 0.14, 0.34, 0.18, 0xe92d25, true)
    magnet.box(0.152 * d, -0.84, 0, 0.15, 0.113, 0.18, white, true)
  }
  const cutter = new Parts()
  cutter.box(0, -0.213, 0, 0.18, 0.844, 0.24, iron, true)
  cutter.box(0, -0.34, 0, 0.29, 0.47, 0.24, orange, true)
  cutter.bar([-0.053, -0.74, 0], [0.053, -0.74, 0], 0.24, steel, true)
  cutter.bar([-0.082, -0.74, 0], [0.082, -0.74, 0], 0.094, ink, true)
  return {
    shovel: shovel.mesh(parent),
    detector: detector.mesh(parent),
    magnet: magnet.mesh(parent),
    cutter: cutter.mesh(parent),
  }
}

function makeLeg(level = 1) {
  const leg = new Parts()
  leg.box(0, -0.206, 0, 0.249, 0.485, 0.286, 0x354965, true)
  leg.box(0, -0.349, 0, 0.264, 0.081, 0.303, 0x5d7992, true)
  if (level === 1) {
    leg.box(0, -0.51, 0.067, 0.308, 0.247, 0.466, 0x68351e, true)
    leg.box(0, -0.59, 0.073, 0.319, 0.104, 0.483, rubber, true)
    leg.box(0, -0.478, 0.206, 0.32, 0.151, 0.208, 0x95512b, true)
    for (let i = 0; i < 2; i++)
      leg.box(0, -0.383 + i * 0.027, 0.17 - i * 0.025, 0.17, 0.018, 0.044, 0xffcb73)
    return leg
  }

  // All soles land at the same -0.642 m relative to the moving hip pivot.
  const paint = level === 2 ? 0xe78a21 : level === 3 ? 0xc44327 : petrol
  leg.box(0, -0.443, 0.049, 0.307, 0.234, 0.414, paint, true)
  leg.box(0, -0.473, 0.219, 0.319, 0.145, 0.226, level === 2 ? rubber : iron, true)
  leg.box(0, -0.557, 0.074, 0.322, 0.092, 0.519, ink)
  leg.box(0, -0.332, 0, 0.292, 0.064, 0.329, rubber)
  if (level === 2) {
    leg.box(0, -0.409, 0.248, 0.213, 0.041, 0.042, white)
    for (let i = 0; i < 5; i++) leg.box(0, -0.615, i * 0.106 - 0.137, 0.326, 0.054, 0.073, rubber)
  } else if (level === 3) {
    leg.box(0, -0.422, 0.015, 0.319, 0.059, 0.37, gold, false, -0.176)
    leg.box(0, -0.568, 0.076, 0.325, 0.054, 0.533, steel)
    for (const s of pair) {
      for (const z of [-0.146, 0.055, 0.255]) {
        leg.box(s * 0.125, -0.607, z, 0.074, 0.07, 0.071, 0xd5e3ec)
      }
      leg.box(s * 0.101, -0.571, 0.353, 0.065, 0.058, 0.119, 0xd5e3ec, false, 0.46)
    }
  } else {
    leg.box(0, -0.39, -0.17, 0.265, 0.316, 0.109, iron, true)
    leg.box(0, -0.34, -0.226, 0.175, 0.068, 0.018, 0x78ffdf)
    leg.bar([-0.161, -0.422, -0.064], [0.161, -0.422, -0.064], 0.083, gold, true)
    leg.bar([-0.163, -0.422, -0.064], [0.163, -0.422, -0.064], 0.053, ink)
    leg.box(0, -0.563, 0.076, 0.325, 0.043, 0.532, 0x78ffdf)
    for (const z of [-0.087, 0.23]) leg.box(0, -0.61, z, 0.324, 0.064, 0.204, rubber)
  }
  return leg
}

// Export substitute meshes in the same local coordinates as the rig nodes.
export function makeEquipment(kind: 'shovel' | 'boots', level: number) {
  const root = new T.Group()
  const part = kind === 'shovel' ? upgradedShovel(level) : makeLeg(level)
  part.mesh(root)
  return root
}

export function makeHero() {
  const root = new T.Group(),
    body = pivot(root, 0, 0.64, 0)
  const jacket = new Parts()
  jacket.box(0, 0.3, 0, 0.664, 0.606, 0.455, 0xffaf0c, true)
  jacket.box(0, 0.565, -0.03, 0.724, 0.175, 0.52, gold, true)
  jacket.box(0, 0.035, 0, 0.643, 0.13, 0.47, 0xba6216, true)
  jacket.box(0, 0.342, 0.23, 0.033, 0.52, 0.021, 0xa45a18)
  jacket.box(0, 0.45, 0.248, 0.047, 0.069, 0.016, white)
  const legs: T.Mesh[] = [],
    arms: T.Mesh[] = []
  for (const s of pair) {
    jacket.box(s * 0.19, 0.404, 0.216, 0.071, 0.448, 0.042, 0x2b5861, true, 0, 0, s * -0.147)
    jacket.box(s * 0.19, 0.36, 0.244, 0.082, 0.076, 0.021, steel, true)
    jacket.box(s * 0.17, 0.143, 0.226, 0.169, 0.13, 0.05, gold, true)
    legs.push(makeLeg().mesh(body, 0.164 * s, 0, 0))

    // Local negative Y points down each arm, with a bent elbow.
    const sleeve = new Parts()
    sleeve.box(0.029 * s, -0.161, 0.016, 0.243, 0.357, 0.295, gold, true, -0.167, 0, 0.118 * s)
    sleeve.bar([s * 0.053, -0.25, 0.023], [s * 0.079, -0.426, 0.18], 0.128, 0xffa209, true)
    sleeve.bar([s * 0.081, -0.391, 0.149], [s * 0.086, -0.449, 0.204], 0.118, 0x965120, true)
    sleeve.ball(s * 0.078, -0.462, 0.235, 0.127, 0.129, 0.128, 0x7a431e)
    sleeve.ball(s * -0.008, -0.413, 0.283, 0.057, 0.06, 0.077, 0xce8135)
    arms.push(sleeve.mesh(body, 0.368 * s, 0.525, 0))
  }
  jacket.mesh(body)
  const grip = pivot(arms[1], 0.082, -0.465, 0.24)
  const tools = makeHandTools(grip)
  const bag = new Parts()
  bag.box(0, 0, 0, 0.657, 0.67, 0.35, 0x163858, true)
  bag.box(0, 0.21, -0.024, 0.673, 0.261, 0.387, 0x227e9c, true)
  bag.box(0, -0.116, -0.188, 0.494, 0.257, 0.122, 0x235779, true)
  for (const s of pair) {
    bag.box(s * 0.206, 0.019, -0.199, 0.055, 0.4, 0.064, 0x915633, true)
    bag.box(s * 0.206, 0.096, -0.231, 0.084, 0.074, 0.025, gold)
  }
  bag.box(0, 0.192, -0.226, 0.174, 0.109, 0.018, white, true)
  bag.box(0, 0.192, -0.237, 0.1, 0.027, 0.013, orange)
  const pack = bag.mesh(body, 0, 0.35, -0.349)
  const face = new Parts()
  face.box(0, 0, 0, 0.818, 0.68, 0.7, hair, true)
  face.box(0, 0.015, 0.098, 0.773, 0.54, 0.62, skin, true)
  face.box(0, -0.217, 0.227, 0.77, 0.304, 0.54, 0x592c1e, true)
  face.box(0, -0.32, 0.29, 0.54, 0.177, 0.328, hair, true)
  face.box(0, -0.179, 0.497, 0.274, 0.069, 0.037, 0x321924, true)
  face.box(-0.025, -0.165, 0.521, 0.185, 0.034, 0.022, 0xfff5da, true, 0, 0, -0.02)
  face.box(0, 0.058, 0.456, 0.203, 0.047, 0.049, 0x201d27, true)
  for (const s of pair) {
    face.ball(s * 0.391, -0.062, 0.078, 0.098, 0.105, 0.117, skin)
    face.box(s * 0.407, 0.061, 0.229, 0.046, 0.061, 0.442, ink, true)
    face.box(s * 0.207, 0.069, 0.446, 0.39, 0.302, 0.078, ink, true)
    face.box(s * 0.206, 0.07, 0.47, 0.292, 0.205, 0.045, 0xfff0d4, true)
    face.box(s * 0.196, 0.264, 0.42, 0.267, 0.063, 0.063, hair, true, 0, 0, 0.105 * s)
    face.box(s * 0.13, -0.115, 0.49, 0.264, 0.092, 0.107, 0x73371c, true, 0, 0, -0.19 * s)
    face.ball(s * 0.289, 0.269, 0.305, 0.172, 0.133, 0.122, 0x63341f)
  }
  face.box(0, -0.043, 0.494, 0.16, 0.129, 0.18, 0xf18753, true)
  // Ribbed orange hat with a folded cuff.
  face.ball(0, 0.347, -0.051, 0.501, 0.356, 0.452, 0xde4310)
  face.ball(-0.049, 0.475, -0.143, 0.368, 0.251, 0.332, 0xff6513)
  face.bar([0, 0.252, -0.029], [0, 0.421, -0.029], 0.527, 0xf2610d, true)
  for (let i = 0; i < 24; i++) {
    const a = (i * Math.PI) / 12
    face.box(
      Math.sin(a) * 0.515,
      0.349,
      Math.cos(a) * 0.515 - 0.029,
      0.082,
      0.176,
      0.045,
      i % 2 ? 0xff7916 : 0xff6710,
      true,
      0,
      a,
    )
  }
  face.box(-0.226, 0.349, 0.446, 0.128, 0.108, 0.043, white, true, 0, -0.45)
  const head = face.mesh(body, 0, 0.847, 0.017)
  const eyes = new Parts()
  for (const s of pair) {
    eyes.box(s * 0.177, 0.059, 0.5, 0.086, 0.144, 0.043, ink, true)
    eyes.ball(s * 0.177 - 0.013, 0.095, 0.522, 0.021, 0.021, 0.017, 0xffffff)
  }
  const pupils = eyes.mesh(head)
  // A purchased headlamp rides the moving cap, clear of the glasses and tools.
  const lamp = new Parts()
  lamp.bar([0, 0.299, -0.029], [0, 0.407, -0.029], 0.553, 0x19383f, true)
  lamp.box(0, 0.362, 0.505, 0.341, 0.242, 0.153, ink, true)
  lamp.bar([0, 0.36, 0.552], [0, 0.36, 0.635], 0.128, gold, true)
  lamp.bar([0, 0.36, 0.634], [0, 0.36, 0.656], 0.095, 0xfffcd2, true)
  for (const side of pair) lamp.box(side * 0.553, 0.353, -0.025, 0.043, 0.142, 0.173, iron)
  lamp.mesh(head).visible = false
  root.scale.setScalar(0.926)
  let previous = ''
  let stride = 0,
    lastTime = 0
  function update(
    timeSeconds: number,
    walkAmount: number,
    swingPhase: number,
    tool: string,
    loadFraction: number,
  ) {
    swingPhase = T.MathUtils.clamp(swingPhase, 0, 1)
    const walk = T.MathUtils.clamp(walkAmount, 0, 1)
    const t = timeSeconds
    stride += Math.min(0.075, Math.max(0, t - lastTime)) * walk * 10.8
    lastTime = t
    const step = Math.sin(stride) * walk
    const dig = Math.sin(swingPhase * Math.PI) ** 2
    const load = T.MathUtils.clamp(loadFraction, 0, 1)
    const breathe = Math.sin(t * 2.7)
    const machine = tool === 'excavator' || tool === 'loader' || tool === 'crane'
    if (tool !== previous) {
      const visible = machine ? '' : Object.prototype.hasOwnProperty.call(tools, tool) ? tool : 'shovel'
      for (const [id, m] of Object.entries(tools)) m.visible = id === visible
      previous = tool
    }
    body.position.y = 0.645 + 0.056 * Math.abs(step) + 0.01 * breathe - 0.06 * dig
    body.rotation.set(0.048 * walk + 0.22 * dig + 0.04 * load, 0.09 * step - 0.126 * dig, 0.05 * step)
    head.rotation.set(
      0.035 * breathe - 0.016 * walk + 0.095 * dig,
      Math.sin(t * 1.45) * 0.088 * (1 - walk) - 0.088 * step,
      step * 0.022,
    )
    pupils.scale.y = (t + 0.9) % 3.47 < 0.098 ? 0.09 : 1
    pupils.position.y = 0.059 * (1 - pupils.scale.y)
    legs[0].rotation.x = step * 0.58 + 0.16 * dig
    legs[1].rotation.x = -step * 0.58 - 0.13 * dig
    arms[0].rotation.x = -step * 0.47 - 0.48 * dig
    arms[0].rotation.z = -0.055 - 0.2 * dig
    arms[1].rotation.x = machine ? -0.63 : 0.2 * step - 0.22 - 1.06 * dig
    arms[1].rotation.z = 0.073
    grip.rotation.x =
      -0.49 - 0.62 * walk + 0.79 * dig + 0.031 * breathe - Math.sin(swingPhase * 2 * Math.PI) * 0.53
    pack.scale.set(1 + 0.13 * load, 1 + 0.18 * load, 1 + 0.29 * load)
    pack.rotation.z = -0.094 * step * (1 + load)
  }
  update(0, 0, 0, 'shovel', 0)
  return { root, update }
}

function tyre(p: Parts, x: number, y: number, z: number, side: number, r: number, hub: number) {
  const cap = (offset: number, width: number, radius: number, c: number) => {
    const start = x + offset * side * r
    p.bar([start, y, z], [start + width * side * r, y, z], radius * r, c, true)
  }
  cap(-0.365, 0.73, 0.966, 0x1b2029)
  cap(0.36, 0.082, 0.747, rubber)
  cap(0.435, 0.083, 0.574, hub)
  cap(0.518, 0.032, 0.425, iron)
  cap(0.55, 0.086, 0.223, hub)
  for (let i = 0; i < 14; i++) {
    const a = (i * Math.PI) / 7
    const sin = Math.sin(a),
      cos = Math.cos(a)
    p.box(x, y + cos * r * 0.941, z + sin * r * 0.941, 0.696 * r, 0.122 * r, 0.273 * r, rubber, false, a)
    if (i % 2 === 0) {
      const yy = y + 0.338 * r * cos,
        zz = z + 0.338 * r * sin
      p.bar([x + side * 0.548 * r, yy, zz], [x + side * 0.603 * r, yy, zz], 0.057 * r, steel)
    }
  }
}

export function makeTrailer() {
  const root = new T.Group()
  const a = new Parts()
  const cream = 0xefd8b1,
    faded = 0xdbcca9,
    glass = 0x335261
  a.box(0, 0.422, 0, 6, 0.242, 3, iron, true)
  a.box(0, 1.67, 0, 6, 2.511, 3.15, cream, true)
  a.box(0, 1.107, 0, 6.019, 0.301, 3.161, teal, true)
  a.box(0, 0.91, 0, 6.013, 0.071, 3.167, petrol, true)
  a.box(0, 2.839, 0, 5.85, 0.14, 3, 0xd8ab78, true)
  // Roof skins interrupted by rusty joints and a box vent.
  for (let i = 0; i < 10; i++) {
    const x = (i - 4.5) * 0.548
    a.box(x, 2.935, 0, 0.543, 0.113, 2.847, i % 4 === 1 ? cream : faded, true)
    a.box(x - 0.268, 2.995, 0, 0.023, 0.027, 2.74, i % 4 === 0 ? rust : 0xc1a989)
  }
  for (const side of pair) {
    tyre(a, side * 1.606, 0.422, 0.438, side, 0.422, steel)
    a.box(side * 2.258, 0.21, 1.03, 0.237, 0.421, 0.231, iron)
    a.box(side * 2.258, 0.067, 1.03, 0.42, 0.134, 0.343, wood)
    a.box(side * 2.85, 1.711, 0, 0.325, 0.806, 1.31, 0x7d7666, true)
    a.box(side * 2.92, 1.711, 0, 0.236, 0.659, 1.177, glass, true)
    a.box(side * 3.051, 1.71, 0, 0.026, 0.702, 0.048, white)
    a.box(side * 3.035, 2.183, 0, 0.258, 0.09, 1.5, 0xb34d27)
    for (const z of pair) {
      a.box(side * 2.457, 1.721, z * 1.577, 0.046, 1.76, 0.02, 0xd1ae85)
      a.box(side * 2.24, 2.633, z * 1.569, 0.23, 0.072, 0.064, 0xc04717, true)
      a.box(side * 1.512, 0.412, z * 1.306, 0.753, 0.703, 0.46, ink, true)
    }
  }
  // Service hatch and shutter.
  for (let i = 0; i < 4; i++) a.box(-2.229, 0.706 + i * 0.092, 1.604, 0.534, 0.042, 0.045, 0x746658)
  for (const x of [-1.994, 1.815]) {
    a.box(x, 1.835, 1.605, 1.207, 0.874, 0.115, 0x817662, true)
    a.box(x, 1.835, 1.679, 1.102, 0.764, 0.068, white, true)
    a.box(x, 1.835, 1.722, 1.023, 0.664, 0.046, glass, true)
    a.box(x - 0.217, 1.867, 1.749, 0.107, 0.595, 0.021, 0x618794, false, 0, 0, -0.348)
    a.box(x - 0.037, 1.881, 1.749, 0.061, 0.595, 0.021, 0x618794, false, 0, 0, -0.348)
    a.box(x, 1.835, 1.774, 0.05, 0.694, 0.034, white)
    a.box(x, 1.461, 1.727, 1.228, 0.084, 0.241, white)
  }

  // Rooftop HVAC and TV aerial.
  a.box(-0.71, 3.211, 0.295, 1.05, 0.462, 0.793, cream, true)
  for (let i = 0; i < 6; i++) a.box(-0.71, 3.055 + i * 0.055, 0.695, 0.744, 0.023, 0.032, iron)
  for (let i = 0; i < 6; i++) a.box(-0.71, 3.447, 0.101 + i * 0.079, 0.67, 0.015, 0.029, steel)
  a.bar([-2.17, 2.973, -0.887], [-2.17, 4.21, -0.887], 0.035, iron)
  a.bar([-2.79, 4.011, -0.887], [-1.52, 4.224, -0.887], 0.032, steel)
  for (let i = 0; i < 4; i++) {
    const x = -2.66 + i * 0.32,
      y = 4.02 + i * 0.055,
      l = 0.54 - i * 0.087
    a.bar([x, y, -0.887 - l], [x, y, -0.887 + l], 0.024, steel)
  }
  // Rustic wooden door and porch steps.
  a.box(-0.587, 1.489, 1.67, 1.188, 2.066, 0.216, wood, true)
  a.box(-0.587, 1.468, 1.773, 1.061, 1.995, 0.106, 0x3d3932, true)
  a.box(-0.604, 1.471, 1.84, 0.965, 1.924, 0.116, 0xb87946, true, 0.002, -0.085)
  for (let i = 0; i < 4; i++) a.box(-0.932 + i * 0.219, 1.422, 1.913, 0.019, 1.706, 0.02, 0x995d31)
  a.box(-0.582, 1.833, 1.929, 0.739, 0.748, 0.093, wood)
  a.box(-0.582, 1.845, 1.979, 0.602, 0.622, 0.02, 0x3f4e4e)
  a.bar([-0.289, 1.28, 1.911], [-0.289, 1.28, 2.044], 0.055, ink)
  a.box(-0.6, 0.198, 2.107, 1.707, 0.414, 0.685, 0x583e30)
  for (let i = 0; i < 4; i++) {
    a.box(-0.6, 0.434, 1.798 + i * 0.23, 1.897, 0.111, 0.217, i % 2 ? 0xca7e47 : 0xb26a41)
  }
  for (let i = 0; i < 2; i++) {
    a.box(-0.6, 0.303 - i * 0.147, 2.742 + i * 0.281, 1.494, 0.143, 0.29, wood)
    a.box(-0.6, 0.34 - i * 0.147, 2.755 + i * 0.281, 1.54, 0.081, 0.297, 0xd68d51)
  }
  for (const s of pair) {
    const x = -0.6 + s * 0.825
    a.box(x, 0.918, 2.434, 0.104, 0.975, 0.101, wood)
    a.box(x, 1.353, 2.139, 0.145, 0.119, 0.845, 0xc88a54)
    a.bar([x, 0.5, 2.456], [x, 1.362, 1.817], 0.049, 0x895032)
  }
  // Corrugated awning with visible seams.
  for (let i = 0; i < 10; i++) {
    const x = -2.158 + i * 0.337
    a.box(x, 2.594, 2.176, 0.333, 0.114, 1.538, [0xe56523, 0xdc561e, 0xf1772c][i % 3], false, 0.29)
    a.box(x - 0.161, 2.641, 2.188, 0.032, 0.049, 1.544, 0xff963a, false, 0.29)
    a.box(x, 2.305, 2.897, 0.329, 0.178, 0.049, i % 2 ? 0xc5411b : 0xcb501b)
  }
  for (const x of [-2.038, 0.723]) a.bar([x, 1.991, 1.722], [x, 2.364, 2.745], 0.029, iron)
  // Weathering in small clusters, keeping the broad panels readable.
  for (const [x, y, w] of [
    [-1.71, 1.28, 0.38],
    [1.107, 2.34, 0.23],
    [2.36, 1.222, 0.34],
    [0.398, 0.772, 0.295],
    [-2.171, 2.547, 0.26],
    [0.489, 2.348, 0.1],
  ]) {
    a.box(x, y, 1.588, w, 0.086, 0.016, 0xc7763b)
    a.box(x + 0.035, y - 0.016, 1.598, 0.72 * w, 0.055, 0.024, rust)
    a.box(x - w * 0.244, y - 0.081, 1.591, 0.042, 0.145, 0.016, 0xbf733b)
  }
  // Workbench, little CRT, keyboard, coffee mug and task lamp.
  for (const s of pair) {
    for (const j of pair) a.box(1.806 + s * 0.837, 0.455, 2.084 + j * 0.294, 0.113, 0.91, 0.117, wood)
    a.box(1.806, 0.502, 2.096 + s * 0.301, 1.795, 0.084, 0.068, 0x874625)
  }
  a.box(1.806, 0.945, 2.094, 2.039, 0.137, 0.897, 0xc87c3d, true)
  a.box(1.806, 0.879, 2.509, 2.006, 0.055, 0.055, wood)
  a.box(1.801, 1.096, 2.033, 0.606, 0.148, 0.466, 0xb49a76, true)
  a.box(1.801, 1.429, 2.013, 0.802, 0.649, 0.594, cream, true)
  a.box(1.801, 1.449, 2.314, 0.69, 0.49, 0.056, 0x534e43, true)
  a.box(1.801, 1.45, 2.344, 0.644, 0.451, 0.039, 0x093742, true)
  for (let i = 0; i < 3; i++)
    a.box(1.663 + i * 0.033, 1.566 - i * 0.082, 2.369, 0.244 + i * 0.071, 0.021, 0.025, 0x7dffc0)
  a.box(2.116, 1.169, 2.312, 0.052, 0.028, 0.024, 0xabed77)
  a.box(1.794, 1.044, 2.434, 0.799, 0.068, 0.224, white, true)
  for (let i = 0; i < 3; i++) a.box(1.801, 1.084, 2.379 + i * 0.056, 0.711, 0.013, 0.021, steel)
  a.box(2.241, 0.432, 2.033, 0.372, 0.725, 0.553, 0x827e68, true)
  a.box(2.241, 0.432, 2.313, 0.329, 0.681, 0.047, cream, true)
  for (let i = 0; i < 3; i++) a.box(2.241, 0.68 - i * 0.079, 2.344, 0.25, 0.044, 0.021, iron)
  a.bar([2.473, 1.022, 2.237], [2.473, 1.231, 2.237], 0.093, white, true)
  a.bar([2.473, 1.225, 2.237], [2.473, 1.237, 2.237], 0.075, 0x532d16, true)
  a.box(2.566, 1.112, 2.237, 0.092, 0.102, 0.053, white, true)
  a.bar([1.063, 1.021, 2.082], [1.063, 1.071, 2.082], 0.119, ink, true)
  a.bar([1.063, 1.055, 2.091], [0.923, 1.577, 2.048], 0.027, iron)
  a.bar([0.923, 1.577, 2.048], [1.203, 1.756, 2.019], 0.027, iron)
  a.bar([1.247, 1.765, 2.019], [1.316, 1.616, 2.074], 0.102, gold, true)
  a.ball(1.338, 1.585, 2.086, 0.077, 0.075, 0.072, white)
  // A patched-up fuel can and the folding chair next to the stoop.
  a.box(-2.05, 0.293, 2, 0.491, 0.557, 0.308, 0xc43e21, true)
  a.box(-2.05, 0.559, 2, 0.232, 0.119, 0.147, rust)
  a.box(-2.203, 0.576, 2, 0.079, 0.068, 0.156, ink)
  for (const s of pair) {
    const x = -2.982 + 0.351 * s
    a.bar([x, 0, 2.361], [x, 0.526, 3.082], 0.026, steel)
    a.bar([x, 0, 3.094], [x, 1.091, 2.201], 0.026, steel)
    a.bar([x, 0.429, 2.6], [x, 1.127, 2.401], 0.029, white)
  }
  a.box(-2.982, 0.524, 2.79, 0.769, 0.068, 0.681, petrol)
  a.box(-2.982, 0.841, 2.477, 0.752, 0.626, 0.06, teal, true, -0.276)
  for (const s of pair) a.box(-2.982 + 0.197 * s, 0.841, 2.518, 0.062, 0.626, 0.032, cream, false, -0.276)
  a.mesh(root)
  return root
}

export function makeTruck() {
  const root = new T.Group()
  const cab = new Parts()
  // Three axles with twin mudguards and chromed hubs.
  cab.box(0, 0.649, 0, 1.652, 0.542, 5.177, 0x252d3c, true)
  cab.box(0, 0.938, -0.784, 2.133, 0.172, 3.672, iron)
  for (const s of pair) {
    cab.box(s * 1.026, 1.083, -1.452, 0.401, 0.138, 2.244, iron, true)
    cab.box(s * 1.012, 0.609, 0.131, 0.41, 0.577, 0.828, steel, true)
    cab.box(s * 1.024, 0.611, 0.228, 0.427, 0.594, 0.09, iron)
    cab.box(s * 1.061, 0.708, 0.526, 0.39, 0.14, 0.511, iron)
    cab.box(s * 1.053, 0.488, 0.439, 0.431, 0.118, 0.437, steel)
    cab.box(s * 1.136, 0.432, -2.488, 0.264, 0.691, 0.071, rubber)
  }
  cab.box(0, 0.623, -2.691, 2.256, 0.232, 0.201, iron, true)
  for (const s of pair) {
    cab.box(s * 0.887, 0.684, -2.806, 0.31, 0.154, 0.045, 0xa11916, true)
    cab.box(s * 0.664, 0.684, -2.806, 0.093, 0.154, 0.045, gold, true)
  }

  // Cab has a dark interior and an open side window for the driver.
  cab.box(0, 1.492, 1.714, 2.259, 0.96, 1.968, teal, true)
  cab.box(0, 1.048, 1.716, 2.174, 0.146, 1.987, petrol, true)
  cab.box(0, 2.178, 0.874, 2.135, 1, 0.239, petrol, true)
  cab.box(0, 2.039, 1.238, 1.857, 0.553, 0.338, 0x17364a, true)
  cab.box(0, 2.613, 1.687, 2.234, 0.224, 1.891, teal, true)
  cab.box(0, 2.736, 1.561, 1.66, 0.067, 1.119, 0x25c5b7, true)
  cab.box(0, 2.614, 2.516, 2.043, 0.126, 0.308, 0x178d8b, true)
  cab.box(0, 2.157, 2.415, 1.996, 0.758, 0.171, 0x1f3a4b, true, -0.267)
  cab.box(0, 2.176, 2.481, 1.882, 0.626, 0.126, 0x305461, true, -0.267)
  cab.box(-0.605, 2.191, 2.556, 0.203, 0.51, 0.033, 0x477686, false, -0.267, 0, -0.38)
  cab.box(-0.392, 2.191, 2.556, 0.081, 0.51, 0.033, 0x477686, false, -0.267, 0, -0.38)
  cab.box(0, 2.181, 2.565, 0.031, 0.683, 0.043, iron, false, -0.267)
  for (const s of pair) {
    cab.box(s * 0.993, 2.174, 2.434, 0.146, 0.809, 0.19, teal, true, -0.267)
    cab.box(s * 1.038, 2.221, 1.044, 0.145, 0.838, 0.373, teal, true)
    cab.box(s * 1.074, 1.508, 1.64, 0.143, 0.743, 1.152, petrol, true)
    cab.box(s * 1.098, 1.517, 1.643, 0.124, 0.686, 1.102, 0x29bbb1, true)
    cab.box(s * 1.172, 1.672, 1.331, 0.051, 0.081, 0.257, ink, true)
    cab.box(s * 1.163, 1.381, 1.815, 0.023, 0.115, 0.366, white)
    cab.box(s * 1.166, 1.269, 1.815, 0.022, 0.044, 0.366, gold)
    cab.box(s * 1.063, 1.889, 1.766, 0.114, 0.064, 1.157, ink)
    cab.bar([s * 1.102, 2.22, 2.156], [s * 1.288, 2.22, 2.335], 0.035, iron)
    cab.box(s * 1.269, 2.191, 2.302, 0.147, 0.344, 0.224, rubber, true)
    cab.box(s * 1.269, 2.198, 2.191, 0.111, 0.278, 0.035, steel, true)
    cab.bar([s * 0.46, 1.889, 2.693], [s * 0.07, 2.076, 2.61], 0.021, ink)
    cab.bar([s * 0.085, 2.061, 2.621], [s * 0.764, 2.051, 2.627], 0.022, ink)
    cab.bar([s * 0.729, 2.698, 1.181], [s * 0.729, 2.757, 1.181], 0.165, iron, true)
    cab.bar([s * 0.729, 2.759, 1.181], [s * 0.729, 2.926, 1.181], 0.129, 0xff8c0c, true)
    cab.ball(s * 0.729, 2.92, 1.181, 0.124, 0.061, 0.124, gold)
  }
  // Front bumper and lights.
  cab.box(0, 1.39, 2.686, 1.116, 0.487, 0.082, petrol, true)
  cab.box(0, 1.405, 2.746, 0.983, 0.399, 0.076, ink, true)
  for (let i = 0; i < 3; i++) cab.box(0, 1.294 + i * 0.112, 2.793, 0.867, 0.038, 0.032, steel)
  cab.box(0, 0.944, 2.56, 2.334, 0.298, 0.409, iron, true)
  cab.box(0, 0.96, 2.776, 0.536, 0.153, 0.041, white, true)
  cab.box(0, 0.964, 2.801, 0.425, 0.047, 0.021, ink)
  for (const s of pair) {
    cab.box(0.812 * s, 1.355, 2.647, 0.479, 0.382, 0.142, petrol, true)
    cab.box(0.817 * s, 1.33, 2.727, 0.369, 0.217, 0.092, 0xffe5a4, true)
    cab.box(0.817 * s, 1.48, 2.729, 0.369, 0.081, 0.09, 0xff861f, true)
    cab.box(s * 0.743, 2.703, 2.427, 0.232, 0.09, 0.266, gold, true)
    cab.box(s * 0.743, 2.694, 2.546, 0.192, 0.059, 0.066, white)
    cab.box(s * 0.895, 0.944, 2.764, 0.261, 0.091, 0.046, steel)
  }
  cab.box(0, 2.705, 2.411, 0.271, 0.086, 0.285, gold, true)

  // The driver leans on the window sill.
  cab.box(-0.89, 1.951, 1.681, 0.512, 0.506, 0.52, 0x118a86, true)
  cab.box(-1.013, 2.21, 1.733, 0.398, 0.417, 0.389, 0xe49355, true)
  cab.box(-1.049, 2.318, 1.683, 0.429, 0.174, 0.384, hair, true)
  cab.box(-1.05, 2.421, 1.707, 0.486, 0.201, 0.477, 0x137975, true)
  cab.box(-1.168, 2.361, 1.831, 0.464, 0.054, 0.435, teal, true, 0, -0.489)
  cab.box(-1.224, 2.211, 1.831, 0.086, 0.087, 0.104, skin, true)
  for (const s of pair) cab.box(-1.219, 2.261, 1.803 + s * 0.075, 0.033, 0.059, 0.037, ink, true)
  cab.box(-1.222, 2.131, 1.765, 0.033, 0.045, 0.135, white, true)
  cab.bar([-1.066, 1.969, 1.581], [-1.246, 1.971, 1.609], 0.133, teal, true)
  cab.bar([-1.26, 1.976, 1.603], [-1.287, 1.816, 1.908], 0.089, skin, true)
  cab.ball(-1.294, 1.797, 1.939, 0.115, 0.127, 0.108, skin)
  cab.mesh(root)

  // Split at the axle centres so that the wheels roll independently of the
  // chassis and the two front tyres also turn with the steering rack.
  for (const z of [-1.997, -0.931]) {
    const axle = new Parts()
    for (const s of pair) tyre(axle, s * 0.987, 0, 0, s, 0.497, steel)
    axle.mesh(root, 0, 0.496, z)
  }
  for (const s of pair) {
    const wheel = new Parts()
    tyre(wheel, 0, 0, 0, s, 0.497, 0xc2c8bd)
    wheel.mesh(root, s * 0.987, 0.496, 1.756)
  }

  // Bed pivots around its rear axle. Hinged tailgate lifts clear of the load.
  const lift = pivot(root, 0, 1.051, -2.674)
  const bed = new Parts()
  bed.box(0, 0.093, 1.589, 2.302, 0.186, 3.268, 0x817967, true)
  bed.box(0, 0.194, 1.593, 2.247, 0.156, 3.274, 0xb78a65, true)
  bed.box(0, 0.977, 3.158, 2.387, 1.691, 0.163, 0xebd8b4, true)
  bed.box(0, 1.842, 3.174, 2.397, 0.103, 0.194, white)
  bed.box(0, 1.768, 3.31, 2.323, 0.14, 0.345, 0xd1ba8e, true)
  for (const s of pair) {
    bed.box(s * 1.09, 0.881, 1.564, 0.166, 1.513, 3.173, 0xe4d2b1)
    bed.box(s * 1.102, 1.611, 1.555, 0.215, 0.158, 3.302, white, true)
    bed.box(s * 1.126, 0.266, 1.561, 0.188, 0.205, 3.292, petrol, true)
    bed.box(s * 1.181, 0.438, 1.563, 0.026, 0.114, 3.258, teal)
    for (let i = 0; i < 5; i++) {
      const z = i * 0.762 + 0.042
      bed.box(s * 1.185, 0.966, z, 0.103, 1.288, 0.105, 0xf1e8cf, true, -0.063)
      bed.box(s * 1.188, 0.438, z, 0.103, 0.17, 0.115, petrol)
    }
    for (const [z, y, w] of [
      [0.378, 0.601, 0.351],
      [1.31, 1.416, 0.184],
      [2.319, 0.611, 0.196],
      [0.688, 1.27, 0.078],
      [2.842, 0.768, 0.214],
    ]) {
      bed.box(s * 1.174, y, z, 0.029, 0.111, w, 0xb67341, true)
      bed.box(s * 1.181, y - 0.07, z + 0.033, 0.026, 0.142, w * 0.61, 0x995331, true)
    }
    for (let i = 0; i < 7; i++)
      bed.box(s * 1.223, 0.243, 0.24 + i * 0.45, 0.026, 0.087, 0.251, i % 2 ? white : 0xea461d)
  }

  const trash = new Parts()
  const fragments = [0x517365, 0x463e42, 0x3c4053, 0xaf572a, 0x667784, 0xab8669, 0x79514b]
  for (let j = 0; j < 35; j++) {
    const x = Math.sin(j * 21) * 0.818,
      z = 1.49 + Math.cos(4 * j) * 1.172
    const y = 0.871 + Math.sin(j * 4.33) * 0.142
    trash.box(
      x,
      y,
      z,
      0.49,
      1.327,
      0.582,
      fragments[j % 7],
      false,
      Math.sin(j) * 0.24,
      j * 1.662,
      Math.cos(j) * 0.161,
    )
  }
  const garbage = trash.mesh(lift)
  bed.mesh(lift)
  const gate = new Parts()
  gate.box(0, -0.667, 0, 2.324, 1.368, 0.129, 0xd3c2a5, true)
  gate.box(0, -1.246, -0.076, 2.326, 0.247, 0.139, petrol)
  for (let i = 0; i < 6; i++) gate.box(-0.986 + i * 0.385, -0.637, -0.069, 0.093, 1.061, 0.074, white)
  for (const s of pair) gate.box(s * 0.802, -0.809, -0.128, 0.335, 0.167, 0.085, orange)
  const hinge = gate.mesh(lift, 0, 1.604, -0.038)
  const tip = (fraction: number) => {
    const t = T.MathUtils.clamp(fraction, 0, 1)
    lift.rotation.x = -0.955 * t
    hinge.rotation.x = t * 1.734
    garbage.visible = t < 0.92
    garbage.scale.y = Math.max(0.02, 1 - Math.max(0, t - 0.41) * 1.8)
    garbage.position.z = -Math.max(0, t - 0.48) * 0.65
  }
  return { root, tip }
}

export function makeGate() {
  const root = new T.Group()
  const a = new Parts()
  for (const s of pair) {
    for (const x of [2.56, 5]) {
      a.box(x * s, 0.109, 0, 0.414, 0.218, 0.42, steel, true)
      a.bar([x * s, 0, 0], [x * s, 1.77, 0], 0.082, iron)
      a.bar([x * s, 1.72, 0], [x * s, 1.8, 0], 0.098, steel)
      a.bar([x * s, 0.272, 0], [x * s, 0.392, 0], 0.091, orange)
    }
    for (const y of [0.168, 1.641]) a.bar([s * 2.56, y, 0], [s * 5, y, 0], 0.041, steel)
    for (let k = -5; k < 9; k++) {
      const start = k * 0.307
      const t0 = Math.max(0, -start),
        t1 = Math.min(1.473, 2.44 - start)
      if (t0 < t1) {
        const lo = (2.56 + start + t0) * s,
          hi = (2.56 + start + t1) * s
        a.bar([lo, 0.168 + t0, 0], [hi, 0.168 + t1, 0], 0.012, steel)
        a.bar([lo, 1.641 - t0, 0], [hi, 1.641 - t1, 0], 0.012, steel)
      }
    }
  }
  a.box(-2.521, 0.789, 0.301, 0.369, 1.475, 0.335, gold, true)
  a.box(-2.521, 1.299, 0.31, 0.447, 0.548, 0.414, iron, true)
  a.box(-2.519, 0.813, 0.477, 0.245, 0.382, 0.074, rubber, true)
  a.box(-2.519, 0.902, 0.527, 0.142, 0.072, 0.032, 0x99ef81)
  for (const d of pair) a.box(-2.519 + 0.052 * d, 0.772, 0.533, 0.054, 0.044, 0.036, white)
  a.bar([-2.514, 1.367, 0.453], [-2.514, 1.367, 0.67], 0.181, steel, true)
  const angle = 1.12
  for (let i = 0; i < 12; i++) {
    const along = (i + 0.5) * 0.368
    a.box(
      -2.521 + Math.cos(angle) * along,
      1.36 + Math.sin(angle) * along,
      0.665,
      0.372,
      0.158,
      0.108,
      i % 2 ? gold : rubber,
      false,
      0,
      0,
      angle,
    )
  }
  a.bar([2.558, 1.799, 0], [2.558, 1.952, 0], 0.094, 0xff941a, true)
  a.ball(2.558, 1.94, 0, 0.094, 0.07, 0.094, gold)
  a.mesh(root)
  return root
}

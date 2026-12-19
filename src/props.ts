import * as THREE from 'three'

// One baked mesh for each type of salvage, vehicle or building. Actors can be
// cloned, carried and rotated independently without cloning any GPU resources.
type Point = [number, number, number]
type Layer = [number, number, number, number?, number?] // height, width, length, z offset, x offset
type Paint = number
const rubber = 0x302e39,
  dark = 0x182335,
  ironPad = 0x484758,
  steel = 0x667685,
  light = 0xc6cfd1,
  chrome = 0xe9f3ef
const teal = 0x179493,
  deep = 0x156068,
  pale = 0x48c6bc,
  mint = 0xa5f4dc,
  windowBlue = 0x3b6880
const butter = 0xffd35f,
  yellow = 0xf4a422,
  orange = 0xe97322,
  red = 0xde4a34,
  wine = 0x8e3630
const clay = 0xb77143,
  wood = 0x995330,
  walnut = 0x593738,
  sand = 0xe9d4ac,
  cream = 0xfff0cb
const Q = Math.PI / 2
const both = [-1, 1]
const cube = new THREE.BoxGeometry()
const material = new THREE.MeshLambertMaterial({ vertexColors: true, flatShading: true })
const cache = new Map<string, THREE.Group>()

export class Parts {
  vertices: number[] = []
  colors: number[] = []
  tint = new THREE.Color()
  private vertex(x: number, y: number, z: number) {
    this.vertices.push(x, y, z)
    this.colors.push(this.tint.r, this.tint.g, this.tint.b)
  }
  private triangle(a: Point, b: Point, c: Point) {
    this.vertex(...a)
    this.vertex(...b)
    this.vertex(...c)
  }
  private add(
    geometry: THREE.BufferGeometry,
    x: number,
    y: number,
    z: number,
    w: number,
    h: number,
    d: number,
    c: Paint,
    rx = 0,
    ry = 0,
    rz = 0,
  ) {
    const pos = geometry.getAttribute('position')
    const index = geometry.index
    const rotation = new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz, 'YXZ'))
    const point = new THREE.Vector3()
    this.tint.setHex(c)
    for (let i = 0; i < (index?.count ?? pos.count); i++) {
      point.fromBufferAttribute(pos, index ? index.getX(i) : i)
      point.set(point.x * w, point.y * h, point.z * d).applyQuaternion(rotation)
      this.vertex(point.x + x, point.y + y, point.z + z)
    }
    if (geometry !== cube) geometry.dispose()
  }
  box(x: number, y: number, z: number, w: number, h: number, d: number, c: Paint, rx = 0, ry = 0, rz = 0) {
    this.add(cube, x, y, z, w, h, d, c, rx, ry, rz)
  }
  drum(
    x: number,
    y: number,
    z: number,
    r: number,
    h: number,
    c: Paint,
    axis: 'x' | 'y' | 'z' = 'y',
    n = 12,
    top = r,
  ) {
    this.add(
      new THREE.CylinderGeometry(top, r, h, n),
      x,
      y,
      z,
      1,
      1,
      1,
      c,
      axis === 'z' ? Q : 0,
      0,
      axis === 'x' ? Q : 0,
    )
  }
  ring(
    x: number,
    y: number,
    z: number,
    r: number,
    thickness: number,
    c: Paint,
    axis: 'x' | 'y' | 'z' = 'z',
    n = 12,
  ) {
    this.add(
      new THREE.TorusGeometry(r, thickness, 6, n),
      x,
      y,
      z,
      1,
      1,
      1,
      c,
      axis === 'y' ? Q : 0,
      axis === 'x' ? Q : 0,
    )
  }
  // Connected horizontal sections make e.g. sloping windscreens and hoppers.
  hull(x: number, z: number, sections: Layer[], c: Paint, bevel = 0.1) {
    this.tint.setHex(c)
    const rings = sections.map(([y, w, d, offZ = 0, offX = 0]) => {
      const a = w / 2,
        b = d / 2,
        k = Math.min(bevel, a * 0.8, b * 0.8)
      return [
        [-a + k, -b],
        [a - k, -b],
        [a, -b + k],
        [a, b - k],
        [a - k, b],
        [-a + k, b],
        [-a, b - k],
        [-a, -b + k],
      ].map(([u, v]): Point => [u + x + offX, y, v + z + offZ])
    })
    const last = rings[rings.length - 1]
    const first = rings[0]
    for (let i = 1; i < 7; i++) {
      this.triangle(first[0], first[i], first[i + 1])
      this.triangle(last[0], last[i + 1], last[i])
    }
    for (let l = 1; l < rings.length; l++) {
      const a = rings[l - 1],
        b = rings[l]
      for (let i = 0; i < 8; i++) {
        const j = (i + 1) % 8
        this.triangle(a[i], b[i], b[j])
        this.triangle(a[i], b[j], a[j])
      }
    }
  }
  beam(a: Point, b: Point, width: number, c: Paint) {
    const dir = new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2])
    const rotation = new THREE.Euler().setFromQuaternion(
      new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir.clone().normalize()),
      'YXZ',
    )
    this.box(
      (a[0] + b[0]) / 2,
      (a[1] + b[1]) / 2,
      (a[2] + b[2]) / 2,
      width,
      dir.length(),
      width,
      c,
      rotation.x,
      rotation.y,
      rotation.z,
    )
  }
  bake(name: string, frame?: Parts | 'origin') {
    const g = new THREE.BufferGeometry()
    g.setAttribute('position', new THREE.Float32BufferAttribute(this.vertices, 3))
    g.setAttribute('color', new THREE.Float32BufferAttribute(this.colors, 3))
    g.computeBoundingBox()
    // Articulated parts keep their authored hinge. The cart and its cargo
    // layers share one pivot at wheel contact.
    if (frame !== 'origin') {
      const bounds = frame ? new THREE.Box3().setFromArray(frame.vertices) : g.boundingBox!
      g.translate(-(bounds.max.x + bounds.min.x) / 2, -bounds.min.y, -(bounds.max.z + bounds.min.z) / 2)
    }
    g.computeVertexNormals()
    g.computeBoundingSphere()
    const mesh = new THREE.Mesh(g, material)
    mesh.name = name
    mesh.castShadow = mesh.receiveShadow = true
    const group = new THREE.Group()
    group.add(mesh)
    group.name = name
    return group
  }
}

function loose(m: Parts, kind: string) {
  switch (kind) {
    case 'can':
      m.drum(0, 0.16, 0, 0.11, 0.27, red, 'y', 8)
      for (const y of [0.025, 0.295]) m.drum(0, y, 0, 0.107, 0.035, light, 'y', 8)
      m.drum(0, 0.14, 0, 0.113, 0.044, cream, 'y', 8)
      m.box(0.01, 0.313, 0.03, 0.05, 0.01, 0.054, dark)
      break
    case 'bottle':
      m.drum(0, 0.176, 0, 0.124, 0.34, 0x199589, 'y', 8)
      m.drum(0, 0.39, 0, 0.124, 0.09, 0x49cba7, 'y', 8, 0.053)
      m.drum(0, 0.44, 0, 0.052, 0.06, deep, 'y', 8)
      m.drum(0, 0.487, 0, 0.066, 0.043, orange, 'y', 8)
      m.drum(0, 0.216, 0, 0.125, 0.13, cream, 'y', 8)
      break
    case 'wire':
      m.drum(0, 0.205, 0, 0.18, 0.38, wood)
      for (const y of [0.025, 0.425]) m.drum(0, y, 0, 0.32, 0.05, 0x94573b)
      for (let i = 0; i < 6; i++)
        m.drum(0, 0.08 + 0.057 * i, 0, 0.266, 0.057, [orange, 0xba5323, 0xe98c4a][i % 3])
      m.drum(0, 0.45, 0, 0.085, 0.005, walnut)
      for (let a = 0; a < 6; a++)
        m.drum(
          0.22 * Math.cos((a * Math.PI) / 3),
          0.45,
          0.22 * Math.sin((a * Math.PI) / 3),
          0.023,
          0.006,
          walnut,
          'y',
          6,
        )
      break
    case 'box':
      m.box(0, 0.315, 0, 0.84, 0.63, 0.73, 0xd78f4e)
      m.box(0, 0.641, 0, 0.85, 0.034, 0.735, 0xe4ab6d)
      m.box(0, 0.57, 0, 0.16, 0.185, 0.75, sand)
      m.box(-0.18, 0.335, 0.368, 0.31, 0.17, 0.012, cream)
      m.box(-0.18, 0.374, 0.378, 0.22, 0.026, 0.012, wood)
      break
    case 'bag':
      m.hull(
        0,
        0,
        [
          [0, 0.52, 0.5],
          [0.17, 0.79, 0.72],
          [0.44, 0.72, 0.73, -0.025, 0.025],
          [0.74, 0.14, 0.16, 0.015, -0.05],
        ],
        rubber,
        0.205,
      )
      m.hull(
        -0.05,
        0,
        [
          [0.72, 0.13, 0.13],
          [0.87, 0.3, 0.23, 0.065, 0.068],
        ],
        0x4a4958,
        0.064,
      )
      m.drum(-0.045, 0.74, 0, 0.113, 0.048, 0xbfa97b, 'y', 7)
      m.beam([-0.05, 0.67, 0.095], [0.08, 0.43, 0.357], 0.028, 0x504c57)
      break
    case 'tire':
      m.ring(0, 0.45, 0, 0.318, 0.133, rubber, 'x', 14)
      for (const s of both) m.ring(s * 0.095, 0.45, 0, 0.32, 0.032, 0x484754, 'x', 14)
      for (let i = 0; i < 16; i++) {
        const a = (i * Math.PI) / 8
        m.box(0, 0.45 + 0.432 * Math.cos(a), 0.432 * Math.sin(a), 0.19, 0.039, 0.061, 0x222532, a)
      }
      break
    case 'disk':
      m.box(0, 0.046, 0, 0.39, 0.092, 0.51, dark)
      m.hull(
        0,
        0,
        [
          [0.086, 0.39, 0.51],
          [0.11, 0.37, 0.49],
        ],
        chrome,
        0.05,
      )
      m.drum(0, 0.112, -0.045, 0.158, 0.012, steel)
      m.drum(0, 0.122, -0.045, 0.137, 0.013, 0xa6dff0)
      m.drum(0, 0.132, -0.045, 0.046, 0.012, light)
      m.drum(0, 0.14, -0.045, 0.022, 0.01, dark)
      m.box(0.062, 0.143, 0.073, 0.04, 0.016, 0.19, cream, 0, 0.59)
      m.box(0, 0.055, 0.253, 0.27, 0.033, 0.012, yellow)
      break
    case 'clue':
      m.box(0, 0.038, 0, 0.57, 0.076, 0.59, 0x305ba4)
      m.box(0, 0.082, -0.17, 0.33, 0.025, 0.257, light)
      m.box(0.068, 0.096, -0.194, 0.06, 0.008, 0.162, dark)
      m.box(0, 0.082, 0.138, 0.48, 0.025, 0.28, cream)
      for (const z of [0.096, 0.151, 0.206]) m.box(0, 0.097, z, 0.37, 0.012, 0.012, steel)
      m.box(0, 0.101, 0.031, 0.47, 0.018, 0.07, red)
      break
  }
}

function appliances(m: Parts, kind: string) {
  switch (kind) {
    case 'barrel':
      m.drum(0, 0.51, 0, 0.4, 1.02, 0x377ec0)
      for (const h of [0.025, 0.32, 0.73, 1.02]) m.drum(0, h, 0, 0.425, 0.047, 0x2b608b)
      m.drum(0, 1.048, 0, 0.377, 0.017, 0x6191ae)
      m.drum(-0.17, 1.07, -0.11, 0.082, 0.034, walnut)
      m.box(-0.036, 0.537, 0.393, 0.255, 0.192, 0.018, sand)
      m.box(-0.063, 0.545, 0.411, 0.163, 0.04, 0.013, red)
      for (const [x, y] of [
        [-0.14, 0.83],
        [-0.1, 0.86],
        [0.054, 0.12],
        [0.108, 0.16],
      ])
        m.box(x, y, 0.394, 0.098, 0.071, 0.014, 0x995442, 0, 0, 0.15)
      break
    case 'washer':
      m.box(0, 0.675, 0, 1.19, 1.35, 1.13, 0xe0d3b9)
      m.box(0, 1.38, 0, 1.244, 0.086, 1.19, cream)
      m.box(0, 1.193, 0.58, 1.18, 0.251, 0.049, 0xd0ba9c)
      m.box(-0.321, 1.18, 0.61, 0.41, 0.1, 0.03, cream)
      m.box(0.081, 1.182, 0.608, 0.232, 0.104, 0.034, steel)
      m.drum(0.415, 1.19, 0.632, 0.091, 0.073, cream, 'z')
      m.drum(0, 0.595, 0.58, 0.412, 0.081, steel, 'z', 16)
      m.drum(0, 0.595, 0.629, 0.334, 0.037, windowBlue, 'z', 16)
      m.ring(0, 0.595, 0.627, 0.358, 0.061, light, 'z', 16)
      m.box(-0.111, 0.73, 0.657, 0.06, 0.013, 0.031, light, 0, 0, -0.65)
      m.box(-0.326, 0.048, 0.568, 0.35, 0.06, 0.015, clay)
      break
    case 'fridge':
      m.hull(
        0,
        -0.08,
        [
          [0, 1.22, 1.151],
          [2.46, 1.22, 1.151],
          [2.51, 1.16, 1.09],
        ],
        0xbfb09c,
        0.068,
      )
      m.box(0, 1.23, 0.493, 1.145, 2.4, 0.043, walnut)
      for (const [h, y] of [
        [1.56, 0.824],
        [0.82, 2.064],
      ]) {
        m.hull(
          0,
          0.565,
          [
            [y - h / 2, 1.204, 0.17],
            [y + h / 2, 1.204, 0.17],
          ],
          cream,
          0.048,
        )
        m.box(-0.454, y, 0.67, 0.06, h * 0.45, 0.055, steel)
      }
      m.box(0.33, 2.22, 0.669, 0.23, 0.111, 0.022, 0xbbaca0)
      m.box(0.291, 1.269, 0.67, 0.2, 0.28, 0.028, butter, 0, 0, 0.16)
      m.drum(0.294, 1.36, 0.689, 0.048, 0.024, red, 'z')
      for (const x of [0.163, 0.51, -0.29]) m.box(x, 0.052, 0.656, 0.14, 0.074, 0.021, clay)
      break
    case 'tv':
      m.box(0, 0.371, -0.108, 0.64, 0.54, 0.572, 0x9b866a)
      m.hull(
        0,
        0.182,
        [
          [0.04, 0.88, 0.35],
          [0.72, 0.911, 0.38],
          [0.776, 0.859, 0.36],
        ],
        0xddc9ab,
        0.062,
      )
      m.box(-0.066, 0.402, 0.362, 0.687, 0.592, 0.049, walnut)
      m.hull(
        -0.066,
        0.373,
        [
          [0.156, 0.56, 0.086],
          [0.21, 0.61, 0.126],
          [0.6, 0.61, 0.126],
          [0.649, 0.56, 0.085],
        ],
        0x3c5565,
        0.058,
      )
      m.box(-0.21, 0.512, 0.442, 0.162, 0.028, 0.012, 0x8498a0, 0, 0, -0.32)
      for (const y of [0.612, 0.477]) m.drum(0.347, y, 0.387, 0.055, 0.054, steel, 'z', 8)
      for (let i = 0; i < 4; i++) m.box(0.348, 0.211 + i * 0.045, 0.379, 0.092, 0.024, 0.021, wood)
      break
    case 'sofa':
      m.box(0, 0.292, 0, 2.4, 0.403, 1.07, wine)
      m.box(0, 0.76, -0.405, 2.39, 0.92, 0.34, 0xb25554, -0.167)
      for (const s of both) {
        m.hull(
          s * 1.09,
          0.061,
          [
            [0.316, 0.3, 1.099],
            [0.811, 0.31, 1.113],
            [0.877, 0.245, 1.05],
          ],
          0xd16d54,
          0.105,
        )
        m.hull(
          s * 0.471,
          0.131,
          [
            [0.43, 0.94, 0.803],
            [0.646, 0.911, 0.82],
            [0.68, 0.89, 0.74],
          ],
          0xe38966,
          0.091,
        )
        m.box(s * 0.474, 0.922, -0.213, 0.9, 0.555, 0.256, 0xc96354, -0.167)
        for (const z of both) m.box(s * 1.03, 0.081, 0.422 * z, 0.148, 0.161, 0.147, walnut)
      }
      break
    case 'car':
      car(m)
      break
  }
}

function wheel(m: Parts, x: number, y: number, z: number, r: number, hub: Paint) {
  const s = Math.sign(x)
  m.drum(x, y, z, r, r * 0.73, rubber, 'x', 14)
  m.drum(x + r * 0.377 * s, y, z, r * 0.635, r * 0.071, steel, 'x')
  m.drum(x + r * 0.426 * s, y, z, r * 0.443, r * 0.059, hub, 'x')
  m.drum(x + r * 0.461 * s, y, z, r * 0.18, r * 0.054, dark, 'x', 8)
}

function car(m: Parts) {
  // A boxy red hatchback. Inset windows with painted pillars, oxidized bumpers.
  m.hull(
    0,
    0,
    [
      [0.23, 1.62, 3.46],
      [0.448, 1.88, 3.631],
      [0.883, 1.884, 3.62],
      [1, 1.76, 3.49],
    ],
    red,
    0.138,
  )
  m.hull(
    0,
    -0.336,
    [
      [0.987, 1.76, 2.662],
      [1.609, 1.497, 1.864],
    ],
    0x416278,
    0.104,
  )
  m.hull(
    0,
    -0.337,
    [
      [1.593, 1.56, 1.991],
      [1.696, 1.513, 1.93],
      [1.733, 1.335, 1.763],
    ],
    0xe85540,
    0.107,
  )
  m.box(0, 0.687, 1.811, 1.528, 0.279, 0.039, rubber)
  m.box(0, 0.469, 1.82, 1.86, 0.124, 0.146, light)
  m.box(0, 0.483, 1.898, 0.632, 0.126, 0.02, sand)
  m.box(0, 0.447, -1.814, 1.83, 0.161, 0.138, steel)
  for (let n = 0; n < 3; n++) m.box(0, 0.608 + n * 0.072, 1.837, 0.832, 0.018, 0.018, steel)
  for (const s of both) {
    wheel(m, s * 0.835, 0.355, 1.153, 0.355, light)
    wheel(m, s * 0.835, 0.355, -1.074, 0.355, light)
    m.box(s * 0.925, 0.538, 0, 0.044, 0.061, 3.421, wine)
    m.box(s * 0.941, 0.468, 0, 0.031, 0.046, 1.312, clay)
    m.box(s * 0.948, 0.836, -0.151, 0.037, 0.046, 0.224, chrome)
    m.box(s * 0.643, 0.673, 1.855, 0.331, 0.202, 0.076, cream)
    m.box(s * 0.656, 0.71, -1.8, 0.321, 0.172, 0.067, wine)
    m.box(s * 0.654, 0.784, -1.837, 0.294, 0.042, 0.021, yellow)
    m.beam([s * 0.839, 0.969, 0.934], [s * 0.704, 1.61, 0.581], 0.095, red)
    m.beam([s * 0.851, 0.97, -0.391], [s * 0.723, 1.61, -0.391], 0.127, wine)
    m.beam([s * 0.85, 0.981, -1.575], [s * 0.716, 1.63, -1.238], 0.151, red)
    m.box(s * 0.928, 1.112, 0.691, 0.14, 0.123, 0.218, wine)
  }
  for (const [x, z] of [
    [-0.425, 1.54],
    [-0.366, 1.422],
    [0.654, 1.193],
  ])
    m.box(x, 1.006, z, 0.195, 0.015, 0.137, 0x9c452e, 0, 0.284)
}

function stripes(m: Parts, x: number, y: number, z: number, w: number, n: number) {
  m.box(x, y, z, w, 0.144, 0.032, butter)
  for (let i = 0; i < n; i++)
    m.box(x + w * ((i + 0.5) / n - 0.5), y, z + 0.02, 0.105, 0.161, 0.015, rubber, 0, 0, -0.43)
}

function recycler(m: Parts) {
  // Open skip bin with a folded lip and a large three-arrow stencil.
  m.box(0, 0.15, 0, 2.68, 0.196, 2.18, deep)
  m.box(0, 0.39, 0, 2.62, 0.21, 2.15, 0x183f48)
  for (const s of both) {
    m.box(1.322 * s, 0.837, 0, 0.108, 1.299, 2.183, deep, 0, 0, -0.072 * s)
    m.box(1.383 * s, 1.5, 0, 0.171, 0.155, 2.37, pale)
    m.box(0, 0.83, s * 1.084, 2.792, 1.282, 0.119, teal)
    m.box(0, 1.514, s * 1.124, 2.925, 0.142, 0.183, pale)
    m.box(s * 1.234, 0.078, 0, 0.189, 0.172, 2.31, rubber)
    for (const z of [-0.91, 0, 0.91]) {
      m.box(s * 1.371, 0.796, z, 0.153, 1.283, 0.136, teal, 0, 0, -0.069 * s)
    }
    for (const x of [-1.296, -0.772, 0.772, 1.296]) {
      m.box(x, 0.813, s * 1.132, 0.098, 1.266, 0.099, deep)
    }
    stripes(m, s * 1.023, 0.816, 1.158, 0.418, 2)
    m.box(s * 1.017, 1.184, 1.171, 0.284, 0.061, 0.042, light)
  }
  // The spiral is intentionally formed by solids so it remains crisp at any zoom.
  m.drum(0, 0.835, 1.157, 0.565, 0.088, deep, 'z', 18)
  m.drum(0, 0.835, 1.204, 0.509, 0.031, cream, 'z', 18)
  for (let i = 0; i < 3; i++) {
    const a = ((i - 1) * Math.PI * 2) / 3
    const p = (u: number, v: number): Point => [
      u * Math.cos(a) - v * Math.sin(a),
      0.835 + u * Math.sin(a) + v * Math.cos(a),
      1.237,
    ]
    m.beam(p(-0.263, -0.214), p(0.231, -0.214), 0.076, teal)
    m.beam(p(0.156, -0.311), p(0.266, -0.214), 0.078, teal)
    m.beam(p(0.156, -0.118), p(0.266, -0.214), 0.078, teal)
  }
  for (let j = 0; j < 6; j++) {
    const x = (j % 3) - 0.99,
      z = j < 3 ? -0.446 : 0.373
    m.box(
      x * 0.832,
      1.087,
      z,
      0.73,
      0.491,
      0.644,
      [steel, 0x306d7c, dark, wood, rubber, light][j],
      j * 0.152,
      0.21 * j,
      0.185 * j,
    )
  }
  m.ring(-0.743, 1.349, -0.267, 0.286, 0.104, rubber)
  m.box(0.342, 1.421, -0.135, 1.08, 0.114, 0.234, orange, -0.213, 0.52, -0.183)
  m.box(0.449, 1.117, 0.344, 0.72, 0.414, 0.641, steel, 0, -0.197, 0.21)
  m.box(-0.277, 1.48, 0.339, 0.399, 0.247, 0.277, light, 0.351, 0, 0.182)
}

// The original 14-sided caster sits 4 mm above the authoring plane.
// All wheels and tread pads must meet that same plane before baking.
const cartContact = 0.159 * (1 - Math.cos(Math.PI / 14))

function cartTracks(m: Parts, s: number) {
  const x = s * 0.553
  const y = 0.245 + cartContact
  const z = -0.067
  const radius = 0.216
  const axle = 0.513
  // Two half-circles joined by straight runs, with one pad every 11.4 cm.
  m.box(x, y, z, 0.216, radius * 2, axle * 2, rubber)
  for (const end of both) {
    m.drum(x, y, z + axle * end, radius, 0.216, rubber, 'x')
    for (let i = 0; i <= 9; i++) {
      m.box(x, y + radius * end, z - axle + i * 0.114, 0.254, 0.058, 0.081, ironPad)
    }
    for (let i = 1; i < 6; i++) {
      const a = end * i * Math.PI / 6
      m.box(x, y + radius * Math.cos(a), z + axle * end + radius * Math.sin(a),
        0.254, 0.058, 0.081, ironPad, a)
    }
  }
  for (let i = 0; i < 4; i++) {
    const drive = i === 0 || i === 3
    const p = z - axle + i * 0.342
    const h = drive ? y : 0.186
    m.drum(s * 0.662, h, p, drive ? 0.164 : 0.122, 0.043, drive ? yellow : steel, 'x', 10)
    m.drum(s * 0.689, h, p, drive ? 0.106 : 0.078, 0.039, dark, 'x', 8)
    m.drum(s * 0.714, h, p, 0.045, 0.028, light, 'x', 6)
  }
  m.box(s * 0.676, 0.355, z, 0.059, 0.084, 0.661, red)
  m.box(s * 0.504, 0.524, z, 0.223, 0.077, 1.263, dark)
}

function cartChassis(m: Parts, level: number, s: number) {
  if (level === 1) {
    wheel(m, s * 0.476, 0.249, -0.103, 0.248, yellow)
    wheel(m, s * 0.438, 0.159, 0.524, 0.159, light)
  } else if (level === 2) {
    // Deep sidewalls on the main pair and smaller front swivel wheels.
    const main = cartContact + 0.312 * Math.cos(Math.PI / 14)
    const front = cartContact + 0.196 * Math.cos(Math.PI / 14)
    wheel(m, s * 0.546, main, -0.19, 0.312, butter)
    m.drum(s * 0.651, main, -0.19, 0.268, 0.036, 0x474452, 'x', 14)
    wheel(m, s * 0.485, front, 0.481, 0.196, teal)
    m.box(s * 0.406, 0.278, 0.481, 0.059, 0.218, 0.117, steel)
    m.box(s * 0.464, 0.581, 0.258, 0.073, 0.306, 0.096, deep, 0, 0, -s * 0.199)
  } else if (level === 3) {
    // Each axle carries two wide tyres with projecting rubber lugs.
    const y = 0.343 + cartContact
    for (const z of [-0.449, 0.315]) {
      wheel(m, s * 0.571, y, z, 0.313, orange)
      for (let i = 0; i < 14; i++) {
        const a = i * Math.PI / 7
        m.box(s * 0.571, y + 0.322 * Math.cos(a), z + 0.322 * Math.sin(a),
          0.259, 0.042, 0.091, dark, a)
      }
    }
    m.box(s * 0.458, 0.405, -0.067, 0.153, 0.167, 1.028, ironPad)
  } else {
    cartTracks(m, s)
  }
}

function cart(m: Parts, level = 1) {
  const paint = [0xe56736, teal, yellow, red][level - 1]
  const trim = [yellow, cream, dark, dark][level - 1]
  if (level === 2) {
    m.drum(0, 0.308, -0.19, 0.067, 1.092, dark, 'x', 8)
    m.drum(0, 0.195, 0.481, 0.041, 0.97, dark, 'x', 8)
  }
  for (const s of both) {
    cartChassis(m, level, s)
    m.beam([s * 0.341, 0.263, 0.435], [s * 0.341, 0.889, 1.046], 0.062, steel)
  }
  m.box(0, 0.888, 1.045, 0.804, 0.086, 0.083, rubber)
  m.hull(
    0,
    -0.067,
    [
      [0.268, 0.72, 1.12],
      [0.78, 0.936, 1.479],
      [0.78, 0.84, 1.38],
      [0.61, 0.78, 1.29],
    ],
    paint,
  )
  for (const s of both) {
    m.box(0.46 * s, 0.79, -0.067, 0.087, 0.08, 1.551, trim)
    m.box(0, 0.79, -0.067 + 0.731 * s, 0.833, 0.08, 0.089, trim)
    m.box(0.235 * s, 0.617, -0.067, 0.011, 0.014, 1.21, wood)
    if (level > 1) {
      m.box(0.259 * s, 0.712, -0.788, 0.179, 0.069, 0.052, level === 4 ? butter : cream, -0.33)
      for (let i = 0; i < level; i++) {
        const z = -0.067 + (i - (level - 1) / 2) * 0.141
        m.box(0.461 * s, 0.759, z, 0.103, 0.139, 0.067, level === 3 ? yellow : butter, 0.414)
      }
    }
  }
  m.box(0, 0.615, -0.067, 0.712, 0.01, 1.212, walnut)
}

const cartBody = new Parts()
cart(cartBody)

// Authored from the bed upwards. Each mesh adds a permanent piece of the
// silhouette so that picking up more scrap never reshuffles the visible load.
const cartLoads: Record<string, (m: Parts) => void> = {
  cartLoadA(m) {
    // A bright striped can protrudes above the lip even at the first pickup.
    m.drum(-0.156, 0.797, -0.316, 0.142, 0.334, red, 'y', 8)
    for (const y of [0.636, 0.955]) m.drum(-0.156, y, -0.316, 0.146, 0.032, chrome, 'y', 8)
    m.drum(-0.156, 0.884, -0.316, 0.144, 0.067, cream, 'y', 8)
    m.box(-0.151, 0.973, -0.271, 0.051, 0.01, 0.072, dark)
  },
  cartLoadB(m) {
    // Circuit board and heat sink.
    m.box(0.17, 0.65, -0.322, 0.32, 0.06, 0.529, teal)
    m.box(0.158, 0.698, -0.419, 0.17, 0.036, 0.146, dark)
    for (let i = 0; i < 4; i++) {
      m.box(0.07 + 0.066 * i, 0.773, -0.218, 0.04, 0.186, 0.178, light)
      m.box(0.078 + 0.06 * i, 0.688, -0.556, 0.041, 0.016, 0.061, butter)
    }
    m.box(-0.142, 0.757, -0.56, 0.362, 0.267, 0.145, 0x568897, 0, 0.065)
  },
  cartLoadC(m) {
    m.box(-0.158, 0.804, 0.241, 0.402, 0.365, 0.433, 0xc88847, 0, 0.08)
    m.box(-0.158, 0.809, 0.241, 0.096, 0.363, 0.439, sand, 0, 0.08)
    m.drum(0.209, 0.785, 0.285, 0.12, 0.33, teal, 'y', 8)
    m.drum(0.209, 0.99, 0.285, 0.12, 0.08, pale, 'y', 8, 0.05)
    m.drum(0.209, 1.052, 0.285, 0.055, 0.052, yellow, 'y', 8)
  },
  cartLoadD(m) {
    // Salvaged spool of copper and a crosspiece in the centre gap.
    m.box(-0.087, 0.808, -0.07, 0.517, 0.369, 0.139, steel, 0, 0.055)
    m.drum(0.174, 0.988, -0.334, 0.153, 0.21, 0xf07a37, 'y', 10)
    for (const y of [0.877, 1.105]) m.drum(0.174, y, -0.334, 0.186, 0.038, wood, 'y', 10)
    m.drum(0.174, 1.127, -0.334, 0.052, 0.01, walnut, 'y', 8)
    m.drum(0.174, 0.99, -0.334, 0.157, 0.027, butter, 'y', 10)
  },
  cartLoadE(m) {
    m.box(-0.067, 1.046, 0.113, 0.566, 0.117, 0.375, 0x516071, 0, -0.14, 0.09)
    m.box(-0.154, 1.082, 0.302, 0.405, 0.185, 0.296, chrome, 0.11, 0.28, -0.057)
    m.box(-0.206, 1.13, 0.307, 0.069, 0.116, 0.303, steel, 0.11, 0.28, -0.057)
    m.beam([-0.312, 0.947, -0.626], [-0.196, 1.128, 0.082], 0.124, dark)
  },
  cartLoadF(m) {
    // Broken blue casing, with ventilation slots on its lid.
    m.box(-0.082, 1.168, -0.331, 0.511, 0.224, 0.415, 0x277d97, 0, -0.157, 0.155)
    for (let i = 0; i < 3; i++)
      m.box(-0.116 - i * 0.013, 1.28, -0.419 + 0.083 * i, 0.295, 0.019, 0.043, deep, 0, -0.157, 0.155)
    m.beam([0.315, 1.217, -0.432], [0.245, 1.138, 0.453], 0.144, orange)
  },
  cartLoadG(m) {
    m.box(0.127, 1.238, 0.151, 0.457, 0.192, 0.443, 0xb45d37, 0.13, -0.205, 0.09)
    m.box(0.072, 1.364, 0.176, 0.535, 0.076, 0.298, light, 0.13, -0.205, 0.09)
    m.beam([-0.329, 1.203, 0.387], [-0.25, 1.392, -0.228], 0.125, pale)
  },
  cartLoadH(m) {
    // A discarded wheel is the final distinctive silhouette.
    m.ring(0.017, 1.563, -0.192, 0.213, 0.084, rubber, 'x')
    for (let i = 0; i < 12; i++) {
      const a = (i * Math.PI) / 6
      m.box(0.017, 1.563 + 0.286 * Math.cos(a), -0.192 + 0.286 * Math.sin(a), 0.142, 0.036, 0.069, dark, a)
    }
    m.drum(0.064, 1.504, 0.229, 0.109, 0.334, yellow, 'x', 8)
    m.drum(0.233, 1.504, 0.229, 0.111, 0.023, light, 'x', 8)
    m.drum(-0.046, 1.504, 0.229, 0.112, 0.045, cream, 'x', 8)
  },
}

// The continuous deck is swept along the installed path by ConveyorDeck.cs.
// Keep the legs on the straight part, clear of the inside of a bend.
function conveyor(m: Parts) {
  for (const s of both) {
    for (const z of [-0.73, 0.73]) {
      m.box(s * 0.539, 0.35, z, 0.146, 0.7, 0.164, deep)
      m.box(s * 0.539, 0.072, z, 0.258, 0.135, 0.281, steel)
    }
  }
}

// Keep the pivot at deck height so the clamps wrap the yellow rails.
function beltScanner(m: Parts) {
  m.hull(0, 0, [[1.46, 1.56, 0.32], [1.62, 1.56, 0.32], [1.69, 1.44, 0.24]], dark, 0.042)
  m.box(0, 1.46, 0, 0.97, 0.02, 0.115, windowBlue)
  // The lit strip is drawn by Unity on this graphite bezel at y = 1.72.
  m.box(0, 1.702, 0, 0.94, 0.036, 0.26, 0x101a27)
  for (const d of both) m.box(0, 1.565, d * 0.164, 1.12, 0.098, 0.019, teal)
  for (const s of both) {
    const x = s * 0.72
    m.hull(x, 0, [[-0.19, 0.30, 0.4], [0.16, 0.30, 0.4], [0.25, 0.23, 0.32]], dark, 0.04)
    m.box(x, 0.104, 0, 0.306, 0.064, 0.407, yellow)
    m.box(x, 0.85, 0, 0.225, 1.27, 0.29, deep)
    m.hull(x, 0, [[0.62, 0.255, 0.32], [1.32, 0.255, 0.32], [1.4, 0.209, 0.29]], teal, 0.036)
    m.box(x, 0.543, 0, 0.242, 0.09, 0.312, chrome)
    // Optical slit inside, black and yellow safety markings on the outer covers.
    m.box(s * 0.586, 0.985, 0, 0.036, 0.55, 0.16, dark)
    m.box(s * 0.566, 0.985, 0, 0.008, 0.42, 0.068, windowBlue)
    m.box(s * 0.85, 0.91, 0, 0.024, 0.455, 0.23, yellow)
    for (const y of [0.816, 0.99]) m.box(s * 0.865, y, 0, 0.013, 0.078, 0.222, dark, s * 0.47)
    for (const d of both) m.box(x, 1.04, d * 0.162, 0.073, 0.44, 0.012, pale)
    // Chamfered white shoulder caps and a pair of cooling slots.
    m.hull(s * 0.705, 0, [[1.46, 0.29, 0.34], [1.6, 0.36, 0.39], [1.739, 0.255, 0.3]], chrome, 0.042)
    for (const z of [-0.06, 0.06]) m.box(s * 0.705, 1.742, z, 0.145, 0.012, 0.048, dark)
    m.box(s * 0.524, 1.669, 0, 0.075, 0.106, 0.319, yellow)
  }
}

// Rigid telescoping boom parts. Positive Y runs from the shoulder to
// the wrist. Sleeve pivots are at their outer ends, so the hidden length
// retracts into the next larger sleeve without stretching any painted bands.
function armHousing(m: Parts, fore: boolean, upgraded: boolean) {
  const width = fore ? 0.268 : 0.302
  const depth = fore ? 0.308 : 0.356
  const radius = fore ? 0.139 : 0.189
  const paint = upgraded ? teal : yellow
  const edges = upgraded ? butter : pale
  m.hull(
    0,
    0,
    [
      [0, width * 0.82, depth * 0.7],
      [0.29, width, depth],
      [1.21, width, depth],
      [1.43, width * 0.91, depth * 0.89],
    ],
    paint,
    0.037,
  )
  m.box(0, 1.417, 0, width + 0.024, 0.166, depth, dark)
  m.box(0, 1.45, 0, width + 0.035, 0.054, depth + 0.01, edges)
  m.drum(0, 0, 0, radius, width, rubber, 'x')

  // External hydraulic accumulator on the fixed housing (Unity -Z).
  const ram = depth / 2 + 0.094
  for (const y of [0.34, 1.25]) {
    m.box(0, y, ram / 2, 0.118, 0.12, ram, dark)
    m.drum(0, y, ram, 0.082, 0.154, steel, 'x', 8)
  }
  m.drum(0, 0.79, ram, 0.072, 0.86, deep, 'y', 8)
  for (const y of [0.49, 1.09]) m.drum(0, y, ram, 0.078, 0.08, edges, 'y', 8)
  if (upgraded) {
    m.box(0, 0.77, -depth / 2, width * 0.62, 0.68, 0.032, deep)
    for (let i = 0; i < 3; i++) m.box(0, 0.56 + 0.21*i, -depth / 2 - 0.019, width * 0.47, 0.092, 0.018, mint)
  }

  // High-contrast paint reads from either side as the turret turns.
  for (const s of both) {
    const x = s * width / 2
    if (fore) {
      for (const y of [0.564, 0.779, 0.994]) {
        m.box(x, y, 0, 0.012, 0.094, depth * 0.885, upgraded ? butter : rubber, 0.449)
      }
    } else {
      for (const y of [0.71, 0.943]) {
        for (const d of both) m.box(x, y, d * 0.06, 0.012, 0.079, 0.161, upgraded ? mint : dark, d * 0.53)
      }
    }
  }
}

// Each of the four sliding shells has a steel box beam, a pair of
// polished guide rails and a contrasting end stop. The fifth is the pin.
function armSleeve(m: Parts, upgraded: boolean) {
  m.box(0, -0.76, 0, 0.24, 1.48, 0.27, upgraded ? windowBlue : steel)
  for (const s of both) m.box(0.12 * s, -0.76, 0, 0.01, 1.42, 0.044, chrome)
  m.box(0, -0.035, 0, 0.276, 0.07, 0.312, upgraded ? butter : dark)
  for (const s of both) m.box(0, -0.13, 0.136 * s, 0.187, 0.08, 0.006, upgraded ? yellow : light)
}

function armPin(m: Parts, fore: boolean) {
  const radius = fore ? 0.139 : 0.189
  const width = fore ? 0.221 : 0.293
  m.box(0, -1.11, 0, 0.121, 1.5, 0.136, light)
  m.box(0, -0.19, 0, width * 0.8, 0.38, 0.222, yellow)
  m.box(0, -0.331, 0, width * 0.85, 0.075, 0.238, rubber)
  m.drum(0, 0, 0, radius, width + 0.054, dark, 'x')
  m.drum(0, 0, 0, radius * 0.712, width + 0.079, teal, 'x', 10)
  m.drum(0, 0, 0, radius * 0.412, width + 0.098, light, 'x', 8)
}

const armParts: Record<string, (m: Parts) => void> = {
  armBase(m) {
    m.box(0, 0.042, 0, 0.469, 0.084, 0.562, dark)
    m.drum(0, 0.13, 0, 0.254, 0.119, teal, 'y', 12, 0.216)
    m.drum(0, 0.211, 0, 0.221, 0.058, rubber, 'y')
    for (const s of both) m.box(0, 0.066, s * 0.242, 0.481, 0.071, 0.084, yellow)
  },
  armJoint(m) {
    // Yaw at the top of the base. A fork supports the shoulder 30 cm above it.
    m.drum(0, 0.042, 0, 0.231, 0.084, yellow, 'y')
    for (const s of both) m.box(s * 0.156, 0.183, 0, 0.06, 0.254, 0.281, orange)
    m.drum(0, 0.3, 0, 0.17, 0.386, yellow, 'x')
    m.drum(0, 0.3, 0, 0.129, 0.411, dark, 'x')
    m.drum(0, 0.3, 0, 0.089, 0.437, pale, 'x', 10)
    m.drum(0, 0.3, 0, 0.056, 0.455, chrome, 'x', 6)
  },
  armUpper: (m) => armHousing(m, false, false),
  armFore: (m) => armHousing(m, true, false),
  armUpperPro: (m) => armHousing(m, false, true),
  armForePro: (m) => armHousing(m, true, true),
  armSleeve: (m) => armSleeve(m, false),
  armSleevePro: (m) => armSleeve(m, true),
  armElbow: (m) => armPin(m, false),
  armWrist: (m) => armPin(m, true),
  armPalm(m) {
    m.box(0, -0.095, 0, 0.173, 0.192, 0.19, steel)
    m.box(0, -0.162, 0, 0.254, 0.131, 0.355, teal)
    for (const s of both) {
      m.box(s * 0.107, -0.166, 0, 0.053, 0.131, 0.403, dark)
      m.box(s * 0.136, -0.167, 0, 0.016, 0.052, 0.139, mint)
      m.drum(0, -0.19, s * 0.16, 0.071, 0.27, steel, 'x', 8)
      m.drum(0, -0.19, s * 0.16, 0.042, 0.295, butter, 'x', 8)
    }
  },
  armFinger(m) {
    // Hook at palm +Z in Unity. Rotate its twin 180 degrees around Y.
    m.hull(
      0,
      0,
      [
        [-0.426, 0.146, 0.101, 0.082],
        [-0.343, 0.159, 0.167, -0.061],
        [-0.201, 0.164, 0.131, -0.132],
        [-0.097, 0.17, 0.148, -0.099],
        [0.018, 0.149, 0.114, 0.009],
      ],
      orange,
      0.024,
    )
    m.hull(
      0,
      0,
      [
        [-0.46, 0.151, 0.046, 0.137],
        [-0.41, 0.173, 0.105, 0.106],
        [-0.37, 0.169, 0.069, 0.069],
      ],
      rubber,
      0.016,
    )
  },
}

function machinery(m: Parts, crusher: boolean) {
  const paint = crusher ? red : teal,
    trim = crusher ? orange : pale
  for (const s of both) {
    for (const z of [-0.75, 0.75]) {
      m.box(s * 0.78, 0.644, z, 0.157, 1.241, 0.148, steel)
      m.box(s * 0.78, 0.101, z, 0.336, 0.207, 0.289, rubber)
    }
    m.box(s * 0.91, 1.169, 0, 0.11, 1.226, 1.816, trim)
    for (let i = 0; i < 5; i++) m.box(s * 0.972, 1.412 - i * 0.107, 0.266, 0.024, 0.056, 0.746, rubber)
    m.drum(s * 0.966, 1.225, -0.54, 0.249, 0.173, dark, 'x')
    m.drum(s * 1.074, 1.225, -0.54, 0.18, 0.049, light, 'x')
  }
  m.box(0, 1.191, 0, 1.785, 1.3, 1.81, paint)
  m.box(0, 1.226, 0.924, 1.538, 0.623, 0.078, dark)
  m.box(0, 0.868, 1.005, 1.633, 0.11, 0.287, steel)
  stripes(m, 0, 1.669, 0.945, 1.5, 6)
  m.hull(
    0,
    0,
    [
      [1.797, 1.198, 1.136],
      [2.349, 2.218, 2.133],
    ],
    paint,
    0.116,
  )
  m.hull(
    0,
    0,
    [
      [2.316, 2.27, 2.211],
      [2.429, 2.27, 2.211],
    ],
    trim,
    0.104,
  )
  m.hull(
    0,
    0,
    [
      [2.424, 2.029, 1.953],
      [2.452, 2.029, 1.953],
    ],
    dark,
    0.132,
  )
  if (crusher) {
    for (const s of both) {
      m.drum(0, 2.362, s * 0.404, 0.298, 1.821, steel, 'x', 10)
      for (let i = 0; i < 5; i++)
        m.drum(-0.709 + i * 0.335 + 0.056 * s, 2.381, s * 0.404, 0.411, 0.139, light, 'x', 8)
      m.drum(0, 1.226 + 0.137 * s, 0.954, 0.131, 1.448, steel, 'x')
    }
  } else {
    for (let i = 0; i < 3; i++) {
      m.box(-0.499 + i * 0.5, 1.18, 0.968, 0.387, 0.411, 0.031, [red, yellow, mint][i])
      m.box(-0.579 + i * 0.58, 2.475, 0, 0.061, 0.138, 1.789, light)
    }
  }
}

function robot(m: Parts) {
  m.hull(
    0,
    0,
    [
      [0.172, 0.712, 0.697],
      [0.769, 0.884, 0.782],
    ],
    teal,
  )
  m.hull(
    0,
    0,
    [
      [0.739, 1.032, 0.857],
      [1.12, 1.068, 0.892],
      [1.233, 0.867, 0.673],
    ],
    cream,
  )
  m.box(0, 0.98, 0.446, 0.787, 0.334, 0.075, dark)
  for (const s of both) {
    wheel(m, s * 0.432, 0.286, 0, 0.286, yellow)
    m.box(0.176 * s, 0.979, 0.494, 0.093, 0.189, 0.035, mint)
    m.beam([0.417 * s, 0.592, 0.164], [0.539 * s, 0.315, 0.722], 0.102, steel)
    m.box(s * 0.492, 0.297, 0.799, 0.262, 0.109, 0.123, yellow)
  }
  m.box(0, 0.647, 0.391, 0.336, 0.078, 0.052, butter)
  m.box(-0.266, 1.419, -0.19, 0.036, 0.441, 0.036, steel)
  m.drum(-0.266, 1.645, -0.19, 0.084, 0.099, red, 'y', 8)
}

function loaderBlade(rank: number) {
  // No automatic recentering: Z=1.95 (Unity -Z) is the terrain contact line
  // for all four widths. The body and the blade share their vehicle pivot.
  const m = new Parts()
  const half = 1.1 + rank * 0.15
  m.box(0, 0.513, 1.307, half * 2 - 0.064, 0.962, 0.152, steel, -0.19)
  m.box(0, 0.098, 1.535, half * 2 - 0.036, 0.151, 0.706, rubber)
  m.box(0, 0.074, 1.884, half * 2, 0.112, 0.132, rank ? chrome : light)
  for (const s of both) {
    const x = s * (half - 0.077)
    m.hull(
      x,
      0,
      [
        [0.056, 0.13, 0.647, 1.597],
        [0.256, 0.13, 0.663, 1.578],
        [rank >= 2 ? 0.912 : 0.651, 0.13, 0.274, 1.351],
      ],
      rank >= 2 ? orange : rubber,
      0.019,
    )
    if (rank) {
      // Bolt-on wings and a yellow cap mark the added working width.
      const extra = half - 1.1
      m.box(s * (1.076 + extra / 2), 0.545, 1.305, extra, 0.902, 0.181, dark, -0.19)
      m.box(s * (1.074 + extra / 2), 0.964, 1.221, extra + 0.052, 0.096, 0.197, yellow, -0.19)
      m.box(s * 1.095, 0.089, 1.848, 0.084, 0.106, 0.199, yellow)
    }
    if (rank >= 2) {
      m.beam([x, 0.885, 1.462], [x, 0.239, 1.884], 0.113, yellow)
      m.drum(x, 0.615, 1.465, 0.076, 0.15, dark, 'x', 8)
    }
    if (rank === 3) {
      m.beam([s * 0.624, 1.238, 0.09], [s * 1.055, 1.123, 0.738], 0.144, teal)
      m.beam([s * 1.041, 1.144, 0.716], [s * 1.337, 0.703, 1.183], 0.085, chrome)
      m.drum(s * 1.338, 0.708, 1.174, 0.136, 0.203, yellow, 'x', 10)
    }
  }
  return m.bake('loaderBlade' + rank, 'origin')
}

function loaderAxle(z: number) {
  const m = new Parts()
  for (const s of both) {
    const x = s * 0.948
    wheel(m, x, 0, 0, 0.457, yellow)
    // Raised tread blocks and a single rim marker make the roll legible.
    for (let i = 0; i < 14; i++) {
      const a = i * Math.PI / 7
      m.box(x, 0.464 * Math.cos(a), 0.464 * Math.sin(a), 0.351, 0.042, 0.108, dark, a)
    }
    m.box(s * 1.159, 0.144, 0, 0.018, 0.099, 0.071, cream)
  }
  const axle = m.bake('axle', 'origin').children[0]
  axle.position.set(0, 0.488, z)
  return axle
}

function loaderModel() {
  const body = new Parts()
  rig(body, 'loader')
  const root = body.bake('loader', 'origin')
  root.add(loaderAxle(0.643), loaderAxle(-0.921), loaderBlade(0).children[0])
  return root
}

function rig(m: Parts, kind: string) {
  const loader = kind === 'loader',
    crane = kind === 'crane'
  const paint = crane ? butter : yellow
  m.hull(
    0,
    -0.175,
    [
      [0.431, 1.84, 2.445],
      [0.953, 1.947, 2.483],
      [1.159, 1.86, 2.401],
    ],
    paint,
  )
  m.box(0, 0.823, -1.413, 1.675, 0.373, 0.113, rubber)
  m.box(0, 1.211, -0.944, 1.782, 0.371, 0.846, orange)
  for (let i = 0; i < 5; i++) m.box(-0.339 + i * 0.167, 1.419, -0.968, 0.084, 0.078, 0.486, steel)
  stripes(m, 0, 1.056, -1.488, 1.381, 6)
  for (const s of both) {
    if (!loader) {
      m.box(s * 0.871, 0.376, -0.128, 0.526, 0.716, 2.139, rubber)
      for (let i = 0; i < 5; i++) {
        const z = -1.105 + i * 0.496
        m.drum(s * 0.871, 0.353, z, 0.344, 0.534, rubber, 'x', 10)
        m.drum(s * 1.14, 0.353, z, 0.226, 0.066, steel, 'x', 10)
        m.drum(s * 1.177, 0.353, z, 0.119, 0.039, yellow, 'x', 8)
      }
    }
    m.box(0.716 * s, 1.019, 1.039, 0.268, 0.149, 0.088, cream)
    m.box(0.881 * s, 1.026, -1.388, 0.17, 0.188, 0.062, red)
  }
  m.drum(0.804, 1.676, -1.032, 0.074, 0.838, rubber, 'y', 8)
  m.drum(0.804, 2.091, -1.032, 0.104, 0.118, steel, 'y', 8)
  const x = loader ? 0 : -0.363
  m.hull(
    x,
    0.036,
    [
      [1.146, 1.03, 1.28],
      [2.332, 1.029, 1.085, -0.073],
    ],
    windowBlue,
    0.079,
  )
  for (const s of both) {
    m.beam([x + 0.471 * s, 1.126, 0.679], [x + 0.471 * s, 2.31, 0.489], 0.114, paint)
    m.beam([x + 0.471 * s, 1.12, -0.535], [x + 0.471 * s, 2.31, -0.535], 0.123, paint)
  }
  m.hull(
    x,
    0,
    [
      [2.297, 1.22, 1.372],
      [2.431, 1.22, 1.361],
      [2.491, 1.103, 1.245],
    ],
    paint,
    0.079,
  )
  m.drum(x, 2.52, -0.413, 0.156, 0.061, dark)
  m.drum(x, 2.624, -0.413, 0.111, 0.168, orange)
  if (loader) {
    for (const s of both) {
      m.beam([s * 0.633, 1.204, -0.224], [s * 0.663, 0.759, 1.254], 0.19, paint)
      m.beam([s * 0.637, 0.704, 0.141], [s * 0.66, 0.894, 1.2], 0.075, light)
      m.drum(s * 0.637, 1.204, -0.223, 0.167, 0.28, steel, 'x')
    }
  } else if (crane) {
    m.beam([0.527, 0.952, -0.518], [0.527, 3.225, 0.35], 0.32, paint)
    m.beam([0.527, 3.225, 0.35], [0.527, 3.829, 1.446], 0.222, steel)
    m.drum(0.527, 3.821, 1.441, 0.228, 0.353, paint, 'x')
    m.box(0.527, 2.953, 1.473, 0.052, 1.674, 0.052, rubber)
    m.drum(0.527, 2.023, 1.474, 0.169, 0.387, orange)
    m.drum(0.527, 1.815, 1.474, 0.409, 0.158, rubber)
    m.drum(0.527, 1.721, 1.474, 0.409, 0.061, light)
  } else {
    m.beam([0.569, 0.978, -0.214], [0.569, 3.123, 0.43], 0.281, paint)
    m.beam([0.569, 3.148, 0.446], [0.569, 2.048, 1.64], 0.288, orange)
    m.beam([0.573, 1.344, 0.598], [0.573, 2.993, 0.624], 0.115, light)
    m.beam([0.573, 3.322, 0.461], [0.573, 2.3, 1.619], 0.088, light)
    m.drum(0.573, 3.121, 0.433, 0.171, 0.386, steel, 'x')
    m.drum(0.573, 2.049, 1.582, 0.172, 0.4, dark, 'x')
    m.box(0.573, 1.759, 1.576, 0.893, 0.684, 0.316, steel, 0.41)
    m.box(0.573, 1.424, 1.312, 0.919, 0.149, 0.689, rubber)
    for (let i = 0; i < 4; i++) m.box(0.211 + i * 0.239, 1.363, 0.956, 0.111, 0.083, 0.214, light)
  }
}

function building(m: Parts, house: boolean) {
  const wall = house ? sand : steel,
    trim = house ? wood : deep
  m.box(0, 0.132, 0, 3.986, 0.262, 2.933, 0x716260)
  m.box(0, 1.437, 0, 3.801, 2.449, 2.761, wall)
  for (const s of both) {
    m.box(1.889 * s, 1.417, 1.354, 0.137, 2.505, 0.151, trim)
    m.box(1.889 * s, 1.417, -1.354, 0.137, 2.505, 0.151, trim)
    m.box(1.908 * s, 1.655, 0, 0.109, 1.084, 1.279, trim)
    m.box(1.944 * s, 1.655, 0, 0.077, 0.906, 1.096, windowBlue)
    m.box(1.974 * s, 1.655, 0, 0.06, 0.973, 0.083, cream)
  }
  m.hull(
    0,
    0,
    [
      [2.639, 3.81, 2.739],
      [3.395, 0.134, 2.739],
    ],
    wall,
    0.03,
  )
  for (const s of both) {
    m.box(s * 1.007, 3.003, 0, 2.241, 0.209, 3.175, house ? wine : teal, 0, 0, -0.381 * s)
    for (let i = 0; i < 10; i++)
      m.box(s * 1.017, 3.114, -1.507 + i * 0.335, 2.188, 0.062, 0.07, house ? red : pale, 0, 0, -0.381 * s)
  }
  m.box(0, 3.481, 0, 0.238, 0.121, 3.179, house ? red : pale)
  if (house) {
    m.box(-1.29, 3.216, -0.469, 0.435, 1.169, 0.397, wood)
    m.box(-1.29, 3.811, -0.469, 0.493, 0.151, 0.481, walnut)
    m.box(0.872, 1.145, 1.414, 0.961, 1.968, 0.122, teal)
    m.box(0.856, 1.628, 1.482, 0.713, 0.653, 0.029, windowBlue)
    m.drum(0.591, 1.056, 1.491, 0.068, 0.09, butter, 'z')
    m.box(-0.714, 1.438, 1.403, 1.383, 1.177, 0.125, trim)
    m.box(-0.714, 1.438, 1.485, 1.226, 1.01, 0.061, windowBlue)
    m.box(-0.714, 1.438, 1.513, 0.066, 1.05, 0.046, cream)
    m.box(-0.714, 1.438, 1.513, 1.276, 0.071, 0.046, cream)
    m.box(-0.714, 0.817, 1.525, 1.503, 0.156, 0.222, wood)
    m.box(0, 2.785, 1.412, 0.249, 0.244, 0.14, butter)
  } else {
    m.box(-0.339, 1.257, 1.391, 2.585, 2.33, 0.072, deep)
    for (let j = 0; j < 9; j++) m.box(-0.343, 0.343 + j * 0.236, 1.444, 2.412, 0.219, 0.096, light)
    stripes(m, -0.34, 0.311, 1.495, 2.399, 9)
    m.box(-0.341, 2.604, 1.476, 1.667, 0.132, 0.14, butter)
    m.box(1.379, 1.327, 1.432, 0.536, 0.772, 0.13, dark)
    for (const s of both)
      m.drum(1.378, 1.334 + s * 0.172, 1.516, 0.099, 0.036, s === 1 ? mint : red, 'z', 8)
  }
}

function porch(m: Parts) {
  for (const s of both) {
    const x = 0.826 * s
    for (const d of both) {
      m.beam([x + d * 0.307, 0.024, 0.303], [x + d * 0.307, 0.718, -0.302], 0.057, wood)
      m.beam([x + d * 0.307, 0.024, -0.269], [x + d * 0.307, 0.637, 0.248], 0.057, wood)
    }
    m.box(x, 0.537, 0, 0.743, 0.104, 0.671, teal)
    m.box(x, 0.846, -0.306, 0.726, 0.827, 0.123, cream, -0.209)
    for (const a of [-1, 0, 1]) m.box(x + 0.215 * a, 0.846, -0.239, 0.111, 0.817, 0.022, teal, -0.209)
  }
  m.drum(0, 0.317, 0.103, 0.096, 0.626, walnut)
  m.drum(0, 0.652, 0.103, 0.401, 0.071, clay)
  m.drum(0, 0.863, 0.103, 0.13, 0.326, butter)
  m.drum(0, 1.058, 0.103, 0.166, 0.092, walnut, 'y', 8, 0.059)
}

function cot(m: Parts) {
  for (const s of both) {
    m.box(0, 0.391, s * 0.408, 2.116, 0.086, 0.066, wood)
    m.box(s * 1.012, 0.391, 0, 0.071, 0.082, 0.892, clay)
    const x = s * 0.799
    for (const d of both) {
      const leg = x + d * 0.032
      m.beam([leg, 0.036, d * 0.364], [leg, 0.391, -d * 0.405], 0.06, steel)
      m.box(leg, 0.027, d * 0.364, 0.097, 0.054, 0.104, rubber)
    }
    m.drum(x, 0.204, 0, 0.05, 0.142, butter, 'x', 8)
  }
  m.hull(
    0, 0,
    [
      [0.398, 1.989, 0.788],
      [0.478, 2.042, 0.871],
      [0.554, 1.986, 0.812],
    ],
    sand, 0.066,
  )
  m.hull(
    -0.739, 0,
    [
      [0.546, 0.398, 0.657],
      [0.614, 0.463, 0.756],
      [0.701, 0.334, 0.576],
    ],
    chrome, 0.086,
  )

  // The blanket wraps around the mattress, with a folded edge by the pillow.
  m.box(0.296, 0.525, 0, 1.43, 0.174, 0.918, teal)
  m.box(-0.353, 0.611, 0, 0.178, 0.082, 0.952, pale)
  for (const [x, width] of [[-0.17, 0.055], [0.674, 0.134], [0.863, 0.055]]) {
    m.box(x, 0.526, 0, width, 0.182, 0.932, cream)
  }
}

function floodlight(m: Parts) {
  m.box(0, 0.052, 0, 0.572, 0.104, 0.572, dark)
  m.drum(0, 0.21, 0, 0.221, 0.219, yellow, 'y', 8, 0.125)
  m.drum(0, 0.628, 0, 0.107, 0.652, dark, 'y', 8)
  for (const y of [0.436, 0.718, 0.922]) m.drum(0, y, 0, 0.113, 0.118, yellow, 'y', 8)
  m.drum(0, 2.083, 0, 0.065, 2.264, steel, 'y', 8)
  m.box(0, 3.186, 0, 0.542, 0.081, 0.098, yellow)

  for (const s of both) {
    const x = s * 0.141
    m.box(x, 3.314, -0.039, 0.072, 0.223, 0.095, dark)
    // Aim each housing and its concentric lenses downwards and slightly out.
    const tilt = 0.417,
      yaw = s * 0.152
    const layer = (offset: number, w: number, h: number, d: number, c: Paint) => {
      const reach = Math.cos(tilt) * offset
      m.box(
        x + reach * Math.sin(yaw),
        3.439 - offset * Math.sin(tilt),
        reach * Math.cos(yaw),
        w, h, d, c, tilt, yaw,
      )
    }
    layer(-0.052, 0.203, 0.254, 0.119, dark)
    layer(0.026, 0.259, 0.334, 0.095, yellow)
    layer(0.078, 0.242, 0.314, 0.038, rubber)
    layer(0.101, 0.211, 0.28, 0.018, butter)
    layer(0.114, 0.177, 0.239, 0.014, 0xfffce1)
  }
}

function make(kind: string) {
  const m = new Parts()
  if (Object.hasOwn(armParts, kind)) {
    armParts[kind](m)
    return m.bake(kind, 'origin')
  }
  if (kind === 'cart') return cartBody.bake(kind)
  if (kind === 'cart2' || kind === 'cart3' || kind === 'cart4') {
    cart(m, Number(kind.at(-1)))
    return m.bake(kind, cartBody)
  }
  if (Object.hasOwn(cartLoads, kind)) {
    cartLoads[kind](m)
    return m.bake(kind, cartBody)
  }
  switch (kind) {
    case 'car':
    case 'fridge':
    case 'tv':
    case 'sofa':
    case 'washer':
    case 'barrel':
      appliances(m, kind)
      break
    case 'recycler':
      recycler(m)
      break
    case 'robot':
      robot(m)
      break
    case 'conveyor':
      conveyor(m)
      break
    case 'beltScanner':
      beltScanner(m)
      return m.bake(kind, 'origin')
    case 'crusher':
    case 'sorter':
      machinery(m, kind === 'crusher')
      break
    case 'loader':
      return loaderModel()
    case 'loaderBlade1':
    case 'loaderBlade2':
    case 'loaderBlade3':
      return loaderBlade(Number(kind.at(-1)))
    case 'excavator':
    case 'crane':
      rig(m, kind)
      break
    case 'workshop':
    case 'house':
      building(m, kind === 'house')
      break
    case 'home':
      porch(m)
      break
    case 'cot':
      cot(m)
      break
    case 'floodlight':
      floodlight(m)
      break
    case 'can':
    case 'bottle':
    case 'wire':
    case 'box':
    case 'bag':
    case 'disk':
    case 'clue':
    case 'tire':
      loose(m, kind)
      break
    default:
      throw new Error('Unknown prop: ' + kind)
  }
  return m.bake(kind)
}

export function prop(kind: string): THREE.Group {
  let template = cache.get(kind)
  if (!template) {
    template = make(kind)
    cache.set(kind, template)
  }
  return template.clone()
}

import * as T from 'three'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'

// A single baked, vertex-coloured prop. The serving window faces +Z in yard
// coordinates. The customer stands at the middle of the long side of the deck.
export function grocer() {
  const parts: T.BufferGeometry[] = []
  const cream = 0xfff3cc,
    teal = 0x178b79,
    forest = 0x104b49,
    dark = 0x192936
  const oak = 0xb76532,
    plank = 0xe9a150,
    walnut = 0x6f3925,
    gold = 0xffbe28
  const red = 0xf53d36,
    lime = 0x94dc35,
    green = 0x42972d,
    skin = 0xffb373
  const sides = [-1, 1]
  type Point = [number, number]

  function add(g: T.BufferGeometry, paint: number, x: number, y: number, z: number, tilt = 0, roll = 0) {
    const part = g.index ? g.toNonIndexed() : g
    part.rotateZ(roll).rotateX(tilt).translate(x, y, z)
    const n = part.getAttribute('position').count
    const tint = new T.Color(paint)
    const colors = new Float32Array(n * 3)
    for (let i = 0; i < n; i++) tint.toArray(colors, i * 3)
    part.setAttribute('color', new T.BufferAttribute(colors, 3))
    parts.push(part)
  }
  function box(
    x: number,
    y: number,
    z: number,
    w: number,
    h: number,
    d: number,
    c: number,
    tilt = 0,
    roll = 0,
  ) {
    add(new T.BoxGeometry(w, h, d), c, x, y, z, tilt, roll)
  }
  function fruit(x: number, y: number, z: number, rx: number, ry: number, rz: number, c: number) {
    add(new T.IcosahedronGeometry(1, 0).scale(rx, ry, rz), c, x, y, z)
  }
  function plate(points: Point[], thickness: number) {
    const shape = new T.Shape(points.map(([x, y]) => new T.Vector2(x, y)))
    return new T.ExtrudeGeometry(shape, { depth: thickness, bevelEnabled: false })
  }

  // Deck, inset service hatch, painted shutters and window frames.
  box(0, 0.08, 0, 5.12, 0.16, 3.7, walnut)
  for (let i = 0; i < 4; i++) box(0, 0.175, 0.605 + i * 0.35, 5.12, 0.055, 0.337, i % 2 ? oak : 0xc47f46)
  box(0, 1.45, -0.765, 4.8, 2.66, 1.92, teal)
  box(0, 1.72, 0.21, 4.5, 1.97, 0.07, dark)
  box(0, 1.395, -1.748, 1.29, 2.46, 0.085, forest)
  box(0, 1.352, -1.79, 1.07, 2.31, 0.05, oak)
  box(0.38, 1.13, -1.827, 0.084, 0.23, 0.041, gold)
  for (const s of sides) {
    box(2.32 * s, 1.42, 0.385, 0.195, 2.51, 0.46, cream)
    box(2.32 * s, 1.48, -1.63, 0.195, 2.63, 0.21, forest)
    box(2.39 * s, 1.685, -0.69, 0.12, 1.21, 1.23, cream)
    box(2.45 * s, 1.685, -0.69, 0.045, 1.046, 1.07, 0x294353)
    box(2.48 * s, 1.685, -0.69, 0.035, 1.08, 0.068, cream)
    box(2.44 * s, 1.05, -0.69, 0.21, 0.11, 1.37, plank)
    // Behind the merchant, jars on a dark shelf give the window depth.
    box(1.46 * s, 1.71, 0.357, 1.49, 0.09, 0.25, oak)
    box(1.46 * s, 1.262, 0.354, 1.49, 0.069, 0.25, oak)
    for (let i = 0; i < 4; i++) {
      const x = s * (1 + i * 0.305)
      box(x, 1.46, 0.35, 0.223, 0.299, 0.227, i % 2 ? 0x1b7170 : 0xa9412a)
      box(x, 1.454, 0.465, 0.177, 0.131, 0.017, i % 2 ? 0x73b1a2 : 0xef9548)
      const h = i % 2 ? 0.29 : 0.38
      box(x, 1.75 + h / 2, 0.344, 0.216, h, 0.174, [0xb1592d, 0xfeb638, 0x288875, 0xca4533][i])
      box(x, 1.75 + h, 0.344, 0.213, 0.048, 0.18, cream)
    }
  }

  // Broad canvas stripes and a cut-out scallop on every valance.
  box(0, 2.822, -1.138, 5.18, 0.191, 1.36, forest)
  box(0, 2.665, -0.286, 5.061, 0.184, 1.43, forest)
  for (const s of sides) {
    box(s * 2.478, 2.684, 0.478, 0.103, 0.115, 0.841, walnut, 0.274)
    box(s * 2.479, 2.433, 0.6, 0.085, 0.55, 0.083, forest)
    box(s * 2.48, 2.158, 0.6, 0.17, 0.124, 0.169, forest)
    add(new T.CylinderGeometry(0.115, 0.155, 0.24, 8), 0xffdd71, s * 2.48, 2.023, 0.6)
    box(s * 2.48, 1.878, 0.6, 0.237, 0.058, 0.235, walnut)
    box(s * 1.503, 1.818, -1.744, 1.005, 0.76, 0.069, forest)
    for (let i = 0; i < 4; i++)
      box(s * 1.503, 1.57 + 0.161 * i, -1.789, 0.913, 0.109, 0.091, 0x239584, 0.298)
  }
  for (let i = -5; i <= 5; i++) {
    const x = i * 0.47,
      c = i % 2 ? cream : red
    box(x, 2.94, -1.18, 0.459, 0.072, 1.27, 0x177565)
    box(x, 2.84, 0.204, 0.47, 0.106, 1.74, c, 0.274)
    const hem = plate(
      [
        [-0.235, 0],
        [0.235, 0],
        [0.235, -0.15],
        [0.135, -0.226],
        [-0.135, -0.226],
        [-0.235, -0.15],
      ],
      0.079,
    )
    add(hem, c, x, 2.591, 0.959)
  }

  // The dimensional apple leans towards the overhead camera.
  const apple: Point[] = [
    [0, 0.49],
    [0.34, 0.6],
    [0.626, 0.503],
    [0.758, 0.241],
    [0.723, -0.084],
    [0.516, -0.501],
    [0.328, -0.654],
    [0, -0.585],
    [-0.328, -0.654],
    [-0.516, -0.501],
    [-0.723, -0.084],
    [-0.758, 0.241],
    [-0.626, 0.503],
    [-0.34, 0.6],
  ]
  for (const s of sides) box(0.41 * s, 3.26, -0.65, 0.098, 0.72, 0.125, forest)
  function sign(points: Point[], size: number, layer: number, depth: number, color: number) {
    const g = plate(points, depth).scale(size, size, 1).translate(0, 0, layer)
    add(g, color, 0, 3.636, -0.566, -0.62)
  }
  sign(apple, 1.19, -0.1, 0.21, forest)
  sign(apple, 1.13, 0.1, 0.095, cream)
  sign(apple, 1, 0.19, 0.115, 0xdb1730)
  sign(apple, 0.95, 0.304, 0.039, 0xff3639)
  sign(
    [
      [-0.526, 0.09],
      [-0.596, 0.194],
      [-0.485, 0.375],
      [-0.337, 0.433],
      [-0.263, 0.342],
      [-0.419, 0.257],
    ],
    1,
    0.342,
    0.037,
    cream,
  )
  sign(
    [
      [-0.045, 0.46],
      [-0.23, 0.902],
      [-0.075, 0.97],
      [0.083, 0.515],
    ],
    1,
    0.204,
    0.154,
    walnut,
  )
  const leaf: Point[] = [
    [0.022, 0.587],
    [0.087, 0.877],
    [0.37, 1.069],
    [0.75, 1.093],
    [0.603, 0.766],
    [0.37, 0.622],
  ]
  sign(leaf, 1, 0.188, 0.184, green)
  sign([leaf[0], leaf[1], leaf[2], leaf[3]], 1, 0.371, 0.032, lime)

  // A smiling shopkeeper in a peaked cap, leaning over the counter.
  box(0, 1.128, 0.757, 0.754, 0.78, 0.503, gold)
  box(0, 1.24, 1.025, 0.51, 0.401, 0.055, teal)
  box(0, 1.768, 0.79, 0.826, 0.63, 0.646, walnut, -0.32)
  box(0, 1.803, 0.948, 0.786, 0.593, 0.514, skin, -0.32)
  for (const s of sides) {
    box(s * 0.19, 1.911, 1.195, 0.081, 0.139, 0.045, dark, -0.32)
    box(s * 0.14, 1.746, 1.254, 0.297, 0.092, 0.08, walnut, -0.32, 0.18 * s)
    fruit(s * 0.418, 1.771, 0.88, 0.114, 0.139, 0.136, skin)
    box(s * 0.398, 1.306, 0.93, 0.214, 0.268, 0.453, gold, 0.58)
    fruit(s * 0.388, 1.174, 1.234, 0.159, 0.17, 0.189, skin)
  }
  box(0, 1.806, 1.251, 0.152, 0.114, 0.117, 0xf08051, -0.32)
  box(0, 1.632, 1.205, 0.211, 0.087, 0.049, dark, -0.32)
  box(0, 1.665, 1.237, 0.174, 0.062, 0.033, cream, -0.32)
  add(new T.CylinderGeometry(0.302, 0.47, 0.249, 10), teal, 0, 2.147, 0.778, -0.32)
  box(0, 2.092, 1.116, 0.718, 0.052, 0.304, forest, -0.129)
  box(0, 2.225, 1.184, 0.171, 0.084, 0.049, cream, -0.48)

  // Slatted produce bins frame a clear checkout in the middle.
  box(0, 0.596, 1.189, 2.18, 0.812, 0.545, teal)
  box(0, 1.029, 1.226, 2.205, 0.117, 0.679, plank)
  box(0, 0.903, 1.475, 2.18, 0.082, 0.074, forest)
  for (let j = -3; j <= 3; j++) box(j * 0.29, 0.585, 1.47, 0.044, 0.701, 0.041, 0x117568)
  // A pair of loaves in a folded paper sack.
  for (const s of sides) {
    const x = -0.81 + 0.093 * s
    add(new T.CylinderGeometry(0.085, 0.079, 0.714, 7), gold, x, 1.475, 1.225, 0, -s * 0.229)
    fruit(x + 0.078 * s, 1.822, 1.225, 0.101, 0.12, 0.101, gold)
    for (let i = 0; i < 2; i++)
      box(x + (0.037 + i * 0.021) * s, 1.643 + i * 0.092, 1.299, 0.121, 0.041, 0.024, 0xce5f15, 0, 0.216)
  }
  box(-0.81, 1.285, 1.228, 0.371, 0.39, 0.296, 0xd98343)
  box(-0.81, 1.492, 1.228, 0.402, 0.08, 0.32, 0xffd087)
  box(0.815, 1.197, 1.21, 0.357, 0.224, 0.369, dark)
  box(0.815, 1.335, 1.289, 0.327, 0.174, 0.069, forest, -0.6)
  box(0.815, 1.365, 1.33, 0.256, 0.092, 0.025, 0x8bf797, -0.6)
  for (const s of sides) {
    box(1.78 * s, 0.542, 1.16, 1.363, 0.693, 1.058, walnut)
    for (let i = 0; i < 3; i++) box(1.78 * s, 0.367 + i * 0.197, 1.696, 1.34, 0.158, 0.054, oak)
    for (let i = 0; i < 3; i++) box((1.122 + i * 0.657) * s, 0.95, 1.167, 0.072, 0.412, 1.132, plank, 0.157)
    for (let i = 0; i < 2; i++) {
      const x = (1.455 + 0.647 * i) * s
      const c = s < 0 ? (i ? red : lime) : i ? 0x8a4daa : 0xffb312
      box(x, 0.963, 1.14, 0.606, 0.183, 1.113, oak, 0.157)
      for (let k = 0; k < 6; k++) {
        const z = 0.811 + Math.floor(k / 2) * 0.348
        fruit(x + (k % 2 ? 0.15 : -0.15), 1.168 + (1.14 - z) * 0.157, z, 0.17, 0.188, 0.195, c)
      }
      box(x, 0.916, 1.719, 0.651, 0.179, 0.056, plank)
      box(x, 0.95, 1.766, 0.274, 0.157, 0.023, cream, -0.42)
      box(x, 0.969, 1.787, 0.147, 0.041, 0.021, walnut, -0.42)
      if (i === 0) box(x, 1.375, 0.837, 0.306, 0.049, 0.111, green, -0.151, s * 0.398)
    }
  }

  const geometry = mergeGeometries(parts)
  geometry.computeVertexNormals()
  const mesh = new T.Mesh(geometry, new T.MeshLambertMaterial({ flatShading: true, vertexColors: true }))
  mesh.castShadow = mesh.receiveShadow = true
  return new T.Group().add(mesh)
}

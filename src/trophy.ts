import * as T from 'three'

// Shadow, metal, specular facet, lip and enamel. The fourth cup also earns wings.
const finishes = [
  [0x823815, 0xda6827, 0xffac60, 0xffce85, 0xa63416],
  [0x3f5776, 0xa1b3d2, 0xe2f4ff, 0xfaffff, 0x365784],
  [0xa55203, 0xffac00, 0xffec50, 0xfff2a1, 0xe86200],
  [0x22667e, 0xc7eaee, 0xf5feff, 0xffffff, 0x08eacc],
]

type Point = [number, number, number]
type Outline = [number, number][]

// Centred on the bottom of the plinth, with the plaque facing yard +Z.
export function trophy(level: number) {
  if (!Number.isInteger(level) || level < 1 || level > 4) throw new RangeError('Trophy level must be 1–4')
  const [shade, metal, shine, lip, enamel] = finishes[level - 1]
  const platinum = level === 4
  const ink = 0x172435,
    slate = 0x334157
  const vertices: number[] = [],
    colors: number[] = []
  const tint = new T.Color()
  function face(a: Point, b: Point, c: Point, paint: number) {
    tint.setHex(paint)
    vertices.push(...a, ...b, ...c)
    for (let i = 0; i < 3; i++) colors.push(tint.r, tint.g, tint.b)
  }
  function part(g: T.BufferGeometry, paint: number, x = 0, y = 0, z = 0) {
    const pos = g.getAttribute('position')
    function point(i: number): Point {
      const j = g.index ? g.index.getX(i) : i
      return [pos.getX(j) + x, pos.getY(j) + y, pos.getZ(j) + z]
    }
    for (let i = 0; i < (g.index?.count ?? pos.count); i += 3)
      face(point(i), point(i + 1), point(i + 2), paint)
    g.dispose()
  }
  function relief(points: Outline, depth: number) {
    const shape = new T.Shape(points.map(([x, y]) => new T.Vector2(x, y)))
    return new T.ExtrudeGeometry(shape, { depth, bevelEnabled: false }).translate(0, 0, -depth / 2)
  }

  // The stepped plinth follows the flat strips of the trailer roof.
  function base(w: number, d: number, bottom: number, height: number, paint: number) {
    const b = 0.083
    const foot = relief(
      [
        [-w + b, -d],
        [w - b, -d],
        [w, -d + b],
        [w, d - b],
        [w - b, d],
        [-w + b, d],
        [-w, d - b],
        [-w, -d + b],
      ],
      height,
    )
    part(foot.rotateX(-Math.PI / 2), paint, 0, bottom + height / 2)
  }
  base(0.55, 0.48, 0, 0.078, ink)
  base(0.505, 0.433, 0.078, 0.044, platinum ? enamel : metal)
  base(0.455, 0.391, 0.122, 0.161, slate)
  base(0.47, 0.406, 0.283, 0.037, ink)
  for (const side of [-1, 1]) {
    part(new T.BoxGeometry(0.42, 0.124, 0.031), shine, 0, 0.204, side * 0.39)
    for (let tick = 0; tick < level; tick++) {
      part(
        new T.BoxGeometry(0.044, 0.084, 0.016),
        shade,
        0.082 * (tick - (level - 1) / 2),
        0.204,
        side * 0.41,
      )
    }
  }

  // One continuous hollow profile. Paint individual sectors to catch the light
  // even with the game's flat vertex-colour shader.
  const profile = [
    // bottom radius, height, colour of the band above it
    [0.336, 0.32, shade],
    [0.336, 0.368, shine],
    [0.213, 0.445, metal],
    [0.133, 0.501, metal],
    [0.106, 0.652, shine],
    [0.197, 0.681, enamel],
    [0.197, 0.755, metal],
    [0.287, 0.793, metal],
    [0.421, 0.94, metal],
    [0.509, 1.321, shade],
    [0.52, 1.36, platinum ? enamel : shine],
    [0.548, 1.391, metal],
    [0.548, 1.471, lip],
    [0.453, 1.471, shade],
    [0.421, 1.342, ink],
    [0.302, 1.035, ink],
    [0, 1.035, ink],
  ]
  const sectors = 16
  function vertex(r: number, y: number, i: number): Point {
    const a = (i - 0.5) * ((2 * Math.PI) / sectors)
    return [r * Math.sin(a), y, r * Math.cos(a)]
  }
  for (let band = 0; band < profile.length - 1; band++) {
    const [r, y, color] = profile[band]
    const [top, h] = profile[band + 1]
    for (let i = 0; i < sectors; i++) {
      const facet = i % 8
      const c = color === metal ? (facet === 7 ? shine : facet === 3 ? shade : metal) : color
      const a = vertex(r, y, i),
        b = vertex(r, y, i + 1)
      const u = vertex(top, h, i),
        v = vertex(top, h, i + 1)
      face(a, b, v, c)
      if (top) face(a, v, u, c)
    }
  }

  // Curled ears are open at the bowl. Rotation keeps both sides outward-facing.
  const handle: Outline = [
    [0.448, 1.258],
    [0.663, 1.409],
    [0.878, 1.393],
    [0.955, 1.291],
    [0.911, 1.057],
    [0.786, 0.868],
    [0.525, 0.737],
    [0.326, 0.748],
    [0.29, 0.84],
    [0.504, 0.863],
    [0.689, 0.969],
    [0.791, 1.114],
    [0.825, 1.257],
    [0.714, 1.283],
    [0.467, 1.136],
  ]
  const plumes: Outline[] = [
    [
      [0.824, 1.235],
      [1.04, 1.409],
      [1.308, 1.774],
      [1.269, 1.438],
      [1.125, 1.249],
      [0.843, 1.116],
    ],
    [
      [0.827, 1.118],
      [1.109, 1.28],
      [1.247, 1.367],
      [1.159, 1.129],
      [0.994, 1.017],
      [0.796, 0.99],
    ],
    [
      [0.78, 1.006],
      [0.979, 1.044],
      [1.119, 1.12],
      [1.045, 0.957],
      [0.935, 0.884],
      [0.716, 0.858],
    ],
  ]
  for (const side of [-1, 1]) {
    const yaw = side > 0 ? 0 : Math.PI
    part(relief(handle, 0.163).rotateY(yaw), metal)
    if (platinum) {
      // Tilt all three feathers towards the camera, then step them in
      // depth so the overlapping edges cannot flicker after quantisation.
      for (let i = 0; i < plumes.length; i++) {
        const feather = relief(plumes[i], 0.063).rotateY(yaw)
        feather.translate(0, -1.217, i * 0.039 - 0.021).rotateX(-0.46)
        part(feather, i === 1 ? enamel : shine, 0, 1.217, 0)
      }
      part(new T.OctahedronGeometry(0.129), enamel, side * 0.861, 1.274, 0.037)
    }
  }

  // Tilt the raised star into the isometric view. A ridged centre and a dark
  // silhouette retain all five points on small screens.
  const outline: Outline = []
  for (let i = 0; i < 10; i++) {
    const a = (i * Math.PI) / 5
    const r = i % 2 ? 0.237 : 0.51
    outline.push([r * Math.sin(a), r * Math.cos(a)])
  }
  const angle = -0.647,
    height = 1.714
  part(new T.CylinderGeometry(0.063, 0.092, 0.633, 8), metal, 0, 1.341, 0)
  part(relief(outline, 0.132).rotateX(angle), platinum ? 0x095968 : shade, 0, height, 0)
  function starPoint(x: number, y: number, z: number): Point {
    return [
      x,
      height + y * Math.cos(angle) - z * Math.sin(angle),
      y * Math.sin(angle) + z * Math.cos(angle),
    ]
  }
  for (const side of [-1, 1]) {
    const centre = starPoint(0, 0, side * 0.202)
    const edge = outline.map(([x, y]) => starPoint(x * 0.837, y * 0.837, side * 0.066))
    if (side > 0) edge.reverse()
    for (let i = 0; i < 10; i++) {
      const c = platinum ? (i % 2 ? 0x95fff4 : enamel) : i % 2 ? lip : shine
      face(centre, edge[i], edge[(i + 1) % 10], c)
    }
  }

  const g = new T.BufferGeometry()
  g.setAttribute('position', new T.Float32BufferAttribute(vertices, 3))
  g.setAttribute('color', new T.Float32BufferAttribute(colors, 3))
  g.computeVertexNormals()
  const mesh = new T.Mesh(g, new T.MeshLambertMaterial({ flatShading: true, vertexColors: true }))
  mesh.castShadow = mesh.receiveShadow = true
  return new T.Group().add(mesh)
}

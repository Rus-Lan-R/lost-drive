import * as T from 'three'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'

// A standing bag, centred at its base. Both faces carry the grocer's apple.
export function parcel() {
  const parts: T.BufferGeometry[] = []
  const kraft = 0xe49245, fold = 0xb6612e, rim = 0xffca72, cream = 0xfff3cc
  const green = 0x11876b, lime = 0xa5dc32, red = 0xfb3d32
  const sides = [-1, 1]

  function add(shape: T.BufferGeometry, paint: number, x: number, y: number, z: number) {
    const g = shape.index ? shape.toNonIndexed() : shape
    g.translate(x, y, z)
    const tint = new T.Color(paint)
    const colors = new Float32Array(g.getAttribute('position').count * 3)
    for (let i = 0; i < colors.length; i += 3) tint.toArray(colors, i)
    g.setAttribute('color', new T.BufferAttribute(colors, 3))
    parts.push(g)
  }
  function box(w: number, h: number, d: number) {
    return new T.BoxGeometry(w, h, d)
  }
  function oval(rx: number, ry: number, rz: number) {
    return new T.IcosahedronGeometry(1, 0).scale(rx, ry, rz)
  }
  function cutout(points: [number, number][], depth: number) {
    const shape = new T.Shape(points.map(([x, y]) => new T.Vector2(x, y)))
    return new T.ExtrudeGeometry(shape, { depth, bevelEnabled: false }).translate(0, 0, -depth / 2)
  }

  // Folded gussets, turned-over lip and looped paper handles.
  add(box(0.646, 0.55, 0.442), fold, 0, 0.275, 0)
  add(box(0.654, 0.03, 0.431), 0x723a28, 0, 0.554, 0)
  for (const s of sides) {
    for (const z of sides)
      add(box(0.026, 0.597, 0.227).rotateY(s*z*0.26), s*z > 0 ? fold : 0x954321, 0.36*s, 0.303, z*0.111)
    add(box(0.782, 0.6, 0.025), kraft, 0, 0.3, s*0.227)
    add(box(0.79, 0.051, 0.034), rim, 0, 0.578, s*0.229)
    add(box(0.777, 0.052, 0.032), fold, 0, 0.037, s*0.227)
    const loop = cutout([
      [-0.18,0], [-0.18,0.167], [-0.115,0.232], [0.115,0.232], [0.18,0.167], [0.18,0],
      [0.135,0], [0.135,0.149], [0.096,0.19], [-0.096,0.19], [-0.135,0.149], [-0.135,0],
    ], 0.028)
    add(loop.rotateX(0.29*s), cream, 0, 0.562, 0.205*s)
    add(new T.CylinderGeometry(0.213, 0.213, 0.012, 12).rotateX(Math.PI/2), green, 0, 0.317, s*0.242)
    const apple = cutout([
      [0,0.078], [0.068,0.098], [0.122,0.069], [0.139,0.012], [0.102,-0.091],
      [0.06,-0.121], [0,-0.104], [-0.06,-0.121], [-0.102,-0.091], [-0.139,0.012],
      [-0.122,0.069], [-0.068,0.098],
    ], 0.009)
    add(apple, cream, 0, 0.294, s*0.25)
    add(oval(0.075, 0.035, 0.008).rotateZ(0.52*s), lime, 0.055*s, 0.428, s*0.254)
  }

  // Crust with three diagonal scores. Roll the whole loaf towards the left.
  function loaf(g: T.BufferGeometry, paint: number, height: number, z = 0) {
    add(g.translate(0, height, z).rotateZ(0.296), paint, -0.217, 0.6, -0.03)
  }
  loaf(new T.CylinderGeometry(0.103, 0.092, 0.46, 8), 0xf6ae32, 0.125)
  loaf(oval(0.117, 0.139, 0.117), 0xffbf47, 0.344)
  for (const y of [0.078, 0.188, 0.298])
    loaf(oval(0.092, 0.027, 0.028).rotateZ(0.35), 0xbc5e20, y, 0.085)

  // Broad lettuce leaves, a carrot and a tomato protrude above the bag.
  for (let i = 0; i < 5; i++) {
    const tilt = (i - 2) * 0.54
    const leaf = oval(0.085, i === 2 ? 0.25 : 0.201, 0.091)
    add(leaf.rotateZ(tilt).rotateX(-0.22), [green,lime,0x69bc36,lime,0x4a9d33][i], 0.195-tilt*0.051, 0.717, -0.068)
  }
  add(new T.CylinderGeometry(0.079, 0.036, 0.28, 7).rotateZ(-0.36), 0xff7622, 0.241, 0.673, 0.098)
  add(oval(0.142, 0.145, 0.14), red, -0.04, 0.665, 0.057)
  add(oval(0.081, 0.025, 0.065), green, -0.04, 0.787, 0.057)

  const geometry = mergeGeometries(parts)
  geometry.computeVertexNormals()
  const mesh = new T.Mesh(geometry, new T.MeshLambertMaterial({ vertexColors: true, flatShading: true }))
  mesh.castShadow = mesh.receiveShadow = true
  return new T.Group().add(mesh)
}

import * as T from 'three'
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js'

type Point = [number, number, number]

// Seat at the origin, looking up towards the player at the front of the dome (+Z).
export function pilot() {
  const parts: T.BufferGeometry[] = []
  const lime = 0xa9f339,
    leaf = 0x79d630,
    ink = 0x111027
  const violet = 0x6a42c9,
    lilac = 0xbc9aff,
    gold = 0xffad18
  const face = new T.Matrix4().makeRotationX(-0.46)
  face.multiply(new T.Matrix4().makeRotationZ(0.065)).setPosition(-0.038, 0.87, -0.035)

  function add(g: T.BufferGeometry, paint: number, onHead = false) {
    if (onHead) g.applyMatrix4(face)
    const part = g.index ? g.toNonIndexed() : g
    const colors = new Float32Array(part.getAttribute('position').count * 3)
    const color = new T.Color(paint)
    for (let i = 0; i < colors.length; i += 3) color.toArray(colors, i)
    part.setAttribute('color', new T.BufferAttribute(colors, 3))
    parts.push(part)
  }

  function oval(w: number, h: number, d: number, sides = 8) {
    return new T.SphereGeometry(1, sides, sides / 2 + 1).scale(w, h, d)
  }

  function bead(p: Point, r: number, paint: number, onHead = false) {
    add(oval(r, r, r, 6).translate(...p), paint, onHead)
  }

  function stem(from: Point, to: Point, r: number, paint: number, onHead = false) {
    const start = new T.Vector3(...from)
    const v = new T.Vector3(...to).sub(start)
    const centre = start.addScaledVector(v, 0.5)
    const tube = new T.CylinderGeometry(r, r, v.length(), 7)
    tube.applyQuaternion(new T.Quaternion().setFromUnitVectors(new T.Vector3(0, 1, 0), v.normalize()))
    add(tube.translate(centre.x, centre.y, centre.z), paint, onHead)
  }

  // Pressure suit, layered collar and a little chest panel.
  add(new T.CylinderGeometry(0.352, 0.26, 0.42, 12).translate(0, 0.21, 0), violet)
  add(new T.CylinderGeometry(0.372, 0.348, 0.085, 12).translate(0, 0.399, 0), lilac)
  add(new T.CylinderGeometry(0.35, 0.363, 0.046, 12).translate(0, 0.46, 0), gold)
  add(new T.BoxGeometry(0.295, 0.157, 0.073).rotateX(-0.21).translate(0, 0.23, 0.307), ink)
  for (const i of [-1, 0, 1])
    add(new T.BoxGeometry(0.059, 0.067, 0.03).translate(i * 0.088, 0.24, 0.348), i ? gold : 0x69fcea)

  // One hand on the flight stick, three fingers spread in greeting on the other.
  stem([-0.23, 0.32, 0], [-0.49, 0.19, 0.23], 0.131, violet)
  stem([-0.49, 0.19, 0.23], [-0.38, 0.215, 0.49], 0.115, lilac)
  stem([-0.37, 0.011, 0.594], [-0.37, 0.31, 0.528], 0.05, ink)
  bead([-0.37, 0.326, 0.525], 0.08, gold)
  add(oval(0.142, 0.109, 0.109).translate(-0.405, 0.207, 0.523), leaf)
  stem([0.218, 0.308, 0], [0.59, 0.248, 0.14], 0.128, violet)
  stem([0.59, 0.248, 0.14], [0.693, 0.512, 0.297], 0.11, lilac)
  stem([0.681, 0.465, 0.281], [0.702, 0.532, 0.313], 0.124, gold)
  add(oval(0.136, 0.132, 0.082).translate(0.709, 0.615, 0.327), lime)
  for (const side of [-1, 0, 1]) {
    const tip: Point = [0.71 + side * 0.127, side ? 0.794 : 0.861, 0.309]
    stem([0.707 + side * 0.063, 0.646, 0.324], tip, 0.04, lime)
    bead(tip, 0.052, lime)
  }

  // Wider temples taper into the chin. Keep the eyes in the same tilted local
  // frame so the two painted reflections stay readable at yard-camera scale.
  const head = oval(0.664, 0.548, 0.502, 18)
  const pos = head.getAttribute('position')
  for (let i = 0; i < pos.count; i++) pos.setX(i, pos.getX(i) * (1 + 0.46 * pos.getY(i)))
  add(head, lime, true)
  for (const s of [-1, 1]) {
    const tip: Point = [s * 0.253, 0.615, -0.05]
    stem([s * 0.175, 0.444, -0.04], tip, 0.037, leaf, true)
    bead(tip, 0.076, 0xdeff59, true)
    const eye = new T.Matrix4().makeRotationY(s * 0.373)
    eye.multiply(new T.Matrix4().makeRotationZ(-s * 0.37)).setPosition(s * 0.296, 0.011, 0.433)
    add(oval(0.165, 0.242, 0.085, 12).applyMatrix4(eye), 0x439928, true)
    add(oval(0.152, 0.226, 0.083, 12).translate(0, 0, 0.026).applyMatrix4(eye), ink, true)
    add(oval(0.052, 0.066, 0.028).translate(-0.027, 0.089, 0.098).applyMatrix4(eye), 0xffffff, true)
    add(oval(0.024, 0.028, 0.014, 6).translate(0.046, -0.045, 0.102).applyMatrix4(eye), 0x9cfbff, true)
    add(
      oval(0.077, 0.035, 0.021)
        .rotateX(0.37)
        .rotateY(0.61 * s)
        .translate(0.416 * s, -0.172, 0.319),
      0xffbc54,
      true,
    )
  }
  const smile = new T.TorusGeometry(0.132, 0.019, 5, 10, 1.94)
  add(
    smile
      .rotateZ(-Math.PI / 2 - 0.97)
      .rotateX(0.4)
      .translate(0, -0.11, 0.502),
    ink,
    true,
  )

  const geometry = mergeGeometries(parts)
  geometry.computeVertexNormals()
  const mesh = new T.Mesh(geometry, new T.MeshLambertMaterial({ flatShading: true, vertexColors: true }))
  mesh.castShadow = mesh.receiveShadow = true
  return new T.Group().add(mesh)
}

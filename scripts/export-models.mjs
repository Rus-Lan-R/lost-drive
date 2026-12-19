// Run with Node 24 from the project root. Three.js is only used at authoring time.
import assert from 'node:assert/strict'
import { readFileSync, writeFileSync } from 'node:fs'
import { Color, Vector3 } from 'three'
import { makeEquipment, makeGate, makeHero, makeTrailer, makeTruck } from '../src/models.ts'
import { trophy } from '../src/trophy.ts'
import { grocer } from '../src/grocer.ts'
import { saucer } from '../src/saucer.ts'
import { pilot } from '../src/pilot.ts'
import { parcel } from '../src/parcel.ts'
import { facility, powerDetail } from '../src/power.ts'
import { bale } from '../src/bales.ts'
import { goods } from '../src/catalog.ts'
import { prop } from '../src/props.ts'

const output = new URL('../Unity/Assets/Resources/Models.bytes', import.meta.url)
const props = [
  'can',
  'bottle',
  'wire',
  'box',
  'bag',
  'disk',
  'clue',
  'tire',
  'barrel',
  'washer',
  'fridge',
  'tv',
  'sofa',
  'car',
  'recycler',
  'cart',
  'cart2',
  'cart3',
  'cart4',
  'cartLoadA',
  'cartLoadB',
  'cartLoadC',
  'cartLoadD',
  'cartLoadE',
  'cartLoadF',
  'cartLoadG',
  'cartLoadH',
  'conveyor',
  'beltScanner',
  'armBase',
  'armJoint',
  'armUpper',
  'armFore',
  'armUpperPro',
  'armForePro',
  'armSleeve',
  'armSleevePro',
  'armElbow',
  'armWrist',
  'armPalm',
  'armFinger',
  'crusher',
  'sorter',
  'robot',
  'excavator',
  'loaderBlade1',
  'loaderBlade2',
  'loaderBlade3',
  'crane',
  'workshop',
  'house',
  'home',
  'cot',
  'floodlight',
]

// Each rig carries its parent indices and bind transforms, so only the exporter
// depends on the construction order of the unnamed Three.js nodes.
const models = new Map()
function rig(root, names) {
  const nodes = []
  root.traverse((node) => nodes.push(node))
  assert.equal(nodes.length, names.length, 'Check rig layout: ' + names[0])
  models.set(
    names[0],
    nodes.map((node, i) => ({
      node,
      name: names[i],
      parent: i === 0 ? 255 : nodes.indexOf(node.parent),
    })),
  )
}
rig(makeHero().root, [
  'hero',
  'body',
  'leftLeg',
  'leftArm',
  'rightLeg',
  'rightArm',
  'grip',
  'shovel',
  'detector',
  'magnet',
  'cutter',
  'jacket',
  'pack',
  'head',
  'eyes',
  'headlamp',
])
rig(makeTruck().root, [
  'truck', 'cab', 'rearAxle', 'middleAxle', 'frontLeft', 'frontRight',
  'lift', 'garbage', 'bed', 'hinge',
])
rig(prop('loader'), ['loader', 'chassis', 'frontAxle', 'rearAxle', 'blade'])

// Ordinary props are already merged. Avoid creating an extra pivot for every
// loose object in the yard, and center tires at their axle for rolling.
function single(name, root) {
  assert.equal(root.children.length, 1)
  const node = root.children[0]
  assert(node.isMesh && node.children.length === 0)
  root.updateMatrixWorld(true)
  assert(node.matrixWorld.equals(node.matrix))
  models.set(name, [{ node, name, parent: 255 }])
}
for (let tier=1;tier<=4;tier++) single('trophy'+tier, trophy(tier))
single('grocer', grocer())
for (const [kind, width, depth] of [
  ['solar', 3.6, 2.3],
  ['charger', 1.9, 1.4],
  ['fuelStation', 3.6, 2.4],
  ['incinerator', 4.4, 3],
]) {
  const model = facility(kind)
  const { min, max } = model.children[0].geometry.boundingBox
  assert(min.y === 0 && max.y <= 4.4, 'Utility height: ' + kind)
  assert(Math.max(-min.x, max.x) <= width / 2 && Math.max(-min.z, max.z) <= depth / 2,
    'Utility exceeds yard footprint: ' + kind)
  single(kind, model)
}
for (const key of ['panelLight', 'chargeBar', 'firebox', 'steam']) single(key, powerDetail(key))
const ship = saucer()
single('saucer', ship.hull)
single('canopy', ship.glass)
const visitor = pilot()
// The seated pilot can turn inside the canopy. Check against the full
// ellipsoid in local coordinates before baking the three separate meshes.
const seat = visitor.children[0].geometry.attributes.position
for (let i=0; i<seat.count; ++i) {
  const radial = Math.hypot(seat.getX(i),seat.getZ(i)) / 1.226
  const height = (seat.getY(i)+.02) / 1.757
  assert(radial*radial+height*height<1, 'Pilot sticks through canopy')
}
single('pilot', visitor)
single('parcel', parcel())
single('trailer', makeTrailer())
single('gate', makeGate())
for (const level of [2, 3, 4]) {
  for (const kind of ['shovel', 'boots']) single(kind + level, makeEquipment(kind, level))
}
for (const kind of props) single(kind, prop(kind))
for (const kind of Object.keys(goods)) {
  const model = bale(kind)
  const { min, max } = model.children[0].geometry.boundingBox
  assert(min.y >= -0.02 && max.y < 1.35, 'Bale height: ' + kind)
  assert(Math.max(-min.x, max.x, -min.z, max.z) < 0.5, 'Bale clearance: ' + kind)
  single('bale' + kind, model)
}

// LDM1 (little endian). Names use a one-byte length for BinaryReader.ReadString.
// Each face costs 21 bytes: sRGB24 + 3 independent XYZ vertices in 1/4096 m.
let faces = 0
const chunks = [Buffer.from('LDM1'), Buffer.from([models.size])]
function label(name) {
  assert(/^[a-zA-Z][a-zA-Z0-9]{0,126}$/.test(name))
  chunks.push(Buffer.from([name.length]), Buffer.from(name))
}
const tint = new Color()
const points = [new Vector3(), new Vector3(), new Vector3()]
const edge = new Vector3(),
  normal = new Vector3(),
  sourceNormal = new Vector3()
const order = [0, 2, 1] // Reflect Z and reverse winding to keep face normals pointing out.
function meshData(geometry, kind) {
  assert.equal(geometry.index, null)
  const { position, color, normal: normals } = geometry.attributes
  assert.equal(position.count % 3, 0)
  assert.equal(position.count, color.count)
  const data = Buffer.alloc((position.count / 3) * 21)
  let offset = 0
  for (let i = 0; i < position.count; i += 3) {
    for (let j = 0; j < 3; j++) {
      const v = points[j].fromBufferAttribute(position, i + order[j])
      if (kind === 'tire') v.y -= 0.45
      v.z *= -1
      v.multiplyScalar(4096).round()
    }
    normal.subVectors(points[1], points[0]).cross(edge.subVectors(points[2], points[0]))
    if (!normal.lengthSq()) continue
    sourceNormal.fromBufferAttribute(normals, i)
    sourceNormal.z *= -1
    assert(normal.dot(sourceNormal) > 0, 'Invalid winding in ' + kind)
    tint.fromBufferAttribute(color, i)
    for (let j = i + 1; j < i + 3; j++) {
      assert(color.getX(j) === tint.r && color.getY(j) === tint.g && color.getZ(j) === tint.b)
    }
    data.writeUIntBE(tint.getHex(), offset, 3) // Three converts linear to sRGB.
    offset += 3
    for (const p of points) {
      offset = data.writeInt16LE(p.x, offset)
      offset = data.writeInt16LE(p.y, offset)
      offset = data.writeInt16LE(p.z, offset)
    }
  }
  return data.subarray(0, offset)
}
for (const [kind, nodes] of models) {
  label(kind)
  chunks.push(Buffer.from([nodes.length]))
  for (const { node, name, parent } of nodes) {
    label(name)
    const { position: p, quaternion: q, scale: s } = node
    const transform = Buffer.alloc(43)
    transform.writeUInt8(parent)
    const values = [p.x, p.y, -p.z, -q.x, -q.y, q.z, q.w, s.x, s.y, s.z]
    values.forEach((value, i) => transform.writeFloatLE(value, 1 + i * 4))
    const data = node.isMesh ? meshData(node.geometry, kind) : Buffer.alloc(0)
    const count = data.length / 21
    assert(count * 3 < 65536, 'Mesh needs 32-bit indices: ' + name)
    transform.writeUInt16LE(count, 41)
    chunks.push(transform, data)
    faces += count
  }
}
const binary = Buffer.concat(chunks)
if (process.argv.includes('--check')) assert(binary.equals(readFileSync(output)), 'Stale Models.bytes')
else writeFileSync(output, binary)
console.log('Models.bytes:', models.size, 'models,', faces, 'triangles,', binary.length, 'bytes')

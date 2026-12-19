// Render the same low-poly meshes used by export-models.mjs. This also works
// on a headless build host without a canvas, browser or WebGL context.
import { mkdirSync, writeFileSync } from 'node:fs'
import { crc32, deflateSync } from 'node:zlib'
import { Color, Vector3 } from 'three'
import { makeEquipment } from '../src/models.ts'
import { prop } from '../src/props.ts'

const out = new URL('../Unity/Assets/Resources/Icons/', import.meta.url)
const size = 192, samples = 3, width = size * samples
const views = {
  cart: { eye: [-1, .46, -.55], roll: 0 },
  shovel: { eye: [.31, .18, -1], roll: .72 },
  boots: { eye: [1, .39, .47], roll: 0 },
}

function project(kind, level) {
  const mesh = (kind === 'cart' ? prop(kind + level) : makeEquipment(kind, level)).children[0]
  const { position, color } = mesh.geometry.attributes
  const view = views[kind]
  const eye = new Vector3(...view.eye).normalize()
  const right = new Vector3(0, 1, 0).cross(eye).normalize().applyAxisAngle(eye, view.roll)
  const up = eye.clone().cross(right)
  const faces = []
  let left = Infinity, top = Infinity, bottom = -Infinity, far = -Infinity
  for (const foot of kind === 'boots' ? [-1, 1] : [0]) {
    for (let i = 0; i < position.count; i += 3) {
      const paint = new Color().fromBufferAttribute(color, i).getHex()
      const points = [0, 1, 2].map(j => {
        const p = new Vector3().fromBufferAttribute(position, i + j)
        if (foot) {
          // The boot mesh includes a whole leg. Shorten it to the cuff here.
          if (paint === 0x354965) p.y = -.36 + (p.y + .36) * .42
          if (paint === 0x5d7992) p.y += .09
          p.applyAxisAngle(new Vector3(0, 1, 0), foot * .12)
          p.x += foot * .203
          p.z -= foot * .125
        }
        const x = p.dot(right), y = -p.dot(up)
        left = Math.min(left, x)
        far = Math.max(far, x)
        top = Math.min(top, y)
        bottom = Math.max(bottom, y)
        return new Vector3(x, y, p.dot(eye))
      })
      faces.push({ points, paint })
    }
  }
  const scale = (width - 18 * samples) / Math.max(far - left, bottom - top)
  for (const { points } of faces) for (const p of points) {
    p.x = (p.x - (left + far) / 2) * scale + width / 2
    p.y = (p.y - (top + bottom) / 2) * scale + width / 2 - samples
    p.z *= scale
  }
  return faces
}

function render(faces) {
  const depth = new Float32Array(width * width).fill(-Infinity)
  const pixels = new Uint8ClampedArray(width * width * 3)
  for (const { points: [a, b, c], paint } of faces) {
    const u = b.clone().sub(a), v = c.clone().sub(a)
    const n = v.clone().cross(u)
    if (n.z <= 1e-8) continue
    const area = n.z
    n.normalize()
    // Broad warm key from the upper left, cool bounce on the shaded edges.
    const key = Math.max(0, -.48 * n.x - .74 * n.y + .50 * n.z)
    const rim = Math.max(0, .88 * n.x - .42 * n.y - .22 * n.z)
    const light = .63 + .47 * key + .11 * n.z
    const r = (paint >> 16) * light + 15 * rim + 9 * key ** 6
    const g = ((paint >> 8) & 255) * light + 28 * rim + 7 * key ** 6
    const b0 = (paint & 255) * light + 38 * rim + 5
    const x0 = Math.floor(Math.min(a.x, b.x, c.x)), x1 = Math.ceil(Math.max(a.x, b.x, c.x))
    const y0 = Math.floor(Math.min(a.y, b.y, c.y)), y1 = Math.ceil(Math.max(a.y, b.y, c.y))
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
      const px = x + .5 - a.x, py = y + .5 - a.y
      const s = (v.x * py - v.y * px) / area, t = (u.y * px - u.x * py) / area
      if (s < -1e-6 || t < -1e-6 || s + t > 1.000001) continue
      const z = a.z + s * u.z + t * v.z
      const i = y * width + x
      if (z <= depth[i]) continue
      depth[i] = z
      pixels[3 * i] = r
      pixels[3 * i + 1] = g
      pixels[3 * i + 2] = b0
    }
  }
  return finish(depth, pixels)
}

function finish(depth, pixels) {
  // Downsample in premultiplied alpha. A slim cream contour separates rubber
  // and iron from the dark background even on a small touch screen.
  const offsets = []
  for (let y = -3; y <= 3; y++) for (let x = -3; x <= 3; x++)
    if (x * x + y * y <= 9) offsets.push((x + width * y) * samples)
  const rows = Buffer.alloc(size * (1 + size * 4))
  let p = 0
  for (let y = 0; y < size; y++) {
    p++ // unfiltered PNG scanline
    for (let x = 0; x < size; x++) {
      let r = 0, g = 0, b = 0, alpha = 0
      for (let dy = 0; dy < samples; dy++) for (let dx = 0; dx < samples; dx++) {
        const i = (y * samples + dy) * width + x * samples + dx
        if (depth[i] > -Infinity) {
          const occlusion = Math.max(depth[i - samples], depth[i - samples * width]) - depth[i]
          const shade = occlusion > 5 * samples ? .78 : 1
          r += pixels[i * 3] * shade
          g += pixels[i * 3 + 1] * shade
          b += pixels[i * 3 + 2] * shade
          alpha++
        } else if (offsets.some(d => depth[i + d] > -Infinity)) {
          r += 255 * .91
          g += 240 * .91
          b += 203 * .91
          alpha += .91
        }
      }
      if (alpha) {
        rows[p] = Math.round(r / alpha)
        rows[p + 1] = Math.round(g / alpha)
        rows[p + 2] = Math.round(b / alpha)
        rows[p + 3] = Math.round(255 * alpha / (samples * samples))
      }
      p += 4
    }
  }
  return rows
}

function chunk(name, data) {
  const bytes = Buffer.alloc(data.length + 12)
  bytes.writeUInt32BE(data.length)
  bytes.write(name, 4)
  data.copy(bytes, 8)
  bytes.writeUInt32BE(crc32(bytes.subarray(4, -4)), bytes.length - 4)
  return bytes
}

function png(rows) {
  const header = Buffer.alloc(13)
  header.writeUInt32BE(size)
  header.writeUInt32BE(size, 4)
  header[8] = 8
  header[9] = 6 // RGBA
  return Buffer.concat([
    Buffer.from('89504e470d0a1a0a', 'hex'), chunk('IHDR', header),
    chunk('IDAT', deflateSync(rows, { level: 9 })), chunk('IEND', Buffer.alloc(0)),
  ])
}

mkdirSync(out, { recursive: true })
for (const kind of Object.keys(views)) for (const level of [2, 3, 4])
  writeFileSync(new URL(kind + level + '.png', out), png(render(project(kind, level))))

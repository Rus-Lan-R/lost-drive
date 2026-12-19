import type * as THREE from 'three'
import { Parts } from './props.ts'

const ink = 0x203247, silver = 0xc5e1eb, gold = 0xffcb48
const sides = [-1, 1]

// One mesh per outgoing material. Keep the pivot at the belt contact point
// so the same mesh also rotates about the foot of the load during discharge.
export function bale(kind: string): THREE.Group {
  const m = new Parts()
  switch (kind) {
    case 'can':
      for (const x of [-0.188, 0.188]) {
        for (const z of [-0.188, 0.188]) {
          for (const y of [0, 0.286]) {
            m.drum(x, y + 0.135, z, 0.186, 0.27, x * z > 0 ? 0xe53532 : 0xff6951, 'y', 8)
            m.drum(x, y + 0.267, z, 0.177, 0.038, silver, 'y', 8)
          }
          m.box(x, 0.578, z + 0.04, 0.079, 0.016, 0.105, ink)
        }
      }
      for (const s of sides) {
        m.box(0, 0.28, s * 0.37, 0.767, 0.08, 0.024, 0xffe6b2)
        m.box(s * 0.37, 0.28, 0, 0.024, 0.08, 0.767, 0xffe6b2)
      }
      break
    case 'bottle':
      m.box(0, 0.14, 0, 0.8, 0.28, 0.8, 0x105376)
      m.box(0, 0.265, 0, 0.84, 0.07, 0.84, 0x00bbbf)
      for (const x of [-0.186, 0.186]) {
        for (const z of [-0.186, 0.186]) {
          m.drum(x, 0.383, z, 0.165, 0.185, 0x11989c, 'y', 8)
          m.drum(x, 0.533, z, 0.165, 0.115, 0x34e0ce, 'y', 8, 0.079)
          m.drum(x, 0.635, z, 0.078, 0.09, 0x127e8c, 'y', 8)
          m.drum(x, 0.697, z, 0.097, 0.055, gold, 'y', 8)
        }
      }
      break
    case 'iron':
      // A staggered stack of I-beams with a pair of ratchet straps.
      for (let i = 0; i < 5; i++) {
        const x = (i < 3 ? i - 1 : i - 3.5) * 0.265
        const y = i < 3 ? 0 : 0.282
        m.box(x, y + 0.14, 0, 0.088, 0.22, 0.81, 0x34638a)
        m.box(x, y + 0.026, 0, 0.246, 0.052, 0.81, 0x5485b8)
        m.box(x, y + 0.25, 0, 0.246, 0.06, 0.81, 0x91ccf5)
      }
      for (const z of [-0.226, 0.226]) {
        m.box(0, 0.561, z, 0.55, 0.038, 0.066, gold)
        for (const s of sides) m.beam([s * 0.255, 0.547, z], [s * 0.399, 0.021, z], 0.055, gold)
      }
      break
    case 'wire':
      for (let i = 0; i < 5; i++) {
        m.ring(0, 0.065 + i * 0.114, 0, 0.33, 0.075, i % 2 ? 0xcf561b : 0xff8839, 'y')
      }
      for (const s of sides) {
        m.box(0.33 * s, 0.292, 0, 0.183, 0.584, 0.108, ink)
        m.box(0, 0.292, 0.33 * s, 0.108, 0.584, 0.183, ink)
      }
      break
    case 'board':
      m.box(0, 0.249, 0, 0.73, 0.498, 0.675, 0x115449)
      for (let i = 0; i < 5; i++) m.box(0, 0.027 + i * 0.119, 0, 0.804, 0.054, 0.742, 0x20c77c)
      m.box(-0.068, 0.564, -0.026, 0.349, 0.069, 0.319, ink)
      m.box(-0.068, 0.605, -0.026, 0.207, 0.02, 0.187, 0x486371)
      for (let i = -3; i <= 3; i++) m.box(i * 0.093, 0.51, 0.322, 0.061, 0.07, 0.133, gold)
      for (const z of [-0.193, 0, 0.193]) m.drum(0.269, 0.602, z, 0.076, 0.15, silver, 'y', 8)
      break
    case 'rare':
      for (let i = 0; i < 3; i++) {
        const y = 0.187 * i
        for (const x of [-0.199, 0.199]) {
          m.hull(x, 0, [[y, 0.38, 0.789], [y + 0.174, 0.311, 0.716]], 0xf19b17, 0.034)
          m.box(x, y + 0.18, 0, 0.299, 0.014, 0.68, 0xffdc52)
        }
      }
      for (const z of [-0.218, 0.218]) {
        m.box(0, 0.285, z, 0.789, 0.57, 0.078, 0x673c76)
        m.box(0, 0.581, z, 0.122, 0.03, 0.105, 0xfff1ac)
      }
      break
    default:
      throw new Error('Unknown bale material: ' + kind)
  }
  return m.bake('bale' + kind, 'origin')
}

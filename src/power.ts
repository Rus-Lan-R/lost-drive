import { Parts } from './props.ts'

// Static utility buildings share the same metre scale and +Z front as the yard.
// Moving pieces use local pivots for the short status animations in PowerView.
const ink = 0x182338, iron = 0x394859, steel = 0x8997a6, silver = 0xc6dce3
const deep = 0x155463, teal = 0x13928e, mint = 0x49dec9, green = 0x8afa8c
const gold = 0xffc432, orange = 0xff7b21, cream = 0xfff4d8, red = 0xe34029
const sides = [-1, 1]

function foundation(m: Parts, width: number, depth: number) {
  m.hull(0, 0, [[0, width, depth], [0.12, width, depth], [0.18, width - 0.1, depth - 0.1]], steel, 0.17)
  m.hull(0, 0, [[0.175, width - 0.19, depth - 0.19], [0.21, width - 0.19, depth - 0.19]], iron)
}

function cable(m: Parts, x: number, y: number, z: number, color: number) {
  // Slack loop and a plugged-in pistol grip.
  const arc = [[0, -0.18], [0.15, -0.35], [0.16, -0.75], [0.23, -0.86],
    [0.37, -0.86], [0.46, -0.75], [0.46, -0.04], [0.35, 0.14], [0.27, 0.19]]
  for (let i = 1; i < arc.length; i++) {
    const a = arc[i-1], b = arc[i]
    m.beam([x + a[0], y + a[1], z], [x + b[0], y + b[1], z], 0.075, ink)
  }
  m.drum(x + 0.027, y - 0.18, z, 0.085, 0.08, steel, 'x', 8)
  m.box(x + 0.064, y + 0.24, z, 0.21, 0.092, 0.115, steel)
  m.box(x + 0.22, y + 0.225, z, 0.19, 0.14, 0.16, color, 0, 0, -0.29)
  m.box(x + 0.29, y + 0.066, z, 0.094, 0.32, 0.144, color, 0, 0, -0.28)
}

// Two separate cell arrays canted toward the sun. Translate details in the
// rack's reference plane so each row stays coplanar, including the rails.
function solar(m: Parts) {
  const angle = 0.49
  function panel(x: number, y: number, z: number, w: number, h: number, d: number, paint: number) {
    const c = Math.cos(angle), s = Math.sin(angle)
    m.box(x, 1.066 + y*c - z*s, -0.087 + y*s + z*c, w, h, d, paint, angle)
  }
  for (const side of sides) {
    const x = side * 1.03
    m.hull(x, 0, [[0, 0.56, 2.08], [0.16, 0.48, 1.99]], steel)
    m.box(x, 0.65, -0.67, 0.16, 1.16, 0.16, iron)
    m.box(x, 0.334, 0.68, 0.16, 0.426, 0.16, iron)
    m.beam([x, 0.17, 0.68], [x, 1.13, -0.67], 0.106, teal)
    panel(x, -0.102, 0, 0.174, 0.124, 2.202, deep)
    const center = side * 0.891
    panel(center, 0, 0, 1.737, 0.135, 2.258, iron)
    panel(center, 0.067, 0, 1.749, 0.073, 2.264, silver)
    panel(center, 0.108, 0, 1.64, 0.026, 2.149, 0x6ebdd7)
    for (let i = -1; i <= 1; i++) {
      for (let j = -2; j <= 2; j++) {
        const blue = i + j === -side ? 0x3277c5 : (j === 0 ? 0x143e89 : 0x1d4c96)
        panel(center + i*0.54, 0.125, j*0.427, 0.509, 0.025, 0.399, blue)
      }
    }
    m.beam([0.22 * side, 0.36, 0.811], [0.78 * side, 0.37, 0.784], 0.07, orange)
    m.beam([0.78 * side, 0.37, 0.784], [x, 0.536, 0.784], 0.07, orange)
  }
  m.box(0, 0.36, 0.732, 0.754, 0.524, 0.344, deep)
  m.box(0, 0.373, 0.93, 0.647, 0.392, 0.115, teal)
  m.box(0, 0.377, 0.997, 0.519, 0.195, 0.057, ink)
}

function charger(m: Parts) {
  foundation(m, 1.888, 1.375)
  const x = -0.175
  m.hull(x, -0.073, [[0.2, 1.165, 0.895], [0.39, 1.089, 0.814]], deep, 0.14)
  m.hull(x, -0.073, [[0.38, 0.912, 0.733], [1.836, 0.972, 0.733],
    [1.986, 0.839, 0.589, 0.012]], cream, 0.145)
  m.box(x, 1.047, 0.301, 0.654, 1.243, 0.097, teal)
  m.box(x, 0.723, 0.346, 0.52, 0.31, 0.07, deep)
  for (let a = 0; a < 3; a++) m.box(x, 0.632 + a*0.087, 0.396, 0.4, 0.038, 0.057, ink)
  m.box(x, 1.165, 0.329, 0.882, 0.471, 0.14, ink)
  m.box(x - 0.024, 1.18, 0.406, 0.629, 0.277, 0.038, silver)
  m.box(x + 0.306, 1.18, 0.405, 0.073, 0.11, 0.025, silver)
  m.box(x - 0.024, 1.18, 0.432, 0.549, 0.197, 0.035, ink)
  // A raised bolt on an angled black enamel badge.
  m.box(x, 1.731, 0.027, 0.986, 0.75, 0.425, deep, -0.63)
  m.box(x, 1.767, 0.094, 0.902, 0.703, 0.44, mint, -0.63)
  m.box(x, 1.818, 0.164, 0.812, 0.608, 0.337, ink, -0.63)
  m.hull(x, 0.322, [[1.884, 0.379, 0.046, 0.04], [1.978, 0.379, 0.046, -0.03]], gold, 0.004)
  m.hull(x, 0.322, [[1.948, 0.177, 0.045, 0, -0.078], [2.126, 0.183, 0.045, -0.146, 0.087]], gold, 0.004)
  m.hull(x, 0.322, [[1.721, 0.024, 0.045, 0.156, -0.116], [1.92, 0.214, 0.045, 0.022, 0.071]], gold, 0.004)
  cable(m, 0.293, 1.271, 0.058, teal)
  for (const side of sides) {
    m.drum(side * 0.753, 0.408, 0.438, 0.085, 0.413, gold, 'y', 8)
    m.drum(side * 0.753, 0.471, 0.438, 0.087, 0.078, ink, 'y', 8)
  }
}

function fuelStation(m: Parts) {
  foundation(m, 3.56, 2.34)
  for (const s of sides) {
    m.box(s*1.314, 1.256, -0.787, 0.215, 2.254, 0.215, deep)
    m.box(s*1.314, 0.509, -0.787, 0.341, 0.606, 0.341, gold)
    for (const z of [0.089, 0.764]) {
      m.drum(s*1.401, 0.464, z, 0.093, 0.535, gold, 'y', 8)
      m.drum(s*1.401, 0.563, z, 0.096, 0.114, ink, 'y', 8)
    }
  }
  // Two pumps and coiled hoses beneath the cream-striped awning.
  for (const x of [-0.804, 0.397]) {
    m.hull(x, 0.355, [[0.21, 0.768, 0.781], [0.38, 0.675, 0.662]], ink)
    m.box(x, 0.695, 0.354, 0.598, 0.726, 0.531, red)
    m.box(x, 0.732, 0.625, 0.339, 0.303, 0.027, cream)
    m.box(x, 0.732, 0.643, 0.108, 0.253, 0.027, orange, 0, 0, -0.561)
    m.box(x, 1.271, 0.354, 0.707, 0.569, 0.629, cream)
    m.box(x, 1.312, 0.677, 0.594, 0.295, 0.034, ink)
    for (const i of [-1, 0, 1]) m.box(x + i*0.14, 1.32, 0.701, 0.101, 0.145, 0.025, mint)
    m.box(x, 1.607, 0.352, 0.743, 0.14, 0.66, red)
    cable(m, x + 0.341, 1.142, 0.506, gold)
  }
  m.hull(0, -0.511, [[2.283, 3.286, 1.151], [2.419, 3.585, 1.363]], deep, 0.162)
  m.hull(0, -0.511, [[2.416, 3.596, 1.366], [2.604, 3.596, 1.366]], cream, 0.168)
  m.hull(0, -0.511, [[2.598, 3.59, 1.36], [2.692, 3.47, 1.28]], red, 0.164)
  for (const x of [-1.289, -0.98, 0.98, 1.289]) m.box(x, 2.694, -0.51, 0.123, 0.017, 1.239, 0xfc6141)
  // Fuel drop, embossed on the centre of the canopy.
  m.drum(0, 2.712, -0.492, 0.629, 0.11, cream, 'y', 16)
  m.drum(0, 2.772, -0.492, 0.524, 0.066, red, 'y', 16)
  m.drum(0, 2.834, -0.375, 0.266, 0.103, gold)
  m.drum(0, 2.837, -0.546, 0.203, 0.102, gold)
  m.drum(0, 2.84, -0.696, 0.126, 0.105, gold)
  m.box(0, 2.84, -0.792, 0.138, 0.107, 0.162, gold, 0, 0.716)
  m.box(-0.135, 2.902, -0.333, 0.081, 0.046, 0.142, cream, 0, -0.344)
}

function incinerator(m: Parts) {
  foundation(m, 4.377, 2.934)
  // Main firebox with a louvered top and a barred furnace door.
  m.hull(0.506, 0, [[0.208, 2.763, 2.41], [0.583, 2.629, 2.291]], deep, 0.175)
  m.hull(0.506, -0.013, [[0.583, 2.578, 2.217], [2.098, 2.578, 2.217],
    [2.337, 2.326, 2.051]], teal, 0.184)
  m.box(0.403, 1.216, 1.119, 1.735, 1.1, 0.176, iron)
  m.box(0.403, 1.197, 1.228, 1.469, 0.848, 0.114, ink)
  for (let i = -2; i <= 2; i++) m.box(0.403 + i*0.247, 1.19, 1.328, 0.072, 0.816, 0.044, steel)
  for (const y of [0.755, 1.64]) m.box(0.403, y, 1.268, 1.686, 0.105, 0.203, orange)
  for (const x of [-0.493, 1.434]) m.box(x, 1.373, 1.149, 0.163, 1.62, 0.146, deep)
  m.box(0.44, 1.982, 1.101, 1.541, 0.218, 0.082, gold)
  for (let i = 0; i < 5; i++) m.box(-0.19 + i*0.31, 1.982, 1.148, 0.162, 0.221, 0.034, ink, 0, 0, -0.38)
  m.box(0.006, 2.359, -0.292, 0.909, 0.145, 1.246, deep)
  for (let i = 0; i < 5; i++) m.box(0.006, 2.451, -0.736 + 0.224*i, 0.75, 0.058, 0.123, steel, 0.27)
  for (const i of [-1, 1]) {
    const x = 0.442 + 0.883*i
    m.beam([x, 2.251, 0.662], [x, 2.615, 0.662], 0.095, gold)
    m.beam([x, 2.615, 0.662], [x, 2.615, 0.919], 0.095, gold)
  }
  m.beam([-0.44, 2.615, 0.919], [1.325, 2.615, 0.919], 0.098, gold)
  // Flared loading hopper and a few scraps of cardboard and metal in the throat.
  m.box(-1.251, 0.628, 0, 1.216, 0.776, 1.498, steel)
  m.hull(-1.334, 0.123, [[0.795, 0.792, 1.072], [1.807, 1.481, 2.208]], orange)
  m.hull(-1.334, 0.123, [[1.8, 1.564, 2.305], [1.962, 1.564, 2.305]], gold)
  m.hull(-1.334, 0.123, [[1.944, 1.334, 2.076], [1.974, 1.275, 2.016]], ink)
  for (let i=0; i<6; i++) {
    const paint = [0x8d4933, 0x446079, 0xbf9259, 0x30323b, steel, 0xa67947][i]
    m.box(-1.334 + 0.185*Math.cos(i*3), 1.986, -0.596 + i*0.29,
      0.566, 0.302, 0.324, paint, 0.18, i * 0.758, i*0.83)
  }
  // Water circuit and striped stack. The mouth at y=4.39 is the steam origin.
  for (const z of [-0.533, 0.197, 0.775]) {
    m.drum(1.878, 1.142, z, 0.154, 1.721, orange, 'y', 8)
    for (const y of [0.568, 1.743]) m.drum(1.878, y, z, 0.188, 0.146, iron, 'y', 8)
    m.drum(1.796, 2.009, z, 0.147, 0.441, orange, 'x', 8)
  }
  const x = 1.084, z = -0.417
  m.drum(x, 2.469, z, 0.566, 0.433, iron, 'y', 12, 0.46)
  for (let i=0; i<4; i++) m.drum(x, 2.866 + i*0.41, z, 0.417-i*0.033, 0.41,
    i%2 ? red : cream, 'y', 12, 0.384-i*0.033)
  m.drum(x, 4.311, z, 0.395, 0.149, steel)
  m.drum(x, 4.39, z, 0.304, 0.019, ink)
}

export const utilities = { solar, charger, fuelStation, incinerator }

export function facility(kind: keyof typeof utilities) {
  const m = new Parts()
  utilities[kind](m)
  return m.bake(kind, 'origin')
}

// All active-state overlays share the building pivot except the steam particle.
export function powerDetail(kind: string) {
  const m = new Parts()
  switch (kind) {
    case 'panelLight':
      m.box(0, 0.377, 1.029, 0.391, 0.093, 0.026, green)
      break
    case 'chargeBar':
      for (const i of [-1, 0, 1]) m.box(-0.199 + i*0.181, 1.18, 0.451, 0.139, 0.145, 0.024, green)
      break
    case 'firebox':
      m.box(0.403, 1.197, 1.294, 1.419, 0.719, 0.016, 0xff5021)
      for (const i of [-1, 0, 1]) {
        m.box(0.403 + i*0.42, 1.058, 1.304, 0.256, 0.361, 0.011, gold, 0, 0, 0.42)
        m.box(0.488 + i*0.42, 1.182, 1.305, 0.164, 0.425, 0.012, gold, 0, 0, -0.422)
      }
      break
    case 'steam':
      m.hull(0, 0, [[-0.64, 0.8, 0.9], [0.014, 1.93, 1.81], [0.56, 1.37, 1.43],
        [0.72, 0.61, 0.79]], 0xe3ecea, 0.476)
      break
    default:
      throw new Error('Unknown utility detail: ' + kind)
  }
  return m.bake(kind, 'origin')
}

// Render isolated shop cutouts. Broad facets and an outer keyline keep the
// small dark parts (hoses, rails and feet) visible against the yard HUD.
import { Resvg } from '@resvg/resvg-js'
import assert from 'node:assert/strict'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { createHash } from 'node:crypto'

const ink = '#122c34', rubber = '#26384a', slate = '#526e84', steel = '#8caebe'
const silver = '#d6e9e9', white = '#fffef2', cream = '#fff2c8'
const orange = '#eb7619', amber = '#ffb82b', gold = '#ffe468', red = '#f54233'
const teal = '#16b6a4', pine = '#126977', mint = '#7dffe1'
const path = (d, fill, edge = ink) => `<path d="${d}" fill="${fill}" stroke="${edge}"/>`
const facet = (d, fill) => path(d, fill, 'none')
const line = (d, paint = ink, width = 4) =>
  `<path d="${d}" fill="none" stroke="${paint}" stroke-width="${width}"/>`
const pipe = (d, paint, width) => line(d, ink, width + 8) + line(d, paint, width)
const box = (x, y, w, h, r, paint, edge = ink) =>
  `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${paint}" stroke="${edge}"/>`
const disk = (x, y, r, paint, edge = ink) =>
  `<circle cx="${x}" cy="${y}" r="${r}" fill="${paint}" stroke="${edge}"/>`
const repeat = (count, fn) => Array.from({ length: count }, (_, i) => fn(i)).join('')
const group = (transform, ...items) => `<g transform="${transform}">${items.join('')}</g>`

const solar = [
  group('translate(53 53)',
    repeat(12, i => group(`rotate(${30 * i})`, pipe('M0 -44V-38', amber, 6))),
    disk(0, 0, 29, amber),
    facet('M-25 7Q0 23 19 -18A26 26 0 0 1 -25 7', orange),
    disk(-4, -4, 19, gold, 'none'), line('M-19 -6Q-15 -18 -4 -19', white, 5)),
  path('M52 151L111 142L144 152V164L89 176L52 164Z', slate),
  path('M52 151L111 142L144 152L89 163Z', silver),
  line('M94 168L135 159', steel, 3),
  path('M85 102L113 103V151L101 156L85 153Z', steel),
  facet('M101 125L111 123V149L101 153Z', slate),
  line('M91 129V148', white, 4),
  // The four corners of the tilted panel correspond to (0,0), (120,0),
  // (120,90), (0,90) under the same transform as the cells below.
  path('M12 116L65 42L180 63V76L126 151L12 129Z', slate),
  line('M19 125L119 144', steel, 4),
  path('M12 116L65 42L180 63L126 137Z', silver),
  line('M19 113L67 47L153 63', white, 4),
  group('matrix(.95 .175 -.59 .82 65 42)',
    box(8, 8, 104, 74, 2, '#203f86'),
    facet('M10 10H100L70 80H10Z', '#2361ae'),
    facet('M10 10H56L39 80H10ZM68 10H80L62 80H50Z', '#388ed8'),
    line('M34 9V81M60 9V81M86 9V81M9 33H111M9 57H111', '#9cefff', 2.8),
    line('M10 11H109', '#73cdff', 3)),
  facet('M138 41L142 53L154 57L142 61L138 73L134 61L122 57L134 53Z', white),
].join('')

const foot = [
  path('M18 151L41 143H119L130 153V169L118 177H18Z', slate),
  box(18, 151, 100, 26, 4, steel),
  facet('M21 164H115V174H21Z', slate), line('M24 158H110', silver, 4),
].join('')
const cable = 'M107 112C128 111 122 160 151 160Q170 160 170 137V98'
const charger = [
  pipe(cable, slate, 10),
  line('M141 154Q163 166 166 141', steel, 2.8),
  foot,
  path('M46 19H97Q122 19 122 41V148L106 156H47Z', pine),
  box(26, 19, 81, 137, 16, teal),
  facet('M29 117L104 94V142Q104 153 92 153H41Q29 153 29 139Z', pine),
  line('M33 68V40Q33 26 46 26H85', mint, 5),
  box(34, 34, 65, 87, 12, silver),
  box(40, 40, 53, 75, 8, ink),
  facet('M43 48Q43 43 48 43H86L43 93Z', '#254964'),
  facet('M68 48H86L69 73H87L51 108L59 82H45Z', gold),
  facet('M59 100L76 77H82Z', amber),
  line('M51 78L69 52H77', white, 3),
  line('M43 136H90', ink, 13),
  repeat(3, i => line(`M${43 + i * 15} 136h8`, mint, 7)),
  // An oversized two-prong plug reads separately from the fuel nozzle.
  group('translate(155 71) rotate(-23)',
    pipe('M-11 -12V-36M11 -12V-36', silver, 7),
    box(-9, 15, 18, 21, 4, pine),
    path('M-21 -9H21V6Q21 23 0 23Q-21 23 -21 6Z', teal),
    line('M-13 0V6Q-12 15 -3 15', mint, 4),
    box(-25, -15, 50, 12, 4, silver), line('M-19 -10H12', white, 3)),
].join('')

const fuelStation = [
  pipe('M104 114C137 110 116 163 151 163Q171 163 171 137L164 90', slate, 10),
  line('M142 157Q163 167 168 142', steel, 3),
  foot,
  path('M45 21H99Q123 21 123 42V148L106 156H45Z', '#ac3231'),
  box(25, 21, 82, 135, 12, red),
  facet('M28 116L104 83V146L98 153H33L28 145Z', '#cd2931'),
  line('M32 67V41Q32 28 44 28H92', '#ffae66', 5),
  box(35, 39, 62, 40, 7, cream),
  path('M44 67A22 22 0 0 1 88 67Z', rubber),
  line('M51 61Q59 44 76 54', mint, 4),
  line('M66 66L80 53', '#ff753a', 4),
  disk(66, 66, 4, gold, 'none'),
  path('M25 84H107V96H25Z', amber),
  facet('M30 87H100V90H30Z', cream),
  path('M66 103Q83 122 83 131A17 17 0 0 1 49 131Q49 122 66 103Z', gold),
  line('M56 132Q57 138 63 139', white, 4),
  group('translate(157 72) rotate(-10)',
    pipe('M-2 -9L-8 -30L-28 -45', steel, 10),
    line('M-26 -47L-10 -35', white, 3),
    box(-7, 20, 15, 22, 3, steel),
    path('M-13 -20H8L15 -10V26H1L-2 -3H-13Z', red),
    line('M-6 -15H5L9 -8', '#ffb975', 4),
    line('M-12 -4L-15 14L-12 21H3', ink, 7),
    line('M-7 0L-9 10', silver, 4),
    line('M-5 34H5', ink, 3)),
].join('')

const incinerator = [
  path('M107 38C96 35 98 23 109 21C114 8 129 7 137 16C153 12 158 24 148 30Q141 37 124 35L119 42Z', silver),
  line('M112 24Q117 13 128 17', white, 4),
  path('M98 42H130L140 123H87Z', '#c83b30'),
  facet('M101 45H119L123 121H90Z', '#ff6942'),
  path('M95 65H133L136 84H93Z', silver), facet('M98 68H119L120 81H96Z', white),
  box(92, 38, 44, 13, 3, slate), line('M99 44H119', silver, 4),
  path('M124 91L151 77L174 87V153L142 164L124 154Z', pine),
  path('M125 87L150 73L177 84V96L148 105L125 97Z', teal),
  line('M142 82L152 78L172 86', mint, 3),
  repeat(3, i => line(`M153 ${114 + i * 12}l13 -5`, mint, 4)),
  path('M17 116L46 104L145 136V159L119 173H17Z', slate),
  box(17, 121, 103, 52, 3, steel),
  path('M26 98L51 81H122L143 100V146L119 159H26Z', orange),
  box(24, 91, 96, 68, 5, amber),
  path('M18 89L47 74H82L98 86H122V103H18Z', '#ffce4a'),
  line('M29 90L49 80H78', cream, 4),
  box(36, 104, 71, 49, 7, rubber),
  box(43, 108, 57, 42, 4, '#772f2a', 'none'),
  // The fire breaks the rim of the open firebox.
  path('M58 149Q38 136 54 110Q56 121 64 122C60 103 79 98 72 83Q96 100 85 118L95 110Q107 135 87 149Z', '#ff5a22'),
  facet('M63 147Q48 137 59 122Q66 133 71 121L78 104Q88 123 79 131L92 123Q97 139 84 147Z', gold),
  facet('M69 147Q62 140 74 129Q76 139 82 137Q84 144 79 147Z', white),
  path('M24 153H119V166H24Z', gold),
  repeat(4, i => facet(`M${37 + i * 22} 155h11l-7 9H${30 + i * 22}Z`, rubber)),
  disk(31, 96, 3, ink, 'none'), disk(109, 96, 3, ink, 'none'),
].join('')

const folder = new URL('../Unity/Assets/Resources/Icons/', import.meta.url)
const meta = readFileSync(new URL('radar.png.meta', folder), 'utf8')
const check = process.argv.includes('--check')
for (const [id, content] of Object.entries({ solar, charger, fuelStation, incinerator })) {
  const art = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 192 192" width="256" height="256" fill="none" stroke-width="4.5" stroke-linecap="round" stroke-linejoin="round">${content}</svg>`
  const image = new Resvg(art, { font: { loadSystemFonts: false } }).render()
  const png = image.asPng()
  const file = new URL(id + '.png', folder)
  const settings = new URL(id + '.png.meta', folder)
  const guid = createHash('sha256').update('lost-drive/power-icons/' + id).digest('hex').slice(0, 32)
  if (check) {
    assert(png.equals(readFileSync(file)), `Stale icon ${id}`)
    assert(readFileSync(settings, 'utf8').includes('guid: ' + guid), `Unexpected GUID for ${id}`)
  } else {
    writeFileSync(file, png)
    if (!existsSync(settings)) writeFileSync(settings, meta.replace(/^guid: .+$/m, 'guid: ' + guid))
  }
}
console.log('Power icons: 4 cutouts at 256px')

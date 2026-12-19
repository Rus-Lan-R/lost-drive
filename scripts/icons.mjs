import { Resvg } from '@resvg/resvg-js'
import { writeFileSync, mkdirSync } from 'node:fs'
import { icon, iconNames } from '../src/icons.ts'
const dir = 'Unity/Assets/Resources/Icons'
mkdirSync(dir, { recursive: true })
for (const id of iconNames) {
  const svg = icon(id).replace('<svg ', '<svg xmlns="http://www.w3.org/2000/svg" width="96" height="96" stroke="#fff4da" stroke-width="1.9" stroke-linejoin="round" stroke-linecap="round" fill="none" ').replaceAll('currentColor','#fff4da')
  writeFileSync(dir + '/' + id + '.png', new Resvg(svg,{font:{loadSystemFonts:false}}).render().asPng())
}

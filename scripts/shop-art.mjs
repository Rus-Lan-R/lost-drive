// One atlas for the entire catalogue. The first 40 slots follow Catalog.upgrades,
// with a slot for the starting shovel. The bottom rows hold the shop furniture.
import assert from 'node:assert/strict'
import {readFileSync, writeFileSync} from 'node:fs'
import {Resvg} from '@resvg/resvg-js'
import {upgrades} from '../src/catalog.ts'
import {gearArt} from '../src/shop-gear.ts'
import {machineArt} from '../src/shop-machines.ts'
import {yardArt} from '../src/shop-yard.ts'
import {keeper, symbols} from '../src/shop-sign.ts'

const items = {...gearArt, ...machineArt, ...yardArt}
const ids = [...upgrades.filter(u => u[1] !== 6).map(u => u[0]), 'shovel']
assert.deepEqual(Object.keys(items).sort(), [...ids].sort(), 'Check shop art against the catalogue')
assert(ids.length <= 39)
const cells = []
function png(content, width, height, viewBox) {
  return new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${viewBox}" fill="none" stroke-linecap="round" stroke-linejoin="round">${content}</svg>`).render().asPng()
}
function add(slot,content,w=240,h=200,view='192 160'){
  const x = (slot % 8)*256 + 8, y = Math.floor(slot/8)*256 + 8
  const [vw,vh]=view.split(' ').map(Number)
  const art=content.replaceAll('id="',`id="s${slot}-`).replaceAll('url(#',`url(#s${slot}-`)
  cells.push(`<g transform="translate(${x} ${y}) scale(${w/vw} ${h/vh})">${art}</g>`)
}
ids.forEach((id,i)=>add(i,`<g stroke="#122c34" stroke-width="3.8">${items[id]}</g>`))
add(39,keeper)
symbols.forEach((d,i)=>add(40+i,`<g stroke="white" stroke-width="2.2">${d}</g>`,128,128,'24 24'))
add(46,`<path d="M12 7h.01M12 11V17" stroke="white" stroke-width="2.6"/><circle cx="12" cy="12" r="10" stroke="white" stroke-width="2"/>`,96,96,'24 24')
add(47,`<path d="M15 5L8 12L15 19" stroke="white" stroke-width="3.4"/>`,96,96,'24 24')

function plate(light, shade) {
  const dots=[]
  for(let i=0;i<12;i++)for(let j=0;j<9;j++){
    const size=3.7-(i+j)*.25
    if(size>.65)dots.push(`<circle cx="${470-i*15}" cy="${26+j*14}" r="${size}"/>`)
  }
  return `<defs>
   <radialGradient id="spot" cx=".5" cy=".46" r=".66">
     <stop stop-color="${light}"/><stop offset="1" stop-color="${shade}"/>
   </radialGradient>
   <linearGradient id="floor" x2="0" y2="1"><stop stop-color="#142d33" stop-opacity="0"/><stop offset="1" stop-color="#142d33"/></linearGradient>
   <radialGradient id="shadow"><stop stop-color="#031c26" stop-opacity=".77"/><stop offset="1" stop-color="#041c24" stop-opacity="0"/></radialGradient>
  </defs>
  <path d="M0 240V27Q0 0 27 0H469Q496 0 496 27V240Z" fill="url(#spot)"/>
  <path d="M0 174L131 0H189L12 235H0ZM34 240L214 0H228L48 240Z" fill="#ddffff" opacity=".052"/>
  <g fill="#dcffff" opacity=".11">${dots.join('')}</g>
  <path d="M0 137H496V240H0Z" fill="url(#floor)"/>
  <ellipse cx="248" cy="212" rx="138" ry="22" fill="url(#shadow)"/>
  <path d="M43 133h16m-8 -8v16m369 37h14m-7 -7v14" stroke="#ddffff" opacity=".32" stroke-width="3"/>
  <path d="M29 2H466" stroke="#e9ffff" stroke-opacity=".16" stroke-width="3"/>`
}
;[['#428a86','#204751'],['#587c97','#263e56'],['#a3774a','#513931'],['#527b80','#253e47']].forEach(([a,b],i)=>add(48+i*2,plate(a,b),496,240,'496 240'))
add(56, Array.from({length:32},(_,i)=>`<path d="M${i*30} 44l21-36h15l-21 36Z" fill="#ffbd43" opacity="${.14+.72*(1-i/32)**3}"/>`).join(''),1008,52,'1008 52')

const output=new URL('../Unity/Assets/Resources/Shop.png',import.meta.url)
const bytes=png(cells.join(''),2048,2048,'2048 2048')
assert(bytes.length>300000)
if(process.argv.includes('--check'))assert(bytes.equals(readFileSync(output)),'Run node scripts/shop-art.mjs')
else writeFileSync(output,bytes)
console.log(`Shop.png: ${ids.length} illustrations, ${bytes.length} bytes`)

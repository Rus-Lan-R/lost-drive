// One still and one movable overlay per recovered file. The art shares a 120px
// local coordinate system so each pair is also a complete illustration at rest.
import { Resvg } from '@resvg/resvg-js'
import { existsSync, writeFileSync, readFileSync } from 'node:fs'
import assert from 'node:assert/strict'

const ink='#102234', paper='#fff9dd', snow='#fffef8', shade='#8ab1c1', navy='#314b65'
const honey='#ffb42a', orange='#f37819', lemon='#ffe974', coral='#ff5248'
const mint='#61f5ca', sea='#15ab9b', deep='#146779', blue='#78d5fd', pink='#ff94ad'
const grape='#8166c1', plum='#bfa5ff', bark='#693736', tan='#b76134'
const path=(d,c,edge=ink)=>`<path d="${d}" fill="${c}" stroke="${edge}"/>`
const flat=(d,c)=>path(d,c,'none')
const line=(d,c=ink,w=4)=>`<path d="${d}" fill="none" stroke="${c}" stroke-width="${w}"/>`
const rect=(x,y,w,h,r,c,edge=ink)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${c}" stroke="${edge}"/>`
const dot=(x,y,r,c,edge='none')=>`<circle cx="${x}" cy="${y}" r="${r}" fill="${c}" stroke="${edge}"/>`
const move=(t,...a)=>`<g transform="${t}">${a.join('')}</g>`
const ring=(x,y,r,c)=>dot(x,y,r,c,ink)
const rep=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('')
const spark=(x,y,r,c=lemon)=>move(`translate(${x} ${y}) scale(${r/10})`,flat('M0 -12Q1 -1 10 0Q1 1 0 12Q-1 1 -10 0Q-1 -1 0 -12',c))
const heart=path('M0 11Q-20 -4 -10 -10Q-4 -13 0 -6Q6 -14 12 -9Q20 -2 0 11Z',coral)+line('M-8 -5l2 -1',paper,3)
const wheel=x=>ring(x,88,13,navy)+dot(x,88,7,shade)+dot(x,88,3,ink)
const photo=rect(17,22,86,83,6,paper)+rect(24,29,72,59,3,blue,'none')+dot(60,96,3,shade)
const face=(x,y)=>dot(x,y,4,ink)+dot(x-1,y-1,1,snow)
const docs=rect(0,0,73,15,3,paper)+rect(3,7,67,5,1,shade,'none')+line('M9 6h28m14 0h12',snow,2)
const layers=[
  // Last version, really.
  [rep(4,i=>move(`translate(${21+i%2*6} ${89-14*i}) rotate(${i%2?3:-2} 36 7)`,docs)),
   move('rotate(-9 60 46)',path('M24 54L34 18H82L98 34L90 60Z',paper),path('M82 18L80 34H98Z',shade),
     line('M44 29h23 M41 39h29 M38 48h18',deep,4))+
     ring(88,58,18,sea)+line('M79 58l6 6 12 -13',paper,5)+spark(19,25,9)],
  // Another sunset.
  [move('rotate(9 60 60)',photo),move('rotate(-9 60 60)',photo,rect(24,29,72,59,3,coral,'none'),
    flat('M24 53L96 43V73H24Z',orange),dot(63,61,20,lemon),flat('M24 63H96V88H24Z',deep),
    line('M27 69h21m14 0h23M41 76h25m6 0h11M53 82h19',mint,3),
    flat('M24 55Q36 55 52 67H24Z M96 52Q83 51 75 66H96Z',navy),
    line('M31 45h15m27 -6h12',paper,3)) + spark(96,21,13,snow)],
  // Ask mum.
  [line('M35 58V41a25 25 0 0 1 50 0V58',ink,19)+line('M35 58V41a25 25 0 0 1 50 0V58',shade,11)+
    line('M33 41Q33 21 54 18',snow,4)+rect(20,47,80,56,10,honey)+flat('M24 84L98 64V94Q98 101 91 101H30Q23 101 23 94Z',orange)+
    line('M28 63v-7h35',lemon,5)+dot(60,71,9,ink)+line('M60 76v12',ink,9),
   move('translate(87 33) rotate(13) scale(1.36)',heart)+spark(18,43,9)],
  // Tea for the entire construction crew.
  [path('M14 94Q44 89 103 94L87 104H29Z',shade)+ring(88,69,20,honey)+ring(88,69,10,deep)+
    path('M21 49H83V76Q83 95 54 95Q21 95 21 75Z',honey)+
    flat('M24 69Q42 82 81 64V77Q77 94 51 93Q27 92 24 77Z',orange)+
    rect(20,42,64,13,7,bark)+line('M31 63v8',lemon,5)+line('M60 48v16',paper,3)+rect(51,64,18,17,3,mint),
   line('M36 32C21 18 46 21 36 11M53 32C38 18 63 21 53 11M70 32C55 18 80 21 70 11',mint,5)],
  // Add the disk to the shopping list twice.
  [move('rotate(-15 34 58)',rect(23,10,21,61,10,honey),line('M25 23l10 -4M25 35l10 -4M25 47l10 -4',orange,4))+
    move('rotate(9 77 48)',path('M64 51V24L70 15H89L97 26V59Z',paper),rect(68,14,22,8,3,blue),rect(69,31,22,11,2,sea,'none'))+
    path('M13 41H104L98 103H22Z',sea)+flat('M23 78L101 54L96 101H24Z',deep)+line('M20 49H99',mint,5)+
    line('M34 60q0 21 18 21t18 -21',ink,8)+line('M34 60q0 21 18 21t18 -21',lemon,4),
   move('rotate(13 82 70)',rect(61,43,44,56,6,shade),ring(83,65,16,navy),ring(83,65,8,blue),
     line('M98 84L86 72',paper,5),line('M67 92h17',ink,4),dot(98,92,2,mint))+spark(66,37,10)],
  // Family album.
  [move('rotate(-5 60 60)',photo,ring(60,58,30,honey),path('M45 35Q14 26 18 67Q23 81 45 47Z',tan),
     path('M75 35Q106 26 102 67Q97 81 75 47Z',tan),dot(60,72,16,paper),
     face(47,56),face(73,56),rect(54,62,12,8,4,ink),line('M55 74q5 6 10 0',ink,3),
     flat('M56 78H64Q60 91 56 78',coral)),
   move('translate(91 28) rotate(12)',heart)+move('translate(24 39) rotate(-19) scale(.65)',heart)],
  // Internet museum.
  [path('M21 60L19 18L46 35Q60 31 74 35L101 18L99 60C121 114 -1 114 21 60Z',honey)+
    flat('M25 28L40 38L26 46Z M95 28L80 38L94 46Z',coral)+
    flat('M47 36l6 10 3 -12 m2 0 4 13 6 -13 m2 1 2 10 6 -8',orange)+
    dot(50,80,14,paper)+dot(70,80,14,paper)+line('M33 74l-20 -3M33 81l-20 5M87 74l20 -3M87 81l20 5',paper,3)+
    path('M55 71H65L60 75Z',pink)+line('M49 79q5 7 11 -3q6 10 11 3',ink,3),
   path('M14 47H106V54H100Q98 68 81 68Q66 68 64 54H56Q54 68 39 68Q22 68 20 54H14Z',ink)+
     line('M29 52h4v4h4v4h4 M71 52h4v4h4v4h4',mint,4)+spark(98,47,9)],
  // Grandma's lap record.
  [line('M12 78H32M7 63H26M17 50H26',lemon,4)+ring(45,27,13,shade)+ring(56,48,26,paper)+
   ring(58,54,20,'#ffb889')+ring(51,48,7,blue)+ring(68,48,7,blue)+line('M56 60q6 4 9 -1',ink,3),
   path('M18 59H35L42 67H77L82 57H93L106 72V87H18Z',coral)+line('M26 73H88',honey,5)+
     path('M20 65L15 52H29L36 66Z',coral)+wheel(36)+wheel(92)+
     flat('M58 69H71L63 77H70L52 89L58 80H51Z',paper)],
  // A perfect 3D teapot.
  [path('M12 87L58 72L108 87L61 105Z',deep)+line('M25 88l36 12 34 -12',mint,3)+spark(93,25,10)+spark(24,65,7),
   ring(32,53,20,plum)+ring(32,53,9,deep)+path('M76 47L91 46L99 34H112L99 65L82 73Z',plum)+
     ring(59,57,28,plum)+flat('M33 58L50 66L85 48Q91 73 60 83Q36 80 33 58Z',grape)+
     path('M35 39L59 23L83 39Z',mint)+ring(59,23,6,honey)+line('M42 51L46 47',paper,5)],
  // Late again.
  [rect(13,42,62,43,5,honey)+path('M74 47H93L108 67V88H74Z',sea)+path('M80 53H90L100 66H80Z',blue)+
    rep(3,i=>line(`M${26+i*15} 50V74`,orange,6))+rect(9,37,66,9,4,lemon)+rect(12,79,62,9,2,navy)+
    wheel(34)+wheel(88)+rect(101,72,7,6,2,lemon,'none'),
   ring(71,37,28,coral)+ring(71,37,21,paper)+line('M71 24V37L82 43',ink,5)+
     line('M31 29h-11M37 18l-10 -6M102 21l7 -6',lemon,4)]
]

const atlas=layers.flat().map((art,i)=>move(`translate(${i%8*128+4} ${Math.floor(i/8)*128+4})`,art)).join('')
const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="512" fill="none" stroke-width="4" stroke-linecap="round" stroke-linejoin="round">${atlas}</svg>`
const png=new Resvg(svg,{font:{loadSystemFonts:false}}).render().asPng()
const dir=new URL('../Unity/Assets/Resources/',import.meta.url)
const file=new URL('FileGags.png',dir)
const settings=new URL('FileGags.png.meta',dir)
const guid='7d7f8b08a33744d49970b7e13d63dff8'
if (process.argv.includes('--check')) {
  assert(png.equals(readFileSync(file)), 'Stale FileGags.png')
  assert(readFileSync(settings,'utf8').includes(guid), 'Unexpected FileGags.png GUID')
} else {
  writeFileSync(file,png)
  const meta=readFileSync(new URL('Shop.png.meta',dir),'utf8')
  if (!existsSync(settings)) writeFileSync(settings,meta.replace(/^guid: .+$/m,'guid: '+guid))
}
console.log('Recovered files: '+layers.length+' layered illustrations')

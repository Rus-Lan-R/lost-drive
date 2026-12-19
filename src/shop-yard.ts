// Storefront cutouts. Each item is composed inside the same 192 x 160 viewBox.
const ink = '#122c34', tyre = '#26384a', steel = '#8aabbb', silver = '#d6e9e9'
const cream = '#fff2c8', gold = '#ffba32', orange = '#e67420', red = '#ef513a'
const teal = '#16b6a4', dark = '#167574', mint = '#83ffcf', glass = '#255475'
const face = (d: string, color: string) => `<path d="${d}" fill="${color}"/>`
const shade = (d: string, color: string) => `<path d="${d}" fill="${color}" stroke="none"/>`
const line = (d: string, color = ink, width = 3) => `<path d="${d}" stroke="${color}" stroke-width="${width}"/>`
const box = (x: number, y: number, w: number, h: number, r: number, color: string, edge = ink) =>
  `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${color}" stroke="${edge}"/>`
const disk = (x: number, y: number, r: number, color: string, edge = ink, stroke = 3) =>
  `<circle cx="${x}" cy="${y}" r="${r}" fill="${color}" stroke="${edge}" stroke-width="${stroke}"/>`
const group = (transform: string, ...art: string[]) => `<g transform="${transform}">${art.join('')}</g>`
const repeat = (count: number, f: (index: number) => string) => Array.from({length: count}, (_, i) => f(i)).join('')

const dispatcher = group('translate(5 4) scale(.95) rotate(-11 90 90)',
  line('M69 67V13', ink, 13), line('M68 58V14', steel, 5),
  box(59, 38, 19, 24, 3, tyre), box(100, 41, 19, 20, 4, orange),
  line('M105 45v5m6-5v5', cream, 2),
  box(45, 51, 91, 98, 15, tyre),
  shade('M130 59l4 47-9 20-14-4V57Z', '#0c2029'),
  box(46, 51, 77, 98, 12, teal),
  shade('M53 140l11-28h41l16-39v65l-7 8H59Z', dark),
  line('M52 84V64q0-7 8-7h43', mint, 3),
  box(37, 79, 12, 35, 4, red), box(57, 63, 56, 30, 6, ink),
  box(62, 68, 46, 20, 3, mint),
  line('M69 82v-2m6 2v-6m6 6V72m13 5h8', dark, 3),
  box(58, 100, 26, 10, 4, gold),
  line('M60 120h19m-19 8h19m-19 8h19', ink, 4),
  disk(103, 120, 14, tyre), disk(103, 118, 9, gold), line('M104 115l3-4', cream),
  line('M88 32q9 1 10 9m-9-21q18 2 21 16m-21-28q27 2 34 23', ink, 9),
  line('M88 32q9 1 10 9m-9-21q18 2 21 16m-21-28q27 2 34 23', mint, 5),
)

function crate(x: number, y: number, scale: number) {
  return group(`translate(${x} ${y}) scale(${scale})`,
    face('M0 14 34 0l42 11v43L43 70 0 56Z', '#a5502c'),
    face('M0 14l43 12v44L0 56Z', '#e8953c'),
    face('M0 14 34 0l42 11-33 15Z', '#ffca66'),
    line('M7 27l29 9m-29 4 29 9m-29 2 29 9m14-24 19-8m-19 18 19-8m-19 18 19-8', '#8d4529', 2),
    face('M5 20l7 2 26 35v8l-7-2L5 28Z', '#ffcd76'),
    face('M48 52l22-34v12L48 62Z', '#d6813b'),
    line('M5 14l37 10 27-12M4 49V34', '#fff0a7', 2.8),
    disk(7, 52, 2, ink, ink, 0), disk(37, 31, 2, ink, ink, 0),
  )
}
const lot = [
  face('M11 103l74-35 95 23v16l-79 42-90-30Z', dark),
  face('M11 103l74-35 95 23-79 42Z', teal),
  line('M16 109l81 28m14-6 63-34', mint, 3),
  line('M136 14v74', ink, 8), line('M136 14v74', silver, 3),
  face('M135 15q12-9 27 0l17 2-8 10 7 12q-9 3-21-1t-22 0Z', red),
  shade('M138 17q8-5 17-2l6 18-11-2-12 2Z', '#ff9e44'),
  crate(34, 49, .96), crate(87, 57, 1.03), crate(74, 12, .89),
  face('M15 97l76 24v18l-76-25Z', gold),
  shade('M20 101l10 3-6 11-7-2v-6Zm19 6 10 3-7 11-10-3Zm20 6 10 3-7 11-10-3Zm20 6 10 3-7 11-10-3Z', tyre),
].join('')

const wheel = (x: number, y: number, r: number) => [
  disk(x,y,r,tyre), disk(x,y,r*.57,steel), disk(x,y,r*.24,ink,ink,0),
  line(`M${x-r*.55} ${y-r*.55}l${r*.3} ${-r*.15}`, '#607782', 2),
].join('')

function tipper(transform: string, paint: string, shadow: string) {
  return group(transform,
    face('M8 52l125-2v28L67 91 8 76Z', tyre),
    wheel(28,79,15), wheel(113,77,15),
    face('M38 29l18-14 88-9-12 53-71 13Z', '#9ebabf'),
    face('M69 21l74-13-11 46-64 12Z', '#557184'),
    line('M80 23l-4 34m23-37-5 34m22-37-5 33m22-36-6 33', '#334756', 7),
    line('M79 22l-4 33m23-36-5 32m22-35-5 30m22-32-6 30', silver, 3),
    face('M37 22 134 3l12 3-1 9-86 16Z', gold),
    face('M7 36l9-22 43-5 22 9v58L61 87 7 81Z', shadow),
    face('M7 36l9-22 43 5 4 27v41L7 81Z', paint),
    face('M10 42l8-22 35 4 4 23Z', glass),
    shade('M20 23l15 2-17 16-5-1Zm20 2 5 1-17 17-6-1Z', '#7ed8e2'),
    face('M64 24l11-4v23l-8 3Z', glass),
    line('M14 50l40 4m-35-37 35 4', cream, 3),
    box(23,58,23,14,3,tyre),
    line('M28 63l13 1m-13 3 13 1', steel, 2),
    box(9,54,11,11,3,cream), box(49,58,11,11,3,cream),
    face('M4 70l58 6v11L4 81Z', steel),
    line('M9 74l42 4', silver, 2),
    wheel(77,80,16), wheel(112,72,14), wheel(136,67,12),
  )
}
const fleet = tipper('translate(59 8) scale(.79)', gold, orange) +
  tipper('translate(7 44) scale(1.09)', teal, dark)

const workshop = [
  box(32, 54, 125, 77, 6, '#962f30'),
  face('M26 68l30-19 107 11-27 25Z', tyre),
  group('rotate(30 128 62)', box(119,7,19,41,6,gold), box(123,44,11,54,1,steel),
    line('M124 13v22', cream, 3), box(116,38,25,10,3,orange)),
  group('rotate(-25 77 64)',
    face('M65 99V47Q41 32 61 10l5 22h17l5-22q21 16-1 37v52Z',steel),
    shade('M61 15l4 20h22l2 5-13 9v47h-8V45Q52 35 61 15',silver),
    line('M76 56v29','#4a6e81',5)),
  face('M24 66l105 10 37-18v65l-35 25-107-15Z', '#ab3032'),
  face('M24 66l108 10v72L24 133Z', red),
  face('M19 61l113 11 38-17v24l-38 19-113-13Z', '#ff7345'),
  face('M132 72l38-17v24l-38 19Z', '#cb3d37'),
  line('M24 65l102 11M30 90v35', '#ffbd65', 4),
  face('M64 82l27 3v28l-27-3Z', tyre),
  face('M68 85l19 2v17l-19-2Z', gold), line('M72 90l11 1',cream),
  line('M38 117l77 10M38 124l77 10', '#902f35', 4),
  line('M145 101l12-7',silver,5),
  disk(36,76,3,silver),disk(115,85,3,silver),
].join('')

const home = [
  line('M110 121l68-9',ink,11),line('M110 121l67-9',steel,5),
  wheel(45,125,17),wheel(115,122,15),
  line('M47 42 36 13m-10 7 30-9m-25 18 28-8',ink,5),
  box(88,17,45,23,6,steel),line('M95 24h28',silver,3),
  face('M13 48q0-16 16-17l103-4 27 14q10 6 10 19v52l-31 21-125-11Z','#c18854'),
  face('M13 48q0-16 16-17l91 5q20 2 20 18v79L13 122Z',cream),
  shade('M15 84l123 8v38L15 120Z',orange),shade('M142 92l25-12v31l-25 18Z','#a5532d'),
  line('M17 109l120 11m7-4 21-12','#ffcb65',4),
  line('M22 39l95 4m-96 4 37 2','#dfb87d',2),
  face('M25 60l38 3v28l-38-3Z',glass),shade('M28 62l19 2-18 19ZM54 65l6 1-18 20h-7Z','#70c5c5'),
  line('M44 63v25',cream,3),
  face('M83 127V65l36 2v63Z',dark),box(89,73,24,23,3,glass),
  line('M91 105h6',gold,4),
  face('M21 52l99 4 12 18-115-6Z',red),shade('M35 55l12 1-2 11-13-1Zm33 1 13 1 4 12-15-1Zm33 2 12 1 9 12-16-1Z','#ffd977'),
  face('M148 60l14-7v22l-14 8Z',glass),
  wheel(53,130,18), face('M75 132l44 4 4 12-54-6Z',steel),
].join('')

const house = [
  face('M27 77l49-52 83 35v65l-58 22-74-13Z','#bb7446'),
  face('M27 77l38-44 38 45v69l-76-13Z','#ffdda2'),
  line('M33 91l64 8m-64 5 64 8m-64 5 64 8m-64 5 64 8m16-27 38-14m-38 30 38-14','#d39455',2),
  face('M108 24V10l22 4v36Z',orange),
  face('M12 80l48-66 62 10 55 54-72 16L62 41 23 91Z','#b43637'),
  face('M61 15l61 9 55 54-63 11Z',red),
  line('M18 80l43-59 52 63 58-9','#ffac58',5),
  line('M89 27l38 53m-16-50 39 47','#bd3833',3),
  disk(65,67,10,glass),line('M60 66l7-5',mint,2.5),
  face('M50 138V94l31 3v46Z',teal),line('M55 101v28',mint,3),
  disk(74,121,3,gold),
  face('M117 97l29-9v25l-29 11Z',glass),line('M121 103l20-7m-9 2v17',cream,3),
  face('M44 136l39 6v9l-45-7Z',steel),
  face('M102 146q-5-13 6-18 6-15 22-5 11-20 26-12 19-5 19 14l-15 12Z',dark),
  shade('M105 140q3-19 20-16l-5 7 12 1q11-24 25-17l-13 11-8 8Z',mint),
].join('')

const log = group('translate(2 3) scale(.98) rotate(-12 94 78)',
  face('M45 18h84q13 0 13 14v102q0 9-13 9H48q-13 0-13-14V36Z','#99412a'),
  box(40,22,102,115,6,'#deb36f'),
  line('M127 126h9m-28 5h19m-64 0h30',cream,2),
  face('M96 107v45l10-8 10 8v-45Z',teal),shade('M99 127h5v15l-5 5Z',mint),
  box(35,11,101,113,8,'#bf4930'),
  shade('M45 13h80L57 122H40Z','#df6437'),
  face('M59 12v112H44q-9 0-9-9V20q0-8 9-8Z','#953b30'),
  line('M63 20h57m-57 97h39','#ffb961',3),
  line('M56 19v93','#e48140',2),
  box(69,35,54,42,4,cream),
  line('M78 45h32m-32 9h25m-25 9h19','#925534',3),
  line('M115 43v24','#ebad62',1.8),
  repeat(4, i=>group(`translate(0 ${26*i})`,
    disk(48,29,5,ink),box(26,24,23,10,5,steel),line('M31 27h12',silver,2.4))),
  face('M108 87h36v23h-36l-8-12Z',gold),line('M110 91h29',cream,3),
  disk(115,99,5,orange),
  group('rotate(33 145 105)',
    box(141,54,16,81,3,gold),box(141,56,16,13,2,red),
    box(140,69,18,11,2,silver),face('M141 135l8 18 8-18Z','#fcd494'),
    line('M149 152v-5',ink,4),line('M146 85v44',cream,3)),
)

const photo = [
  group('rotate(13 109 80)',box(62,16,102,119,4,'#e1c39a'),box(70,26,86,82,2,'#589ab0')),
  group('rotate(-12 87 82)',
    box(30,20,118,121,4,cream),
    box(39,29,100,86,2,'#76dadb'),
    disk(110,52,15,'#ffe38a',cream,3),
    shade('M42 89V73l20-17 13 5 9-6 20 22 15-11 18 7v25Z',dark),
    shade('M42 90l26-19 6 8 10-6 12 15 41-8v33H42Z','#c67c44'),
    line('M51 45h16m-5-5h13',cream,4),
    group('translate(44 54) scale(.56)',tipper('',gold,orange)),
    line('M44 125h38m-38 7h19','#ac7951',3),
    line('M109 87l23 18m-25-1 26-21',ink,8),
    line('M109 87l23 18m-25-1 26-21','#ff5946',5)),
  group('rotate(15 98 18)',
    face('M82 26l18-15 9 11-24 8Z',silver),disk(106,22,11,'#b23833'),
    disk(110,17,11,red),line('M105 15l4-3','#ffe8b7',3)),
].join('')

const witness = [
  face('M26 125q0-22 45-34l53-2q39 10 43 33v17q-68 27-141-1Z',dark),
  shade('M31 137v-15q5-18 40-26l66 1q20 9 25 26l-39-7-8 28-39 4-13-36-25 11Z', teal),
  face('M74 84v20l20 30 22-28-1-21Z','#be613e'),
  face('M79 102l13 29-17-7-12-22 1-9Z',cream),
  face('M111 102l-18 30 21-8 13-23-5-9Z',cream),
  face('M49 103l17-8 14 53-18-1Z',gold),
  face('M130 96l17 8-16 43-18 2Z',orange),
  line('M56 106l4 14m78-13-4 12',cream,4),
  face('M43 62q-7 6 2 17l14 6q5 26 32 29 37 4 44-30 16 2 16-19l-9-8-15-20-62-3Z','#db7546'),
  shade('M59 46l64 5 7 27-13 18-32 9-24-18Z','#ffa76a'),
  face('M47 61l-4-19 20 2-2 24-6 5Zm86-19 11 5 1 14-9 16-9-4Z','#774238'),
  face('M55 79l17 9 18 4 30-4 13-13-2 20-16 18-19 7-25-8-13-10Z','#704137'),
  shade('M60 89l7 7 1 9-6-5Zm15 11 5 3 1 8-5-3Zm37 1 8-5-5 11-5 5Z','#d38d64'),
  face('M72 67h13l4 18-21 4-4-6Z','#8a4636'),
  face('M99 72l11 3 10 7 2 8-27-5Z','#8a4636'),
  line('M79 93q12 7 23 0',cream,4),
  face('M86 66l-6 10 4 6h13l4-6-6-10Z','#f68a51'),
  line('M86 75l6-1','#ffc793',3),
  disk(73,64,4,ink),disk(111,65,4,ink),disk(72,62,1.6,cream,cream,0),disk(110,63,1.6,cream,cream,0),
  line('M65 55l14-1m25 1 14 4','#61332e',5),
  face('M43 46l6-19 18-13 41-5q31 6 38 32l-2 15-34-10-39 8Z',orange),
  shade('M51 38l6-12 21-13 27-1 15 11 3 17Z',gold),
  line('M66 33l7-13 14-4','#ffe493',4),
  line('M116 17l11 11 1 9','#9b4931',2.5),
  face('M49 38l45-5 35 8-28 10-58 1-15-4Z','#be4d2d'),
  shade('M39 46l13-6 39-5 24 5-14 5Z','#ff9131'),
  box(83,16,24,15,4,cream),line('M89 23h12',dark,4),
  disk(151,132,5,steel),
].join('')

const scanner = group('translate(2 1) scale(.98) rotate(11 94 86)',
  line('M53 40V20M123 40V14',ink,10),line('M53 40V20M123 40V14',steel,4),
  box(39,29,124,115,19,tyre),
  box(34,23,115,122,18,dark),
  shade('M43 30h95l6 73-18-5-57 29-32-14 1-71Z',teal),
  line('M40 51V42q0-13 12-13h55',mint,4),
  box(26,60,14,54,5,tyre),box(145,60,14,54,5,tyre),
  line('M31 67v21m119-21v21',steel,3),
  disk(92,75,44,steel),disk(92,75,39,ink),disk(92,75,30,dark,teal,2),
  disk(92,75,17,dark,teal,2),
  line('M92 40v68m-34-33h68',teal,2),
  shade('M92 75V39q20 0 31 19Z','#29d791'),
  line('M92 75l30-17',mint,4),disk(110,56,4,cream,gold,2),disk(78,89,5,mint,dark,2),
  disk(68,127,6,gold),disk(90,127,6,red),line('M111 128h16M51 57V44',ink,4),
)

const rays = (transform: string) => group(transform,
  line('M6 0l7-16M20 9l15-11M25 23l18-3', ink, 10),
  line('M6 0l7-16M20 9l15-11M25 23l18-3', '#ffd65a', 5),
)
function flashlight(transform: string, paint: string, shadow: string) {
  return group(transform,
    box(10,53,104,48,15,shadow),
    shade('M15 79q-1-23 10-23h76v31H18Z',paint),
    line('M28 60h49',cream,4),box(8,56,16,42,5,tyre),
    line('M13 63v21',steel,3),line('M37 71v21m10-21v21m10-21v21',shadow,5),
    box(65,67,27,18,7,tyre),box(68,70,13,12,4,red),
    face('M88 54l29-19 21 7v72l-19 6-31-18Z',tyre),
    shade('M94 55l20-13v65l-20-13Z','#456677'),
    line('M94 58l16-10',silver,4),
    box(107,36,39,83,11,orange),shade('M112 45l14-7h14v53h-30Z',gold),
    line('M114 47v12',cream,4),
    '<ellipse cx="139" cy="77" rx="25" ry="43" fill="#344c5c"/><ellipse cx="140" cy="77" rx="20" ry="37" fill="#ffb529"/>',
    '<ellipse cx="143" cy="75" rx="14" ry="31" fill="#fff59c" stroke="#fff2c8"/>',
    '<ellipse cx="145" cy="73" rx="9" ry="21" fill="#fff" stroke="none"/>',
  )
}
const torch = flashlight('translate(1 2) rotate(-34 94 77)',teal,dark) + rays('translate(128 27)')
const beam = [
  shade('M96 72l62-59 20 34 3 55-79-4Z','#ef9c2c'),
  shade('M96 78l66-46 16 34 2 25-75 3Z','#ffd65a'),
  shade('M98 82l74-29 5 12-66 24Z','#fff5b7'),
  line('M124 33l11-19m9 98 21 6',gold,5),
  flashlight('translate(4 48) rotate(-28 67 54) scale(.72)',red,'#a63834'),
].join('')

function floodlight(transform: string) {
  return group(transform,
    box(12,8,128,72,10,tyre),
    box(5,3,128,71,9,teal),
    line('M10 32V15q0-7 6-7h62',mint,3),
    box(13,10,112,57,6,tyre),
    box(18,15,102,47,3,gold),
    shade('M22 19h93L98 52H23Z','#ffd86b'),
    repeat(5, i=> group(`translate(${21*i} 0)`,
      box(25,22,9,33,4,'#fff8bf','#fffbdc'),
      line('M29 25v18','#fff',4))),
    disk(64,71,3,silver),disk(75,71,3,silver),
  )
}
const flood = [
  line('M91 95v38',ink,25),line('M91 95v38',steel,16),line('M87 109v18',silver,4),
  face('M41 139l13-12 79-6 18 9v11l-107 10Z',tyre),
  face('M41 139l13-12 79-6 18 9Z',teal),
  line('M62 132l40-4',mint,3),
  line('M29 65v30q0 13 11 12l100-10q11-1 11-13V53',ink,17),
  line('M29 65v30q0 13 11 12l100-10q11-1 11-13V53',steel,9),
  floodlight('translate(19 34) rotate(-8 30 27)'),
  disk(29,78,9,tyre), disk(151,59,9,tyre),
  disk(29,78,4,gold),disk(151,59,4,gold),
  line('M26 19l5 9m27-17 1 11m28-13-5 10m80 21 14-5m-13 30 14 4', gold, 5),
].join('')

function tower(transform: string) {
  return group(transform,
    line('M45 131l44-27-36-22 29-20M93 131l-44-27 37-22-29-20', ink, 10),
    line('M45 131l44-27-36-22 29-20M93 131l-44-27 37-22-29-20', steel, 4),
    face('M32 140l19-83h12l-13 83Zm64 0L78 57h12l22 83Z', steel),
    line('M53 67l-10 49m42-49 13 46',silver,3),
    box(27,132,29,12,3,orange),box(89,132,29,12,3,orange),
    box(32,58,74,12,4,dark),
    floodlight('translate(-1 16) rotate(-7 65 35) scale(.5 .6)'),
    floodlight('translate(65 8) rotate(-7 65 35) scale(.5 .6)'),
    line('M48 10l-5-8m25 5 1-7m30 4 3-8',gold,4),
  )
}
const towers = tower('translate(86 40) scale(.7)') + tower('translate(10 13) scale(.95)')

const portable = [
  line('M45 82V49q0-37 51-37t49 37v38',ink,12),
  line('M45 82V49q0-37 51-37t49 37v38',steel,5),
  box(73,6,48,13,5,tyre),line('M80 10h28',silver,3),
  box(79,26,32,22,5,tyre),line('M86 31h18',steel,3),
  face('M51 66l7-20q36-21 73-2l12 23Z',teal),
  shade('M100 38l26 7 9 16h-24Z',dark),line('M64 48l18-6',mint,4),
  box(53,65,86,63,11,gold),
  box(62,64,66,58,10,'#ffe074','#ffefac'),
  box(71,65,46,53,8,'#fffac8','none'),
  line('M91 79v26m10-24v19','#fff',7),
  line('M60 68l19 49m52-49-19 49',tyre,5),
  box(44,54,103,17,7,tyre),line('M53 59h65',steel,3),
  face('M49 114h94l6 18-6 12q-48 14-93 0l-6-11Z',dark),
  shade('M51 117h67v22l-23 7-42-4-5-9Z',teal),
  line('M55 124h13m53 3h14m-80 6h13m53 3h14',dark,4),
  disk(95,132,15,tyre),disk(95,130,10,red),line('M95 128v-5',cream,4),
  line('M32 75l-14-7m12 22H12m21 14-15 8m141-37 14-7m-13 22h18m-21 14 15 8',gold,5),
].join('')

export const yardArt: Record<string, string> = {
  dispatcher, lot, fleet, workshop, home, house, log, photo, witness, scanner,
  torch, beam, flood, towers, portable,
}

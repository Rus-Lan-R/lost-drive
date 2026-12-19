// Transparent cutouts for the equipment shelf. Reuse the same silhouette
// for the far glove and boot, with a cooler layer of shadow behind the pair.
const glove = `
  <path fill="#d76b22" d="M20 100 7 80Q-3 65 2 60Q8 55 16 62L26 70 21 31Q20 21 28 20Q34 19 36 26L39 16Q40 7 48 8Q55 8 55 17L56 21Q57 12 65 14Q71 15 71 24V33Q74 27 80 30Q87 32 85 44L83 81Q82 90 72 105L57 118 30 116Z"/>
  <path fill="#ffae26" stroke="none" d="M19 91 4 69Q1 57 10 61L26 74 31 70 24 28Q24 19 32 24L42 60 41 16Q45 5 52 15L56 57 59 21Q64 12 69 22V59L74 37Q80 27 82 40L77 80 63 99 34 101Z"/>
  <path fill="#ffe07b" stroke="none" d="m24 32 4 2 8 29-5 5ZM43 21l5 3 3 29-7 2ZM59 29l5-3-2 27h-5ZM5 65l4-2 18 15-4 3Z"/>
  <path stroke="#803f32" stroke-width="3.2" d="m36 26 6 30m14-35 1 34m14-22-1 26M27 71q19-5 28 14"/>
  <path fill="#87452f" stroke-width="2.6" d="m31 50-7-22q1-8 9-5l6 23Zm10-14-2-19q0-9 10-8l5 6 1 19Zm17 2V21q5-11 12-1v17Zm15 13V35q5-9 12-1l-2 18Z"/>
  <path stroke="#e88a45" stroke-width="3" d="m28 28 3 11m13-23 1 12m18-8v12m15 4-1 10"/>
  <path fill="#9c502b" d="m37 61 40-3-2 15-14 15-13-10Z" stroke-width="2.6"/>
  <path fill="#c06a34" stroke="none" d="m42 63 29-2-3 7-16 4Z"/>
  <path fill="#087f81" d="m21 98 53-3 4 26-57 3-4-19Z"/>
  <path fill="#1cceab" stroke="none" d="m23 101 40-2 3 15-42 3Z"/>
  <path stroke="#b1fff2" stroke-width="2.8" d="m25 104 27-2"/>
  <path fill="#ffe399" d="m53 102 15-1 1 12-15 1Z" stroke-width="2.5"/>`

const workBoot = `
  <path d="M18 23 77 15 82 51 99 67Q122 69 126 82L127 99 57 108 13 98 12 70 18 56Z" fill="#b55528"/>
  <path d="m20 38 36-4 17 20 10 20-34 9L22 58Z" fill="#ed862c" stroke="none"/>
  <path d="m21 37 27 2-1 25-7-10-19-6Z" fill="#ffb842" stroke="none"/>
  <path d="m16 55 18 9 11 23-31-2Z" fill="#733f33" stroke-width="2.5"/>
  <path d="m51 24 22-3 11 30 18 15-21 14-14-24Z" fill="#7b3e32"/>
  <path d="M12 34 9 16Q13 6 32 4L73 1 83 11 85 27 64 32 53 24 48 37Z" fill="#294355"/>
  <path d="M13 16Q29 8 71 6L78 11 58 14 44 23 14 25Z" stroke="none" fill="#668398"/>
  <path d="m21 17 26-5 12-1" stroke="#bcdbdd"/>
  <path d="M18 40 22 52M27 41l2 8" stroke="#884532" stroke-width="2.6"/>
  <path d="m64 29 18 2m-15 9 17 2M70 51l18 1m-11 9 18-1" stroke="#412c29" stroke-width="8"/>
  <path d="m64 28 18 2m-15 9 17 2M70 50l18 1m-11 9 18-1" stroke="#ffe588" stroke-width="4"/>
  <path d="m53 36 6 19 14 17" stroke="#ffc65b" stroke-width="3"/>
  <path d="M63 89Q80 66 95 66H110Q129 70 128 91L105 99Z" fill="#ed892d"/>
  <path d="M77 83Q91 65 112 70L119 77 99 76Z" fill="#ffc657" stroke="none"/>
  <path d="M68 93Q78 78 112 80L128 85 129 99 85 107 59 103Z" fill="#354e5c"/>
  <path d="M79 90Q97 82 116 85" stroke="#94b3b9"/>
  <path d="M11 79 51 89 87 97Q113 97 130 88L132 102 120 111 112 110 108 115 94 115 89 111 84 115 69 111 67 105 56 102 50 106 34 104 30 99 24 102 9 96Z" fill="#293946"/>
  <path d="m13 85 69 16q28 3 46-6" stroke="#7c9aa1" stroke-width="3"/>
  <path d="m37 94 3 9m39 1 2 8m33-10 3 7" stroke-width="3"/>`

const wheel = `
  <circle r="27" fill="#172738"/>
  <path d="M-25-3Q-20-26 1-25L13-21 8-17Q-12-21-19 3Z" fill="#56697c" stroke="none"/>
  <circle r="17.5" fill="#df6c28"/>
  <circle cy="-2" r="14" fill="#ffb431" stroke="#ffe079" stroke-width="3"/>
  <circle r="7" fill="#354f5d"/>
  <path d="m-4-2 4-2 4 2" stroke="#a9ced3" stroke-width="2.6"/>`

export const gearArt: Record<string, string> = {
  bag: `
    <path d="M64 43 68 21Q70 10 80 9L99 10Q108 10 109 19L113 43" stroke-width="14"/>
    <path d="M69 31 73 17 81 13 100 14" stroke="#607080" stroke-width="5"/>
    <path d="M127 40Q172 20 165 90L150 117 136 112Q161 64 133 58Z" fill="#2d4753"/>
    <path d="M36 119 39 54 58 32 133 26 152 43 155 117 139 140 67 149 42 137Z" fill="#076570"/>
    <path d="M46 53 132 47 129 136 59 144 45 132Z" fill="#11aaa3" stroke="none"/>
    <path d="m53 84 76-7-3 38-4-23-54 5-10 32Z" fill="#0b7679" stroke="none"/>
    <path d="M42 74 26 79 22 90 25 123 41 129 53 125 50 82Z" fill="#95502e"/>
    <path d="m22 96 24-3 3 30-22-3Z" stroke="none" fill="#dc7632"/>
    <path d="m22 89 9-10 15 2 6 7-7 10-22 1Z" fill="#ffba4c"/>
    <path d="m135 87 21-9 10 9-1 36-20 13-12-7Z" fill="#ac582a"/>
    <path d="m137 96 16-4-1 33-13 5Z" fill="#ec8933" stroke="none"/>
    <path d="m133 89 22-12 12 7-3 12-22 10-11-4Z" fill="#ffb23b"/>
    <path d="M38 55 48 41 130 38 137 49 130 79 110 88 62 89 44 78Z" fill="#1ac0a8"/>
    <path d="M45 59 117 54 111 64 58 70Z" fill="#69eed0" stroke="none"/>
    <path d="M52 94 121 88 132 96 129 132 116 143 62 148 52 142Z" fill="#07576a"/>
    <path d="m52 101 8-7 55-5 9 8-3 38-58 9-10-7Z" fill="#15aba4"/>
    <path d="m61 99 53-6 2 9-56 6Z" fill="#64e3c9" stroke="none"/>
    <path d="m62 112 55-5" stroke-width="4"/>
    <path d="m99 110 1 10" stroke="#ffe18a" stroke-width="5"/>
    <path d="m68 122 18-2v12l-18 2Z" fill="#ffd661" stroke-width="2.4"/>
    <path d="M45 27 127 19Q141 18 149 32T143 56L58 64Q34 68 30 51T45 27Z" fill="#f5872d"/>
    <path d="M45 28 127 21Q141 21 144 32L140 43 50 51Z" fill="#ffc244" stroke="none"/>
    <path d="m58 33 68-8" stroke="#fff4a8" stroke-width="5"/>
    <ellipse cx="48" cy="46" rx="17" ry="18" fill="#ffcd54"/>
    <path d="M52 60Q35 58 37 44T52 36Q60 39 56 49Q51 56 45 49L47 44" stroke="#ae5028" stroke-width="3.2"/>
    <path d="M66 25 79 24 83 32 83 82 69 84 70 38ZM107 21 120 20 125 32 121 79 108 80 112 34Z" fill="#2d4753"/>
    <path d="m71 28 7 8v28m36-39 5 7-2 27" stroke="#62818e"/>
    <path d="m67 66 19-1v12l-20 1Zm40-5 18-1-1 13-19 1Z" fill="#ffe486" stroke-width="3"/>
    <path d="m74 71 5-.3m34-3.6 5-.4" stroke="#80412b" stroke-width="3"/>
  `,
  gloves: `
    <g transform="translate(5 40) rotate(-19) scale(.97)">${glove}<path d="M30 59 74 55 72 119 25 122Z" fill="#863b20" stroke="none" opacity=".21"/></g>
    <g transform="translate(195 34) rotate(18) scale(-1 1)">${glove}</g>
  `,
  boots: `
    <g transform="translate(10 12) scale(.93)">${workBoot}</g>
    <g transform="translate(51 36) rotate(-1)">${workBoot}</g>
  `,
  cart: `
    <path d="M101 109 142 33 168 24M126 110 154 47 175 41" stroke-width="12"/>
    <path d="M101 109 142 33 168 24M126 110 154 47 175 41" stroke="#9bb6be" stroke-width="5"/>
    <path d="m143 33 12 14 22-6-11-16Z" fill="#2e4553" stroke-width="8"/>
    <path d="m145 32 11 12 20-6-11-13Z" fill="#355a64" stroke="#81e0d1" stroke-width="3.5"/>
    <path fill="#293847" d="M24 94 63 116 127 106 137 112 128 125 55 137 28 120Z"/>
    <g transform="translate(128 126) scale(.84)">${wheel}</g>
    <path d="M10 65 110 48 149 64 132 113 49 126 25 112Z" fill="#ae3c26"/>
    <path d="m53 80 94-15-17 46-73 12Z" fill="#ed5724"/>
    <path d="M14 66 104 51 147 64 57 83Z" fill="#753532"/>
    <path d="m39 70-2-26 23-15 22 4 20 30-23 19Z" fill="#138a8d"/>
    <path d="M37 44 60 28 81 33 57 49Z" fill="#7cf5d2"/>
    <path d="M57 49 81 33 95 69 66 78Z" fill="#26cdb1"/>
    <path d="m68 36 11-21 14 5-6 12 26 18-4 20Z" fill="#455d73"/>
    <path d="M76 45 89 26 109 30 126 60 110 72Z" fill="#9fb6c2"/>
    <path d="m89 27 14 16 9 24-17-8Z" fill="#e5f8e9" stroke="none"/>
    <path fill="#354555" d="m49 69 14-6 13-11 30 7 14 16-56 9Z"/>
    <path d="m33 86 8 17 8 5-7-21Zm31 3 70-11-8 25-57 10Z" fill="#ff8434" stroke="none"/>
    <path d="m73 96 39-6" stroke="#b14524" stroke-width="6"/>
    <path d="m73 95 39-6" stroke="#ffd16a" stroke-width="3"/>
    <path d="M10 61 57 76 150 60 149 71 57 88 10 71Z" fill="#ffb62b"/>
    <path d="m19 67 38 13 86-15" stroke="#fff5a7" stroke-width="3"/>
    <g transform="translate(57 124)">${wheel}</g>
  `,
  magnet: `
    <g transform="translate(90 81) rotate(37)">
      <path d="M-49-52H-12V11A14 14 0 0 0 16 11V-52H53L61-46V15A58 58 0 0 1-55 15V-45Z" fill="#871f38"/>
      <path d="M-52-45V9A53 53 0 0 0 54 9V-45H21V8A20 20 0 0 1-19 8V-45Z" fill="#ef3936"/>
      <path stroke="none" d="M-48-38V10A50 50 0 0 0 20 55Q-35 50-36 4V-38ZM24-31V6Q25 22 8 29Q35 25 35 4V-34Z" fill="#ff7551"/>
      <path d="M-44-15V4M-42 14Q-39 29-26 38M26-14V0" stroke="#ffc189" stroke-width="5"/>
      <path d="M-53-23V-48L-45-55H-12V-30L-19-23ZM20-23V-48L28-55H61V-30L54-23Z" fill="#598398"/>
      <path d="M-53-47H-19V-23H-53ZM20-47H54V-23H20Z" fill="#b9d7df"/>
      <path d="M-53-48-45-55H-12L-19-48ZM20-48 28-55H61L54-48Z" fill="#fdfcd9"/>
      <path d="m-49-44 18 0-14 17h-4Zm74 0h16L28-27h-3Z" stroke="none" fill="#fffcec"/>
      <path d="M-32 36Q-5 59 25 40" stroke="#be252d" stroke-width="3"/>
    </g>
    <path d="M118 10 105 25 113 26 101 43 124 20 115 19ZM165 91 149 101 160 103 145 119 178 97 164 98Z" stroke="#553122" stroke-width="2.4" fill="#ffe254"/>
    <path d="M114 47 93 67 106 67 95 88 125 58 112 59 125 43Z" fill="#ffbd36" stroke-width="2.6"/>
    <path d="m110 54-8 8h7" stroke="#ffffb6" stroke-width="3"/>
  `,
  cutter: `
    <path d="M96 62 71 36 65 38 58 34 47 19 54 11 64 11 79 29 78 33 105 52Z" fill="#42596b"/>
    <path d="M54 17 65 33" stroke="#9aafbc"/>
    <path d="M26 107 73 76 91 103 46 137Z" fill="#3e5364"/>
    <path d="m34 109 32-22 6 5-29 22Z" fill="#8ba9b0" stroke="none"/>
    <path d="M11 101 30 98 60 139 49 150 28 144 10 116Z" fill="#344257"/>
    <path d="M16 103 29 102 48 129 38 136Z" fill="#f45e26" stroke-width="2.6"/>
    <path d="m18 109 11 17" stroke="#ffc43b" stroke-width="4"/>
    <path d="M50 77 92 44 108 44 130 78 78 125 61 122 41 93Z" fill="#e16523"/>
    <path d="m47 91 9-13 39-29 14 14-39 35-17 3Z" fill="#ffb725" stroke="none"/>
    <path d="m54 87 35-29" stroke="#fff195" stroke-width="5"/>
    <path d="m62 101 18-14m-11 20 16-12m-10 19 13-10" stroke="#652f2a" stroke-width="4.5"/>
    <path d="M85 61 100 43 129 36 142 72 121 98 98 94Z" fill="#4d6877"/>
    <path d="M90 62 105 46 121 47 112 62 100 79Z" stroke="none" fill="#bcd1cf"/>
    <path d="m98 53 9-8" stroke="#fff6ce"/>
    <circle cx="132" cy="69" r="43" fill="#3f5362"/>
    <circle cx="136" cy="73" r="41" fill="#a9bac1"/>
    <path d="M107 51Q128 24 160 46L136 73 103 91Z" fill="#eef6e9" stroke="none"/>
    <path d="m136 73 27 26-25 13Z" fill="#778895" stroke="none"/>
    <g stroke="#526776" stroke-width="3.2">
      <path d="M136 35v8m36 17-8 4m7 24-8-4m-57 14 8-7m22 20v-8m-35-40 7 3"/>
    </g>
    <circle cx="136" cy="73" r="17" fill="#465564"/>
    <path d="m127 75 2-9 11-2 6 8-3 9-11 1Z" fill="#ffc64a"/>
    <path d="M88 65Q90 30 123 21 161 11 182 53L162 62Q147 30 115 54L105 71Z" fill="#344856"/>
    <path d="M93 57Q108 23 139 28L132 37 110 42 99 58Z" fill="#7597a8" stroke="none"/>
    <path d="M98 43Q108 29 123 27" stroke="#cfe5dd"/>
    <path d="m158 116 16 14m-30-10 5 14m18-29 13 5" stroke="#ffb832" stroke-width="6"/>
    <path d="m157 116 8 7m-21-3 2 6m21-21 5 2" stroke="#fff5a6" stroke-width="3.5"/>
  `,
  detector: `
    <g transform="rotate(-10 61 124)">
      <ellipse cx="61" cy="126" rx="51" ry="23" fill="#264756"/>
      <ellipse cx="61" cy="119" rx="51" ry="23" fill="#199892"/>
      <ellipse cx="61" cy="119" rx="33" ry="13" fill="#163242"/>
      <path d="M17 119Q20 103 64 101M30 132l7 2" stroke="#69ffe2"/>
      <path d="m39 107 44 24 10-6-47-23Z" fill="#446575"/>
      <path d="m31 127 48-26 9 6-46 27Z" fill="#8cb2b9"/>
      <path d="M49 123v-14l10-9 16 9v11l-13 5Z" fill="#455e70"/>
    </g>
    <path d="M63 111 134 27 164 42" stroke-width="17"/>
    <path d="M63 111 134 27 164 42" stroke-width="10" stroke="#7294a2"/>
    <path d="m61 108 73-84" stroke="#e7fff2"/>
    <path d="m126 31 11-14 9-6 30 17 4 11-9 18-23-10-7-12Z" fill="#226870"/>
    <path d="m138 22 8-7 27 16-9 10Z" fill="#2cd1af" stroke="none"/>
    <path d="m143 21 11 5" stroke="#d3ffd9"/>
    <path d="m69 91 14 13m-3-25 14 13m-3-24 15 12" stroke-width="8"/>
    <path d="m69 90 11 10m0-22 10 10m1-21 12 10" stroke="#7398a4" stroke-width="3"/>
    <path d="M99 78 83 46 99 39 116 65Z" fill="#354b58"/>
    <g transform="translate(86 41) rotate(12)">
      <path d="M-32-24-23-29H26L36-21 38 19 30 28-23 30-31 18Z" fill="#bd4b1e"/>
      <rect x="-35" y="-29" width="65" height="53" rx="8" fill="#ffb728"/>
      <path d="M-29-18v-4h32" stroke="#fff4b9"/>
      <rect x="-26" y="-19" width="48" height="30" rx="5" fill="#0f474c"/>
      <path d="M-20 4Q-15-15-3-14T16 4Z" stroke="none" fill="#247d72"/>
      <path d="M-20 4Q-15-14-3-14T16 4M-2 4 9-10" stroke="#69ffbd" stroke-width="3.6"/>
      <path d="M-18 17h10M1 17h2m9 0h1" stroke-width="4"/>
    </g>
    <path d="m24 81-10-2m18-7-12-8m21-2-6-10" stroke="#73ffde" stroke-width="5"/>
  `,
  shovel: `
    <g transform="translate(94 84) rotate(49) scale(.933)">
      <path d="M-9-63H9V51H-9Z" fill="#b8572a"/>
      <path d="M-7-61H2V37H-7Z" fill="#f4a137" stroke="none"/>
      <path d="M-4-45V6" stroke="#ffe288" stroke-width="3"/>
      <path d="M-33-87-27-96H27L33-87 22-60 9-47H-10L-24-60Z M-16-81-10-67-4-62H5L15-81Z" fill-rule="evenodd" fill="#e67026"/>
      <path d="M-28-86-19-64-10-56H8L16-64" stroke="#ffca39" stroke-width="5"/>
      <rect x="-24" y="-96" width="48" height="15" rx="4" fill="#405564"/>
      <path d="M-17-91H3" stroke="#b5d3d1"/>
      <path d="M-11-49H11V-36H-11Z" fill="#0f938e"/>
      <path d="M-43 25-38 62Q-31 84 0 98Q31 84 38 62L43 25Z" fill="#577486"/>
      <path d="M-34 37-30 67-11 86 20 75 32 38Z" fill="#a7bfca" stroke="none"/>
      <path d="M-34 37-29 64-9 82-18 38Z" fill="#e2f1ef" stroke="none"/>
      <path d="M0 96 14 62 32 38 28 71Z" fill="#7d9cb0" stroke="none"/>
      <path d="M-42 37H42L45 24H-45Z" fill="#324958"/>
      <path d="M-37 29H-21M17 29H34" stroke="#8eb9bf"/>
      <path d="M-12 13H12L10 45 1 70-10 45Z" fill="#577a8b"/>
      <path d="M-6 18V41L-1 53" stroke="#bce3e3" stroke-width="5"/>
      <path d="M-12 8H12V21H-12Z" fill="#21c2ad"/>
      <path d="M-30 70Q-19 83 0 91Q18 83 30 69" stroke="#d9f8f2" stroke-width="4"/>
      <path d="M17 50 19 43M23 52l2-8" stroke="#647f89" stroke-width="3"/>
    </g>
  `,
}

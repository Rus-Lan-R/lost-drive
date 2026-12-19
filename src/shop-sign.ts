// The mechanic and fascia belong to the shop, separate from the tiny field HUD.
export const keeper = `
<g stroke="#102632" stroke-width="5" stroke-linejoin="round" stroke-linecap="round">
  <path d="M21 128L43 110Q43 93 33 85Q19 77 13 93L22 96L24 108L13 114L3 106Q1 126 21 128Z" fill="#bad9df"/>
  <path d="M45 143L126 148L165 70C184 66 189 49 182 33L169 50L157 46L153 35L164 22Q133 19 132 53L92 108Z" fill="#67889b"/>
  <path d="M135 51Q135 29 156 26M156 61Q179 71 182 41M116 98L136 63" stroke="#c1e5e1" stroke-width="5"/>
  <path d="M29 147Q30 118 66 108L106 105Q142 113 148 147Z" fill="#f87c28"/>
  <path d="M49 137L45 117L62 108L77 133L101 130L112 108L131 115L121 150H45Z" fill="#198789"/>
  <path d="M58 119L63 130M116 119L112 128" stroke="#85fce1" stroke-width="6"/>
  <path d="M52 74Q33 69 37 94Q38 106 53 104L57 121L84 134L114 124Q138 118 139 76L129 52L50 51Z" fill="#ef8a43"/>
  <path d="M69 77L134 70Q140 106 119 119L90 125L69 111Z" fill="#ffb85a" stroke="none"/>
  <path d="M50 66L71 70L66 86L64 96Q72 110 88 106L119 103L132 96Q143 123 110 136L84 137L62 124L51 104Z" fill="#744037"/>
  <path d="M59 102Q79 123 95 118L111 118L130 106Q113 141 81 126Z" fill="#a75533" stroke="none"/>
  <path d="M81 109Q104 110 124 102Q118 122 104 124Q92 123 81 109Z" fill="#fff5cc" stroke-width="3.4"/>
  <path d="M81 92Q70 94 65 106Q87 114 105 101Q116 109 136 102Q124 88 116 88Z" fill="#693931" stroke-width="4"/>
  <path d="M78 99L91 96M115 95L124 96" stroke="#d07540" stroke-width="4"/>
  <path d="M100 81Q102 75 109 78L117 88Q109 100 97 91" fill="#fa843c" stroke-width="3.5"/>
  <path d="M77 80Q82 73 89 78M119 76Q123 69 129 74" stroke-width="5.5"/>
  <path d="M42 62Q30 22 83 13Q127 7 138 52L152 56Q155 68 69 71L40 70L29 66L29 58Z" fill="#ff8d16"/>
  <path d="M44 52Q44 24 78 18L119 26L107 43L62 54Z" fill="#ffc628" stroke="none"/>
  <path d="M84 42L74 14L89 8L99 10L107 40" fill="#ffbc20"/>
  <path d="M82 18L89 16L94 30M48 44Q50 35 59 32" stroke="#fff2a6" stroke-width="6"/>
  <path d="M32 49L136 37L140 51L40 66Z" fill="#433536"/>
  <path d="M63 69L147 56L153 60Q157 71 83 73Z" fill="#ffba29"/>
  <path d="M37 50L77 41L104 38L133 35L140 48L110 53L98 48L84 50L78 60L44 65Z" fill="#eb7529"/>
  <g transform="rotate(-8 93 49)">
    <rect x="58" y="32" width="41" height="30" rx="11" fill="#577179"/>
    <rect x="101" y="32" width="35" height="30" rx="11" fill="#577179"/>
    <rect x="63" y="36" width="31" height="21" rx="7" fill="#1ab5aa" stroke-width="3"/>
    <rect x="106" y="36" width="26" height="21" rx="7" fill="#1ab5aa" stroke-width="3"/>
    <path d="M68 48L74 41M76 51L85 41M111 50L119 41" stroke="#adffe5" stroke-width="4"/>
  </g>
  <path d="M41 142L22 132L25 111L19 93L20 74Q30 70 35 82L38 92L52 84L62 88L69 104L59 127Z" fill="#ffaf23"/>
  <path d="M21 97L34 111L55 111L57 129L38 136L25 124Z" fill="#d25b20" stroke="none"/>
  <path d="M41 97L57 92M45 106L62 101" stroke-width="3.6"/>
  <path d="M15 134L25 119L53 131L48 151H24Z" fill="#1ab5aa"/>
  <path d="M25 140L29 133L39 137" stroke="#b9ffe1" stroke-width="4"/>
  <path d="M21 151H150" stroke-width="6"/>
</g>`

// Monochrome category markers are tinted by the active tab.
export const symbols = [
  '<path d="M9 8V6Q9 3 12 3Q15 3 15 6V8M5 20V11Q5 7 9 7H15Q19 7 19 11V20Q19 21 17 21H7Q5 21 5 20ZM5 13H3V19H5M19 13H21V19H19M9 21V15H15V21M10 11H14"/>',
  '<path d="M2 15V7H13L16 14H18L21 10V18H18M10 6V3H7M10 7V12H15M9 17H12"/><circle cx="6" cy="17" r="3.5"/><circle cx="15" cy="18" r="2.5"/>',
  '<path d="M2 21V10L9 6V11L15 7V11H17L18 3H21L22 21ZM6 16H7M12 16H13M18 16H19"/>',
  '<circle cx="10" cy="10" r="7.4"/><path d="M15.5 15.5L21 21M7 10Q7 7 10 7"/>',
  '<path d="M8 15Q8 13 6.5 11.5A7 7 0 1 1 17.5 11.5Q16 13 16 15ZM9 18H15M10.5 21H13.5M12 15V10L10 8M12 10L14 8"/>',
  '<rect x="4" y="7" width="16" height="13" rx="4"/><path d="M11 3H13M12 4V7M2 12V16M22 12V16M9 12V14M15 12V14M10 17H14"/>'
]

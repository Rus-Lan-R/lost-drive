const coin = (edge:string, face:string, light:string, emblem:string) => `
 <circle cx="12" cy="12" r="10.4" fill="${edge}" stroke="${face}" stroke-width="1.9"/>
 <circle cx="12" cy="11.6" r="9.2" fill="${face}" stroke="${light}" stroke-width="1.5"/>
 <path d="M3.2 7.2a10 10 0 0 1 4.7-4.6" stroke="#fff" stroke-width="1.1" opacity=".75"/>
 <g stroke="none">${emblem}</g>`

const shapes:Record<string,string>={
 coinTin:coin('#087578','#1dd4bf','#aaffeb',`
  <g transform="rotate(-16 12 12)">
   <path d="M8.5 5.5h7L16.7 8v7.6l-1.2 2.3h-7l-1.2-2.3V8Z" fill="#ed3657" stroke="#244058" stroke-width="1.1"/>
   <path d="M15 7.4h1.1v8.1l-.9 1.7h-1.5Z" fill="#bb163d"/>
   <path d="M8.1 5.4h7.8M8.1 18h7.8" stroke="#27435c" stroke-width="2.1"/>
   <path d="M8.1 5.3h7.8M8.1 17.9h7.8" stroke="#efffff" stroke-width="1.4"/>
   <path d="M8.9 8.1v2.4" stroke="#ffb6b2" stroke-width="1.2"/>
   <path d="M13.7 7.1 9 12.6h2.6l-.9 3.9 4.7-5.8h-2.7Z" fill="#ffef95"/>
  </g>`),
 coinRat:coin('#5426a5','#9761f1','#e3bdff',`
  <g transform="rotate(9 12 12)">
   <g fill="#ff83a5" stroke="#373154" stroke-width="1.1">
    <circle cx="7.2" cy="8.3" r="3.2"/><circle cx="16.8" cy="8.3" r="3.2"/>
   </g>
   <path d="M6.4 13a5.6 5.8 0 0 1 11.2 0c0 2.1-3.8 5.9-5.6 5.9S6.4 15.1 6.4 13Z" fill="#c8d4ec" stroke="#373154" stroke-width="1.1"/>
   <ellipse cx="12" cy="15.8" rx="3.4" ry="2.6" fill="#fff3df"/>
   <path d="M9.5 11.9v.7m5-.7v.7" stroke="#28223f" stroke-width="1.9"/>
   <path d="M10.5 15.4c0-1.3 3-1.3 3 0 0 1-1.5 1.8-1.5 1.8s-1.5-.8-1.5-1.8Z" fill="#ec517e"/>
   <path d="m8.3 14.8-3.3-.7m3.7 2-2.6.9m9.6-2.2 3.3-.7m-3.7 2 2.6.9" stroke="#392853" stroke-width=".9"/>
  </g>`),
 coinBag:coin('#46921d','#a7ea3e','#ebffab',`
  <path d="m10.9 8-2.5-3 2.8-.4L12 6l2.5-1.4 1.4.8L13.1 8Z" fill="#405470" stroke="#182639" stroke-width="1.1"/>
  <path d="M10.6 8.2c-2 1.7-5.1 4.4-5.1 7 .1 2.7 2.6 3.4 6.5 3.4s6.4-.7 6.5-3.4c0-2.6-3.1-5.3-5.1-7Z" fill="#253548" stroke="#132432" stroke-width="1.2"/>
  <path d="M7.4 15q.6-3 3.8-5M14 10l1.6 2.6" stroke="#6583a2" stroke-width="1.6"/>
  <path d="m15.9 14 .9 2.6H11Z" fill="#162235"/>
  <path d="M10 8h4.1" stroke="#ff783b" stroke-width="2.2"/>
  <path d="M10.2 7.7h2.6" stroke="#ffd558" stroke-width="1.1"/>`),
 coinBird:coin('#1062a9','#3caefa','#bcefff',`
  <path d="M5.1 15.4q3.3-2.8 3.3-6.1c0-6.4 8.4-6.3 8.4-.6q-1.6 2.8.8 8.2-6.6 5.3-12.5-1.5Z" fill="#545277" stroke="#252e50" stroke-width="1.15"/>
  <path d="M9 8.7q.5-5.1 5.5-3-3.7.3-5.5 3Z" fill="#929cc8"/>
  <path d="M8.7 11q3 2.2 6.8 0l.2 1.8-4 2.9-4-2.4Z" fill="#23d2b3"/>
  <path d="M7.9 12.8q4.5 2.9 7.8 0l.8 2.2-5.8 2.8-4-3.4Z" fill="#ad74cf"/>
  <path d="M5.9 15.5q5.1 3.1 10.6-.9l.8 2.1q-6.3 4.9-11.4-1.2Z" fill="#b4c2dd"/>
  <circle cx="13.1" cy="8.3" r="2" fill="#ffb128"/>
  <circle cx="13.4" cy="8.3" r="1" fill="#16233f"/>
  <path d="m16.6 8 3.7 2.2-4.6.3Z" fill="#ffa435" stroke="#273050" stroke-width=".9"/>
  <path d="m15.7 8.3 1.2.5" stroke="#fffceb" stroke-width="1.4"/>`),
 coinFlip:coin('#ba3448','#ff705c','#ffcc9f',`
  <g transform="rotate(28 12 12)">
   <path d="M7.3 8c0-4.7 9.3-6.2 9.3-.5 0 3.8-1.4 4.9-1.1 8.9.3 4.6-7.3 4.5-7.1-.2.1-3.4-1.1-5.3-1.1-8.2Z" fill="#ffcb39" stroke="#6d2745" stroke-width="1.2"/>
   <path d="M8 9.6Q6.8 5 13.6 4.9Z" fill="#fff5a5"/>
   <path d="m9.1 15.5 5.9-2.6-.1 2.5-5.8 2.3Z" fill="#fff7ba"/>
   <path d="M7.6 12.5Q8 9.8 11.9 7.8q3.8 1.8 4.2 4.7" stroke="#133f62" stroke-width="3.1"/>
   <path d="M7.6 12Q8 9.5 11.9 7.5q3.8 1.8 4.2 4.5" stroke="#34ffe0" stroke-width="1.7"/>
  </g>`),
 digbot:`
  <path d="M15 13 8 3 2.8 12" stroke="#ffa126" stroke-width="3.8"/>
  <circle cx="8" cy="3" r="1.7" fill="#34475c" stroke="#ffd776" stroke-width="1.3"/>
  <path d="m2 11.8 3 .3 1.3 3 3.1.4-2.3 2.3Q.6 18.4 2 11.8Z" stroke="#c9e3ee" fill="#6490ac" stroke-width="1.5"/>
  <path d="M12.3 10q0-4 3.8-4h2q4 0 4 4v6.7H10.5v-4.2l1.8-.8Z" fill="#fa6019" stroke="#ffad3a" stroke-width="1.75"/>
  <rect x="12.5" y="8.3" width="8.5" height="5.3" rx="2.3" fill="#1c3348" stroke="none"/>
  <path d="M14.8 10.6v.7m3.7-.7v.7" stroke="#63ffea" stroke-width="2"/>
  <path d="m17.8 3.6.2-1.1" stroke="#7cfbe4" stroke-width="3.3"/>
  <rect x="8.5" y="16.7" width="14.1" height="5.4" rx="2.7" fill="#2e435e" stroke="#a6c2d8" stroke-width="1.5"/>
  <path d="M11.6 19.4h.1m3.8 0h.1m3.8 0h.1" stroke="#ffd16c" stroke-width="2.1"/>`,
 stacker:`
  <rect x="13.1" y="11" width="8.8" height="9.8" rx="2" fill="#2872da" stroke="#69baff" stroke-width="1.6"/>
  <path d="M14.5 20.5h6" stroke="#accef0" stroke-width="3.7"/>
  <path d="M16.3 4V2" stroke="#ffbb3f" stroke-width="2.6"/>
  <rect x="9.1" y="3.7" width="13.4" height="9.5" rx="3.3" fill="#edfaff" stroke="#7cbaff" stroke-width="1.5"/>
  <rect x="10.2" y="5.8" width="10.5" height="5.6" rx="2.5" fill="#1b3657" stroke="none"/>
  <path d="M13 8.1v1m4.4-1v1" stroke="#79f8ff" stroke-width="2.3"/>
  <path d="M17.8 15.5 12 17" stroke="#c5eeff" stroke-width="2.6"/>
  <rect x="1.6" y="10.7" width="8.4" height="7.8" rx=".8" fill="#df7728" stroke="#ffbf69" stroke-width="1.5"/>
  <path d="M4.4 10.5h2.8V15l-1.4-.9-1.4.9Z" fill="#ffe7ae" stroke="none"/>
  <path d="M12.1 13.6v6.9H2" stroke="#65aeff" stroke-width="2.4"/>`,
 sortbot:`
  <path d="M3 9l-1 4m19-4 1 4" stroke="#7ceffd" stroke-width="2.1"/>
  <path d="M8 11 5 15l2 4m9-8 3 4-2 4" stroke="#a7c7d9" stroke-width="2.1"/>
  <path d="M7.8 16.2H6l1.9 4m8.3-4H18l-1.9 4" stroke="#ffba35" stroke-width="2.4"/>
  <path d="M3.5 5.7 3 8.3m17.5-2.6.5 2.6" stroke="#ffd255" stroke-width="3.9"/>
  <rect x="5.2" y="3.8" width="13.6" height="8.7" rx="3" fill="#119d98" stroke="#56f7ce" stroke-width="1.6"/>
  <circle cx="12" cy="7.8" r="5" fill="#183249" stroke="#ffc33a" stroke-width="1.9"/>
  <circle cx="12" cy="7.8" r="2.6" fill="#17cbca" stroke="none"/>
  <circle cx="11.3" cy="7.1" r="1.3" fill="#edffff" stroke="none"/>
  <rect x="9.6" y="16.6" width="4.8" height="4.8" rx=".6" transform="rotate(-12 12 19)" stroke="#5fedb6" stroke-width="1.4" fill="#144547"/>
  <path d="M8.7 18.6h6.6" stroke="#ecffff" stroke-width="1.5"/>`,
 piler:`
  <path d="M3.2 9 2 14m18.8-5 1.2 5" stroke="#74f6ff" stroke-width="2.3"/>
  <path d="M3.7 6.8 3 9.5m17.3-2.7.7 2.7" stroke="#ff872c" stroke-width="4.3"/>
  <path d="M8 10l-3 3 .8 3M16 10l3 3-.8 3" stroke="#abcbd5" stroke-width="2.3"/>
  <path d="M12 2.6V4" stroke="#ff6d43" stroke-width="3.7"/>
  <rect x="5.3" y="3.6" width="13.4" height="8.8" rx="2.8" fill="#ff9d22" stroke="#ffdb57" stroke-width="1.7"/>
  <rect x="6.6" y="5.6" width="10.8" height="5.3" rx="2.3" fill="#1a3648" stroke="none"/>
  <path d="M9.8 7.8v.9m4.4-.9v.9" stroke="#8affed" stroke-width="2.2"/>
  <path d="M7 19l2.5-4 2 .8 3-2 3 5" fill="#638196" stroke="#bcd8e8" stroke-width="1.3"/>
  <path d="M3.5 19.5 5 14l4 4h6l4-4 1.5 5.5Z" fill="#ee6918" stroke="#ffb228" stroke-width="1.9"/>
  <path d="M5 20v1.7M9.6 20v1.7m4.8-1.7v1.7M19 20v1.7" stroke="#d1e5ed" stroke-width="2.4"/>`,
 radar:`
  <path d="M10 13 4.5 21.8M10 14v7.8M10 13l5.5 8.8" stroke="#a9bfd9" stroke-width="2.2"/>
  <rect x="6" y="13.5" width="8" height="3.6" rx="1" fill="#117784" stroke="#64eed6" stroke-width="1.45"/>
  <path d="M3 3.5 16.7 13Q10 17.6 5 13.6 1.2 10.3 3 3.5Z" fill="#946bf2" stroke="#d1aeff" stroke-width="1.8"/>
  <path d="m3 3.5 13.7 9.6" stroke="#f6efff" stroke-width="2"/>
  <path d="m8 10.9 4.6-6.2" stroke="#f6efff" stroke-width="1.9"/>
  <circle cx="12.5" cy="4.8" r="2.1" fill="#57fbd6" stroke="none"/>
  <path d="M16.8 4.5q1.8 1.2 1.6 3.7m.2-6.6q4.3 2 3.7 7.6" stroke="#60fbdc" stroke-width="1.9"/>`,
 spider:`
  <g stroke="#859eb1" stroke-width="2.6">
   <path d="M7.2 10 3.3 7.8 1.4 14M16.8 10l3.9-2.2 1.9 6.2"/>
   <path d="M9 12 5 14.4 3.3 20M15 12l4 2.4 1.7 5.6" stroke="#c1d4df" stroke-width="3.3"/>
   <path d="M9 12 5 14.4 3.3 20M15 12l4 2.4 1.7 5.6" stroke="#38445d" stroke-width="1.5"/>
  </g>
  <g fill="#f3801b" stroke="#ffce51" stroke-width="1.2">
   <circle cx="5" cy="14.4" r="1.6"/><circle cx="19" cy="14.4" r="1.6"/>
  </g>
  <path d="M9.4 13h5.2l-.5 5.6-2.1 4.1-2.1-4.1Z" fill="#55718a" stroke="#b7cddf" stroke-width="1.2"/>
  <path d="m9.2 17.5 5.6-1.8m-5 4.5 4.4-1.4" stroke="#effaff" stroke-width="1.65"/>
  <path d="M5.2 7.8q0-5.5 6.8-5.5t6.8 5.5v3.4L16 14H8l-2.8-2.8Z" fill="#f99316" stroke="#ffce43" stroke-width="1.7"/>
  <path d="M7 5.8q1-3 5-3t5 3Z" fill="#ffe16d" stroke="none"/>
  <rect x="6.3" y="6.3" width="11.4" height="6.1" rx="2.5" fill="#1c3747" stroke="none"/>
  <path d="M9.5 8.9v1m5-1v1" stroke="#6dffe9" stroke-width="2.5"/>`,
 drone:`
  <path d="M6 3v2l4 3m8-5v2l-4 3" stroke="#61899a" stroke-width="2.3"/>
  <path d="M3 2.3h6m6 0h6" stroke="#8ecacb" stroke-width="1.8"/>
  <path d="M9 11 6 16m9-5 3 5" stroke="#c7dce2" stroke-width="1.45"/>
  <path d="M9 10H5L3.6 8V7m11.4 3h4l1.4-2V7" stroke="#13ab9d" stroke-width="2.4"/>
  <path d="M1.1 6.6h5.2m11.4 0h5.2" stroke="#e1fff9" stroke-width="2.1"/>
  <path d="M7 9.3 8 6.8q.4-1.3 2-1.3h4q1.6 0 2 1.3l1 2.5-1.8 3.2H8.8Z" fill="#10b8ac" stroke="#76ffdb" stroke-width="1.7"/>
  <rect x="8.2" y="8" width="7.6" height="3.5" rx="1.7" fill="#183a50" stroke="none"/>
  <path d="M10.4 9.7h.1m3 0h.1" stroke="#a2fff2" stroke-width="1.8"/>
  <rect x="5.7" y="15.1" width="12.6" height="7.1" rx="1.1" fill="#f48122" stroke="#ffce61" stroke-width="1.5"/>
  <path d="M10.4 15h3.2v4.8l-1.6-1-1.6 1Z" fill="#ffefb2" stroke="none"/>`,
 trophy:'<path d="M6 5H1.5q.2 7 6.3 7m10.2-7h4.5q-.2 7-6.3 7" stroke="#ffbc36" stroke-width="2.1"/><path d="M12 14v5" stroke="#f49b1c" stroke-width="4.3"/><path d="M5.6 2.5h12.8l-.6 7.2q-.5 5-5.8 5.9-5.3-.9-5.8-5.9Z" fill="#ffbc22" stroke="#ffdf6e" stroke-width="1.6"/><path d="m12 4 1.5 3 3.3.5-2.4 2.3.6 3.2-3-1.5L9 13l.6-3.2-2.4-2.3 3.3-.5Z" fill="#974613" stroke="none"/><path d="M5 2.5h14" stroke="#fff1ae" stroke-width="2"/><path d="M7.8 18.5h8.4l1.5 3.5H6.3Z" fill="#c2681d" stroke="#ffd24c" stroke-width="1.7"/>',
 medal:'<path d="M2.5 2h6.2l6.3 10H8.8Z" fill="#de3445" stroke="#ff7968" stroke-width="1.5"/><path d="M21.5 2h-6.2L9 12h6.2Z" fill="#109e9f" stroke="#77f5d5" stroke-width="1.5"/><circle cx="12" cy="15.4" r="7" fill="#a85918" stroke="#ffcb3e" stroke-width="1.8"/><path d="m12 9.6 1.7 3.6 4 .5-2.9 2.8.7 4-3.5-1.9-3.5 1.9.7-4-2.9-2.8 4-.5Z" fill="#ffdf59" stroke="none"/><path d="m12 9.6 1.7 3.6-1.7 2-5.7-1.5 4-.5Z" fill="#fff4b9" stroke="none"/>',
 laurel:'<g fill="#ffcd44" stroke="none"><path id="wreath" d="M11.3 21.6Q6.5 23.4 4 19q2-.6 3.7 0-4.9.4-6.1-4.6 2-.1 3.4 1.1Q.6 14.2.6 9.7q2.2.5 3.1 2.4Q.3 8.3 2.2 5q1.6 1.3 1.9 3.4Q3.1 3.5 7.8 1.5q-.1 3.8-3.2 6.1-.5 1.7-.5 2.9.4-2.2 2.9-3.2Q7.2 10 4.2 13l.6 2q.1-2.4 2.2-3-.1 3.1-1.4 4.5l1.9 2q-.6-1.4-.1-3.6 2.8 1.9 2.4 4.8l2.1.6Z"/><use href="#wreath" transform="translate(24 0) scale(-1 1)"/></g><path d="m12 4.9 1.6 3.4 3.8.5-2.8 2.7.7 3.8-3.3-1.8-3.3 1.8.7-3.8-2.8-2.7 3.8-.5Z" fill="#ffa421" stroke="#fff0a1" stroke-width="1.1"/>',
 streak:'<path d="M11.6 1.4q.7 3.5-3.7 7.3L6.1 6.2Q-1.7 19.6 11.5 22q12.9-.4 8-14.9-1.1 2-2.7 2.4-.1-5.3-5.2-8.1Z" fill="#ff6320" stroke="#ff9542" stroke-width="1.5"/><path d="M12.7 8.7q.5 2.5-3.7 5.5-1.3.9-1.3 3.4a4.8 4.8 0 0 0 9.5-.5q0-2.9-4.5-8.4Z" fill="#ffcd33" stroke="none"/><path d="M12.4 21.8q-3.7-1.2.4-6.5 4.6 4.9-.4 6.5Z" fill="#fff5c2" stroke="none"/>',
 diamond:'<path d="M1.5 9 6.1 3h11.8l4.6 6L12 21.8Z" fill="#11b3ba" stroke="#90fff7" stroke-width="1.6"/><path d="m1.5 9 4.6-6L8 9Zm6.5 0 4-6 4 6Z" fill="#c9fff6" stroke="none"/><path d="m6.1 3 1.9 6 4-6Zm9.9 6L12 3h5.9Z" fill="#59fdd4" stroke="none"/><path d="m16 9-4 12.8L22.5 9Z" fill="#1579a7" stroke="none"/><path d="m8 9 4 12.8L16 9Z" fill="#28ffda" stroke="none"/><path d="M2 9h20" stroke="#e1fff9" stroke-width="1.1"/>',
 bitcoin:'<circle cx="12" cy="12" r="10.4" fill="#e5811c" stroke="#ffc440" stroke-width="1.9"/><circle cx="12" cy="11.6" r="9.2" fill="#ffbf26" stroke="#ffed8b" stroke-width="1.5"/><g transform="rotate(14 12 12)" stroke="#8c4613"><path d="M7.5 6.9h5.8q5.3 0 2 4.7 2.1.3 2.1 2.6 0 2.9-4.1 2.9H7.5m1.7-10v10m.4-5.4h4.8" stroke-width="2.1"/><path d="M10.5 4.6v2m3.1-2v2m-3.1 10.6v2.2m3.1-2.2v2.2" stroke-width="1.5"/></g>',
 mountain:'<path d="M11 12V2" stroke="#ffeac4" stroke-width="1.8"/><path d="m11.5 2 8.9 2.1-8.9 3.3Z" fill="#ef3440" stroke="#ff7460" stroke-width="1.4"/><path d="m1.6 21 2.2-5.3 2.8-.6L9 10.6l4.6-.8 3.4 4.4 2.4.8 3 6Z" fill="#7e8cac" stroke="#bfdae2" stroke-width="1.5"/><path d="M1.6 21 7 17l1.7 3.9ZM11 18l2.6-8.2 3.4 4.4ZM13.4 21l3.6-6.8 5.4 6.8Z" fill="#3e536f" stroke="none"/><path d="M6.6 15.1 9 10.6l4.6-.8-2.4 4-1.5-.9-1.3 2.6Z" fill="#ebf5f3" stroke="none"/><path d="m8 18 3.5-1 1.2 3.7H9Z" fill="#ea8341" stroke="none"/>',
 grocer:'<path d="M4 8h16v12H4Z" fill="#194947" stroke="#ffc96b" stroke-width="2"/><path d="M4.5 3h15l3 5q0 4-4.2 2-2.1 2.6-4.2 0-2.1 2.6-4.2 0-2.1 2.6-4.2 0Q1.5 12 1.5 8Z" fill="#12b486" stroke="#73f3bb" stroke-width="1.5"/><path d="M7.5 3h3l-.6 7q-2.1 2.6-4.2 0Zm6 0h3l1.8 7q-2.1 2.6-4.2 0Z" stroke="none" fill="#fff6ce"/><g stroke-width="1.2"><circle cx="7" cy="16" r="2.4" fill="#ef3c44" stroke="#ff8976"/><circle cx="12" cy="15.5" r="2.5" fill="#ffa919" stroke="#ffe369"/><circle cx="17" cy="16" r="2.4" fill="#66cd3f" stroke="#c6f475"/><path d="M2.5 18h19l-1 4h-17Z" fill="#c36a2a" stroke="#ffd38f"/></g>',
 bike:'<g stroke="#d5e8ee" stroke-width="2" fill="#233949"><circle cx="5.4" cy="17.1" r="4.1"/><circle cx="18.6" cy="17.1" r="4.1"/></g><path d="m5.4 17.1 4.1-6.7h6.8l-4.9 6.7h-6l6.1.1L8.7 8" stroke="#61eac3" stroke-width="1.8"/><path d="M18.6 17.1 15.1 6h4.2l.7 1.5" stroke="#66e3dc" stroke-width="2"/><path d="M7.7 7.5H11" stroke="#ffdda3" stroke-width="2.4"/><rect x="1.4" y="2.5" width="7.6" height="7.7" rx="1.1" fill="#ff6c23" stroke="#ffcb57" stroke-width="1.4"/><path d="m4.2 4.5 2.1 1.8-2.1 1.8" stroke="#fffae9" stroke-width="1.6"/><circle cx="11.5" cy="17.1" r="1.4" fill="#ffc348" stroke="none"/>',
 snack:'<path d="M12 10Q12 5 9 3" stroke="#f1b466" stroke-width="1.9"/><path d="M12.4 6Q12.9.8 19 1.6q-.8 5-6.6 4.4Z" fill="#8de54a" stroke="#bbf777" stroke-width="1"/><path d="M12 8C3.5 3.3-.7 12.5 6.2 21c1.9 2.2 4.1.3 5.8.3s4 2 5.8-.3C24.7 12.5 20.5 3.3 12 8Z" fill="#f23943" stroke="#ff8075" stroke-width="1.5"/><path d="M19.2 10.6Q18.9 18.8 9 20.4c2-.7 4.5-.4 5.8.2 3.4 1.2 6.6-7.4 4.4-10Z" fill="#bd2841" stroke="none"/><path d="M6.7 13.9Q6 10.8 9 10.3" stroke="#ffe9c6" stroke-width="2.1"/>',
 lunch:'<path d="M2.2 15h19.6v3.4q0 2-2 2H4.2q-2 0-2-2Z" fill="#e89842" stroke="#ffda89" stroke-width="1.5"/><path d="M2 13h20l-1 2.5-2.5.3q-2.4 3.5-5.3.5l-3.1-.5q-2.1 3-4.5.4L2 16Z" fill="#58bf42" stroke="#a6ec5b" stroke-width="1.3"/><path d="M3 12h18" stroke="#ee4035" stroke-width="3.6"/><path d="M2 9h20l-1 2.2h-3l-3.5 3.4-3.5-3.4H3Z" fill="#ffc62e" stroke="#ffde40" stroke-width="1.3"/><path d="m2.4 9 8.4-5.4q1.2-.8 2.4 0L21.6 9Z" fill="#ffe1a0" stroke="#ffae4c" stroke-width="2"/><path d="M8 7.2h1m3-1.6h1" stroke="#fff4d0" stroke-width="1.4"/>',
 dinner:'<path d="M17.6 2 13 12m8.7-8.2L15 12" stroke="#ffae4a" stroke-width="1.9"/><path d="M5 7C7 5 3 4.8 5 2.7M10 6C12 4 8 3.8 10 1.7" stroke="#b6e9e6" stroke-width="1.7"/><path d="M4 13q0-5.6 4.3-3.1Q11 5.5 14 10q4-1 5 2" stroke="#ffd264" stroke-width="2.1"/><path d="M9 21h6" stroke="#c6ebe6" stroke-width="3"/><path d="M2 12h20q-1.8 9-10 9T2 12Z" fill="#e64e38" stroke="#ff8768" stroke-width="1.5"/><path d="M2.2 12h19.6" stroke="#fff1d8" stroke-width="2.2"/><path d="M6.5 15q.8 2 3.7 3" stroke="#ffbd83" stroke-width="1.8"/>',
 parcel:'<path d="M6 13 2.4 5Q1 1.4 4.4 1.5q1.9-.1 3 2.6l4.2 9Z" fill="#faad37" stroke="#ffda74" stroke-width="1.4"/><path d="M4.5 5.9 6.4 5M6 9l1.9-.9" stroke="#a84e19" stroke-width="1.4"/><path d="M16 12q-2-7 4-9 1.8 4.1-1.5 7.4Q20 7 23 7.7q.2 4.3-5 6.3Z" stroke="none" fill="#90e05d"/><path d="M13 8q-1-4-3-4 3-.8 4.4 1" stroke="#baf75d" stroke-width="1.6"/><circle cx="13" cy="10" r="3.8" fill="#f24147" stroke="#ff8177" stroke-width="1.3"/><path d="M3.2 10.2H21L19.5 22H4.7Z" fill="#d88a41" stroke="#ffcf8b" stroke-width="1.5"/><path d="M17 11h3l-1.1 10-4 .2Z" fill="#ac5929" stroke="none"/><path d="M8.5 14c0 5.6 6 5.6 6 0" stroke="#ffe4ad" stroke-width="1.9"/>',
 can:'<g transform="rotate(-14 12 12)"><path d="M7 3h10l1.5 3v12L17 21H7l-1.5-3V6Z" fill="#cc2546" stroke="#ff6975" stroke-width="1.5"/><path d="M7 3h10M7 21h10" stroke="#d1e3ea" stroke-width="2.6"/><path d="M8 6v5" stroke="#ff9ba1" stroke-width="1.4"/><path d="M14 6.5 8.5 13H12l-1 5 5-7h-3.5Z" fill="#fff3cf" stroke="#fff3cf" stroke-width=".8"/></g>',
 bottle:'<g transform="rotate(18 12 12)"><path d="M9.5 4h5v2c0 2 3 2 3 5v8q0 3-3 3h-5q-3 0-3-3v-8c0-3 3-3 3-5Z" fill="#168e92" stroke="#62f0d8" stroke-width="1.6"/><rect x="8.8" y="1.4" width="6.4" height="3.7" rx="1" fill="#ffc65a" stroke="none"/><path d="M7 11h10v5H7Z" fill="#b4f4dc" stroke="none"/><path d="M9 18h6" stroke="#54d6c2" stroke-width="1.6"/><path d="m9 10 1.5-1.7" stroke="#ddfff6" stroke-width="1.5"/></g>',
 wire:'<path d="M21 19h-4q-3 0-3-3V6" stroke="#d36a37" stroke-width="3"/><g transform="rotate(23 12 12)" stroke-width="2.7"><ellipse cx="14.5" cy="11.5" rx="6.4" ry="8.5" stroke="#dc6933"/><ellipse cx="11" cy="12" rx="6.4" ry="8.5" stroke="#f6924f"/><ellipse cx="7.5" cy="12.5" rx="5.5" ry="8.5" stroke="#ffc17c"/></g><path d="M19 19h3" stroke="#ffdb92" stroke-width="1.9"/>',
 iron:'<g stroke-width="1.3"><path d="M2 10 12 3h10v3l-4 3v3l4 1v2l-10 7H2v-3h3v-6H2Z" fill="#7990ad" stroke="#b9cee0"/><path d="M9 13 19 6v7L9 20Z" fill="#37475f" stroke="none"/><path d="m12 10 10-7H12L2 10Zm0 9 10-6h-4l-9 6Z" fill="#c9e1ed" stroke="#c9e1ed"/><path d="M2 10h10v3H9v6h3v3H2v-3h3v-6H2Z" fill="#e3f2f6" stroke="#8aa8bd"/></g>',
 board:'<g transform="rotate(-9 12 12)"><path d="M4 17h16v5H4Z" fill="#f6b83c" stroke="none"/><path d="M8 18v4m4-4v4m4-4v4" stroke="#65482a" stroke-width="1.3"/><rect x="2.5" y="3" width="19" height="15" rx="2" fill="#25915e" stroke="#77ed9a" stroke-width="1.6"/><path d="M5 7h4v3m10-3h-4m0 5h4v3M5 14h4" stroke="#d0f58b" stroke-width="1.6"/><rect x="8.2" y="6.4" width="7.6" height="8.4" rx="1" fill="#223542" stroke="#79baa0" stroke-width="1.2"/></g>',
 rare:'<path d="m2 16 4-7 6-2 3 5 5 1 2 5-6 3H7Z" fill="#eca31b" stroke="#ffd34d" stroke-width="1.6"/><path d="m2 16 7-2 3-7-6 2Zm7-2 6-2 5 1-6 4Z" fill="#fff192" stroke="none"/><path d="m9 14 5 3 2 4H7Z" fill="#ca7117" stroke="none"/><path d="m18 1 1.3 3.7L23 6l-3.7 1.3L18 11l-1.3-3.7L13 6l3.7-1.3Z" fill="#fff6ce" stroke="none"/>',
 store:'<rect x="3.5" y="8" width="17" height="13" rx="1" fill="#ffb637" stroke="#ffce63" stroke-width="1.5"/><path d="M6 13h6v5H6Zm8 0h4v8h-4Z" fill="#3d4651" stroke="none"/><path d="M5 3h14l3 6q0 4-4 1-2 3-4 0-2 3-4 0-2 3-4 0-4 3-4-1Z" fill="#cf7419" stroke="#ffca52" stroke-width="1.6"/><path d="M8 3h3l-1 7q-2 3-4 0Zm5 0h3l2 7q-2 3-4 0Z" fill="#fff0bd" stroke="none"/><path d="M5 3h14" stroke="#ffd967" stroke-width="2.2"/>',
 drop:'<path d="M12 3v12m-6-6 6 6 6-6" stroke="#f3eddc" stroke-width="2.8"/><path d="M3 17v3h18v-3" stroke="#aecacb" stroke-width="2.3"/>',
 task:'<rect x="3" y="4" width="16" height="17" rx="2" fill="#547487" stroke="#c5e5ee" stroke-width="1.7"/><path d="M8 2h6v4H8Z" fill="#ffba44" stroke="#ffdb83" stroke-width="1.4"/><circle cx="10.5" cy="12.5" r="4.3" fill="#183846" stroke="#a0eee2" stroke-width="2"/><circle cx="10.5" cy="12.5" r="1.3" fill="#ffc459" stroke="none"/><path d="m12 17 3 3 7-7" stroke="#144646" stroke-width="5"/><path d="m12 17 3 3 7-7" stroke="#7dffd2" stroke-width="2.7"/>',
 upgrade:'<path d="m3 10 9-7 9 7v4l-9-7-9 7z" fill="#76ffcd" stroke="#b4ffe9" stroke-width="1.4"/><path d="m3 18 9-7 9 7v4l-9-7-9 7z" fill="#32bd9f" stroke="#6bf8d0" stroke-width="1.4"/>',
 boots:'<path d="M3 5h9l1 5 4 3 3 1q2 1 2 5H3Z" fill="#bc5e29" stroke="#ffb460"/><path d="M3 5h8M4 9v5" stroke="#743924" stroke-width="3"/><path d="M9 8h4m-3 3h4m-2 3h4" stroke="#ffefbd" stroke-width="1.6"/><path d="M2 17h20v3h-3v1h-3v-1h-3v1h-2l-2-2H8v2H2z" fill="#353543" stroke="#aebdc0" stroke-width="1.3"/>',
 gloves:'<g transform="rotate(-13 12 12)"><path d="M8 18 3 11q-1-3 2-2l3 3V5q1-3 3-1V3q1.5-2 3 0l.4 1q2-2 3 .5v2q2-1.5 3 1V14l-3 5z" fill="#ed9835" stroke="#ffda83" stroke-width="1.6"/><path d="M11 5v4m3-4v4m3-2v3m-9 2q3-2 5 1" stroke="#9b4b22" stroke-width="1.4"/><rect x="7" y="17" width="11" height="4" rx="1" fill="#138e84" stroke="#8bffe2" stroke-width="1.6"/></g>',
 robot:'<path d="M12 7V3m-7 9v8m14-8v8" stroke="#c3d6db" stroke-width="3"/><circle cx="12" cy="3" r="1.5" fill="#fc633c" stroke="#ffb478"/><rect x="6" y="11" width="12" height="9" rx="2" fill="#178b88" stroke="#5ae5c7"/><rect x="3" y="6" width="18" height="9" rx="3" fill="#263848" stroke="#fff0c9" stroke-width="2.5"/><path d="M9 10v1m6-1v1" stroke="#7efedf" stroke-width="2.6"/><path d="M10 18h4" stroke="#ffbd48"/>',
 crusher:'<path d="M4 8h16v12H4z" fill="#3c3241" stroke="#ee7048"/><path d="M2 3h20l-3 6H5Z" fill="#d94930" stroke="#ffa06a"/><path d="m6 10 2 3 2-3 2 3 2-3 2 3 2-3M6 18l2-2 2 2 2-2 2 2 2-2 2 2" stroke="#f6e7ce" stroke-width="1.7"/><path d="M3 21h18" stroke="#ffb940" stroke-width="3"/>',
 sorter:'<path d="M3 3h18l-6 7H9Z" fill="#218f88" stroke="#70ffe0"/><path d="M12 10v2H6v4m6-4h6v4" stroke="#d6e8ee" stroke-width="2.3"/><path d="M2 16h8l-1 5H3Z" stroke="#ffda83" fill="#f39c29"/><path d="M14 16h8l-1 5h-6Z" fill="#ef6840" stroke="#ffae92"/>',
 dispatcher:'<path d="M6 10V2m7 6q0-3-3-3m7 3a7 7 0 0 0-7-7" stroke="#90fbe1"/><rect x="3" y="8" width="14" height="14" rx="2" fill="#236178" stroke="#9ed5dd"/><path d="M7 12h6" stroke="#7affe2" stroke-width="2.5"/><path d="M7 16h6m-6 3h4" stroke="#142d43" stroke-width="1.7"/><path d="M20 11v4" stroke="#ffba41" stroke-width="3"/>',
 house:'<path d="M5 10v11h14V10l-7-6Z" fill="#ffcf86" stroke="#ffefc6"/><path d="M18 7V3" stroke="#f1a647" stroke-width="3"/><path d="m2 11 10-8 10 8" stroke="#ff7346" stroke-width="3.2"/><path d="M9 21v-7h6v7" fill="#704031" stroke="#8a4b2e"/><circle cx="12" cy="10" r="1.5" fill="#196868" stroke="#7be9dc" stroke-width="1.3"/>',
 workshop:'<path d="m4 19 8-8a6 6 0 0 1 6-9l-4 4 4 4 4-4a6 6 0 0 1-8 7l-8 8q-4 2-4-2Z" fill="#91adbf" stroke="#eef9f4" stroke-width="1.6"/><path d="m9 14-5 5" stroke="#e77822" stroke-width="3.8"/><path d="M17 16h4l2 3-2 3h-4l-2-3Z" fill="#f1a028" stroke="#ffe08b" stroke-width="1.3"/><circle cx="19" cy="19" r="1.4" fill="#805029" stroke="none"/>',
 home:'<path d="M2 18h20" stroke="#c1cfd4" stroke-width="2.4"/><rect x="2" y="5" width="18" height="12" rx="3" fill="#dd7938" stroke="#ffcc83"/><path d="M3 13h16" stroke="#ffd780"/><path d="M5 8h5v3H5Zm8 0h4v9h-4Z" fill="#225466" stroke="#8ee4e1" stroke-width="1.4"/><circle cx="7" cy="18" r="2.8" fill="#2a343d" stroke="#c4d3d9"/><path d="M16 18v3" stroke="#c4d3d9"/>',
 fleet:'<g stroke-width="1.5"><path d="M2 14V7l2-4h8l2 4v7Z" fill="#da7e21" stroke="#ffd366"/><path d="M5 6h5v2H5" stroke="#614130" fill="#614130"/><path d="M3 13v3m8 3v2m9-2v2" stroke="#bdc9cf" stroke-width="3"/><path d="M8 19v-6l2-5h10l2 5v6Z" fill="#198c8c" stroke="#89f9db"/><path d="M11 13l1-3h6l1 3Z" fill="#273c50" stroke="#273c50"/><path d="M4 11h1m6 5h1m6 0h1" stroke="#fff3be" stroke-width="2.3"/></g>',
 lot:'<path d="m2 15 10-5 10 5-10 6Z" stroke="#72d6bf" fill="#1a6c69"/><path d="M2 15v-4m20 4v-4M12 21v-3" stroke="#c2dede"/><path d="m6 6 6-3 6 3v7l-6 3-6-3Z" fill="#c57d36" stroke="#ffd68b" stroke-width="1.5"/><path d="m6 6 6 3 6-3m-6 3v7" stroke="#ffdd98" stroke-width="1.5"/>',
 scanner:'<circle cx="12" cy="12" r="10" fill="#164f50" stroke="#7fffe0"/><circle cx="12" cy="12" r="5.7" stroke="#30a693" stroke-width="1.3"/><path d="M12 12V3q6 0 8 5Z" fill="#328c7d" stroke="none"/><path d="m12 12 8-5" stroke="#bcffe3" stroke-width="2.2"/><circle cx="8" cy="15" r="2.2" fill="#ffb130" stroke="#ffe59b" stroke-width="1.3"/>',
 witness:'<path d="M2 21v-3q2-5 7-5t7 5v3Z" fill="#167d85" stroke="#75ddda"/><circle cx="9" cy="10" r="4.5" fill="#ed9d66" stroke="#ffcb95"/><path d="M4 9q0-6 5-6t5 6h2Z" fill="#da7e21" stroke="#ffcb4c"/><path d="M14 3h8v7h-3l-3 3v-3h-2Z" stroke="#ffedc7" fill="#395769" stroke-width="1.5"/><path d="M17 6.5h2" stroke="#fff2ca" stroke-width="1.6"/>',
 photo:'<g transform="rotate(-10 12 12)"><rect x="3" y="3" width="18" height="18" rx="1.5" fill="#ffe8bb" stroke="#fff5dc"/><path d="M5 5h14v12H5Z" fill="#4f96ac" stroke="none"/><circle cx="15" cy="8" r="2" fill="#ffcf56" stroke="none"/><path d="m5 14 4-5 5 5 2-2 3 3v2H5Z" stroke="none" fill="#235965"/></g>',
 beam:'<path d="M10 10 22 3v18L10 14Z" fill="#eab642" stroke="#ffe7a4" stroke-width="1.5"/><path d="M12 12h7" stroke="#fff9c9"/><rect x="2" y="9" width="7" height="6" rx="1.5" fill="#198e87" stroke="#9bffdf"/><path d="m7 9 4-2v10l-4-2Z" fill="#eb8a25" stroke="#ffc463" stroke-width="1.7"/>',
 flood:'<path d="M12 11v10m-6 0h12" stroke="#c4d5db" stroke-width="2.8"/><path d="M5 10v5h14v-5" stroke="#758999" stroke-width="2.5"/><g transform="rotate(-12 12 8)"><rect x="3" y="3" width="18" height="10" rx="2" fill="#374854" stroke="#ffb133"/><rect x="6" y="5.5" width="12" height="5" rx="1" fill="#fff5bf" stroke="#ffd96f" stroke-width="1.3"/></g>',
 towers:'<path d="m2 22 4-12 4 12M5 18h3m5 4 4-14 5 14m-8-5h6" stroke="#a7c6d3" stroke-width="1.9"/><g fill="#ffe498" stroke="#f3a629" stroke-width="1.6"><rect x="1.5" y="5" width="9" height="6" rx="1"/><rect x="13" y="2" width="9.5" height="6" rx="1"/></g><path d="M6 6v4m11.7-7v4" stroke="#f3a629" stroke-width="1.4"/>',
 portable:'<path d="M7 10V6a5 4 0 0 1 10 0v4" stroke="#9cffe5" stroke-width="2.3"/><path d="M7 9h10l1 10H6Z" fill="#ffd259" stroke="#ffe6a5"/><path d="M12 11v5" stroke="#fffbd6" stroke-width="3.2"/><path d="M5 9 8 6h8l3 3ZM4 21l2-3h12l2 3Z" fill="#1a817f" stroke="#65e3c3" stroke-width="1.6"/><path d="M2 13h1m18 0h1" stroke="#ffe9aa"/>',
 arm:'<path d="M2 22h12l-1-4H3z" fill="#238a84" stroke="#6bf8d0"/><path d="m8 17-4-9 8-4 6 4" stroke="#703c15" stroke-width="6"/><path d="m8 17-4-9 8-4 6 4" stroke="#ffb43b" stroke-width="4"/><g fill="#284556" stroke="#ffdf84"><circle cx="4" cy="8" r="2.6"/><circle cx="12" cy="4" r="2.3"/><rect x="15" y="7" width="6" height="4" rx="1"/></g><path d="m16 12-2 3 2 3m4-6 2 3-2 3" stroke="#c9e6eb" stroke-width="2.2"/>',
 bed:'<path d="M2 5v15m20-7v7M2 16h20" stroke="#ffc36a" stroke-width="2.8"/><path d="M5 12V8h3q3 0 3 4Z" fill="#ffefc6"/><path d="M12 7h5q5 0 5 5v1H12Z" fill="#2cae99" stroke="#79ffdb"/>',
 energy:'<path d="M14 2 4 14h7l-1 8 10-13h-7z" fill="#ffc43c" stroke="#ffe090"/>',
 food:'<path d="M12 8q0-5 5-6" stroke="#a2e864" stroke-width="3"/><path d="M12 8C3 3-1 12 6.5 21c1.6 1.5 3.5 0 5.5 0s4 1.5 5.5 0C25 11 21 3 12 8Z" fill="#e96139" stroke="#ff9678"/><path d="M6 13q0-2 2-2" stroke="#ffe1b8"/>',
 torch:'<g transform="rotate(38 12 12)"><rect x="9" y="10" width="6" height="12" rx="1.6" fill="#2cae99" stroke="#99ffe2"/><path d="M6 5h12l-3 6H9z" fill="#ffad33" stroke="#ffcd6f"/><path d="M12 1v1M6 1l1 1m10 0 1-1M12 14v1" stroke="#fff8cb"/></g>',
 turnRight:'<path d="M20.5 10a8.4 8.4 0 1 0-1.6 7.4" stroke-width="2.3"/><path d="M20.5 4.3V10h-5.7" stroke-width="2.3"/>',
 turnLeft:'<path d="M3.5 10a8.4 8.4 0 1 1 1.6 7.4" stroke-width="2.3"/><path d="M3.5 4.3V10h5.7" stroke-width="2.3"/>',
 conveyor:'<rect x="1.5" y="7" width="21" height="10" rx="5" fill="#198b86" stroke="#9affdc"/><path d="M6 18v3m12-3v3" stroke="#9affdc"/><circle cx="6.5" cy="12" r="1.6"/><circle cx="12" cy="12" r="1.6"/><circle cx="17.5" cy="12" r="1.6"/><path d="m8 3 7 0" stroke="#ffd559" stroke-width="3"/>',
 menu:'<path d="M5 8l7 7 7-7" stroke-width="3"/>',
 cash:'<circle cx="12" cy="12" r="10" fill="#f39a23" stroke="#ffcf48"/><circle cx="12" cy="11" r="9" fill="#ffcd38" stroke="#ffe580"/><path d="M15 8h-4a1.9 1.9 0 0 0 0 4h2a1.9 1.9 0 0 1 0 4H9m3-10v12" stroke="#a45614"/>',
 cart:'<path d="M14 16l5-10h3" stroke="#c6cfd1" stroke-width="1.9"/><path d="M2 8h16l-3 8H5z" fill="#de6333" stroke="#8c3921" stroke-width="1.5"/><path d="M6 9V5l5-2 3 6" fill="#46cabe" stroke="#164849" stroke-width="1.4"/><path d="M2 8h16" stroke="#ffc444" stroke-width="2.5"/><path d="M6 11h8" stroke="#ff9962" stroke-width="1.6"/><circle cx="7" cy="17" r="3.1" fill="#343747" stroke="#b1bec3" stroke-width="1.5"/><circle cx="7" cy="17" r="1.15" fill="#ffc444" stroke="none"/><circle cx="16" cy="17.5" r="2" fill="#343747" stroke="#b1bec3" stroke-width="1.4"/>',
 bag:'<path d="M9 5V3q3-2 6 0v2M4 14H2v7h5m13-7h2v7h-5" stroke="#402b26" fill="#cb7136"/><path d="M4 21V10a8 7 0 1 1 16 0v11q-8 3-16 0" fill="#dc8839" stroke="#412c2a"/><path d="M7 13h10v6H7z" fill="#faab52" stroke="#653822"/><path d="M7 8h10m-5 6v2" stroke="#ffecb2"/>',
 disk:'<g transform="rotate(-10 12 12)"><rect x="4" y="2" width="16" height="20" rx="2" fill="#7a92a1" stroke="#362b34"/><rect x="4" y="1" width="16" height="19" rx="2" fill="#cededc" stroke="#ffeabe"/><circle cx="12" cy="9" r="6" fill="#5bbfbb" stroke="#273643"/><circle cx="12" cy="9" r="1.5" fill="#f9bd42" stroke="#333745"/><path d="m16 17-1-7-3 6zM7 18h4" stroke="#394359"/></g>',
 shovel:'<g transform="rotate(39 12 12)"><path d="M12 5v12" stroke="#653826" stroke-width="5"/><path d="M12 4v12" stroke="#e89041" stroke-width="2.6"/><path d="M7 1h10l-1 4-4 2-4-2z" stroke="#f7aa44"/><path d="M6 14h12v4q-1 3-6 6-5-3-6-6z" fill="#acccda" stroke="#334052"/><path d="m7 16 1 3 4 3m0-9v5" stroke="#e8fcff"/></g>',
 magnet:'<g transform="rotate(38 12 12)"><path d="M4 3v10a8 8 0 1 0 16 0V3h-5v10a3 3 0 1 1-6 0V3z" fill="#ee6143" stroke="#522937"/><path d="M4 3h5v5H4zm11 0h5v5h-5z" fill="#c6e6e3" stroke="#d9f2f1"/></g>',
 detector:'<ellipse cx="9" cy="18" rx="7.5" ry="3.7" stroke="#54d3d0" stroke-width="3"/><path d="M9 18 17 4l4 2" stroke="#d1e4e6" stroke-width="2.6"/><path d="m11 6 3-5 6 3-3 6z" fill="#ffb934" stroke="#724023"/>',
 cutter:'<path d="m7 21 8-12M3 18l7 3 4-9-5-3z" fill="#fdb741" stroke="#b85f21"/><circle cx="15" cy="8" r="6.2" fill="#aec9d4" stroke="#eaf4ff"/><circle cx="15" cy="8" r="2" fill="#4e5e73" stroke="none"/>',
 lock:'<rect x="6" y="10" width="12" height="10" rx="2" fill="currentColor"/><path d="M8 10V6a4 4 0 1 1 8 0v4"/><path d="M12 14v3" stroke="#352c31"/>',
 play:'<path d="M6 4v16l14-8z" fill="currentColor"/>',
 pause:'<path d="M8 5v14m8-14v14" stroke-width="4"/>',
 journal:'<path d="M6 3h15v18H6zM3 6h5M3 12h5M3 18h5m4-11h5m-5 5h5"/>',
 map:'<path d="m2 5 7-3 6 3 7-3v17l-7 3-6-3-7 3zM9 2v17m6-14v17"/>',
 info:'<path d="M7 8a5 5 0 0 1 10 0c0 5-5 3-5 7m0 4v.1" stroke-width="3"/>',
 sound:'<path d="M3 9h4l5-5v16l-5-5H3zM16 8q4 4 0 8m3-11q7 7 0 14"/>',
 mute:'<path d="M3 9h4l5-5v16l-5-5H3zM17 9l5 6m0-6-5 6"/>',
 sun:'<circle cx="12" cy="12" r="5" fill="#ffbd36"/><path d="M12 1v2m0 18v2M1 12h2m18 0h2M4 4l1.5 1.5M19 19l1 1M4 20l1.5-1.5M19 5l1-1" stroke="#ffc44d"/>',
 moon:'<path d="M13 2A10 10 0 1 0 22 15 10 10 0 0 1 13 2z" fill="#fff1b8"/>',
 shop:'<path d="M4 11v10h16V11m-17 1 2-9h14l3 9q-3 4-7 0-3 4-6 0-3 4-6 0zm6 0 1-9m5 9-1-9M9 21v-5h6v5"/>',
 truck:'<path d="M2 6h12v12H2zm12 4h5l3 4v4h-8z"/><circle cx="6" cy="18" r="2" fill="#ffb738"/><circle cx="18" cy="18" r="2" fill="#ffb738"/>',
 pc:'<rect x="2" y="3" width="20" height="14" rx="2"/><path d="M12 17v4m-5 0h10M6 8l2 2-2 2m6 0h3"/>',
 sell:'<path d="M15 6h-5a3 3 0 0 0 0 6h4a3 3 0 0 1 0 6H8m4-15v18" stroke-width="2.8"/>',
 close:'<path d="M5 5l14 14M19 5 5 19"/>',
 arrow:'<path d="M3 12h18m-7-7 7 7-7 7"/>',
 check:'<path d="m4 13 5 5L20 6" stroke-width="3"/>',
 excavator:'<path d="M5 14V8h6v6zm5-5 6-6 5 9-2 1-4-6-3 6H3v3h12" fill="#f19b23" stroke="#ffcc45"/><rect x="2" y="17" width="14" height="4" rx="2" fill="#626574"/><path d="M21 12v6h-5l2-4z" fill="#d18327" stroke="#ffb936"/>',
 crane:'<path d="M3 6h18L9 3v17H4L8 6m-2 5h5M2 21h11M18 7v8" stroke="#ffbb38"/><path d="M18 14q6 6-1 6l-2-2" stroke="#fff5dc"/><path d="M3 7h7v5H3z" fill="#eb9634" stroke="#ffca53"/>',
 loader:'<path d="M2 16h13V9H9V5H5v7H2zm13-4 7 5V9l-3 3z" stroke="#ffca53" fill="#eb8826"/><circle cx="5" cy="17" r="3"/><circle cx="13" cy="17" r="3"/>',
}
// The same engraved cup as the navigation button, in the roof trophy's metal.
const trophyPalette = (colors: Record<string,string>) =>
  shapes.trophy.replace(/#[0-9a-f]{6}/g, color => colors[color] ?? color)
shapes.bronze = trophyPalette({
  '#ffbc36':'#e08550', '#f49b1c':'#c06736', '#ffbc22':'#e9975a', '#ffdf6e':'#ffcd8d',
  '#974613':'#873b23', '#fff1ae':'#ffe8c5', '#c2681d':'#933b22', '#ffd24c':'#f29864'
})
shapes.silver = trophyPalette({
  '#ffbc36':'#c2d2e7', '#f49b1c':'#8ea6c1', '#ffbc22':'#c6dcf6', '#ffdf6e':'#eef7ff',
  '#974613':'#455876', '#fff1ae':'#ffffff', '#c2681d':'#5b708c', '#ffd24c':'#c4d6f2'
})
shapes.platinum = trophyPalette({
  '#ffbc36':'#54efda', '#f49b1c':'#5dbfc5', '#ffbc22':'#d6fafd', '#ffdf6e':'#ffffff',
  '#974613':'#137c85', '#fff1ae':'#ffffff', '#c2681d':'#197787', '#ffd24c':'#6df8e1'
})
export const iconNames = Object.keys(shapes)
export const icon=(name:string)=>'<svg viewBox="0 0 24 24" aria-hidden="true">'+(shapes[name]??shapes.loader)+'</svg>'

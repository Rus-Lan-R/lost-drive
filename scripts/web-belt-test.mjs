import assert from 'node:assert/strict'
import { chromium } from 'playwright-core'

const url = new URL(process.env.LOST_DRIVE_URL ?? 'http://127.0.0.1:4182/')
assert(['localhost', '127.0.0.1', '[::1]'].includes(url.hostname), 'Use a local WebGL build')
url.searchParams.set('lang', 'ru')

async function testBelt(browser, phone) {
  const viewport = phone ? { width: 390, height: 844 } : { width: 1280, height: 760 }
  const page = await browser.newPage({ viewport, isMobile: phone, hasTouch: phone })
  const errors = []
  page.on('pageerror', e => errors.push(e.message))
  page.on('console', m => {
    if (m.type() === 'error' || /Exception:|Shader error/.test(m.text())) errors.push(m.text().slice(0, 250))
  })
  // Keep the game on its initial account screen until the local fixture is installed.
  await page.route(/^https?:/, route => {
    const request = new URL(route.request().url())
    return request.origin === url.origin && !request.pathname.startsWith('/api/')
      ? route.continue() : route.abort()
  })
  await page.addInitScript(() => {
    Object.defineProperty(window, 'yardOnline', {
      set(api) {
        window.bridge = api
        api.record = (_, json) => { window.saved = JSON.parse(json) }
        api.offer = () => (window.hold = true)
        api.active = () => window.hold
      },
      get() { return window.bridge }
    })
  })
  const ready = () => page.waitForFunction(
    () => window.unityInstance && window.saved && window.hold && document.querySelector('#loader').hidden,
    null, { timeout: 90000 })
  await page.goto(url.href)
  await ready()
  await page.evaluate(() => {
    const file = structuredClone(window.saved)
    file.heights.fill(0)
    const part = (x, receiver, z = -26) => ({ x, z, turns: 2, receiver, hasOutlet: receiver === -2 })
    const s = file.state
    Object.assign(s, {
      ownedPlots: 511, income: s.cost + 15000, bonusXp: 2100, deliveryPaused: true,
      hasTrip: false, first: false, items: [], armOff: true, armSection: 7,
      // The penultimate entry is an unrelated hopper, not the tip's receiver.
      extensions: [part(-29, -2), part(-24.94, 2), part(-20.88, 3), part(-16.82, 4),
        part(20, -2, -39), part(-12.76, 5)]
    })
    s.upgrades.push('conveyor', 'arm')
    window.unityInstance.SendMessage('/Lost Drive', 'LoadCloudYard', JSON.stringify(file))
  })
  await page.waitForFunction(() => window.saved.state.armSection === 7)
  await page.evaluate(() => { window.hold = false })
  const wait = ms => page.waitForTimeout(ms)
  await wait(700)
  await page.keyboard.press('c', { delay: 150 })
  await wait(500)
  const read = () => page.evaluate(() => {
    const s = window.saved.state
    return { parts: s.extensions, stock: s.spareBelts, arm: s.armSection, money: s.income - s.cost }
  })
  const initial = await read()
  assert.equal(initial.parts.length, 6)
  const cdp = await page.context().newCDPSession(page)
  const touch = (type, ...touchPoints) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints })
  const press = async ([x, y], ms = 150) => {
    if (phone) await touch('touchStart', { id: 0, x, y })
    else {
      await page.mouse.move(x, y)
      await page.mouse.down()
    }
    await wait(ms)
  }
  const release = async (cancel = false) => {
    if (phone) await touch(cancel ? 'touchCancel' : 'touchEnd')
    else await page.mouse.up()
    await wait(480)
    assert.deepEqual(errors, [])
    return read()
  }
  const tap = async ([x, y]) => {
    // Exercise down and up within a single WebGL frame, too.
    if (phone) await page.touchscreen.tap(x, y)
    else await page.mouse.click(x, y)
    await wait(480)
    assert.deepEqual(errors, [])
    return read()
  }
  const remove = phone ? [340, 175] : [870, 175]
  const add = phone ? [231, 103] : [685, 103]
  const trimmed = await tap(remove)
  assert.deepEqual(trimmed, { ...initial, parts: initial.parts.slice(0, -1), stock: 1, arm: 5 })
  await press(remove, 1800)
  const short = await release()
  assert.deepEqual(short, { ...initial, parts: [initial.parts[0], initial.parts[4]], stock: 4, arm: 2 })
  await press(phone ? [52, 795] : [422, 711])
  const restored = await release()
  assert.deepEqual(restored, { ...short, parts: [...short.parts, initial.parts[1]], stock: 3, arm: 4 })
  const single = await tap(add)
  assert.equal(single.parts.length, 4)
  assert.equal(single.stock, 2)
  assert.equal(single.money, 15000)
  await press(add, 1400)
  const straight = await release()
  assert.equal(straight.parts.length, 6, 'Holding + Section should stop when out of spares')
  assert.equal(straight.money, 15000)
  await press(add)
  if (!phone) await page.mouse.move(960, 350)
  assert.deepEqual(await release(true), straight, 'A cancelled purchase must not change the yard')
  // With a level yard and zero yaw, Inspect projects the inlet 1.95 m right of centre.
  const { width, height } = viewport
  const scale = height / (2 * Math.max(7.7, 5.7 * height / width))
  const x = Math.round(width / 2 + 1.95 * scale)
  const y = Math.round(height / 2 - Math.cos(43 * Math.PI / 180) * scale)
  await press([x, y])
  if (phone) await touch('touchMove', { id: 0, x: x + 96, y })
  else await page.mouse.move(x + 400, y, { steps: 8 })
  await wait(130)
  assert.deepEqual(await read(), straight, 'A preview must not spend money')
  const built = await release()
  const n = built.parts.length
  assert(n >= straight.parts.length + (phone ? 1 : 2), 'Dragging the inlet should build on release')
  assert.deepEqual(built.parts.slice(0, 2), short.parts)
  assert.equal(built.arm, n + 1)
  assert.equal(built.stock, 0)
  let balance = 15000
  for (let i = 6; i < n; i++) balance -= 145 + 15 * i
  assert.equal(built.money, balance)
  for (let i = 2; i < n; i++) {
    const b = built.parts[i]
    assert.equal(b.receiver, i === 2 ? 2 : i + 1)
    assert.equal(b.turns, 2)
    assert(Math.abs(b.x - (-29 + (i - 1) * 4.06)) < .001 && b.z === -26)
  }
  // The preceding intake has a feeder. Pulling out a side branch must
  // leave it running and a held trim must stop at that same junction.
  await tap(phone ? [39, 103] : [392, 103])
  await press([x, y])
  if (phone) await touch('touchMove', { id: 0, x, y: y + 107 })
  else await page.mouse.move(x, y + 151, { steps: 6 })
  await wait(180)
  const branch = await release()
  assert.equal(branch.parts.length, n + 1)
  assert.equal(branch.parts[n].receiver, n)
  assert.equal(branch.parts[n].turns, 4)
  assert.deepEqual(branch.parts.slice(0, n), built.parts)
  assert.equal(branch.arm, built.arm)
  await press(remove, 1200)
  const final = await release()
  assert.deepEqual(final, { ...built, stock: 1, money: built.money - 145 - 15 * n })
  await page.reload()
  await ready()
  assert.deepEqual(await read(), final)
  assert.deepEqual(errors, [])
  await page.close()
  console.log(phone ? 'Touch' : 'Mouse', 'belt editing checks passed')
}

const browser = await chromium.launch({ channel: 'chromium', args: ['--enable-unsafe-swiftshader'] })
try {
  for (const phone of [false, true]) await testBelt(browser, phone)
} finally {
  await browser.close()
}

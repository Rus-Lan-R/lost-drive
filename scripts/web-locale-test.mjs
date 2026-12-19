import { chromium } from 'playwright-core'
import { mkdirSync } from 'node:fs'
import assert from 'node:assert/strict'

const base = process.env.LOST_DRIVE_URL ?? 'http://127.0.0.1:4182/'
const out = 'Unity/Logs/QA/locales'
const languages = ['ru', 'en', 'zh-Hans', 'hi']
mkdirSync(out, {recursive:true})
const browser = await chromium.launch({ channel:'chromium', args:['--enable-unsafe-swiftshader'] })
try {
  // Hold Unity startup so small screens can be measured even on a warm cache.
  const loader=await browser.newPage({viewport:{width:390,height:844},hasTouch:true,isMobile:true,locale:'ru-RU'})
  await loader.route('**/Web.loader.js*',r=>r.fulfill({
    body:'window.createUnityInstance=()=>new Promise(()=>{})',contentType:'application/javascript'
  }))
  const link=new URL(base)
  link.searchParams.set('lang','hi')
  await loader.goto(link.href)
  assert.equal(await loader.evaluate(()=>document.documentElement.lang),'hi')
  for(const [width,height,lang] of [[390,844,'hi'],[844,390,'zh-Hans'],[320,568,'ru'],[1280,760,'en']]){
    await loader.setViewportSize({width,height})
    await loader.locator('#languages button[lang="'+lang+'"]').tap()
    const metrics=await loader.evaluate(()=>{
      const el=document.querySelector('#loader'), track=document.querySelector('#track')
      return [document.documentElement.lang,el.scrollWidth-el.clientWidth,el.scrollHeight-el.clientHeight,
              track.getBoundingClientRect().bottom,localStorage.getItem('lost-drive.language')]
    })
    assert.equal(metrics[0],lang)
    assert.equal(metrics[1],0)
    assert.equal(metrics[2],0)
    assert(metrics[3]>0&&metrics[3]<=height)
    assert.equal(metrics[4],lang.split('-')[0])
    await loader.screenshot({path:out+'/loader-'+width+'.png'})
  }
  await loader.close()
  for (const phone of [false,true]) {
    const page = await browser.newPage({
      viewport:phone ? {width:390,height:844} : {width:1280,height:760},
      locale:phone ? 'hi-IN' : 'en-US', hasTouch:phone, isMobile:phone
    })
    const errors = []
    page.on('pageerror', e => errors.push(e.message))
    page.on('console', m => {
      if (m.type()==='error'||/Exception:|Shader error|glyph not found|Unable to load font/i.test(m.text()))
        errors.push(m.text().slice(0,210))
    })
    const press = async key => {
      await page.keyboard.press(key,{delay:150})
      await page.waitForTimeout(390)
    }
    const tap = async (x,y) => {
      if (phone) await page.touchscreen.tap(x,y)
      else await page.mouse.click(x,y,{delay:130})
      await page.waitForTimeout(550)
    }
    const snap = async name => {
      const path=out+'/'+(phone?'phone-':'desktop-')+name+'.png'
      await page.screenshot({path})
      assert.deepEqual(errors,[])
    }
    const loaded = async () => {
      await page.waitForFunction(() => window.unityInstance && document.getElementById('loader').hidden,
                                 null,{timeout:90000})
      await page.waitForTimeout(980)
    }
    const current = () => page.evaluate(()=>document.documentElement.lang)
    const pageUrl = new URL(base)
    pageUrl.searchParams.delete('lang')
    await page.goto(pageUrl.href)
    await loaded()
    assert.equal(await current(),phone?'hi':'en')
    await snap('start')
    if(phone) await tap(361,27)
    else await press('Escape')
    const change = async id => {
      await tap(phone ? 69+84*id : 412+152*id, phone ? 218 : 175)
      assert.equal(await current(),languages[id])
      await snap(languages[id]+'-pause')
      console.log(phone?'Phone':'Desktop', languages[id], 'pause OK')
    }
    for (const id of (phone?[2,0,3,1]:[0,1,3,2])) {
      await change(id)
      if(phone)continue
      await press('Escape')
      await snap(languages[id]+'-yard')
      await press('i')
      await snap(languages[id]+'-levels')
      await press('Escape')
      await tap(1184,705)
      await snap(languages[id]+'-shop')
      await press('Escape')
      await press('Escape')
    }
    const chosen=await current()
    await page.reload()
    await loaded()
    assert.equal(await current(),chosen)
    await snap('reloaded')
    console.log(phone?'Phone':'Desktop','language restored',chosen)
    await page.close()
  }
} finally {await browser.close()}

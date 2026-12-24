import { chromium } from 'playwright-core'
import assert from 'node:assert/strict'
import { mkdirSync } from 'node:fs'
import { randomBytes } from 'node:crypto'
import { gunzipSync } from 'node:zlib'
import { withSite } from '../server/test-site.mjs'

const out='Unity/Logs/QA/accounts'
mkdirSync(out,{recursive:true})

function upload(request){
  const body=request.postDataBuffer()
  const bytes=request.headers()['content-encoding']==='gzip'?gunzipSync(body):body
  return JSON.parse(bytes.toString())
}

await withSite(async ({url})=>{
  const browser=await chromium.launch({channel:'chromium',args:['--enable-unsafe-swiftshader']})
  try {
    for(const phone of [false,true]){
      const page=await browser.newPage({
        viewport:phone?{width:390,height:844}:{width:1280,height:760},hasTouch:phone,isMobile:phone
      })
      const errors=[],saves=[],calls=[]
      page.on('pageerror',e=>errors.push(e.message))
      page.on('console',m=>{
        if(/Exception:|Shader error|glyph not found|Unable to load font/i.test(m.text()))errors.push(m.text().slice(0,180))
      })
      page.on('request',r=>{
        if(r.url().startsWith(url+'/api/'))calls.push(r.url())
        if(r.method()==='POST'&&r.url()===url+'/api/save')saves.push(upload(r))
      })
      page.setDefaultTimeout(6000)
      const nick=phone?'玩家123':'wasdgbuj'
      const pass=randomBytes(9).toString('hex')
      const el=id=>page.locator('#rank-'+id)
      const wait=ms=>page.waitForTimeout(ms)
      const snap=name=>page.screenshot({path:out+'/'+(phone?'phone-':'desktop-')+name+'.png'})
      async function loaded(){
        await page.waitForFunction(()=>window.unityInstance&&document.getElementById('loader').hidden,null,{timeout:90000})
        await wait(1250)
      }
      async function rank(){
        if(phone)await page.touchscreen.tap(361,27)
        else await page.keyboard.press('Escape',{delay:160})
        await wait(570)
        if(phone)await page.touchscreen.tap(276,441)
        else await page.mouse.click(795,399,{delay:150})
        await page.locator('dialog[open] #rank-refresh:enabled').waitFor()
        assert.equal(await el('title').innerText(),phone?'回收场排行':'Рейтинг свалок')
      }
      try {
        await page.goto(url+'/?lang='+(phone?'zh':'ru'))
        await loaded()
        assert.equal(calls.length,0)
        assert.equal(await page.locator('#ranking').isVisible(),false)
        if(phone){
          // Return once, back out of login, dismiss, and continue playing.
          await page.touchscreen.tap(361,27)
          await wait(1050)
          await page.reload()
          await loaded()
          await el('continue').waitFor()
          assert.equal(await el('title').innerText(),'欢迎回来！')
          await snap('welcome')
          await el('login').tap()
          await el('back').tap()
          await el('continue').tap()
          await wait(400)
          await page.reload()
          await loaded()
          assert.equal(await page.locator('#ranking').isVisible(),false)
          assert.equal(saves.length,0)
        }
        await rank()
        await snap('guest')
        await el('register').click()
        await snap('signup')
        if(phone)await el('nick').fill(nick)
        else await el('nick').pressSequentially(nick,{delay:55})
        assert.equal(await el('nick').inputValue(),nick)
        await el('pass').pressSequentially(pass,{delay:30})
        await el('pass').press('Enter')
        await el('best').waitFor()
        assert.equal(await el('name').innerText(),nick)
        assert.equal(saves.length,1)
        assert.match(saves[0].yard,/^[a-f0-9]{32}$/)
        assert.equal(saves[0].actor,nick)
        assert.equal(await page.evaluate(()=>document.cookie.includes('ldsession')),false)
        assert.equal(await el('pass').inputValue(),'')
        if(!phone){
          await el('close').click()
          await wait(450)
          await page.keyboard.press('Escape',{delay:150})
          await wait(450)
          // Walk over the starter cans, return to the bin and recycle in Unity.
          await page.keyboard.press('d',{delay:575})
          await wait(270)
          await page.keyboard.press('a',{delay:1570})
          await wait(440)
          await snap('bin')
          await page.keyboard.press('e',{delay:165})
          await wait(950)
          await rank()
          await page.locator('#rank-table tr.you').waitFor()
          const sold=Number(await el('sold').innerText())
          assert(sold>0)
          assert.equal(saves.at(-1).sold,sold)
          assert.equal(await page.locator('tr.you td:last-child').innerText(),String(sold))
          assert((await el('best').innerText()).includes('#1'))
          await snap('record')
          await page.reload()
          await loaded()
          assert.equal(await page.locator('#ranking').isVisible(),false)
          await rank()
          assert.equal(await el('name').innerText(),nick)
          assert.equal(await el('sold').innerText(),String(sold))
          assert.equal(saves.at(-1).yard,saves[0].yard)
          console.log('Unity → MongoDB → reload, scrap sold:',sold)
        }
        await page.route('**/api/board',route=>route.abort())
        await el('refresh').click()
        await page.locator('#rank-refresh:enabled').waitFor()
        assert((await el('message').innerText()).includes(phone?'服务器':'Сервер'))
        await el('close').click()
        await wait(450)
        await page.unroute('**/api/board')
        // Returning to the pause menu and reopening retries the connection.
        if(phone)await page.touchscreen.tap(276,441)
        else await page.mouse.click(795,399,{delay:150})
        await page.locator('dialog[open] #rank-refresh:enabled').waitFor()
        assert.equal(await el('name').innerText(),nick)
        assert.equal(await el('message').innerText(),'')
        await el('logout').click()
        await el('login').click()
        await el('nick').fill(nick)
        await el('pass').fill(pass+'x')
        await el('submit').click()
        await page.locator('#rank-submit:enabled').waitFor()
        assert((await el('message').innerText()).length>0)
        await el('pass').fill(pass)
        await el('submit').click()
        await el('best').waitFor()
        assert.equal(await el('name').innerText(),nick)
        await snap('login')
        assert(await page.locator('dialog').evaluate(b=>b.scrollWidth===b.clientWidth))
        await el('close').click()
        await wait(500)
        assert(await page.evaluate(()=>document.activeElement.id==='unity-canvas'))
        assert.deepEqual(errors,[])
        console.log(phone?'Phone':'Desktop','guest, register, session, logout, login OK')
      }catch(e){
        await snap('failure')
        console.log(errors,await el('message').innerText(),saves.map(s=>s.sold))
        throw e
      }finally{await page.close()}
    }

    // A guest earns a score before creating an account. Opening the invitation
    // must neither claim the yard nor publish that score without a sign-in.
    const guest=await browser.newPage({viewport:{width:1280,height:760}})
    const posts=[]
    guest.on('request',r=>{
      if(r.method()==='POST'&&r.url().startsWith(url+'/api/'))posts.push(new URL(r.url()).pathname)
    })
    const load=async()=>{
      await guest.waitForFunction(()=>window.unityInstance&&document.querySelector('#loader').hidden,
        null,{timeout:90000})
      await guest.waitForTimeout(1250)
    }
    await guest.goto(url+'/?lang=ru')
    await load()
    await guest.keyboard.press('d',{delay:575})
    await guest.waitForTimeout(270)
    await guest.keyboard.press('a',{delay:1570})
    await guest.waitForTimeout(440)
    await guest.keyboard.press('e',{delay:165})
    await guest.waitForTimeout(1050)
    await guest.keyboard.press('Escape',{delay:160})
    await guest.waitForTimeout(850)
    await guest.route('**/api/board',r=>r.abort())
    await guest.reload()
    await load()
    assert.equal(await guest.evaluate(()=>window.yardOnline.active()),false)
    await guest.unroute('**/api/board')
    await guest.reload()
    await load()
    await guest.locator('#rank-continue').waitFor({timeout:5000})
    assert.equal(await guest.locator('#rank-title').innerText(),'С возвращением!')
    const sold=await guest.locator('#rank-sold').innerText()
    assert(Number(sold)>0)
    assert.deepEqual(posts,[])
    await guest.screenshot({path:out+'/desktop-welcome.png'})
    await guest.locator('#rank-register').click()
    await guest.locator('#rank-nick').fill('Сборщик')
    const password=randomBytes(9).toString('hex')
    await guest.locator('#rank-pass').fill(password)
    await guest.locator('#rank-submit').click()
    await guest.locator('#rank-table tr.you').waitFor({timeout:6000})
    assert.equal(await guest.locator('tr.you td:last-child').innerText(),sold)
    assert.deepEqual(posts,['/api/register','/api/save'])
    await guest.locator('#rank-close').click()
    await guest.waitForTimeout(550)
    await guest.keyboard.press('Escape',{delay:160})
    await guest.waitForTimeout(570)
    await guest.mouse.click(795,399,{delay:150})
    await guest.locator('#rank-logout:enabled').waitFor({timeout:6000})
    await transfer(browser,url,guest,password,sold)
    await guest.close()
    console.log('Returning guest, offline retry, optional signup with previous score OK')
  }finally{await browser.close()}
})

async function transfer(browser,url,desktop,password,sold) {
  const cloud=async()=>{
    const response=await desktop.request.get(url+'/api/save')
    assert.equal(response.status(),200)
    return JSON.parse((await response.json()).game)
  }
  const original=await cloud()
  assert.equal(original.state.sold,Number(sold))
  assert.equal(original.state.ownedPlots,1)
  assert.equal(original.state.heroDisk,0)
  const phone=await browser.newPage({viewport:{width:390,height:844},hasTouch:true,isMobile:true})
  const writes=[],errors=[]
  phone.setDefaultTimeout(8000)
  phone.on('pageerror',e=>errors.push(e.message))
  phone.on('console',m=>{
    if(/Exception:|SendMessage|not found|no receiver|could not restore/i.test(m.text()))errors.push(m.text().slice(0,160))
  })
  phone.on('request',r=>{
    if(r.method()==='POST'&&r.url()===url+'/api/save')writes.push(upload(r))
  })
  const rank=id=>phone.locator('#rank-'+id)
  const ready=async()=>{
    await phone.waitForFunction(()=>window.unityInstance&&document.querySelector('#loader').hidden,null,{timeout:90000})
    await phone.waitForTimeout(1100)
  }
  const profile=async()=>{
    await phone.touchscreen.tap(361,27)
    await phone.waitForTimeout(620)
    await phone.touchscreen.tap(276,441)
    await rank('refresh:enabled').waitFor()
  }
  try{
    await phone.goto(url+'/?lang=ru')
    await ready()
    await profile()
    await rank('login').tap()
    await rank('nick').fill('Сборщик')
    await rank('pass').fill(password)
    await rank('submit').tap()
    await rank('restore:enabled').waitFor()
    assert.equal(writes.length,0)
    assert.equal(await rank('sold').innerText(),'0')
    assert.match(await rank('remote').innerText(),new RegExp('Сдано '+sold+'$'))
    assert(await phone.locator('dialog').evaluate(b=>b.scrollWidth===b.clientWidth))
    await phone.screenshot({path:out+'/phone-cloud.png'})
    await rank('use-local').tap()
    await rank('cancel').tap()
    assert.equal((await cloud()).checkpoint,original.checkpoint)
    await rank('restore').tap()
    await rank('confirm').tap()
    await phone.locator('dialog').waitFor({state:'hidden'})
    await phone.waitForTimeout(1300)
    await phone.screenshot({path:out+'/phone-restored.png'})
    await profile()
    assert.equal(await rank('sold').innerText(),sold)
    assert.match(await rank('status').innerText(),/сохранена в облаке/)
    assert.equal(writes[0].base,original.checkpoint)
    const next=await cloud()
    assert.notEqual(next.checkpoint,original.checkpoint)
    assert.equal(next.parent,original.checkpoint)
    for(const key of ['yardId','seed','player','sold','inventory','income','cost','upgrades',
      'ownedPlots','soldAtPurchase','heroDisk'])
      assert.deepEqual(next.state[key],original.state[key],key)
    assert(next.heights.every((value,i)=>original.heights[i]===value),'Terrain changed on transfer')
    assert.deepEqual(errors,[])
    await phone.reload()
    await ready()
    assert.equal(await phone.locator('#ranking').isVisible(),false)
    await profile()
    assert.equal(await rank('sold').innerText(),sold)
    assert.equal(writes.at(-1).yard,original.state.yardId)
    const newest=await cloud()
    // Desktop is still on the older copy. A refresh or restart must not overwrite the phone.
    await desktop.locator('#rank-refresh').click()
    await desktop.locator('#rank-restore:enabled').waitFor({timeout:6000})
    await desktop.reload()
    await desktop.waitForFunction(()=>window.unityInstance&&document.querySelector('#loader').hidden,null,{timeout:90000})
    await desktop.locator('#rank-restore:enabled').waitFor({timeout:6000})
    assert.equal((await cloud()).checkpoint,newest.checkpoint)
    await desktop.screenshot({path:out+'/desktop-conflict.png'})
    // Keep playing without a connection. Retry from the last confirmed phone save.
    await phone.route('**/api/save',r=>r.abort())
    await phone.reload()
    await ready()
    await profile()
    assert.match(await rank('status').innerText(),/на устройстве/)
    assert.equal((await cloud()).checkpoint,newest.checkpoint)
    await phone.unroute('**/api/save')
    await rank('refresh').tap()
    await rank('refresh:enabled').waitFor()
    assert.match(await rank('status').innerText(),/сохранена в облаке/)
    const recovered=await cloud()
    assert.notEqual(recovered.checkpoint,newest.checkpoint)
    assert.equal(recovered.parent,newest.checkpoint)
    // The desktop was looking at a now outdated choice. Even an explicit
    // overwrite needs confirmation against the revision the player saw.
    await desktop.locator('#rank-use-local').click()
    await desktop.locator('#rank-confirm').click()
    await desktop.locator('#rank-refresh:enabled').waitFor()
    assert.equal((await cloud()).checkpoint,recovered.checkpoint)
    assert.match(await desktop.locator('#rank-message').innerText(),/новое сохранение/)
    await desktop.locator('#rank-use-local').click()
    await desktop.locator('#rank-confirm').click()
    await desktop.locator('#rank-refresh:enabled').waitFor()
    assert.equal((await cloud()).checkpoint,original.checkpoint)
    // A phone that saw the newer copy must not overwrite a deliberate rollback.
    await rank('refresh').tap()
    await rank('restore:enabled').waitFor()
    assert.equal((await cloud()).checkpoint,original.checkpoint)
    console.log('Desktop → fresh phone → phone reload → stale desktop: world, position, funds and conflict handling OK')

    // Buy the farthest band first. A world over the WebGL PlayerPrefs limit
    // must retain the four unpurchased gaps across restore, reload and sync.
    const full=structuredClone(original)
    full.parent=original.checkpoint
    full.checkpoint=randomBytes(16).toString('hex')
    const s=full.state
    s.heroDisk=++s.serial
    s.checkedIds.push(s.heroDisk)
    s.found=true
    s.ownedPlots=511|(1<<13)
    s.bonusXp=2000
    full.heights=[...Array(193*160).fill(0.0000012345678912345678),...original.heights]
    full.heights[720]=3.25
    const game=JSON.stringify(full)
    assert(game.length>1024*1024)
    const result=await desktop.request.post(url+'/api/save',{headers:{origin:url},data:{
      ...writes[0],base:original.checkpoint,game,found:true,level:8,disks:s.checkedIds.length
    }})
    assert.equal(result.status(),200)
    await rank('refresh').tap()
    await rank('refresh:enabled').waitFor()
    await rank('restore').tap()
    await rank('confirm').tap()
    await phone.locator('dialog').waitFor({state:'hidden'})
    await phone.waitForTimeout(900)
    await phone.reload()
    await ready()
    assert.equal(await phone.locator('#ranking').isVisible(),false)
    await profile()
    const restored=await cloud()
    assert.notEqual(restored.checkpoint,full.checkpoint)
    assert.equal(restored.state.ownedPlots,s.ownedPlots)
    assert.equal(restored.heights.length,full.heights.length)
    assert.equal(restored.heights[720],3.25)
    assert.deepEqual(errors,[])
    console.log('Expanded yard over 1 MiB restored, reloaded and synced')
  }catch(e){
    await phone.screenshot({path:out+'/phone-transfer-failure.png'})
    console.log('Transfer',errors,await rank('message').textContent(),writes.length)
    throw e
  }finally{await phone.close()}
}

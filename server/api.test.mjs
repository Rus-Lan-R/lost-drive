import { test } from 'node:test'
import assert from 'node:assert/strict'
import { randomBytes } from 'node:crypto'
import { withSite } from './test-site.mjs'

const password=randomBytes(12).toString('hex')
const alice={name:'Сборщик',password}
const bob={name:'工人_7',password}
const yard=()=>randomBytes(16).toString('hex')
const stats={actor:alice.name,yard:yard(),sold:60,level:4,disks:1,awards:3,found:false}

function requests({url,origin}){
  return async (path,body,cookie='',status=200,from=origin)=>{
    const res=await fetch(url+'/api/'+path,{
      method:body?'POST':'GET',headers:{origin:from,cookie,'content-type':'application/json'},
      body:body&&JSON.stringify(body)
    })
    const data=await res.json()
    assert.equal(res.status,status,path+' '+(data.error||''))
    assert.equal(res.headers.get('cache-control'),'no-store')
    const set=res.headers.get('set-cookie')
    return {data,set,cookie:set?.split(';')[0]}
  }
}

test('accounts, secure session rotation, logout and bad requests',()=>withSite(async site=>{
  const request=requests(site)
  assert.deepEqual((await request('board')).data,{me:null,top:[]})
  await request('register',alice,'',403,'https://other.invalid')
  await request('register',{...alice,name:'xx'},'',400)
  await request('register',{...alice,password:'123'},'',400)
  await request('register',{...alice,password:'a'.repeat(2050)},'',413)
  const first=await request('register',alice)
  assert.match(first.set,/^__Host-ldsession=[a-f0-9]{64}; Path=\/; HttpOnly; SameSite=Lax; Max-Age=2592000; Secure$/)
  const {db}=site
  const record=await db.collection('players').findOne({})
  assert.ok(record.verifier&&record.salt&&!JSON.stringify(record).includes(password))
  assert.notEqual((await db.collection('sessions').findOne({}))._id,first.cookie.split('=')[1])
  await request('register',{...alice,name:'сборщик'},'',409)
  await request('login',{...alice,password:password+'x'},'',401)
  const second=await request('login',{...alice,name:'СБОРЩИК'},first.cookie)
  assert.notEqual(first.cookie,second.cookie)
  assert.equal((await request('board',null,first.cookie)).data.me,null)
  assert.equal((await request('board',null,second.cookie)).data.me.name,alice.name)
  assert.match((await request('logout',{},second.cookie)).set,/Max-Age=0/)
  await request('stats',stats,second.cookie,401)
  const login=await request('login',alice)
  await db.collection('sessions').updateMany({},{$set:{expiresAt:new Date(0)}})
  await request('stats',stats,login.cookie,401)
},{secure:true}))

test('single owner per save, personal rank, tie break, top 20 and best score survive restart',()=>withSite(async site=>{
  const request=requests(site)
  const a=(await request('register',alice)).cookie
  const b=(await request('register',bob)).cookie
  await request('stats',stats,'',401)
  await request('stats',stats,b,401)
  for(const patch of [{sold:-1},{level:9},{level:1},{awards:17},{yard:{}},{sold:2.5},{disks:0,found:true}])
    await request('stats',{...stats,...patch},a,400)
  await Promise.all([60,56,40].map(sold=>request('stats',{...stats,sold},a)))
  await request('stats',{...stats,actor:bob.name},b,409)
  await request('stats',{...stats,actor:bob.name,yard:yard()},b)
  await request('stats',{...stats,yard:yard(),sold:1},a)
  await request('stats',{...stats,awards:5},a)
  await request('stats',stats,a)
  const {me,top}=(await request('board',null,a)).data
  assert.equal(me.rank,1)
  assert.deepEqual(me.best,{sold:60,level:4,disks:1,awards:5,found:false})
  assert.deepEqual(top.map(x=>x.name),[alice.name,bob.name])
  assert.deepEqual(Object.keys(top[0]).sort(),['best','name'])
  assert.deepEqual(top[0].best,{level:4,sold:60})
  await site.db.collection('players').insertMany(Array.from({length:21},(_,i)=>({
    _id:'local'+i,name:'Local'+i,best:{...me.best,sold:i+61}
  })))
  const next=(await request('board',null,b)).data
  assert.equal(next.me.rank,23)
  assert.equal(next.top.length,20)
  assert.equal(next.top[0].best.sold,81)
  assert.equal((await request('board')).data.me,null)
}))

test('repeated sign-in attempts are throttled',()=>withSite(async site=>{
  const request=requests(site)
  for(let i=0;i<12;i++)await request('login',{},'',400)
  await request('login',{},'',429)
}))

test('terrain extends to the farthest northern purchase, including gaps',()=>withSite(async site=>{
  const request=requests(site)
  const a=(await request('register',alice)).cookie
  let base=null
  for(let extra=0;extra<=5;extra++){
    const state={...stats,found:true,yardId:stats.yard,seed:34,time:92,player:{x:0,z:-50-extra*16},
      inventory:[0,0,0,0,0,0],income:82000,cost:9020,items:[],checkedIds:[45],upgrades:[],
      ownedPlots:2**(9+extra)-1}
    const heights=Array(193*(161+32*extra)).fill(0)
    heights[0]=extra+.25
    const snapshot=(s,h)=>({...stats,found:s.found,base,game:JSON.stringify({state:s,heights:h,checkpoint:yard()})})
    await request('save',snapshot(state,heights.slice(1)),a,400)
    if(extra===5){
      await request('save',snapshot({...state,ownedPlots:state.ownedPlots-1},heights),a,400)
      await request('save',snapshot({...state,found:false},heights),a,400)
      await request('save',snapshot({...state,ownedPlots:2**(8+extra)-1},heights),a,400)
      await request('save',snapshot({...state,ownedPlots:2**(9+extra)+511},heights),a,400)
    }
    if(extra>1){
      const remote=snapshot({...state,ownedPlots:511+2**(8+extra)},heights)
      base=(await request('save',remote,a)).data.cloud.revision
      assert.equal((await request('save',null,a)).data.game,remote.game)
    }
    const next=snapshot(state,heights)
    base=(await request('save',next,a)).data.cloud.revision
    assert.equal((await request('save',null,a)).data.game,next.game)
  }
}))

test('private complete saves, gzip, account isolation and optimistic concurrency',()=>withSite(async site=>{
  const request=requests(site)
  const a=(await request('register',alice)).cookie
  const b=(await request('register',bob)).cookie
  const world={state:{yardId:stats.yard,seed:34,time:65.5,player:{x:9.25,z:-10},sold:60,found:false,
    inventory:[1,3,2,3,0,0],income:880,cost:211,items:[{id:3,x:0,z:0}],checkedIds:[45],
    upgrades:['arm','conveyor'],extensions:[{turns:2,x:0,z:0}],power:{grid:80}},
    heights:Array(193*161).fill(0),checkpoint:yard()}
  world.heights[30000]=4.5
  const first={...stats,base:null,game:JSON.stringify(world)}
  await request('save',null,'',401)
  await request('save',first,'',401)
  await request('save',first,b,401)
  await request('save',{...first,game:'{}'},a,400)
  await request('save',{...first,game:JSON.stringify({...world,heights:[1]})},a,400)
  await request('save',{...first,game:JSON.stringify({...world,state:{...world.state,inventory:[]}})},a,400)
  await request('save',{...first,game:JSON.stringify({...world,state:{...world.state,yardId:yard()}})},a,400)
  assert.equal(await site.db.collection('saves').countDocuments(),0)
  const {gzipSync}=await import('node:zlib')
  const upload=body=>fetch(site.url+'/api/save',{method:'POST',headers:{
    origin:site.origin,cookie:a,'content-type':'application/json','content-encoding':'gzip'
  },body:gzipSync(body)})
  assert.equal((await upload('a'.repeat(3*1024*1024+1))).status,413)
  assert.equal((await upload(JSON.stringify(first))).status,200)
  assert.equal((await request('save',first,a)).data.cloud.revision,world.checkpoint)
  assert.equal((await request('save',null,a)).data.game,first.game)
  await request('save',null,b,404)
  await request('save',{...first,actor:bob.name},b,409)
  const board=(await request('board',null,a)).data
  assert.equal(board.me.cloud.revision,world.checkpoint)
  assert.equal(board.me.cloud.balance,669)
  assert(!JSON.stringify(board.top).includes(world.checkpoint))
  assert(!JSON.stringify(board).includes('heights'))
  const other=(await request('login',alice)).cookie
  assert.equal((await request('save',null,other)).data.game,first.game)
  const next=x=>({...stats,base:world.checkpoint,game:JSON.stringify({...world,
    state:{...world.state,player:{x,z:3}},checkpoint:yard()})})
  const updates=[next(1),next(2)]
  const responses=await Promise.all(updates.map((body,i)=>fetch(site.url+'/api/save',{method:'POST',
    headers:{origin:site.origin,cookie:i?a:other,'content-type':'application/json'},body:JSON.stringify(body)})))
  assert.deepEqual(responses.map(x=>x.status).sort(),[200,409])
  const winner=updates[responses.findIndex(x=>x.ok)]
  await request('save',first,a,409)
  assert.equal((await request('save',null,a)).data.game,winner.game)
  assert.equal(await site.db.collection('saves').countDocuments(),1)
  await request('logout',{},other)
  await request('save',null,other,401)
}))

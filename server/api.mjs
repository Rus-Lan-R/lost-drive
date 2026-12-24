import { createHash, randomBytes, scrypt, timingSafeEqual } from 'node:crypto'
import { promisify } from 'node:util'
import { gzip, gunzip } from 'node:zlib'

const hash = token => createHash('sha256').update(token).digest('hex')
const derive = promisify(scrypt)
const compress = promisify(gzip)
const expand = promisify(gunzip)
const saveLimit = 3*1024*1024
const month = 30 * 86400
const empty = {sold:0, level:1, disks:0, awards:0, found:false}
const ranking = { 'best.sold':-1, _id:1 }
const publicData = {projection:{ _id:0, name:1, 'best.sold':1, 'best.level':1 }}
const personalData = {projection:{ _id:0, name:1, best:1 }}
class RequestError extends Error {}
const fail = (status,code) => { throw Object.assign(new RequestError(code),{status}) }

async function readBody(req,game=false) {
  if (req.headers['content-type']?.split(';')[0] !== 'application/json') fail(415,'json')
  const limit=game?saveLimit:2048
  const encoded=req.headers['content-encoding']
  if(encoded && !(game&&encoded==='gzip'))fail(415,'json')
  if(Number(req.headers['content-length'])>limit)fail(413,'large')
  const chunks=[]
  let bytes=0
  for await (const chunk of req) {
    bytes+=chunk.length
    if (bytes>limit) fail(413,'large')
    chunks.push(chunk)
  }
  let body
  try {
    let data=Buffer.concat(chunks)
    if(encoded)data=await expand(data,{maxOutputLength:limit})
    body=JSON.parse(data.toString())
  } catch(e) { if(e.code==='ERR_BUFFER_TOO_LARGE')fail(413,'large'); fail(400,'invalid') }
  if (!body || Array.isArray(body) || typeof body !== 'object') fail(400,'invalid')
  return body
}

// The original 96 x 80 m grid has one vertex per half metre and both
// endpoints. Each northern strip adds 16 m, sharing the old edge.
function validTerrain(state,heights) {
  if(!Array.isArray(heights))return false
  const owned=state.ownedPlots??0
  const extra=(heights.length-193*161)/(193*32)
  if(!Number.isInteger(extra)||extra<0||extra>5||!Number.isInteger(owned))return false
  if(extra===0 && (owned<0||owned>=512))return false
  // The farthest deed sets the fence. Intermediate strips can still be for sale.
  if(extra>0 && (!state.found || (owned&511)!==511 || owned<2**(8+extra) || owned>=2**(9+extra)))return false
  return heights.every(v=>Number.isFinite(v)&&v>=0&&v<1e10)
}

// Preserve the Unity JSON verbatim, including terrain and floating-point values.
// Validate the envelope before replacing a working copy.
function checkpoint(body) {
  const validId=x=>typeof x==='string'&&/^[a-f0-9]{32}$/.test(x)
  const {base,game}=body
  if(typeof game!=='string'||(base!==null&&!validId(base)))fail(400,'badSave')
  let save
  try {save=JSON.parse(game)}catch{fail(400,'badSave')}
  const s=save?.state
  const finite=x=>Number.isFinite(x)&&Math.abs(x)<1e10
  if(!s || !validId(save.checkpoint) || save.checkpoint===base ||
      s.yardId!==body.yard || !Number.isInteger(s.seed)||!finite(s.time)||s.time<0||
      !finite(s.restTime??0)||(s.restTime??0)<0||
      !Number.isSafeInteger(s.income)||!Number.isSafeInteger(s.cost)||
      !finite(s.player?.x)||!finite(s.player?.z)||!Array.isArray(s.items)||!Array.isArray(s.upgrades)||
      !Array.isArray(s.inventory)||s.inventory.length!==6||!s.inventory.every(Number.isSafeInteger)||
      !validTerrain(s,save.heights)||
      s.sold!==body.sold||s.found!==body.found||!Array.isArray(s.checkedIds)||s.checkedIds.length!==body.disks)
    fail(400,'badSave')
  return {revision:save.checkpoint,seconds:s.time+(s.restTime??0),balance:s.income-s.cost}
}

// Only accept a snapshot of a single yard. No client-supplied rank, user ID,
// money or increments. Repeating a save cannot multiply the record.
function snapshot(body) {
  const {sold,level,disks,awards,found,yard}=body
  const valid=(x,max)=>Number.isSafeInteger(x)&&x>=0&&x<=max
  if (typeof yard!=='string'||!/^[a-f0-9]{32}$/.test(yard)||
      !valid(sold,1e8)||!valid(level,8)||!level||!valid(disks,100000)||
      !valid(awards,16)||typeof found!=='boolean'||(found&&!disks)) fail(400,'stats')
  // A lower bound from Progression.Experience. Other sources can add XP.
  const minXp=3*sold+(sold?10:0)+40*disks
  if(minXp>=[0,12,55,145,310,600,1050,1750,Infinity][level])fail(400,'stats')
  return {sold,level,disks,awards,found}
}

export async function createApi(db, origin) {
  const players=db.collection('players')
  const sessions=db.collection('sessions')
  const yards=db.collection('yards')
  const saves=db.collection('saves')
  await Promise.all([
    players.createIndex(ranking),
    sessions.createIndex({expiresAt:1},{expireAfterSeconds:0})
  ])
  const secure=origin.startsWith('https://')
  const cookie=secure?'__Host-ldsession':'ldsession'
  const dummySalt=randomBytes(16).toString('hex')
  const attempts=new Map()
  let hashing=0
  function limit(key,max) {
    const now=Date.now()
    if (attempts.size>=5000) {
      for (const [k,v] of attempts) if(v.until<=now) attempts.delete(k)
      if(attempts.size>=5000) fail(429,'busy')
    }
    let item=attempts.get(key)
    if(!item || item.until<=now) {
      item={count:0,until:now+60000}
      attempts.set(key,item)
    }
    if (++item.count>max) fail(429,'busy')
  }
  async function credentials(path,body,ip) {
    limit('auth:'+ip,12)
    if (typeof body.name!=='string') fail(400,'name')
    const name=body.name.trim().normalize('NFKC')
    if(!/^[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd}_-]{2,19}$/u.test(name)) fail(400,'name')
    const key=name.toLowerCase()
    if(typeof body.password!=='string'||body.password.length<8||body.password.length>128||!body.password.trim()) fail(400,'password')
    limit('user:'+key,10)
    const registering=path==='/api/register'
    const player=registering?null:await players.findOne({_id:key})
    const salt=registering?randomBytes(16).toString('hex'):player?.salt??dummySalt
    if(hashing>=2) fail(429,'busy')
    let digest
    hashing++
    try {
      digest=await derive(body.password,salt,32,{N:32768,r:8,p:3,maxmem:64*1024**2})
    } finally { hashing-- }
    if(registering) {
      try {
        await players.insertOne({_id:key,name,salt,verifier:digest.toString('hex'),best:empty,joined:new Date()})
      } catch(e) { if(e.code===11000) fail(409,'taken'); throw e }
    } else if(!player||!timingSafeEqual(Buffer.from(player.verifier,'hex'),digest)) fail(401,'incorrect')
    return {owner:key,name:player?.name??name}
  }
  async function board(owner) {
    const [top,me,cloud]=await Promise.all([
      players.find({'best.sold':{$gt:0}},publicData).sort(ranking).limit(20).toArray(),
      owner?players.findOne({_id:owner},personalData):null,
      owner?saves.findOne({_id:owner},{projection:{_id:0,meta:1}}):null
    ])
    if(me)me.cloud=cloud?.meta??null
    if(me && me.best.sold>0) {
      const sold=me.best.sold
      me.rank=1+await players.countDocuments({$or:[
        {'best.sold':{$gt:sold}}, {'best.sold':sold,_id:{$lt:owner}}
      ]})
    }
    return {top,me}
  }
  async function claimYard(owner,yard) {
    let claim
    try {
      claim=await yards.findOneAndUpdate({_id:yard},{$setOnInsert:{owner}}, {upsert:true,returnDocument:'after'})
    } catch(e) {
      if(e.code!==11000)throw e
      claim=await yards.findOne({_id:yard})
    }
    if(claim?.owner!==owner)fail(409,'claimed')
  }
  async function saveYard(owner,body,stats,info) {
    const meta={...info,level:stats.level,sold:stats.sold,savedAt:new Date()}
    const digest=hash(body.game)
    const payload=await compress(body.game,{level:3})
    const document={meta,payload,digest}
    // Atomically compare against the revision this device actually loaded.
    // A dropped response can be retried, but a stale device cannot write twice.
    if(body.base===null){
      try {
        await saves.insertOne({_id:owner,...document})
        return meta
      }catch(e){if(e.code!==11000)throw e}
    }else{
      const result=await saves.updateOne({_id:owner,'meta.revision':body.base},{$set:document})
      if(result.matchedCount)return meta
    }
    const same=await saves.findOne({_id:owner,digest},{projection:{meta:1}})
    if(same)return same.meta
    fail(409,'conflict')
  }
  async function record(owner,body,save) {
    const stats=snapshot(body)
    const yard=hash(body.yard)
    if(!save&&!stats.sold&&!stats.disks&&!stats.awards&&stats.level===1)return
    const info=save?checkpoint(body):null
    await claimYard(owner,yard)
    const cloud=save?await saveYard(owner,body,stats,info):undefined
    // Never roll back a best score on restart, a second device or a stale tab.
    const newer={ $or:[{'best.sold':{$lt:stats.sold}},{bestYard:{$exists:false}}] }
    const changed=await players.updateOne({_id:owner,...newer},
      {$set:{best:stats,bestYard:yard,updatedAt:new Date()}})
    if(!changed.matchedCount) {
      await players.updateOne({_id:owner,bestYard:yard,'best.sold':stats.sold},
        {$max:{'best.level':stats.level,'best.disks':stats.disks,'best.awards':stats.awards,'best.found':stats.found}})
    }
    return cloud
  }

  return async function api(req,res) {
    function reply(code,data) {
      res.writeHead(code,{'Content-Type':'application/json; charset=utf-8','Cache-Control':'no-store','X-Content-Type-Options':'nosniff'})
      res.end(JSON.stringify(data))
    }
    function setCookie(value,ttl) {
      res.setHeader('Set-Cookie',cookie+'='+value+'; Path=/; HttpOnly; SameSite=Lax; Max-Age='+ttl+(secure?'; Secure':''))
    }
    try {
      const path=req.url
      const ip=secure?req.headers['x-real-ip']||req.socket.remoteAddress:req.socket.remoteAddress
      if(path==='/api/health' && req.method==='GET') {
        await db.command({ping:1})
        return reply(200,{ok:true})
      }
      const save=path==='/api/save'
      const read=(path==='/api/board'||save)&&req.method==='GET'
      if(!read) {
        if(req.method!=='POST'||(!save&&!['/api/register','/api/login','/api/logout','/api/stats'].includes(path)))fail(404,'route')
        if(req.headers.origin!==origin)fail(403,'origin')
      }
      limit('api:'+ip,180)
      const prefix=cookie+'='
      const token=req.headers.cookie?.split(/;\s*/).find(item=>item.startsWith(prefix))?.slice(prefix.length)
      const sessionId=token&&/^[a-f0-9]{64}$/.test(token)?hash(token):null
      // Authenticate before allocating a buffer or inflating a world.
      const session=(save||read||path==='/api/stats')&&sessionId?
        await sessions.findOne({_id:sessionId,expiresAt:{$gt:new Date()}}):null
      if(save){
        if(!session)fail(401,'expired')
        limit('world:'+session.owner,36)
        if(read){
          const doc=await saves.findOne({_id:session.owner},{promoteBuffers:true})
          if(!doc)fail(404,'missing')
          const game=(await expand(doc.payload,{maxOutputLength:saveLimit})).toString()
          if(hash(game)!==doc.digest)fail(422,'badSave')
          return reply(200,{actor:session.owner,cloud:doc.meta,game})
        }
      }
      const body=read?null:await readBody(req,save)
      if(path==='/api/logout') {
        if(sessionId)await sessions.deleteOne({_id:sessionId})
        setCookie('',0)
        return reply(200,{ok:true})
      }
      if(path==='/api/login'||path==='/api/register') {
        const {owner,name}=await credentials(path,body,ip)
        const next=randomBytes(32).toString('hex')
        await sessions.insertOne({_id:hash(next),owner,expiresAt:new Date(Date.now()+month*1000)})
        if(sessionId)await sessions.deleteOne({_id:sessionId})
        setCookie(next,month)
        return reply(200,{name})
      }
      if(read)return reply(200,await board(session?.owner))
      if(!session||typeof body.actor!=='string'||session.owner!==body.actor.toLowerCase()) fail(401,'expired')
      const cloud=await record(session.owner,body,save)
      return reply(200,{ok:true,cloud})
    } catch(e) {
      if(e instanceof RequestError)return reply(e.status,{error:e.message})
      console.error('API request failed',e.name,Number(e.code)||'')
      reply(503,{error:'offline'})
    }
  }
}

import { createServer } from 'node:http'
import { readFileSync } from 'node:fs'
import { servePlayer } from './preview.mjs'
import { createApi } from './api.mjs'

const preview=process.argv.includes('--preview')
const port=preview?Number(process.env.PORT||4182):8081
const host=preview?'127.0.0.1':'0.0.0.0'
const origin=preview?'http://127.0.0.1:'+port:'https://lost-drive.warnify.org'
let endpoint,client
try {
  const { MongoClient } = await import('mongodb')
  const uri=preview?'mongodb://127.0.0.1:'+Number(process.env.LOST_DRIVE_MONGO_PORT||27017):readFileSync('/run/secrets/mongo','utf8').trim()
  client=new MongoClient(uri,{
    appName:'lost-drive',maxPoolSize:8,serverSelectionTimeoutMS:preview?1800:5000,
    connectTimeoutMS:5000,socketTimeoutMS:8000,waitQueueTimeoutMS:2000
  })
  const db=client.db('lost_drive')
  if(!preview) {
    if(!uri.startsWith('mongodb+srv://')||!client.options.tls)throw Error('Expected Atlas with TLS')
    const status=await db.command({connectionStatus:1})
    const roles=status.authInfo.authenticatedUserRoles
    if(!roles.length||roles.some(r=>r.db!=='lost_drive'||r.role!=='readWrite'))throw Error('Use a dedicated readWrite user')
  }
  endpoint=await createApi(db,origin)
} catch(e) {
  console.error('Game database unavailable. Check connection and lost_drive privileges.',e.name,e.code??'')
  if(!preview)process.exit(1)
  await client?.close()
}
const server=createServer({requestTimeout:12000,headersTimeout:10000},(req,res)=>{
  if(req.url.startsWith('/api/')){
    if(endpoint)return endpoint(req,res)
    res.writeHead(503,{'Content-Type':'application/json'})
    return res.end('{"error":"offline"}')
  }
  if(preview)return servePlayer(req,res)
  res.writeHead(404)
  res.end()
})
server.listen(port,host,()=>console.log('Lost Drive',origin,endpoint?'online':'guest only'))
for(const sig of ['SIGINT','SIGTERM'])process.once(sig,()=>server.close(async()=>{await client?.close()}))

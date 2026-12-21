// Only test on loopback. Never read the application's credentials or game database.
import { randomUUID } from 'node:crypto'
import { createServer } from 'node:http'
import { once } from 'node:events'
import { MongoClient } from 'mongodb'
import { createApi } from './api.mjs'
import { servePlayer } from './preview.mjs'

export async function withSite(run,{secure=false}={}) {
  const port=Number(process.env.LOST_DRIVE_MONGO_PORT||27017)
  const client=new MongoClient('mongodb://127.0.0.1:'+port,{serverSelectionTimeoutMS:2000,directConnection:true})
  const db=client.db('lost_drive_test_'+randomUUID())
  let api
  const server=createServer((req,res)=> req.url.startsWith('/api/') ? api(req,res) : servePlayer(req,res))
  try {
    await client.connect()
    server.listen(0,'127.0.0.1')
    await once(server,'listening')
    const url='http://127.0.0.1:'+server.address().port
    const origin=secure?'https://test.invalid':url
    api=await createApi(db,origin)
    await run({url,origin,db})
  } finally {
    try {
      if(server.listening){
        await new Promise(resolve=>server.close(resolve))
        await db.dropDatabase()
      }
    } finally { await client.close() }
  }
}

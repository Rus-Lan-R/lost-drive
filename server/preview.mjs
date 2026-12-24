import {createReadStream, statSync} from 'node:fs'

const types={html:'text/html; charset=utf-8',pdf:'application/pdf',png:'image/png',mp4:'video/mp4',js:'application/javascript',data:'application/octet-stream',wasm:'application/wasm'}
const root=new URL('../Unity/Build/Web/',import.meta.url)

export function servePlayer(req,res){
  if(['GET','HEAD'].includes(req.method)) {
    const file=req.url.split('?')[0].slice(1)||'index.html'
    if(/^(?:index\.html|privacy\.html|onepager\.(?:pdf|html)|yard\.png|gameplay\.mp4|Build\/Web\.(?:data|wasm|loader\.js|framework\.js))$/.test(file)){
      const path=new URL(file,root)
      const stat=statSync(path,{throwIfNoEntry:false})
      if(stat){
        const headers={'Content-Type':types[file.split('.').pop()],'Content-Length':stat.size,'Cache-Control':'no-store'}
        let range
        if(file==='gameplay.mp4'){
          // Safari probes the first bytes before starting inline playback.
          headers['Accept-Ranges']='bytes'
          const match=req.method==='GET' && /^bytes=(\d*)-(\d*)$/.exec(req.headers.range)
          if(match && (match[1]||match[2])){
            const start=match[1]?Number(match[1]):Math.max(0,stat.size-Number(match[2]))
            const end=match[1] && match[2]?Math.min(stat.size-1,Number(match[2])):stat.size-1
            if(start>end){
              res.writeHead(416,{'Content-Range':'bytes */'+stat.size})
              return res.end()
            }
            range={start,end}
            headers['Content-Range']=`bytes ${start}-${end}/${stat.size}`
            headers['Content-Length']=end-start+1
          }
        }
        res.writeHead(range?206:200,headers)
        if(req.method==='HEAD')return res.end()
        const stream=createReadStream(path,range)
        res.on('close',()=>stream.destroy())
        return stream.on('error',()=>res.destroy()).pipe(res)
      }
    }
  }
  res.writeHead(404)
  res.end()
}

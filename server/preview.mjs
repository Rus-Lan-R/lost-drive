import {createReadStream, statSync} from 'node:fs'

const types={html:'text/html; charset=utf-8',pdf:'application/pdf',png:'image/png',js:'application/javascript',data:'application/octet-stream',wasm:'application/wasm'}
const root=new URL('../Unity/Build/Web/',import.meta.url)

export function servePlayer(req,res){
  if(['GET','HEAD'].includes(req.method)) {
    const file=req.url.split('?')[0].slice(1)||'index.html'
    if(/^(?:index\.html|onepager\.(?:pdf|html)|yard\.png|Build\/Web\.(?:data|wasm|loader\.js|framework\.js))$/.test(file)){
      const path=new URL(file,root)
      const stat=statSync(path,{throwIfNoEntry:false})
      if(stat){
        res.writeHead(200,{'Content-Type':types[file.split('.').pop()],'Content-Length':stat.size,'Cache-Control':'no-store'})
        if(req.method==='HEAD')return res.end()
        return createReadStream(path).on('error',()=>res.destroy()).pipe(res)
      }
    }
  }
  res.writeHead(404)
  res.end()
}

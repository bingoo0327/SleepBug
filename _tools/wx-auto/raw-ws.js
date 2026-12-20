// 裸 WebSocket 探测：看 9420 自动化服务对各命令是否回包
const WebSocket = require('ws')
const ws = new WebSocket(process.env.WS || 'ws://127.0.0.1:9420')

let seq = 0
const pending = new Map()
ws.on('open', () => console.log('[raw] open'))
ws.on('message', (data) => {
  let m
  try { m = JSON.parse(data) } catch (e) { return console.log('[raw] non-json:', String(data).slice(0, 200)) }
  console.log('[raw] msg:', JSON.stringify(m).slice(0, 300))
  if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id) }
})
ws.on('error', (e) => console.log('[raw] error:', e.message))
ws.on('close', () => console.log('[raw] close'))

function call(method, params = {}) {
  return new Promise((resolve) => {
    const id = String(++seq)
    pending.set(id, resolve)
    ws.send(JSON.stringify({ id, method, params }))
    setTimeout(() => { if (pending.has(id)) { pending.delete(id); resolve({ timeout: true, method }) } }, 3000)
  })
}

;(async () => {
  await new Promise(r => ws.on('open', r) || setTimeout(r, 1000))
  for (const method of ['Tool.getInfo', 'App.getCurrentPage', 'App.getPageStack', 'App.enableLog']) {
    const r = await call(method)
    console.log('[raw] result', method, '=>', JSON.stringify(r).slice(0, 300))
  }
  setTimeout(() => { ws.close(); process.exit(0) }, 500)
})()

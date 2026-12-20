/**
 * SleepBug 微信小游戏自动化探测脚本（miniprogram-automator）
 * 用途：连接开发者工具已开启的自动化端口，收集 console / JS 异常、截图、
 *       读取榜单本地 KV，输出 report.json 供人工/Codex 判读。
 * 前置：CLI 已起 `cli auto --project <minigame> --auto-port 9420 --trust-project`。
 * 不调用 close()，避免关掉用户已开的项目窗口；结束只 disconnect。
 */
const path = require('path')
const fs = require('fs')
const automator = require('miniprogram-automator')

const WS = process.env.WX_AUTO_WS || 'ws://127.0.0.1:9420'
const MODE = process.env.WX_AUTO_MODE || 'connect' // connect | launch
const PROJECT = process.env.WX_AUTO_PROJECT || 'I:\\NewWork2026\\SleepBug\\SleepBug_unity\\SleepBug_unity\\Builds\\SleepBug_WX\\minigame'
const CLI = process.env.WX_AUTO_CLI || 'C:\\Program Files (x86)\\Tencent\\微信web开发者工具\\cli.bat'
const WAIT_MS = Number(process.env.WX_AUTO_WAIT || 12000)
const SHOT_DIR = path.join(__dirname, 'shots')
const REPORT = path.join(__dirname, 'report.json')

function fmtArg(a) {
  if (a === null || a === undefined) return String(a)
  if (typeof a === 'object') {
    try { return JSON.stringify(a) } catch (e) { return String(a) }
  }
  return String(a)
}

;(async () => {
  fs.mkdirSync(SHOT_DIR, { recursive: true })
  const report = { ws: WS, waitMs: WAIT_MS, startedAt: new Date().toISOString(), console: [], exceptions: [], systemInfo: null, currentPage: null, rankStorage: null, screenshots: [], errors: [] }

  let miniProgram
  try {
    if (MODE === 'launch') {
      miniProgram = await automator.launch({ cliPath: CLI, projectPath: PROJECT, trustProject: true, timeout: 60000 })
      console.log('[probe] launched:', PROJECT)
    } else {
      miniProgram = await automator.connect({ wsEndpoint: WS })
      console.log('[probe] connected:', WS)
    }
  } catch (e) {
    report.errors.push('connect: ' + e.message)
    fs.writeFileSync(REPORT, JSON.stringify(report, null, 2))
    console.error('[probe] connect failed:', e.message)
    process.exit(2)
  }

  miniProgram.on('console', (msg) => {
    const entry = { type: msg && msg.type, message: msg && (msg.message || (msg.args || []).map(fmtArg).join(' ')), raw: msg }
    report.console.push(entry)
  })
  miniProgram.on('exception', (err) => {
    report.exceptions.push({ message: err && err.message, stack: err && err.stack, raw: err })
  })

  // 等待 Unity WASM 启动 + 首屏加载
  await new Promise((r) => setTimeout(r, WAIT_MS))

  try { report.systemInfo = await miniProgram.systemInfo() } catch (e) { report.errors.push('systemInfo: ' + e.message) }
  try {
    const page = await miniProgram.currentPage()
    report.currentPage = { path: page && page.path, query: page && page.query }
  } catch (e) { report.errors.push('currentPage: ' + e.message) }

  // 读取榜单相关本地 KV
  try {
    report.rankStorage = await miniProgram.evaluate(function () {
      const keys = ['sleep_depth', 'sleep_droplets', 'sleep_cleanup', 'sleep_tide']
      const out = {}
      for (const k of keys) {
        try { out[k] = wx.getStorageSync(k) } catch (e) { out[k] = 'err:' + e.message }
      }
      return out
    })
  } catch (e) { report.errors.push('evaluate: ' + e.message) }

  // 截图（两张：首屏 + 延迟一张，便于看是否二次渲染）
  const stamps = [Date.now()]
  for (const ts of stamps) {
    const shot = path.join(SHOT_DIR, `shot-${ts}.png`)
    try {
      await miniProgram.screenshot({ path: shot })
      report.screenshots.push(shot)
    } catch (e) { report.errors.push('screenshot: ' + e.message) }
  }

  report.finishedAt = new Date().toISOString()
  fs.writeFileSync(REPORT, JSON.stringify(report, null, 2))

  console.log('[probe] console 条数:', report.console.length)
  console.log('[probe] 异常条数:', report.exceptions.length)
  console.log('[probe] 截图:', report.screenshots)
  console.log('[probe] rankStorage:', JSON.stringify(report.rankStorage))
  if (report.errors.length) console.log('[probe] errors:', report.errors)

  await miniProgram.disconnect()
  process.exit(0)
})().catch((e) => {
  console.error('[probe] fatal:', e)
  try { fs.writeFileSync(REPORT, JSON.stringify({ fatal: e.message, stack: e.stack }, null, 2)) } catch (_) {}
  process.exit(1)
})

'use strict'
// Isolated Electron fixture. Never select an existing application or user's screen.
const { app, BrowserWindow, ipcMain } = require('electron')
const { join, resolve } = require('node:path'),
  fs = require('node:fs'),
  assert = require('node:assert/strict')
const { randomInt } = require('node:crypto')
const out = resolve('.smoke')
fs.mkdirSync(out, { recursive: true })
app.setPath('userData', join(out, 'electron'))
app.setPath('sessionData', join(out, 'session'))
app.setAppLogsPath(join(out, 'logs'))
const log = (t) => fs.appendFileSync(join(out, 'smoke.txt'), String(t) + '\n')
fs.writeFileSync(join(out, 'smoke.txt'), 'Início\n')
const { Bus } = require('../lib/contract'),
  { Frames } = require('../lib/frames'),
  { Gate } = require('../lib/safety'),
  { Executor } = require('../lib/executor')
const { host } = require('../lib/mcp'),
  { Capture } = require('../lib/capture')
const { Client } = require('@modelcontextprotocol/sdk/client/index.js')
const { StdioClientTransport } = require('@modelcontextprotocol/sdk/client/stdio.js')
const { nodePath } = require('../lib/project')
const { setTimeout: delay } = require('node:timers/promises')
let close, client
async function smoke() {
  const id = 'J9-' + randomInt(100000, 999999)
  const win = new BrowserWindow({
    show: false,
    webPreferences: { preload: resolve('preload.js'), sandbox: true, backgroundThrottling: false },
  })
  const fixture = new BrowserWindow({
    width: 640,
    height: 360,
    frame: false,
    show: false,
    skipTaskbar: true,
    webPreferences: { sandbox: true },
  })
  const hwnd = fixture.getNativeWindowHandle().readUInt32LE()
  const html =
    '<title>' +
    id +
    '</title><body style="background:#162438;color:white;font:30px Segoe UI;padding:24px">Janela de teste<br><b style="color:#61edff;font-size:68px">' +
    id +
    '</b><br><button style="font-size:26px;background:#acff85;border:0;padding:18px" onclick="this.innerText=\'Concluído\'">Continuar</button></body>'
  await fixture.loadURL('data:text/html;charset=utf-8,' + encodeURIComponent(html))
  fixture.showInactive()
  const frames = new Frames(),
    bus = new Bus(),
    cap = new Capture(win, frames, bus)
  const sources = await cap.sources('window')
  const src = sources.find((s) => s.hwnd === hwnd && s.name === id)
  assert(src, 'Fonte da janela isolada ausente')
  log('Janela identificada. Monitores disponíveis: ' + (await cap.sources('screen')).length)
  const gate = new Gate(
    async ({ name }) =>
      [
        'get_screen',
        'get_region',
        'get_frame_metadata',
        'highlight_element',
        'compare_frames',
        'wait_for_change',
        'ocr',
      ].includes(name) && frames.source?.hwnd === hwnd,
  )
  const executor = new Executor({
    frames,
    bus,
    gate,
    verifySource: cap.verifySource.bind(cap),
    draw: cap.draw.bind(cap),
    ocr: cap.ocr.bind(cap),
  })
  const env = { ...process.env, LOCALAPPDATA: out }
  delete env.ELECTRON_RUN_AS_NODE
  close = await host((...a) => executor.call(...a), join(out, 'JarvisLive9', 'session.json'))
  const t = new StdioClientTransport({
    command: nodePath(),
    args: [resolve('lib/mcp.js')],
    env,
    stderr: 'pipe',
  })
  client = new Client({ name: 'jarvis-test', version: '1.0.0' })
  await client.connect(t)
  const call = async (name, args = {}) => client.callTool({ name, arguments: args })
  log('MCP · ' + (await client.listTools()).tools.length + ' ferramentas')
  assert((await call('get_screen')).isError)
  ipcMain.handle('live', async (e, n, a) => {
    assert(e.sender === win.webContents)
    if (n === 'select') {
      assert(a.id === src.id)
      return cap.select(src.id)
    }
    if (n === 'frame') return cap.frame(a)
    if (n === 'fault') log(a)
    if (n === 'size')
      log('Vídeo solicitado · ' + a.width + ' x ' + a.height + ' · ' + a.frameRate + ' fps')
    if (n === 'stopCapture') cap.stop()
  })
  await win.loadFile(resolve('test/receiver.html'))
  win.webContents.send('event', { id: src.id })
  for (let i = 0; i < 65 && !frames.ring.length; i++) await delay(150)
  const img = await call('get_screen')
  if (img.isError) throw Error(img.content[0].text)
  assert.equal(img.content[1].type, 'image')
  const f = img.structuredContent
  log('MCP · JPEG ' + f.width + ' x ' + f.height)
  fs.writeFileSync(join(out, 'mcp.jpg'), Buffer.from(img.content[1].data, 'base64'))
  const box = { frame: f.frame, x: 32, y: 170, width: 180, height: 80 }
  const part = await call('get_region', box)
  assert(part.content[1].type === 'image')
  assert((await call('click', { frame: f.frame, x: 10, y: 10 })).isError)
  const flash = await call('highlight_element', { ...box, shape: 'arrow' })
  assert(flash.structuredContent?.highlighted)
  log('Recorte, bloqueio de clique e destaque OK')
  await delay(250)
  if (cap.overlay && !cap.overlay.isDestroyed()) {
    const marker = await cap.overlay.webContents.capturePage()
    fs.writeFileSync(join(out, 'cursor.png'), marker.toPNG())
  }
  const wait = call('wait_for_change', { frame: f.frame, timeout: 6000 })
  await fixture.webContents.executeJavaScript("document.querySelector('button').click()")
  const diff = await wait
  assert(diff.structuredContent?.changed, 'Sem mudança visual')
  const compare = await call('compare_frames', { before: f.frame, after: diff.structuredContent.frame })
  log('Mudança · ' + JSON.stringify(compare.structuredContent))
  const ocr = await call('ocr', { frame: f.frame })
  log(
    'OCR · ' +
      (ocr.structuredContent?.text?.includes(id)
        ? 'OK'
        : ocr.isError
          ? 'indisponível'
          : 'sem correspondência exata'),
  )
  cap.stop()
  assert((await call('get_screen')).isError)
  log('Revogação OK. RAM principal ' + Math.round(process.memoryUsage().rss / 1048576) + ' MiB')
}
const finish = async (e) => {
  if (e) log(e.stack || e)
  close?.()
  await client?.close()
  log(e ? 'FALHA' : 'OK')
  app.exit(e ? 1 : 0)
}
app
  .whenReady()
  .then(smoke)
  .then(() => finish(), finish)
setTimeout(() => {
  log('Tempo excedido')
  app.exit(1)
}, 37000)

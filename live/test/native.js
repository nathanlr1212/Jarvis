'use strict'
const { PNG } = require('pngjs'),
  jpeg = require('jpeg-js')
class Picture {
  constructor(png) {
    this.png = png
  }
  getSize() {
    const { width, height } = this.png
    return { width, height }
  }
  toPNG() {
    return PNG.sync.write(this.png)
  }
  toJPEG(q) {
    return jpeg.encode(this.png, q).data
  }
  crop({ x, y, width, height }) {
    const p = new PNG({ width, height })
    PNG.bitblt(this.png, p, x, y, width, height, 0, 0)
    return new Picture(p)
  }
  grid() {
    const p = this.png,
      g = new Uint8Array(256 * 160)
    for (let i = 0; i < g.length; i++) {
      const j =
        (Math.floor((((i % 256) + 0.5) * p.width) / 256) +
          p.width * Math.floor(((Math.floor(i / 256) + 0.5) * p.height) / 160)) *
        4
      g[i] = (p.data[j] * 77 + p.data[j + 1] * 150 + p.data[j + 2] * 29) >> 8
    }
    return g
  }
}
const fs = require('node:fs'),
  { resolve, join } = require('node:path'),
  { spawn } = require('node:child_process')
const { createInterface } = require('node:readline'),
  assert = require('node:assert/strict')
const { Frames, luma } = require('../lib/frames'),
  { Bus } = require('../lib/contract')
const { Executor } = require('../lib/executor'),
  { Gate } = require('../lib/safety'),
  { host } = require('../lib/mcp')
const { Client } = require('@modelcontextprotocol/sdk/client/index.js')
const { StdioClientTransport } = require('@modelcontextprotocol/sdk/client/stdio.js')
const { nodePath } = require('../lib/project'),
  { probe } = require('../lib/desktop')
const out = resolve('.smoke')
fs.mkdirSync(out, { recursive: true })
const file = join(out, 'proof.txt')
fs.writeFileSync(file, '')
const log = (s) => fs.appendFileSync(file, s + '\n')
let p, close, client
async function test() {
  p = spawn(resolve('runtime/Fixture.exe'), [], { windowsHide: true })
  const lines = createInterface({ input: p.stdout })[Symbol.asyncIterator]()
  const hwnd = Number((await lines.next()).value)
  assert(hwnd)
  const button = Number((await lines.next()).value)
  assert(button)
  const f = new Frames(),
    bus = new Bus()
  const src = { kind: 'window', hwnd, id: 'window:' + hwnd }
  const session = f.start(src)
  const gate = new Gate(
    async ({ name }) =>
      [
        'get_screen',
        'get_region',
        'compare_frames',
        'get_frame_metadata',
        'wait_for_change',
        'ocr',
      ].includes(name) && src.hwnd === hwnd,
  )
  const x = new Executor({
    gate,
    bus,
    frames: f,
    verifySource: async (s) => assert.equal(s?.hwnd, hwnd),
    ocr: async (frame, signal) => ({
      text: await require('../lib/runner').run(resolve('runtime/Ocr.exe'), [], {
        input: frame.image.toPNG().toString('base64') + '\n',
        signal,
      }),
    }),
  })
  const input = async (cmd) => {
    p.stdin.write(cmd + '\n')
    const img = new Picture(PNG.sync.read(Buffer.from((await lines.next()).value, 'base64')))
    assert(img.png.width > 0)
    f.put(session, img, img.grid(), Date.now(), { x: 0, y: 0, ...img.getSize() })
  }
  close = await host((...a) => x.call(...a), join(out, 'JarvisLive9', 'session.json'))
  const transport = new StdioClientTransport({
    command: nodePath(),
    args: [resolve('lib/mcp.js')],
    env: { LOCALAPPDATA: out, SystemRoot: process.env.SystemRoot },
    stderr: 'pipe',
  })
  client = new Client({ name: 'validador', version: '1.0.0' })
  const cpuStart = process.cpuUsage(),
    begin = performance.now()
  await client.connect(transport)
  log('SDK MCP · ' + (await client.listTools()).tools.length)
  const call = (name, args = {}) => client.callTool({ name, arguments: args })
  await input('capture')
  const result = await call('get_screen')
  assert(result.content[1]?.type === 'image', result.content[0].text)
  fs.writeFileSync(join(out, 'mcp.jpg'), Buffer.from(result.content[1].data, 'base64'))
  const meta = result.structuredContent
  log(
    'Janela WinForms · ' +
      meta.width +
      ' x ' +
      meta.height +
      ' · inicialização e leitura ' +
      Math.round(performance.now() - begin) +
      ' ms',
  )
  const solo = await require('../lib/runner').run(resolve('runtime/Shot.exe'), [], {
    input: String(p.pid) + '\n' + hwnd + '\n',
    timeout: 4500,
  })
  const pic = jpeg.decode(Buffer.from(solo, 'base64'))
  assert(pic.width >= 600)
  log('Captura alternativa WindowFrame.Take · ' + pic.width + ' x ' + pic.height)
  fs.writeFileSync(join(out, 'picker.jpg'), Buffer.from(solo, 'base64'))
  const box = { frame: meta.frame, x: 25, y: 190, width: 190, height: 90 }
  assert((await call('get_region', box)).content[1].type === 'image')
  assert((await call('click', { frame: meta.frame, x: 55, y: 220 })).isError)
  const wait = call('wait_for_change', { frame: meta.frame, timeout: 3800 })
  await require('../lib/runner').run(resolve('runtime/Shot.exe'), ['--button'], {
    input: String(p.pid) + '\n' + hwnd + '\n' + button + '\n',
    timeout: 4500,
  })
  await new Promise((r) => setTimeout(r, 120))
  log('Win32 · BM_CLICK no botão de teste')
  await input('capture')
  const changed = await wait
  assert(changed.structuredContent?.changed)
  const diff = await call('compare_frames', {
    before: meta.frame,
    after: changed.structuredContent.frame,
  })
  assert(diff.structuredContent?.changed > 0)
  log('Após botão sintético · diferença ' + diff.structuredContent.changed)
  const next = await call('get_screen')
  fs.writeFileSync(join(out, 'after.jpg'), Buffer.from(next.content[1].data, 'base64'))
  try {
    const w = await probe(hwnd)
    log('Sonda: ' + (w.pid === p.pid) + ' seguro: ' + w.safe)
  } catch {
    log('Sonda bloqueada')
  }
  const ocr = await call('ocr', { frame: meta.frame })
  log('OCR: ' + (ocr.structuredContent?.text?.includes('Continuar') ? 'OK' : 'indisponível'))
  const cpu = process.cpuUsage(cpuStart)
  const wall = performance.now() - begin
  log(
    'CPU do validador Node em ms ' +
      Math.round((cpu.user + cpu.system) / 1000) +
      ' em ' +
      Math.round(wall) +
      ' ms',
  )
  const usage = await require('../lib/diagnostics').metrics(
    [
      {
        pid: process.pid,
        type: 'Browser',
        memory: { workingSetSize: process.memoryUsage().rss / 1024 },
        cpu: { percentCPUUsage: 0 },
      },
    ],
    'não medido',
    null,
  )
  log('GPU do validador ' + (usage.gpuLoad === null ? 'indisponível' : usage.gpuLoad + '%'))
  f.clear()
  assert((await call('get_screen')).isError)
  log(
    'Revogação, recorte, recusa de clique OK. RAM processo ' +
      Math.round(process.memoryUsage().rss / 1048576) +
      ' MiB',
  )
}
async function end(e) {
  log(e ? e.stack : 'OK')
  p?.stdin.end('stop\n')
  close?.()
  await client?.close()
  process.exit(e ? 1 : 0)
}
test().then(() => end(), end)
setTimeout(() => process.exit(3), 28000)

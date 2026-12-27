'use strict'
const { desktopCapturer, screen, nativeImage, BrowserWindow } = require('electron')
const { probe, same } = require('./desktop')
const { capturesOff } = require('../vendor/windows-capture')
const { luma } = require('./frames')
const { join } = require('node:path')
const { run } = require('./runner')
function monitor(d) {
  const top = screen.dipToScreenPoint({ x: d.bounds.x, y: d.bounds.y })
  return {
    x: top.x,
    y: top.y,
    width: Math.round(d.size.width * d.scaleFactor),
    height: Math.round(d.size.height * d.scaleFactor),
  }
}
class Capture {
  constructor(win, frames, bus) {
    Object.assign(this, { win, frames, bus })
    this.session = win.webContents.session
    this.session.setDisplayMediaRequestHandler((req, cb) => {
      const src = this.next
      this.next = null
      if (
        !src ||
        req.frame !== win.webContents.mainFrame ||
        req.audioRequested ||
        !req.videoRequested ||
        Date.now() > src.expires
      )
        return cb(null)
      cb({ video: src.source })
    })
  }
  async list(type) {
    const choices = await desktopCapturer.getSources({
      types: type ? [type] : ['window', 'screen'],
      thumbnailSize: { width: 0, height: 0 },
      fetchWindowIcons: false,
    })
    const own = this.win.getNativeWindowHandle().readUInt32LE()
    return choices.flatMap((source) => {
      const { id, name } = source
      const hwnd = Number(id.split(':')[1])
      if (id.startsWith('window:'))
        return hwnd === own || !hwnd ? [] : [{ source, id, kind: 'window', hwnd, name }]
      const display = screen.getAllDisplays().find((d) => String(d.id) === source.display_id)
      if (!display) return []
      return [
        {
          source,
          id,
          kind: 'screen',
          displayId: display.id,
          name:
            'Monitor ' +
            (screen.getAllDisplays().indexOf(display) + 1) +
            ' · ' +
            display.size.width +
            ' × ' +
            display.size.height,
          scale: display.scaleFactor,
          bounds: monitor(display),
        },
      ]
    })
  }
  async sources(type) {
    return (await this.list(type)).map(({ source, ...s }) => s)
  }
  async select(id, crop, resume) {
    if (capturesOff()) throw Error('O Windows não permite a captura.')
    const selected = (await this.list()).find((s) => s.id === id)
    if (!selected) throw Error('A fonte não está disponível.')
    const { source, ...s } = selected
    if (s.hwnd) {
      const w = await probe(s.hwnd)
      if (!w.safe) throw Error('Janela minimizada ou conteúdo protegido.')
      s.identity = w.identity
    }
    if (crop) {
      if (
        s.kind !== 'screen' ||
        !['x', 'y', 'w', 'h'].every((k) => Number.isInteger(crop[k]) && crop[k] >= 0) ||
        !crop.w ||
        !crop.h ||
        crop.w + crop.x > 1000 ||
        crop.h + crop.y > 1000
      )
        throw Error('Região inválida.')
      s.crop = crop
      s.kind = 'region'
    }
    if (
      resume &&
      (s.identity !== this.frames.source?.identity ||
        id !== this.frames.source?.id ||
        resume !== this.frames.session ||
        s.displayId !== this.frames.source.displayId)
    )
      throw Error('A fonte mudou. Selecione novamente.')
    const session = this.frames.start(s)
    this.next = { source, expires: Date.now() + 6000 }
    this.bus.send('capture', { active: true, name: s.name, session })
    return { session, name: s.name }
  }
  async verifySource(src, signal) {
    if (!src || this.frames.source !== src || capturesOff())
      throw Error('A captura está inativa ou foi bloqueada.')
    const w = await probe(src.hwnd || 0, signal)
    if (!w.safe || (src.identity && w.identity !== src.identity))
      throw Error('Fonte protegida ou alterada. Captura pausada.')
    if (src.hwnd) return { x: w.x, y: w.y, width: w.width, height: w.height }
    const d = screen.getAllDisplays().find((d) => d.id === src.displayId)
    if (!d || !same(monitor(d), src.bounds)) throw Error('O monitor mudou. Selecione novamente.')
    const b = src.bounds,
      c = src.crop
    if (!c) return b
    return {
      x: b.x + Math.ceil((c.x * b.width) / 1000),
      y: b.y + Math.ceil((c.y * b.height) / 1000),
      width: Math.floor((c.w * b.width) / 1000),
      height: Math.floor((c.h * b.height) / 1000),
    }
  }
  async frame({ session, bytes, time }) {
    const f = this.frames
    if (session !== f.session || !f.source) return
    try {
      if (bytes.byteLength > 2500000) throw Error('Imagem muito grande.')
      const bounds = await this.verifySource(f.source)
      if (f.session !== session) return
      const image = nativeImage.createFromBuffer(Buffer.from(bytes))
      if (image.isEmpty()) throw Error('Sem imagem.')
      const grid = luma(image)
      if (!grid.some((v) => v > 8))
        throw Error('Imagem preta ou protegida. Selecione a fonte novamente.')
      const meta = f.put(session, image, grid, time, bounds)
      if (meta) this.bus.send('capture', { active: true, ...meta })
      return meta
    } catch (e) {
      if (f.session === session) this.stop()
      throw e
    }
  }
  stop() {
    this.next = null
    this.frames.clear()
    this.bus.send('capture', { active: false })
    this.overlay?.destroy()
    this.overlay = null
  }
  async ocr(frame, signal) {
    const file = join(__dirname, '..', 'runtime', 'Ocr.exe')
    const text = await run(file, [], { input: frame.image.toPNG().toString('base64') + '\n', signal })
    return { text: text.trim() }
  }
  async draw(frame, a) {
    const b = frame.bounds
    const point = (x, y) =>
      screen.screenToDipPoint({
        x: b.x + Math.round((b.width * x) / frame.width),
        y: b.y + Math.round((b.height * y) / frame.height),
      })
    const p = point(a.x, a.y),
      q = point(a.x + a.width, a.y + a.height)
    const width = Math.max(28, q.x - p.x),
      height = Math.max(28, q.y - p.y)
    this.overlay?.destroy()
    const o = (this.overlay = new BrowserWindow({
      x: p.x - 86,
      y: p.y - 86,
      width: width + 172,
      height: height + 172,
      transparent: true,
      frame: false,
      focusable: false,
      alwaysOnTop: true,
      skipTaskbar: true,
      show: false,
      hasShadow: false,
      webPreferences: { sandbox: true, contextIsolation: true, nodeIntegration: false },
    }))
    o.setIgnoreMouseEvents(true)
    o.setContentProtection(true)
    await o
      .loadFile(join(__dirname, '../ui/cursor.html'), {
        query: { shape: a.shape || 'circle', number: String(a.number || 1) },
      })
      .then(() => {
        if (!o.isDestroyed()) {
          o.showInactive()
          setTimeout(() => {
            if (!o.isDestroyed()) o.destroy()
          }, 3400)
        }
      })
      .catch(() => {
        if (!o.isDestroyed()) o.destroy()
        throw Error('Não foi possível desenhar o destaque.')
      })
    if (o.isDestroyed() || !o.isVisible()) throw Error('Destaque interrompido.')
    this.bus.send('highlight', { frame: frame.frame, shape: a.shape || 'circle' })
  }
}
module.exports = { Capture, monitor }

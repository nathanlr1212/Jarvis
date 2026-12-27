'use strict'
const { randomUUID } = require('node:crypto')
// Port of Freefall FrameGate. Keep low/high to catch gradual changes.
class FrameGate {
  feed(grid) {
    if (!this.low || this.low.length !== grid.length) {
      this.low = grid.slice()
      this.high = grid.slice()
      return 1
    }
    let count = 0
    for (let i = 0; i < grid.length; i++) {
      const v = grid[i]
      if (v - this.low[i] > 6 || this.high[i] - v > 6) {
        this.low[i] = this.high[i] = v
        count++
      } else {
        if (v < this.low[i]) this.low[i] = v
        if (v > this.high[i]) this.high[i] = v
      }
    }
    return count / grid.length
  }
}
function luma(image) {
  const b = image.resize({ width: 256, height: 160, quality: 'good' }).toBitmap()
  const g = new Uint8Array(b.length / 4)
  for (let j = 0; j < g.length; j++) {
    const i = j * 4
    g[j] = (29 * b[i] + 150 * b[i + 1] + 77 * b[i + 2]) >> 8
  }
  return g
}
function inside(a, w, h) {
  for (const [x, y] of [
    [a.x, a.y],
    [a.toX, a.toY],
  ]) {
    if (x === undefined && y === undefined) continue
    if (
      !Number.isInteger(x) ||
      !Number.isInteger(y) ||
      x < 0 ||
      y < 0 ||
      x >= w ||
      y >= h ||
      x + (a.width || 1) > w ||
      y + (a.height || 1) > h
    )
      throw Error('Fora da fonte selecionada')
  }
}
class Frames {
  constructor(clock = Date.now) {
    this.clock = clock
    this.clear()
  }
  clear() {
    this.ring = []
    this.gate = new FrameGate()
    this.rev = 0
    this.session = randomUUID()
    this.source = null
  }
  start(source) {
    this.clear()
    this.source = source
    return this.session
  }
  put(session, image, grid, stamp, bounds) {
    const now = this.clock()
    if (
      session !== this.session ||
      !this.source ||
      now - stamp > 1500 ||
      stamp > now + 100 ||
      stamp <= (this.ring.at(-1)?.time || 0)
    )
      return null
    const { width, height } = image.getSize()
    if (width < 2 || height < 2 || width > 1920 || height > 1080)
      throw Error('Dimensões de captura inválidas')
    const delta = this.gate.feed(grid)
    if (delta > 0) this.rev++
    const f = {
      frame: randomUUID(),
      time: stamp,
      width,
      height,
      delta,
      rev: this.rev,
      source: this.source.kind,
      bounds,
    }
    this.ring = this.ring.filter((x) => now - x.time < 16000).slice(-19)
    this.ring.push({ ...f, image, grid })
    return f
  }
  get(id, fresh = false) {
    const f = id ? this.ring.find((x) => x.frame === id) : this.ring.at(-1)
    if (!f || this.clock() - f.time > (fresh ? 2500 : 16000))
      throw Error('Quadro indisponível ou vencido. Solicite uma nova captura.')
    return f
  }
  metadata(f = this.get(null, true)) {
    const { image, grid, ...meta } = f
    return meta
  }
  compare(a, b) {
    const x = this.get(a),
      y = this.get(b)
    let changed = 0
    for (let i = 0; i < x.grid.length; i++) changed += Math.abs(x.grid[i] - y.grid[i]) > 6
    return { before: a, after: b, changed: changed / x.grid.length, revisionChanged: x.rev !== y.rev }
  }
  picture(f, a) {
    let image = f.image,
      info = this.metadata(f)
    if (a) {
      inside(a, f.width, f.height)
      const { x, y, width, height } = a
      image = image.crop({ x, y, width, height })
      info.region = { x, y, width, height }
    }
    return { info, image: image.toJPEG(a ? 92 : f.delta > 0.25 ? 76 : 87).toString('base64') }
  }
}
module.exports = { Frames, FrameGate, luma, inside }

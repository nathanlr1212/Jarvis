'use strict'
const { join } = require('node:path')
const { run } = require('./runner')
const { inside } = require('./frames')
const { setTimeout: delay } = require('node:timers/promises')
const dir = join(__dirname, '..', 'runtime')
async function windows(request, signal) {
  const out = await run(join(dir, 'Windows.exe'), [], {
    input: JSON.stringify({ ...request, deadline: Date.now() + 2300 }) + '\n',
    signal,
    timeout: 3000,
  })
  return JSON.parse(out)
}
async function probe(hwnd = 0, signal) {
  return windows({ action: 'probe', hwnd, self: process.pid }, signal)
}
function map(box, w, h, x, y) {
  return { x: box.x + Math.floor((x * box.width) / w), y: box.y + Math.floor((y * box.height) / h) }
}
function same(a, b) {
  return ['x', 'y', 'width', 'height'].every((k) => a[k] === b[k])
}
async function target(source, active, signal) {
  if (source?.kind !== 'window')
    throw Error('Selecione uma janela inteira para controlar ou ler a interface.')
  const w = await probe(source.hwnd, signal)
  if (w.identity !== source.identity || !w.safe || (active && !w.active))
    throw Error('Janela fora de foco, protegida ou alterada.')
  return w
}
async function tree(source, signal) {
  const w = await target(source, true, signal)
  const output = await run(join(dir, 'Controls.exe'), [], {
    input: JSON.stringify({ self: process.pid, named: true }) + '\n',
    signal,
    timeout: 3200,
  })
  const view = JSON.parse(output.trim().split('\n').at(-1))
  await target(source, true, signal)
  return view.controls
    .filter(
      (c) =>
        c.x >= w.x && c.y >= w.y && c.x + c.width <= w.x + w.width && c.y + c.height <= w.y + w.height,
    )
    .slice(0, 140)
}
async function act(frames, name, args, signal) {
  const s = frames.source
  if (args.window && s?.id !== args.window) throw Error('Selecione a janela solicitada no painel.')
  const w = await target(s, name !== 'focus_window', signal)
  const a = {
    ...args,
    action: name === 'window_action' ? args.action : name,
    left: w.x,
    top: w.y,
    frameWidth: w.width,
    frameHeight: w.height,
    identity: s.identity,
    hwnd: s.hwnd,
  }
  if (args.frame) {
    const f = frames.get(args.frame)
    if (!same(w, f.bounds) || frames.get(null, true).rev !== f.rev)
      throw Error('A janela mudou. Observe novamente.')
    inside(args, f.width, f.height)
    if (args.x !== undefined) Object.assign(a, map(w, f.width, f.height, args.x, args.y))
    if (args.toX !== undefined) {
      const p = map(w, f.width, f.height, args.toX, args.toY)
      a.toX = p.x
      a.toY = p.y
    }
  }
  if (frames.source !== s) throw Error('Fonte alterada.')
  const before = frames.rev
  await windows(a, signal)
  const until = Date.now() + 1250
  while (frames.source === s && frames.rev === before && Date.now() < until)
    await delay(80, null, { signal })
  return {
    input: 'enviado',
    visualChange: frames.source === s && frames.rev !== before,
    verified: name === 'type_text' || name === 'focus_window',
    note: 'Mudança visual não comprova o objetivo. Confira o quadro.',
  }
}
module.exports = { map, probe, target, tree, act, same }

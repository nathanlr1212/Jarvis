'use strict'
const { JSDOM, VirtualConsole } = require('jsdom')
const { test } = require('node:test'),
  assert = require('node:assert/strict'),
  { join } = require('node:path')
const { setTimeout: delay } = require('node:timers/promises')
const { Core } = require('../lib/core'),
  { Bus, tools } = require('../lib/contract'),
  { Gate, modes } = require('../lib/safety')
test('painel em PT-BR ligado ao Core, texto real, Markdown seguro, evento de interrupção e modo compacto', async (t) => {
  const errs = [],
    bus = new Bus(),
    gate = new Gate(() => false),
    core = new Core({ bus, executor: { gate, frames: {} } })
  const vc = new VirtualConsole()
  vc.on('jsdomError', (e) => errs.push(String(e)))
  let command,
    canceled = 0
  const dom = await JSDOM.fromFile(join(__dirname, '../ui/index.html'), {
    runScripts: 'dangerously',
    resources: 'usable',
    virtualConsole: vc,
    beforeParse(w) {
      w.speechSynthesis = {
        cancel() {
          canceled++
        },
        getVoices() {
          return []
        },
      }
      w.jarvis = {
        command: (fn) => (command = fn),
        on: (fn) => bus.on('event', fn),
        call: async (name, data) => {
          if (name === 'init')
            return {
              modes: Object.keys(modes),
              skills: [],
              tools: tools.map((t) => t.name),
              codex: false,
              whisper: false,
              shortcuts: [],
            }
          if (name === 'send') return core.start(data)
          if (name === 'compact') command('mini')
        },
      }
    },
  })
  t.after(() => dom.window.close())
  await new Promise((r) => dom.window.addEventListener('load', r))
  await delay(30)
  const d = dom.window.document,
    el = (id) => d.getElementById(id)
  assert.deepEqual(errs, [])
  assert.equal(el('mode').value, 'Guia')
  el('read').checked = false
  el('question').value = 'Que horas são?'
  el('send').click()
  await delay(30)
  assert.match(el('messages').textContent, /Agora são/)
  bus.send('answer.final', {
    text: '**Teste**\n\n|A|B|\n|---|---|\n|1|2|\n\n~~~js\nx=1\n~~~\n<img src=x onerror=alert(1)>',
  })
  assert(d.querySelector('table'))
  assert(d.querySelector('pre button'))
  assert(!d.querySelector('article img'))
  el('compact').click()
  assert(d.body.classList.contains('mini'))
  const prev = canceled
  el('quiet').click()
  assert(canceled > prev)
  el('read').checked = true
  bus.send('voice', { base64: 'AAAA' })
  assert.deepEqual(errs, [])
  assert(el('observe').disabled)
  assert(el('voiceScreen').disabled)
})

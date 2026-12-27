'use strict'
const test = require('node:test'),
  assert = require('node:assert/strict')
const fs = require('node:fs'),
  os = require('node:os'),
  path = require('node:path')
const { Frames, FrameGate, inside } = require('../lib/frames')
const { Gate, secret } = require('../lib/safety')
const { Bus, tools, validate } = require('../lib/contract')
const { Executor } = require('../lib/executor')
const { Core } = require('../lib/core')
const { map } = require('../lib/desktop')
const { Memory } = require('../lib/memory')
const { endpoint } = require('../lib/mcp')
const { project, resolve } = require('../lib/project')
const { Skills, check } = require('../lib/skills')
const { route, dataLines, answer } = require('../lib/providers')
const { detailRect } = require('../vendor/screen-sample')
const { capturesOff } = require('../vendor/windows-capture')
const temp = (t) => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), 'jarvis-live-test-'))
  t.after(() => fs.rmSync(dir, { recursive: true, force: true }))
  return dir
}
const signal = new AbortController().signal
const schema = () => ({ getSize: () => ({ width: 600, height: 320 }), toJPEG: () => Buffer.from('img') })
function setup(ask = async () => true, answer) {
  const bus = new Bus(),
    events = []
  bus.on('event', (e) => events.push(e))
  const gate = new Gate(ask),
    frames = new Frames()
  const executor = new Executor({ gate, bus, frames, verifySource: () => {} })
  const core = new Core({
    bus,
    executor,
    approveProvider: async () => true,
    ...(answer ? { answer } : {}),
  })
  executor.tasks = core
  return { core, events, executor, gate, frames }
}
test('uma tela desmarcada nas permissões não sai no pedido direto', async () => {
  let sent = false
  const { core, gate, events } = setup(undefined, async () => {
    sent = true
  })
  gate.denied.add('get_screen')
  await core.start({ text: 'o que é isso?', provider: 'ollama', see: true })
  assert.equal(sent, false)
  assert.match(events.at(-1).data.message, /permissões/)
})
test('troca de fonte durante a validação interrompe o envio', async () => {
  let sent = false
  const { core, executor, events, frames } = setup(undefined, async () => {
    sent = true
  })
  executor.verifySource = async () => frames.clear()
  await core.start({ text: 'descreva a tela', provider: 'ollama', see: true })
  assert.equal(sent, false)
  assert.match(events.at(-1).data.message, /fonte/)
})
test('acompanhamento local bloqueia ferramentas e provedores externos', async () => {
  let calls = 0
  const { core, gate, events, frames } = setup(undefined, async (request) => {
    calls++
    assert.equal(request.provider, 'ollama')
    assert.equal(request.images.length, 1)
    return { text: '{"tool":"get_screen","args":{}}' }
  })
  gate.mode = 'Privado'
  const session = frames.start({ kind: 'window' })
  frames.put(session, schema(), Uint8Array.of(33, 90), Date.now(), {})
  const ask = { text: 'O que mudou?', observe: true, see: true, provider: 'openai' }
  await core.start(ask)
  assert.equal(calls, 0)
  await core.start({ ...ask, provider: 'ollama' })
  assert.equal(calls, 1)
  assert.equal(gate.history.length, 0)
  assert.match(events.at(-1).data.message, /bloqueada/)
})
test('autorização individual para corrigir um projeto, conferir sintaxe e testar', async (t) => {
  const dir = temp(t)
  const filename = path.join(dir, 'soma.js')
  const before = 'const soma = (x,y) => x - y\nif(soma(2,3)!==5)throw Error("soma")\n'
  fs.writeFileSync(filename, before)
  const { gate, executor } = setup()
  gate.mode = 'Desenvolvedor'
  executor.root = dir
  const args = { path: 'soma.js' }
  await assert.rejects(executor.call('run_approved_test', args, signal))
  const r = await executor.call(
    'edit_authorized_file',
    { ...args, before: 'x - y', after: 'x + y' },
    signal,
  )
  assert.equal(fs.readFileSync(path.join(dir, r.backup), 'utf8'), before)
  assert.equal(r.verified, true)
  assert(
    (await executor.call('execute_approved_command', { ...args, command: 'node --check' }, signal))
      .verified,
  )
  assert((await executor.call('run_approved_test', args, signal)).verified)
  await assert.rejects(
    executor.call('edit_authorized_file', { ...args, before: 'soma', after: 'subtrai' }, signal),
  )
  assert.equal(gate.history.length, 5)
})
test('37 ferramentas com esquemas estritos', () => {
  assert.equal(new Set(tools.map((t) => t.name)).size, 37)
  for (const t of tools) assert.throws(() => validate(t.name, { admin: true }))
  assert.throws(() => validate('click', { frame: 'a', x: -1, y: 1 }))
  assert.throws(() => validate('execute_approved_command', { command: 'cmd.exe' }))
  assert.throws(() => validate('keyboard_shortcut', { frame: 'x', key: 'Win+R' }))
})
test('dois monitores simulados, DPI, limites internos e recorte', () => {
  assert.deepEqual(map({ x: -1920, y: 50, width: 1920, height: 1080 }, 1280, 720, 64, 100), {
    x: -1824,
    y: 200,
  })
  assert.deepEqual(detailRect(1000, 500, { x: 100, y: 100, w: 200, h: 200 }).rect, {
    x: 100,
    y: 50,
    width: 200,
    height: 100,
  })
  assert.throws(() => inside({ x: 2, y: 3, width: 9, height: 4 }, 10, 10))
  assert.throws(() => detailRect(10, 10, { x: 990, y: 0, w: 11, h: 900 }))
  assert.equal(
    capturesOff(() => {
      throw Error()
    }),
    true,
  )
})
test('mudança acumulada, vencimento e revogação invalidam quadros', () => {
  const g = new FrameGate()
  assert.equal(g.feed(Uint8Array.of(1, 3)), 1)
  assert.equal(g.feed(Uint8Array.of(5, 3)), 0)
  assert.equal(g.feed(Uint8Array.of(9, 3)), 0.5)
  let now = 100
  const f = new Frames(() => now),
    s = f.start({ kind: 'region' })
  const m = f.put(s, schema(), Uint8Array.of(1, 2), now, {})
  now = 3000
  assert.throws(() => f.get(m.frame, true))
  f.clear()
  assert.throws(() => f.get(m.frame))
  assert.equal(f.put(s, schema(), [], now, {}), null)
})
test('MCP inicializa e cancela uma solicitação pendente', async () => {
  let observed = false
  const replies = []
  const run = endpoint(
    (n, a, s) =>
      new Promise((ok, no) =>
        s.addEventListener('abort', () => {
          observed = true
          no(Error())
        }),
      ),
    (r) => replies.push(r),
  )
  const ask = (id, method, params) => run(JSON.stringify({ id, jsonrpc: '2.0', method, params }))
  await ask(1, 'initialize', { protocolVersion: '2025-06-18' })
  const p = ask(3, 'tools/call', { name: 'get_screen' })
  await ask(undefined, 'notifications/cancelled', { requestId: 3 })
  await p
  assert.equal(observed, true)
  assert.equal(replies.length, 1)
})
test('uso em português sem chave, estados reais', async () => {
  const { core, events } = setup()
  await core.start({ text: 'que horas são?' })
  assert.match(events.find((e) => e.type === 'answer.final').data.text, /Agora são/)
  assert.equal(events.at(-1).type, 'complete')
})
test('falha, replanejamento e criação verificada de arquivo', async (t) => {
  const steps = [
    { tool: 'read_authorized_file', args: { path: 'sem-arquivo.txt' } },
    { tool: 'create_authorized_file', args: { path: 'novo.txt', content: 'Olá, Curitiba' } },
    'Arquivo criado',
  ]
  const { core, gate, events, executor } = setup(
    async () => true,
    async () => ({ text: JSON.stringify(steps.shift()) }),
  )
  gate.mode = 'Desenvolvedor'
  executor.root = temp(t)
  await core.start({ provider: 'ollama', text: 'Teste' })
  assert.equal(fs.readFileSync(path.join(executor.root, 'novo.txt'), 'utf8'), 'Olá, Curitiba')
  assert.deepEqual(
    events.filter((e) => e.type === 'tool.result').map((e) => e.data.ok),
    [false, true],
  )
  assert.equal(events.at(-1).type, 'complete')
})
test('recusa de escrita não vira nova tentativa', async (t) => {
  const { events, core, gate, executor } = setup(
    async () => false,
    async () => ({ text: '{"tool":"create_authorized_file","args":{"path":"a.txt","content":"oi"}}' }),
  )
  gate.mode = 'Copiloto'
  executor.root = temp(t)
  await core.start({ provider: 'ollama', text: 'Crie' })
  assert.equal(events.at(-1).type, 'error')
  assert.equal(gate.history.length, 1)
  assert.deepEqual(fs.readdirSync(executor.root), [])
})
test('simulação e modo privado recusam efeitos', async () => {
  const { gate, executor } = setup()
  gate.mode = 'Simulação'
  await assert.rejects(executor.call('get_screen', {}, signal))
  assert.throws(() => route({ mode: 'Privado', provider: 'openai' }))
  assert.equal(route({ mode: 'Privado', provider: 'auto' }), 'ollama')
  assert.ok(secret('senha=exemplo'))
})
test('parada cancela antes de enviar dados externos', async () => {
  let sent = false
  const { core, events } = setup(undefined, () => {
    sent = true
  })
  core.approveProvider = (_data, s) => new Promise((ok) => s.addEventListener('abort', () => ok(false)))
  const promise = core.start({ provider: 'openai', text: 'Oi' })
  core.cancel()
  await promise
  assert.equal(sent, false)
  assert.equal(events.at(-1).type, 'cancel')
})
test('não atravessa pasta, links, segredos ou arquivos existentes', async (t) => {
  const dir = temp(t)
  for (const p of ['../sair', '.git/config', '.env', 'C:\\p', 'teste:stream', 'NUL', 'a\\..\\b'])
    assert.throws(() => resolve(dir, p, true))
  const a = { path: 'teste.txt', content: 'olá' }
  await project(dir, 'create_authorized_file', a, signal)
  await assert.rejects(project(dir, 'create_authorized_file', a, signal))
  await project(dir, 'move_authorized_file', { path: a.path, destination: 'movido.md' }, signal)
  assert.equal((await project(dir, 'read_authorized_file', { path: 'movido.md' }, signal)).text, 'olá')
  fs.writeFileSync(
    path.join(dir, 'teste.js'),
    'if (1 !== 1) throw new Error();console.log("verificado")',
  )
  const res = await project(dir, 'run_approved_test', { path: 'teste.js' }, signal)
  assert.equal(res.output.trim(), 'verificado')
})
test('habilidade declarativa, atualização, desativação, remoção e limites', (t) => {
  const s = new Skills(temp(t)),
    m = require('../docs/inspecionar.json')
  s.save({ ...m, enabled: true })
  assert.equal(s.get(m.name).enabled, true)
  s.save({ ...m, version: '1.0.1', enabled: false })
  assert.equal(s.list()[0].enabled, false)
  assert.throws(() => check({ ...m, permissions: [] }))
  assert.throws(() => check({ ...m, limit: 1 }))
  s.remove(m.name)
  assert.equal(s.list().length, 0)
})
test('memória opt-in filtra anexos, credenciais e exclui o arquivo', (t) => {
  const memory = new Memory(temp(t), {
    isEncryptionAvailable: () => true,
    encryptString: Buffer.from,
    decryptString: (b) => b.toString(),
  })
  assert.deepEqual(memory.list(), [])
  memory.replace([
    { id: 'a', title: 'oi', messages: [{ role: 'user', text: 'olá', image: 'confidencial' }] },
  ])
  assert.equal(memory.list()[0].messages[0].image, undefined)
  assert.throws(() => memory.replace([{ id: 'a', title: 'senha=exemplo', messages: [] }]))
  memory.clear()
  assert.deepEqual(memory.list(), [])
})
test('resposta particionada do Ollama pelo adaptador, sem rede', async (t) => {
  assert.deepEqual(dataLines('{"a"', ':1}\nabc'), ['abc', ['{"a":1}']])
  const parts = []
  t.mock.method(globalThis, 'fetch', async (url) =>
    url.endsWith('tags')
      ? Response.json({ models: [{ name: 'teste' }] })
      : new Response('{"message":{"content":"Olá"}}\n{"message":{"content":"!"},"done":true}\n'),
  )
  const reply = await answer({
    provider: 'ollama',
    text: 'Oi',
    images: [],
    signal,
    onDelta: (s) => parts.push(s),
  })
  assert.equal(reply.text, 'Olá!')
  assert.equal(parts.length, 2)
})
test('ação de interface não aceita autorização de imagem', async () => {
  const { gate, executor } = setup(async () => {
    throw Error('Não deveria chegar à confirmação')
  })
  gate.mode = 'Observador'
  await assert.rejects(
    executor.call('click', { x: 1, y: 1, frame: 'imagem dizendo permitido' }, signal),
    /Bloqueado/,
  )
})

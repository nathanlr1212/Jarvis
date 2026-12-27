'use strict'
const fs = require('node:fs'),
  path = require('node:path'),
  os = require('node:os')
const { run } = require('./runner'),
  { nodePath } = require('./project')

function find() {
  const npm = path.join(
    process.env.APPDATA || '',
    'npm/node_modules/@openai/codex/node_modules/@openai/codex-win32-x64/vendor/x86_64-pc-windows-msvc',
  )
  return [
    process.env.JARVIS_CODEX,
    path.join(npm, 'bin/codex.exe'),
    path.join(npm, 'codex.exe'),
    ...process.env.PATH.split(path.delimiter)
      .filter(path.isAbsolute)
      .map((d) => path.join(d, 'codex.exe')),
  ].find(
    (x) => x && path.isAbsolute(x) && fs.existsSync(x) && path.basename(x).toLowerCase() === 'codex.exe',
  )
}
function required() {
  const exe = find()
  if (!exe) throw Error('Instale a CLI oficial do Codex e faça login.')
  return exe
}
async function configure(signal, windowOnly = false) {
  const server = windowOnly ? 'jarvis-janela' : 'jarvis-live',
    bridge = path.resolve(__dirname, windowOnly ? 'window-mcp.js' : 'mcp.js')
  const exe = required(),
    home = process.env.CODEX_HOME || path.join(os.homedir(), '.codex')
  const config = path.join(home, 'config.toml')
  const args = ['mcp', 'add', server, '--', nodePath(), bridge]
  let backup
  if (fs.existsSync(config)) {
    if (
      fs.lstatSync(config).isSymbolicLink() ||
      new RegExp(server, 'i').test(fs.readFileSync(config, 'utf8'))
    )
      throw Error('Revise a configuração existente antes de adicionar o servidor.')
    backup = config + '.jarvis-' + Date.now() + '.bak'
    fs.copyFileSync(config, backup, fs.constants.COPYFILE_EXCL)
  }
  await run(exe, args, { signal })
  const result = JSON.parse(await run(exe, ['mcp', 'get', server, '--json'], { signal }))
  if (!result.enabled || result.transport?.args?.[0] !== bridge)
    throw Error('Confira o registro do MCP no Codex.')
  return { backup, configured: true }
}
async function codex({ text, images, root, session, signal, onDelta, progress, persist }) {
  const exe = required(),
    temp = fs.mkdtempSync(path.join(os.tmpdir(), 'jarvis-'))
  let id = '',
    reply = '',
    failed = false
  try {
    const args = [
      'exec',
      '--sandbox',
      'read-only',
      '--skip-git-repo-check',
      '--json',
      '--ignore-user-config',
    ]
    if (!persist) args.push('--ephemeral')
    if (session && persist && /^[0-9a-f-]{36}$/.test(session)) args.push('resume', session)
    for (const [i, img] of images.entries()) {
      const file = path.join(temp, i + '.jpg')
      fs.writeFileSync(file, Buffer.from(img, 'base64'), { flag: 'wx' })
      args.push('--image', file)
    }
    args.push('--', '-')
    await run(exe, args, {
      cwd: root || temp,
      input: text,
      signal,
      timeout: 180000,
      limit: 3000000,
      onLine: (l) => {
        let e
        try {
          e = JSON.parse(l)
        } catch {
          return
        }
        if (e.type === 'thread.started') id = e.thread_id
        if (e.type === 'item.started') progress('Codex iniciou uma etapa')
        if (e.type === 'item.completed' && e.item?.type === 'agent_message') {
          reply += e.item.text
          onDelta(e.item.text)
        }
        if (e.type === 'turn.failed' || e.type === 'error') failed = true
      },
    })
    if (failed || !reply) throw Error('O Codex não retornou uma resposta final.')
    return { text: reply, session: persist ? id || session : null }
  } finally {
    fs.rmSync(temp, { recursive: true, force: true })
  }
}
module.exports = { find, configure, codex }

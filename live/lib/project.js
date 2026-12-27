'use strict'
const fs = require('node:fs'),
  path = require('node:path'),
  { run } = require('./runner')
const { secret } = require('./safety')
const forbidden =
  /(^\.|node_modules$|^\.?env$|credential|password|secret|token|^id_(rsa|ed)|\.(pem|key|pfx|p12|kdbx|exe|dll|lnk|url)$|[. ]$|^(con|prn|nul|aux|com\d|lpt\d)(\.|$))/i
function resolve(root, relative, create = false) {
  if (!root || !relative || path.isAbsolute(relative) || /[:\x00-\x1f*?"<>|]/.test(relative))
    throw Error('Caminho recusado.')
  let item = fs.realpathSync(root)
  const parts = relative.split(/[\\/]/)
  for (const [i, part] of parts.entries()) {
    if (!part || forbidden.test(part)) throw Error('Acesso fora do escopo.')
    item = path.join(item, part)
    const s = fs.lstatSync(item, { throwIfNoEntry: false })
    if (!s && create && i === parts.length - 1) break
    if (
      !s ||
      s.isSymbolicLink() ||
      (s.isFile() && s.nlink > 1) ||
      (!s.isDirectory() && !s.isFile()) ||
      fs.realpathSync(item).toLowerCase() !== item.toLowerCase()
    )
      throw Error('Arquivo ausente, especial ou redirecionado.')
  }
  return item
}
function safeText(t) {
  if (secret(t)) throw Error('Possível segredo detectado.')
  return t
}
function read(item) {
  const stat = fs.statSync(item)
  if (!stat.isFile() || stat.size > 96000) throw Error('Escolha um texto de até 96 KB.')
  const t = fs.readFileSync(item, 'utf8')
  if (t.includes('\0') || t.includes('\uFFFD')) throw Error('Apenas texto UTF-8.')
  return safeText(t)
}
function nodePath() {
  const p = process.versions.electron
    ? path.join(process.env.ProgramFiles, 'nodejs', 'node.exe')
    : process.execPath
  if (!fs.existsSync(p)) throw Error('Instale Node.js x64 no local padrão.')
  return p
}
function gitPath() {
  const git = path.join(process.env.ProgramFiles || '', 'Git', 'cmd', 'git.exe')
  if (!fs.existsSync(git)) throw Error('Git para Windows não encontrado.')
  return git
}
async function project(root, name, a, signal) {
  if (!root) throw Error('Selecione uma pasta de projeto.')
  const item = a.path ? resolve(root, a.path, name === 'create_authorized_file') : root
  signal.throwIfAborted()
  const options = {
    signal,
    cwd: root,
    timeout: 18000,
    limit: 96000,
    env: {
      SystemRoot: process.env.SystemRoot,
      PATH: process.env.SystemRoot + '\\System32',
      GIT_TERMINAL_PROMPT: '0',
      GIT_OPTIONAL_LOCKS: '0',
      GIT_PAGER: '',
      GIT_CONFIG_NOSYSTEM: '1',
      GIT_CONFIG_GLOBAL: 'NUL',
    },
  }
  if (name === 'list_project_files')
    return {
      files: fs
        .readdirSync(item, { withFileTypes: true })
        .filter((d) => !d.isSymbolicLink() && !forbidden.test(d.name))
        .slice(0, 180)
        .map((d) => d.name + (d.isDirectory() ? '/' : '')),
    }
  if (name === 'read_authorized_file') return { text: read(item) }
  if (name === 'create_authorized_file') {
    safeText(a.content)
    fs.writeFileSync(item, a.content, { flag: 'wx' })
    if (read(item) !== a.content) throw Error('Falha ao verificar arquivo.')
    return { created: a.path }
  }
  if (name === 'edit_authorized_file') {
    if (!/\.(md|txt|html|css|[cm]?js|jsx|tsx?|cs|lua|luau|py|rs)$/i.test(item))
      throw Error('Selecione um arquivo de texto ou código compatível.')
    const previous = read(item)
    const pos = previous.indexOf(a.before)
    if (pos < 0 || previous.lastIndexOf(a.before) !== pos || a.before === a.after)
      throw Error('Trecho ausente, ambíguo ou sem alteração.')
    const next = safeText(previous.slice(0, pos) + a.after + previous.slice(pos + a.before.length))
    if (Buffer.byteLength(next) > 96000) throw Error('Limite de 96 KB excedido.')
    const id = require('node:crypto').randomUUID()
    const backup = path.join(path.dirname(item), '.jarvis-' + id + '.bak')
    const tmp = backup + '.tmp'
    signal.throwIfAborted()
    fs.copyFileSync(item, backup, fs.constants.COPYFILE_EXCL)
    fs.writeFileSync(tmp, next, { flag: 'wx' })
    try {
      if (
        resolve(root, a.path) !== item ||
        read(item) !== previous ||
        read(backup) !== previous ||
        read(tmp) !== next
      )
        throw Error('A origem mudou. Alteração interrompida.')
      signal.throwIfAborted()
      fs.renameSync(tmp, item)
    } finally {
      if (fs.existsSync(tmp)) fs.unlinkSync(tmp)
    }
    if (read(item) !== next)
      throw Error('Não foi possível verificar a alteração. Cópia em ' + path.basename(backup))
    return { edited: a.path, backup: path.relative(root, backup), verified: true }
  }
  if (name === 'move_authorized_file') {
    const target = resolve(root, a.destination, true)
    const content = read(item)
    fs.copyFileSync(item, target, fs.constants.COPYFILE_EXCL)
    if (read(target) !== content || read(item) !== content)
      throw Error('O conteúdo mudou. Origem preservada.')
    fs.unlinkSync(item)
    return { moved: a.destination }
  }
  const cmd =
    name === 'get_git_diff' ? 'git diff' : name === 'get_project_context' ? 'git status' : a.command
  if (name === 'run_approved_test' || cmd === 'node --check') {
    if (!a.path || !/\.[cm]?js$/i.test(item)) throw Error('Escolha um script JavaScript.')
    read(item)
    const args =
      name === 'run_approved_test'
        ? ['--permission', '--allow-fs-read=' + root, item]
        : ['--check', item]
    return { verified: true, output: safeText(await run(nodePath(), args, options)) }
  }
  if (cmd === 'node --version') return { output: await run(nodePath(), ['--version'], options) }
  if (!['git status', 'git diff'].includes(cmd) || !fs.existsSync(path.join(root, '.git')))
    throw Error('Escolha a raiz de um repositório Git.')
  const args = [
    '--no-pager',
    '-c',
    'core.fsmonitor=false',
    '-c',
    'core.untrackedCache=false',
    '-c',
    'diff.external=',
    '-c',
    'core.hooksPath=NUL',
    ...(cmd === 'git diff' ? ['diff', '--no-ext-diff', '--no-textconv'] : ['status', '--short']),
  ]
  return { project: path.basename(root), output: safeText(await run(gitPath(), args, options)) }
}
module.exports = { resolve, project, nodePath, read }

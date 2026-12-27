'use strict'
const { join, resolve, dirname } = require('node:path')
const fs = require('node:fs')
const { createHash } = require('node:crypto')
const { execFileSync } = require('node:child_process')
const { pipeline } = require('node:stream/promises')
const { version } = require('../package.json')
const url = 'https://github.com/nathanlr1212/Jarvis/releases/download/v7.1.0/JARVIS71-Windows-x64.zip'
const zipHash = 'e12c547c387c78e76c70f9b95e4897e2a92f1714512777d17a07b94001fd5d76'
function hash(file) {
  return createHash('sha256').update(fs.readFileSync(file)).digest('hex')
}
function expected() {
  const files = fs
    .readFileSync('../SHA256SUMS.txt', 'utf8')
    .trim()
    .split(/\r?\n/)
    .map((l) => l.trim().split('  '))
    .filter(([, f]) => /^(voz\.bin|(?:runtimes\/win-x64\/)?[\w.-]+\.dll)$/.test(f))
  if (files.length !== 14) throw Error('Lista de dependências inválida.')
  return files
}
async function main() {
  process.chdir(resolve(__dirname, '..'))
  if (process.platform !== 'win32' || process.arch !== 'x64') throw Error('Requer Windows x64.')
  const files = expected()
  if (
    !files.every(([sha, p]) => fs.existsSync(join('runtime', p)) && hash(join('runtime', p)) === sha)
  ) {
    const zip = resolve(process.argv[2] || '.cache/voz71.zip')
    if (!fs.existsSync(zip)) {
      if (process.argv[2]) throw Error('ZIP local não encontrado.')
      fs.mkdirSync(dirname(zip), { recursive: true })
      console.log('Baixando dependências de voz da versão 7.1…')
      const response = await fetch(url, { signal: AbortSignal.timeout(180000) })
      if (!response.ok) throw Error('Falha de download. HTTP ' + response.status)
      await pipeline(response.body, fs.createWriteStream(zip + '.part'))
      if (hash(zip + '.part') !== zipHash) throw Error('ZIP divergente.')
      fs.renameSync(zip + '.part', zip)
    }
    if (hash(zip) !== zipHash) throw Error('Integridade do pacote 7.1 inválida.')
    for (const [sha, p] of files) {
      const b = execFileSync(
        join(process.env.SystemRoot, 'System32', 'tar.exe'),
        ['-xOf', zip, 'JARVIS71/' + p],
        { maxBuffer: 70000000, windowsHide: true },
      )
      if (createHash('sha256').update(b).digest('hex') !== sha) throw Error('Arquivo divergente: ' + p)
      const dst = join('runtime', p)
      fs.mkdirSync(dirname(dst), { recursive: true })
      fs.writeFileSync(dst, b)
    }
  }
  console.log('Verificando Electron e compilando componentes nativos…')
  const exe = require('electron')
  if (!fs.existsSync(exe)) throw Error('Electron indisponível.')
  require('koffi')
  require('./build')
  fs.writeFileSync('runtime/pronto-' + version, version)
  console.log('Preparação concluída.')
}
main().catch((e) => {
  console.error(e.message)
  process.exitCode = 1
})

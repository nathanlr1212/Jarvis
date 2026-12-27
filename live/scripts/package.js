'use strict'
// Only the explicit distribution allowlist is copied. No working trees, captures or preferences.
const fs = require('node:fs'),
  { join, resolve, dirname } = require('node:path')
const { execFileSync } = require('node:child_process')
const { createHash } = require('node:crypto')
process.chdir(resolve(__dirname, '..'))
const version = require('../package.json').version
const out = resolve('dist', 'Jarvis9-' + version)
if (fs.existsSync(out)) throw Error('Destino existente. Mova a saída anterior antes de gerar outra.')
if (!fs.existsSync('runtime/pronto-' + version)) throw Error('Execute node scripts/prepare.js primeiro.')
fs.cpSync(dirname(require('electron')), out, { recursive: true })
fs.renameSync(join(out, 'electron.exe'), join(out, 'Jarvis9.exe'))
fs.rmSync(join(out, 'resources', 'default_app.asar'), { force: true })
const root = join(out, 'resources', 'app')
function copy(from, to = from) {
  const file = join(root, to)
  fs.mkdirSync(dirname(file), { recursive: true })
  fs.cpSync(from, file, { recursive: true, dereference: false })
}
copy('../assets/Jarvis.ico', 'assets/Jarvis.ico')
copy('../Licencas', 'Licencas')
for (const p of ['main.js', 'preload.js', 'lib', 'ui', 'vendor', 'docs']) copy(p, 'live/' + p)
for (const p of ['dompurify', 'marked', 'koffi', '@koromix/koffi-win32-x64', 'ws'])
  copy('node_modules/' + p, 'live/node_modules/' + p)
const dlls = fs
  .readFileSync('../SHA256SUMS.txt', 'utf8')
  .split(/\r?\n/)
  .map((l) => l.split('  ')[1])
  .filter((f) => /^(voz\.bin|(?:runtimes\/win-x64\/)?[\w.-]+\.dll)$/.test(f))
for (const p of [
  'Gpu.exe',
  'Controls.exe',
  'WindowPicker.exe',
  'Windows.exe',
  'Whisper.exe',
  'Whisper.exe.config',
  'Ocr.exe',
  ...dlls,
])
  copy('runtime/' + p, 'live/runtime/' + p)
fs.writeFileSync(
  join(root, 'package.json'),
  JSON.stringify({ name: 'jarvis-live', version, main: 'live/main.js' }),
)
copy('scripts/vision.js', 'live/scripts/vision.js')
fs.copyFileSync('docs/GUIA.md', join(out, 'LEIA-ME.md'))
fs.copyFileSync('scripts/portable.cmd', join(out, 'CONFIGURAR-VISAO-CODEX.cmd'))
const zip = out + '-Windows-x64.zip'
execFileSync(join(process.env.SystemRoot, 'System32/tar.exe'), ['-a', '-cf', zip, '-C', out, '.'], {
  windowsHide: true,
})
console.log(zip, createHash('sha256').update(fs.readFileSync(zip)).digest('hex'))

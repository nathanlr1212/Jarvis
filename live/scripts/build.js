'use strict'
const fs = require('node:fs'),
  path = require('node:path')
const { execFileSync } = require('node:child_process')
const fw = path.join(process.env.WINDIR, 'Microsoft.NET', 'Framework64', 'v4.0.30319')
process.chdir(path.join(__dirname, '..'))
fs.mkdirSync('runtime', { recursive: true })
function build(file, sources, dlls) {
  execFileSync(
    path.join(fw, 'csc.exe'),
    [
      '/nologo',
      '/codepage:65001',
      '/optimize+',
      '/platform:x64',
      '/out:' + path.resolve('runtime') + path.sep + file + '.exe',
      ...dlls.map((x) => '/r:' + x),
      ...sources.map((x) => path.resolve(x)),
    ],
    { stdio: 'inherit', windowsHide: true },
  )
}
const refs = [
  'System.Web.Extensions.dll',
  ...['WindowsBase', 'UIAutomationClient', 'UIAutomationTypes'].map((n) =>
    path.join(fw, 'WPF', n + '.dll'),
  ),
]
build('Windows', ['native/Windows.cs'], refs)
build('Controls', ['vendor/windows-helper.cs'], refs)
if (fs.existsSync('runtime/voz.bin')) {
  build(
    'Whisper',
    ['native/Whisper.cs', '../src/Voice/Listener.cs'],
    [
      path.join(fw, 'netstandard.dll'),
      ...fs
        .readdirSync('runtime')
        .filter((n) => n.endsWith('.dll'))
        .map((x) => 'runtime/' + x),
    ],
  )
  fs.copyFileSync('../JARVIS7.exe.config', 'runtime/Whisper.exe.config')
}

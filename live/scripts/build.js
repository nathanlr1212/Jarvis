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
      ...(file === 'Shot' ? ['/main:Shot'] : []),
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
build(
  'WindowPicker',
  ['native/WindowPicker.cs'],
  [...refs, 'System.Drawing.dll', 'System.Windows.Forms.dll'],
)
build('Gpu', ['native/Gpu.cs'], [])
build('Windows', ['native/Windows.cs'], refs)
build('Controls', ['vendor/windows-helper.cs'], refs)
if (fs.existsSync('runtime/voz.bin')) {
  build(
    'Whisper',
    ['native/Whisper.cs'],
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
const meta = path.join(process.env.WINDIR, 'System32', 'WinMetadata')
const rt = path.join(
  process.env.WINDIR,
  'Microsoft.NET',
  'assembly',
  'GAC_MSIL',
  'System.Runtime.WindowsRuntime',
  'v4.0_4.0.0.0__b77a5c561934e089',
  'System.Runtime.WindowsRuntime.dll',
)
build(
  'Ocr',
  ['native/Ocr.cs'],
  [
    rt,
    path.join(fw, 'System.Runtime.dll'),
    ...['Foundation', 'Graphics', 'Storage', 'Media', 'Globalization'].map((s) =>
      path.join(meta, 'Windows.' + s + '.winmd'),
    ),
  ],
)
build(
  'Shot',
  ['native/WindowPicker.cs', 'test/Shot.cs'],
  [...refs, 'System.Drawing.dll', 'System.Windows.Forms.dll'],
)
build('Fixture', ['test/Fixture.cs'], ['System.Windows.Forms.dll', 'System.Drawing.dll'])

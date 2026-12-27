'use strict'
const {
  app,
  BrowserWindow,
  dialog,
  screen,
  globalShortcut,
  ipcMain,
  Tray,
  Menu,
  nativeImage,
  safeStorage,
  powerMonitor,
  clipboard,
  shell,
} = require('electron')
const { join, basename, resolve, dirname } = require('node:path')
const fs = require('node:fs'),
  { spawn } = require('node:child_process')
const { Bus, tools } = require('./lib/contract'),
  { Gate, modes, secret } = require('./lib/safety')
const { Frames } = require('./lib/frames'),
  { Voice } = require('./lib/voice')
const { Capture } = require('./lib/capture'),
  { Executor } = require('./lib/executor'),
  { Core } = require('./lib/core')
const { Memory } = require('./lib/memory'),
  { Skills, check } = require('./lib/skills')
const { host } = require('./lib/mcp'),
  codex = require('./lib/codex')
const { randomUUID } = require('node:crypto')
const { read } = require('./lib/project')
const base = __dirname
const bus = new Bus(),
  frames = new Frames(),
  voice = new Voice(join(base, 'runtime'))
let win,
  tray,
  cap,
  executor,
  core,
  gate,
  memory,
  skills,
  stopPipe,
  pending,
  expired,
  ready = false,
  compact = false,
  interval
const send = (channel, x) => {
  if (win && !win.isDestroyed()) win.webContents.send(channel, x)
}
const command = (k) => send('command', k)
bus.on('event', (e) => send('event', e))
const adjust = (mini) => {
  const area = screen.getDisplayMatching(win.getBounds()).workArea
  const old = win.getBounds()
  compact = mini
  const width = Math.min(mini ? 340 : 478, area.width - 12),
    height = Math.min(mini ? 90 : 742, area.height - 16)
  const x = Math.max(area.x, Math.min(area.x + area.width - width, old.x + old.width - width))
  const y = Math.max(area.y, Math.min(area.y + area.height - height, old.y + old.height - height))
  win.setBounds({ x, y, width, height })
  command(mini ? 'mini' : 'full')
}
function reveal() {
  if (win.isMinimized()) win.restore()
  adjust(false)
  win.show()
  win.focus()
}
function confirm(title, detail) {
  return dialog
    .showMessageBox(win, {
      type: 'question',
      title: 'Jarvis · autorização',
      message: title,
      detail,
      buttons: ['Cancelar', 'Permitir uma vez'],
      defaultId: 0,
      cancelId: 0,
      noLink: true,
    })
    .then((r) => r.response === 1)
}
function approve(data, signal) {
  signal.throwIfAborted()
  if (pending) throw Error('Já existe uma confirmação em andamento.')
  const id = randomUUID()
  return new Promise((res) => {
    function finish(ok) {
      clearTimeout(timer)
      signal.removeEventListener('abort', deny)
      if (pending?.id === id) pending = null
      bus.send('approval', { id, closed: true })
      res(ok)
    }
    const deny = () => finish(false)
    const timer = setTimeout(deny, 50000)
    pending = { id, finish }
    signal.addEventListener('abort', deny, { once: true })
    adjust(false)
    win.showInactive()
    bus.state('Aguardando autorização')
    bus.send('approval', { id, ...data })
  })
}
function cancel(all) {
  pending?.finish(false)
  if (core?.current) core.cancel()
  gate?.revoke()
  if (all) {
    cap?.stop()
    voice.stop()
    stopMcp()
    command('panic')
  } else command('interrupt')
  bus.state('Cancelado')
}
function stopMcp() {
  clearTimeout(expired)
  stopPipe?.()
  stopPipe = null
  command('mcp-off')
}
async function launch(appName) {
  const system = process.env.SystemRoot
  const known = {
    bloco: join(system, 'System32', 'notepad.exe'),
    calculadora: join(system, 'System32', 'calc.exe'),
    explorador: join(system, 'explorer.exe'),
    obs: join(process.env.ProgramFiles, 'obs-studio', 'bin', '64bit', 'obs64.exe'),
  }
  if (appName === 'chatgpt') {
    await shell.openExternal('https://chatgpt.com/')
    return { requested: true }
  }
  const exe = known[appName]
  if (!exe || !fs.existsSync(exe)) throw Error('Aplicativo não encontrado.')
  await new Promise((ok, fail) => {
    const p = spawn(exe, [], { cwd: dirname(exe), stdio: 'ignore', shell: false, windowsHide: false })
    p.once('spawn', () => {
      p.unref()
      ok()
    })
    p.once('error', fail)
  })
  return { requested: true, verified: false }
}
function diag() {
  return require('./lib/diagnostics').metrics(
    app.getAppMetrics(),
    app.getGPUFeatureStatus().gpu_compositing,
    frames.ring.at(-1),
  )
}
async function choose(filters, folder = false) {
  const result = await dialog.showOpenDialog(win, {
    properties: [folder ? 'openDirectory' : 'openFile'],
    filters,
  })
  if (result.canceled) return null
  return result.filePaths[0]
}
function data() {
  return {
    modes: Object.keys(modes),
    tools: tools.map((t) => t.name),
    codex: !!codex.find(),
    whisper: fs.existsSync(join(base, 'runtime/Whisper.exe')),
    shortcuts: ready,
    skills: skills.list(),
    project: executor.root && basename(executor.root),
  }
}
async function action(n, a) {
  switch (n) {
    case 'init':
      return data()
    case 'compact':
      adjust(!compact)
      return
    case 'hide':
      adjust(true)
      return
    case 'quit':
      app.quit()
      return
    case 'abort':
      return cancel(false)
    case 'panic':
      return cancel(true)
    case 'authorize':
      if (pending?.id === a.id) pending.finish(a.ok === true)
      return
    case 'sources':
      return cap.sources()
    case 'select':
      if (core.current && frames.source) cancel(false)
      gate.revoke()
      return cap.select(a.id, a.crop, a.resume)
    case 'frame':
      return cap.frame(a)
    case 'stopCapture':
      if (core.current) cancel(false)
      gate.revoke()
      cap.stop()
      return
    case 'decode':
      return voice.decode(Buffer.from(a))
    case 'micOff':
      voice.stop()
      return
    case 'mode':
      if (!Object.hasOwn(modes, a)) throw Error('Modo inválido.')
      if (core.current) cancel(false)
      gate.revoke()
      gate.mode = a
      if (a === 'Privado' || a === 'Simulação') stopMcp()
      return
    case 'deny':
      if (core.current) cancel(false)
      gate.revoke()
      gate.denied = new Set(a)
      return
    case 'mcp':
      if (stopPipe) {
        gate.revoke()
        stopMcp()
        return false
      }
      if (['Privado', 'Simulação'].includes(gate.mode))
        throw Error('Troque de modo para conectar clientes.')
      if (
        !(await confirm(
          'Ativar o MCP por 10 minutos?',
          'Clientes locais poderão pedir imagens e ações. Cada pedido precisa de aprovação no painel. Um cliente externo pode transmitir dados ao seu provedor.',
        ))
      )
        return false
      stopPipe = await host((name, args, signal) => executor.call(name, args, signal))
      expired = setTimeout(() => {
        gate.revoke()
        stopMcp()
      }, 600000)
      return true
    case 'codex':
      if (
        !(await confirm(
          'Registrar o Jarvis no Codex CLI?',
          'O comando codex mcp add cria uma entrada local. Se existir config.toml, será feita uma cópia antes da alteração. Nenhum servidor será habilitado no Jarvis por essa ação.',
        ))
      )
        return
      return codex.configure()
    case 'project': {
      const root = await choose([], true)
      if (
        root &&
        [
          resolve(base, '..'),
          app.getPath('userData'),
          process.env.SystemRoot,
          process.env.USERPROFILE,
        ].some((p) => {
          const a = fs.realpathSync(root).toLowerCase(),
            b = resolve(p).toLowerCase()
          return (
            b === a ||
            b.startsWith(a + '\\') ||
            (p !== process.env.USERPROFILE && a.startsWith(b + '\\'))
          )
        })
      )
        throw Error('Escolha um projeto separado do aplicativo e dos dados do sistema.')
      if (
        root &&
        (await confirm(
          'Autorizar esta pasta?',
          root +
            '\nCada acesso por ferramenta terá uma confirmação. Abra apenas projetos confiáveis. O Codex poderá ler o contexto local autorizado.',
        ))
      ) {
        cancel(false)
        executor.root = fs.realpathSync(root)
      }
      return data()
    }
    case 'removeProject':
      cancel(false)
      executor.root = null
      return data()
    case 'send': {
      if (core.current) throw Error('Aguarde ou interrompa a resposta em andamento.')
      if (gate.mode === 'Simulação' && (a.provider === 'codex' || a.see))
        throw Error('No modo Simulação use um provedor de conversa sem captura.')
      if (
        !Array.isArray(a.images) ||
        a.images.length > 7 ||
        a.images.some((i) => typeof i !== 'string' || i.length > 3600000 || !i.startsWith('/9j/'))
      )
        throw Error('Anexo de imagem inválido.')
      const skill = a.skill ? skills.get(a.skill) : null
      if (skill && !skill.enabled) throw Error('Ative a habilidade antes de usar.')
      if (a.provider === 'codex' && !codex.find()) throw Error('Codex CLI não encontrado.')
      core.start({ ...a, skill }).catch((e) => bus.send('error', { message: e.message }))
      return
    }
    case 'load':
      return memory.list()
    case 'save':
      memory.replace(a)
      return
    case 'erase':
      if (
        await confirm(
          'Apagar as conversas locais?',
          'Isso exclui o histórico criptografado do Jarvis neste computador.',
        )
      ) {
        memory.clear()
        return true
      }
      return false
    case 'export':
    case 'saveCode': {
      const { filePath } = await dialog.showSaveDialog(win, {
        defaultPath: n === 'export' ? 'Conversas-Jarvis.json' : 'Resposta-Jarvis.txt',
      })
      if (!filePath) return
      if (!/\.(txt|md|json|csv)$/i.test(filePath))
        throw Error('Salve como texto, Markdown, CSV ou JSON.')
      fs.writeFileSync(filePath, n === 'export' ? JSON.stringify(a, null, 2) : a, { flag: 'wx' })
      return basename(filePath)
    }
    case 'legacy': {
      if (gate.mode === 'Simulação') throw Error('Saia do modo Simulação para abrir programas.')
      const file = await choose([{ name: 'JARVIS7.exe da versão 7.1', extensions: ['exe'] }])
      if (!file) return
      if (
        basename(file).toLowerCase() !== 'jarvis7.exe' ||
        fs.statSync(file).size !== 316416 ||
        require('node:crypto').createHash('sha256').update(fs.readFileSync(file)).digest('hex') !==
          '1590ef11962653c563c29ca4a2133ed576202d2e673d9870a05817c0c40b5ef5'
      )
        throw Error('Selecione o JARVIS7.exe original da versão 7.1.')
      if (
        !(await confirm(
          'Abrir o painel anterior em paralelo?',
          file +
            '\nUse a pasta completa da versão 7.1. Atalhos das duas versões podem entrar em conflito.',
        ))
      )
        return
      const msg = await shell.openPath(file)
      if (msg) throw Error('O Windows não conseguiu abrir a versão 7.1.')
      return
    }
    case 'chatgpt': {
      if (gate.mode === 'Privado' || gate.mode === 'Simulação')
        throw Error('A ponte externa está desligada neste modo.')
      if (
        !(await confirm(
          'Preparar conteúdo para o ChatGPT?',
          (a.image ? 'Uma imagem' : 'Seu texto') +
            ' substituirá a área de transferência. Cole com Ctrl + V na conversa certa e revise antes de enviar.',
        ))
      )
        return
      if (a.image) clipboard.writeImage(nativeImage.createFromBuffer(Buffer.from(a.image, 'base64')))
      else clipboard.writeText(a.text)
      return launch('chatgpt')
    }
    case 'skills': {
      if (a.action === 'install') {
        const file = await choose([{ name: 'Habilidade JSON', extensions: ['json'] }])
        if (!file) return data()
        const m = check(JSON.parse(read(file)))
        if (
          await confirm(
            'Cadastrar ou atualizar habilidade desativada?',
            JSON.stringify(m, null, 2).slice(0, 2900),
          )
        )
          skills.save({ ...m, enabled: false })
      } else {
        const m = skills.get(a.name)
        if (a.action === 'remove') {
          if (await confirm('Excluir a habilidade ' + m.name + '?', m.description)) skills.remove(a.name)
        } else if (
          m.enabled ||
          (await confirm('Habilitar ' + m.name + '?', JSON.stringify(m, null, 2).slice(0, 3000)))
        )
          skills.save({ ...m, enabled: !m.enabled })
      }
      return data()
    }
    case 'ocr':
    case 'get_screen':
    case 'highlight_element':
      return executor.call(n, a, new AbortController().signal, 'Painel')
    case 'diagnostics':
      return diag()
    default:
      throw Error('Operação desconhecida.')
  }
}
function init() {
  const dir = app.getPath('userData')
  memory = new Memory(dir, safeStorage)
  skills = new Skills(join(dir, 'skills'))
  const area = screen.getPrimaryDisplay().workArea
  const icon = join(base, '..', 'assets', 'Jarvis.ico')
  win = new BrowserWindow({
    x: area.x + area.width - 494,
    y: area.y + 12,
    width: 478,
    height: Math.min(area.height - 22, 742),
    minWidth: 300,
    minHeight: 80,
    transparent: true,
    frame: false,
    show: false,
    alwaysOnTop: true,
    hasShadow: false,
    icon,
    webPreferences: {
      preload: join(base, 'preload.js'),
      sandbox: true,
      contextIsolation: true,
      nodeIntegration: false,
      backgroundThrottling: false,
      partition: 'jarvis-live',
    },
  })
  win.setContentProtection(true)
  const web = win.webContents
  web.setWindowOpenHandler(() => ({ action: 'deny' }))
  web.on('will-navigate', (e) => e.preventDefault())
  web.session.setPermissionRequestHandler((wc, p, cb, d) =>
    cb(
      wc === web &&
        ((p === 'display-capture' && !!cap.next) ||
          (p === 'media' && d.mediaTypes?.length === 1 && d.mediaTypes[0] === 'audio')),
    ),
  )
  web.session.setPermissionCheckHandler(
    (wc, p, origin, d) =>
      wc === web &&
      ((p === 'display-capture' && !!cap.next) || (p === 'media' && d.mediaType === 'audio')),
  )
  cap = new Capture(win, frames, bus)
  bus.on('event', (e) => {
    if (e.type === 'capture' && e.data.active === false) {
      if (core.current && !core.current.c.signal.aborted) core.cancel()
      gate.revoke()
    }
  })
  gate = new Gate((req, signal) =>
    approve(
      { ...req, project: executor.root && basename(executor.root), source: frames.source?.name },
      signal,
    ),
  )
  executor = new Executor({
    frames,
    gate,
    bus,
    launch,
    ...Object.fromEntries(['draw', 'sources', 'verifySource', 'ocr'].map((n) => [n, cap[n].bind(cap)])),
  })
  core = new Core({
    bus,
    executor,
    approveProvider: (a, s) =>
      approve(
        {
          provider: a.provider,
          group: 'provider',
          query: a.query,
          history: a.history,
          images: a.images.length,
          previews: a.images,
          project: a.provider === 'codex' ? a.root : null,
        },
        s,
      ),
  })
  executor.tasks = core
  ipcMain.handle('live', async (e, name, a) => {
    if (e.sender !== web || e.senderFrame !== web.mainFrame) throw Error('Origem inválida.')
    try {
      return await action(name, a)
    } catch (err) {
      throw Error(secret(err.message) ? 'Falha no pedido.' : err.message)
    }
  })
  const shortcuts = [
    ['CommandOrControl+Alt+Space', () => (compact || !win.isVisible() ? reveal() : adjust(true))],
    ['CommandOrControl+Alt+Esc', () => cancel(true)],
    ['CommandOrControl+Alt+Y', () => pending?.finish(true)],
    [
      'CommandOrControl+Alt+M',
      () => {
        reveal()
        command('mic')
      },
    ],
    [
      'CommandOrControl+Alt+T',
      () => {
        reveal()
        command('vision')
      },
    ],
  ]
  ready = shortcuts.filter(([key, fn]) => !globalShortcut.register(key, fn)).map(([key]) => key)
  tray = new Tray(icon)
  tray.setToolTip('Jarvis Live · Clique para abrir')
  tray.setContextMenu(
    Menu.buildFromTemplate([
      { label: 'Abrir Jarvis', click: reveal },
      { label: 'Parar tudo', click: () => cancel(true) },
      { label: 'Sair', click: () => app.quit() },
    ]),
  )
  tray.on('click', reveal)
  for (const name of ['lock-screen', 'suspend']) powerMonitor.on(name, () => cancel(true))
  screen.on('display-removed', () => cancel(true))
  screen.on('display-metrics-changed', () => cap.stop())
  web.on('render-process-gone', () => {
    cancel(true)
    app.quit()
  })
  win.on('closed', () => app.quit())
  win.once('ready-to-show', () => win.show())
  win.loadFile(join(base, 'ui/index.html')).catch(() => {
    dialog.showErrorBox('Jarvis', 'Não foi possível iniciar a interface. Verifique a instalação.')
    app.quit()
  })
  interval = setInterval(() => {
    if (frames.source && frames.ring.length && Date.now() - frames.ring.at(-1).time > 4500) cap.stop()
  }, 1000)
}
if (!app.requestSingleInstanceLock()) app.quit()
else {
  app.on('second-instance', () => {
    if (win) reveal()
  })
  app.whenReady().then(init)
  app.on('before-quit', () => {
    clearInterval(interval)
    globalShortcut.unregisterAll()
    cancel(true)
    tray?.destroy()
  })
}

'use strict'
;(() => {
  const $ = (id) => document.getElementById(id)
  if (!window.jarvis) {
    $('state').textContent = 'Ponte do Windows indisponível'
    return
  }
  const call = window.jarvis.call
  let silence = false,
    noticeTimer,
    busy = false,
    streamed = false,
    info,
    meta,
    currentAnswer = '',
    answer,
    approval,
    marking = false,
    mcp = false,
    pttId = null
  let attachments = [],
    images = [],
    docs = [],
    taskId
  const fresh = () => ({ id: crypto.randomUUID(), title: 'Nova conversa', messages: [] })
  let chats = [fresh()],
    chat = chats[0]
  function notice(text) {
    $('notice').textContent = String(text).replace(/^Error invoking remote method .*?: Error: /, '')
    $('notice').hidden = false
    clearTimeout(noticeTimer)
    noticeTimer = setTimeout(() => ($('notice').hidden = true), 6000)
  }
  function log(message) {
    const li = document.createElement('li')
    li.textContent = new Date().toLocaleTimeString('pt-BR') + ' · ' + message
    $('events').prepend(li)
    if ($('events').children.length > 80) $('events').lastChild.remove()
  }
  function safe(fn) {
    return async (...a) => {
      try {
        return await fn(...a)
      } catch (e) {
        notice(e.message)
      }
    }
  }
  function on(id, fn) {
    $(id).onclick = safe(fn)
  }
  function state(label) {
    if (label === 'Aguardando') label = mic?.stream ? 'Escutando' : meta ? 'Observando' : 'Aguardando'
    $('state').textContent = label
    document.body.classList.toggle(
      'busy',
      ['Escutando', 'Pensando', 'Falando', 'Executando', 'Verificando'].includes(label),
    )
    document.body.classList.toggle('fault', label === 'Erro')
  }
  function btn(name, fn) {
    const b = document.createElement('button')
    b.textContent = name
    b.onclick = safe(fn)
    return b
  }
  function resetChat() {
    if (busy) throw Error('Interrompa a tarefa antes de trocar de conversa.')
    speaker.stop()
    $('chats').replaceChildren(...chats.map((c) => new Option(c.title, c.id)))
    $('chats').value = chat.id
    $('messages').replaceChildren()
    $('empty').hidden = !!chat.messages.length
    for (const m of chat.messages) bubble(m.role, m.text)
    clearAttachments()
    $('question').value = ''
    $('see').checked = false
  }
  function bottom() {
    $('messages').scrollTop = $('messages').scrollHeight
  }
  function bubble(role, text) {
    $('empty').hidden = true
    const article = document.createElement('article')
    article.className = role
    article.textContent = text
    if (role === 'assistant' && text) format(article, text)
    $('messages').append(article)
    bottom()
    return article
  }
  function format(el, text) {
    const html = marked.parse(text, { gfm: true, breaks: true })
    el.innerHTML = DOMPurify.sanitize(html, {
      ALLOWED_TAGS:
        'p h1 h2 h3 h4 ul ol li blockquote strong em br hr table thead tbody tr th td pre code del'.split(
          ' ',
        ),
      ALLOWED_ATTR: [],
    })
    for (const p of el.querySelectorAll('pre')) {
      const src = p.textContent
      p.prepend(
        btn('Copiar código', async () => {
          await navigator.clipboard.writeText(src)
          notice('Código copiado.')
        }),
        btn('Salvar', () => call('saveCode', src)),
        document.createElement('br'),
      )
    }
    el.append(
      btn('Copiar', () => navigator.clipboard.writeText(text)),
      btn('Ouvir', () => speaker.say(text)),
      btn('Salvar texto', () => call('saveCode', text)),
    )
  }
  const persist = safe(async () => {
    if ($('remember').checked) await call('save', chats)
  })
  const setBusy = (b) => {
    busy = b
    $('send').textContent = b ? '■' : '↑'
    $('send').title = b ? 'Interromper' : 'Enviar'
    $('send').setAttribute('aria-label', $('send').title)
    for (const k of ['newChat', 'chats', 'rename', 'drop', 'load', 'provider', 'mode', 'model'])
      $(k).disabled = b
    if (!b) {
      $('process').hidden = true
      taskId = null
    }
  }
  async function send(skill, spoken = false) {
    if (busy) return call('abort')
    if (approval) throw Error('Resolva a solicitação em andamento.')
    const q = $('question').value.trim() || (skill ? 'Executar ' + skill : '')
    if (!q) return notice('Digite ou dite uma pergunta.')
    const history = chat.messages.slice(-10),
      text = [q, ...docs].join('\n')
    speaker.stop()
    streamed = false
    currentAnswer = ''
    answer = null
    setBusy(true)
    tab('chat')
    try {
      await call('send', {
        text,
        skill,
        images,
        history,
        provider: $('provider').value,
        model: $('model').value.trim(),
        session: chat.session,
        persist: $('remember').checked,
        see: $('see').checked || (spoken && $('voiceScreen').checked),
      })
      $('question').value = ''
      clearAttachments()
      $('see').checked = false
    } catch (e) {
      setBusy(false)
      throw e
    }
  }
  const speaker = new Speaker($, state, notice)
  function quiet() {
    silence = true
    speaker.stop()
  }
  const mic = new Mic(call, {
    speaker,
    quiet,
    error: notice,
    indicator: (yes) => {
      $('mic').classList.toggle('active', yes)
      $('micBadge').textContent = yes ? 'Mic ativo' : 'Mic desligado'
      if (!busy) state(yes ? 'Escutando' : 'Aguardando')
    },
    transcript: (text, final, ptt) => {
      handle({ type: final ? 'transcript.final' : 'transcript.partial', data: { text } })
      if (!final) return
      if (/^(?:jarvis[, ]+)?(?:emergência|parar tudo|pare tudo|cancele tudo)[.!]?$/i.test(text)) {
        call('panic')
        return
      }
      if (busy || approval) return
      if (
        !ptt &&
        $('wake').checked &&
        !/^\s*(?:oi[ ,]+|ei[ ,]+)?(?:jarvis|járvis|d[jy]arvis|jarves|javis|jarbas)\b/i.test(text)
      )
        return
      const cleaned = text
        .replace(
          /^\s*(?:oi[ ,]+|ei[ ,]+)?(?:jarvis|járvis|d[jy]arvis|jarves|javis|jarbas)\b[,.:! ]*/i,
          '',
        )
        .trim()
      if (!cleaned) return
      if (/^(?:emergência|parar tudo|pare tudo|cancele tudo)[.!]?$/i.test(cleaned)) {
        call('panic')
        return
      }
      if ($('question').value.trim()) {
        $('question').value += ' ' + cleaned
        return
      }
      $('question').value = cleaned
      if (!attachments.length && (!$('see').checked || $('voiceScreen').checked))
        safe(() => send(null, true))()
    },
  })
  let watch, watchTimer
  function stopWatch(cancel = false) {
    const running = watch?.running
    clearTimeout(watchTimer)
    watch = null
    $('observe').checked = false
    $('watchNote').textContent =
      'Disponível no modo Privado. Até 6 análises locais com um modelo visual, sem executar ferramentas.'
    if (running && cancel) call('abort').catch((e) => notice(e.message))
  }
  function watchMode() {
    if ($('mode').value !== 'Privado' || !meta) stopWatch(true)
    $('observe').disabled = $('mode').value !== 'Privado' || !meta
  }
  $('observe').onchange = () => {
    if (!$('observe').checked || $('observe').disabled) return stopWatch(true)
    if (
      !confirm(
        'Enviar quadros desta fonte ao Ollama neste computador quando houver mudanças? As respostas aparecerão na conversa e, se ativado, no histórico.',
      )
    )
      return stopWatch()
    watch = { next: 0, total: 0, running: false, last: 0, deadline: Date.now() + 120000 }
    watchTimer = setTimeout(() => stopWatch(true), 120000)
    $('watchNote').textContent = 'Observação local ligada por 2 minutos.'
  }
  $('voiceScreen').onchange = () => {
    $('captureBadge').textContent = $('voiceScreen').checked ? 'Tela + voz' : 'Tela ativa'
  }
  function observeFrame(f) {
    if (
      !watch ||
      watch.running ||
      busy ||
      approval ||
      speaker.speaking ||
      $('question').value.trim() ||
      attachments.length
    )
      return
    const now = Date.now()
    if (now > watch.deadline || watch.total >= 6) return stopWatch()
    if (now < watch.next || f.rev === watch.last) return
    watch.running = true
    watch.next = now + 15000
    watch.last = f.rev
    watch.total++
    $('watchNote').textContent = 'Análise local ' + watch.total + ' de 6. Desmarque para encerrar.'
    setBusy(true)
    answer = null
    streamed = false
    currentAnswer = ''
    call('send', {
      provider: 'ollama',
      model: $('model').value.trim(),
      text: 'Descreva o que mudou na tela e indique o próximo passo em uma frase. Se não houver contexto anterior, descreva apenas o quadro atual.',
      images: [],
      see: true,
      observe: true,
      history: chat.messages.slice(-2),
    }).catch((e) => {
      stopWatch()
      setBusy(false)
      notice(e.message)
    })
  }
  const vision = new Vision($('video'), $('preview'), call, (f, e) => {
    if (e) return notice(e.message)
    meta = f
    $('frameInfo').textContent =
      f.width +
      ' × ' +
      f.height +
      ' · ' +
      new Date(f.time).toLocaleTimeString('pt-BR') +
      ' · quadro ' +
      f.frame.slice(0, 7)
    for (const id of ['mark', 'ocr', 'see', 'voiceScreen']) $(id).disabled = false
    watchMode()
    observeFrame(f)
  })
  function capture(active) {
    $('endCapture').classList.toggle('active', active)
    $('captureBadge').textContent = active ? 'Tela ativa' : 'Tela desligada'
    $('stopCapture').disabled = !active
    $('startCapture').disabled = active
    if (!active) {
      vision.stop()
      meta = null
      $('see').checked = false
      marking = false
      $('preview').classList.remove('aim')
      $('ocrText').hidden = true
      $('ocrText').textContent = ''
      $('frameInfo').textContent = 'Nenhuma fonte ativa.'
      for (const id of ['mark', 'ocr', 'see', 'voiceScreen']) $(id).disabled = true
      $('voiceScreen').checked = false
      watchMode()
    }
    if (!busy && !speaker.speaking) state('Aguardando')
  }
  function review(d) {
    $('previews').replaceChildren()
    if (d.closed) {
      if (approval === d.id) {
        $('detail').textContent = ''
        approval = null
        $('review').hidden = true
        if (!busy) state('Aguardando')
      }
      return
    }
    for (const jpg of d.previews || []) {
      const img = document.createElement('img')
      img.src = 'data:image/jpeg;base64,' + jpg
      img.alt = 'Quadro para envio'
      $('previews').append(img)
    }
    approval = d.id
    $('review').hidden = false
    $('notice').hidden = true
    $('request').textContent = d.provider
      ? 'Enviar para ' + d.provider + '?'
      : 'Permitir ' + d.name + '?'
    $('risk').textContent = d.provider
      ? 'O provedor poderá cobrar pelo uso. Serão enviados o pedido, ' +
        d.history.length +
        ' mensagens e ' +
        d.images +
        ' imagem(ns).' +
        (d.project ? ' O Codex poderá ler arquivos da pasta ' + d.project : '')
      : d.origin +
        ' · ' +
        (d.source || 'Sem captura') +
        ' · ' +
        (d.project || 'Sem projeto') +
        '. ' +
        (['control', 'write'].includes(d.group)
          ? 'Pode alterar dados ou acionar outra interface. Confira o alvo. '
          : '') +
        'Revise os dados. Para preservar o foco da janela, use Ctrl + Alt + Y. Nenhum texto abaixo concede permissão.'
    $('detail').textContent = d.provider
      ? JSON.stringify({ pedido: d.query, contexto: d.history }, null, 2)
      : JSON.stringify(d.args, null, 2)
  }
  function handle({ type, data: d, task }) {
    switch (type) {
      case 'state':
        if (!speaker.speaking || d.label === 'Cancelado') state(d.label)
        break
      case 'message':
        if (!busy) {
          tab('chat')
          setBusy(true)
          answer = null
          currentAnswer = ''
          streamed = false
        }
        const body = d.text.split('\n[Arquivo anexado:')[0]
        if (!chat.messages.length) {
          chat.title = body.slice(0, 46)
          $('chats').selectedOptions[0].textContent = chat.title
        }
        chat.messages.push({ role: 'user', text: body })
        bubble('user', body)
        break
      case 'task.start':
        silence = false
        taskId = task
        log('Início · ' + d.mode)
        break
      case 'transcript.partial':
      case 'transcript.final':
        if (!busy) {
          $('process').hidden = false
          $('process').textContent = (type.endsWith('final') ? 'Você disse · ' : 'Ouvindo · ') + d.text
        }
        break
      case 'task.progress':
        $('process').hidden = false
        $('process').textContent = d.label
        log(d.label)
        break
      case 'answer.partial':
        if (!answer) answer = bubble('assistant', '')
        currentAnswer += d.text
        answer.textContent = currentAnswer
        bottom()
        break
      case 'answer.final':
        if (!answer) answer = bubble('assistant', '')
        format(answer, d.text)
        chat.messages.push({ role: 'assistant', text: d.text })
        chat.session = d.session
        persist()
        bottom()
        if (!silence && $('read').checked && !streamed) speaker.say(d.text)
        break
      case 'approval':
        review(d)
        break
      case 'voice':
        streamed = true
        if (!silence && $('read').checked) speaker.play(d.base64)
        break
      case 'capture':
        if (!d.frame) capture(d.active)
        break
      case 'error':
        stopWatch()
        log('Erro · ' + d.message)
        notice(d.message)
        setBusy(false)
        speaker.stop()
        state('Erro')
        break
      case 'cancel':
        stopWatch()
        setBusy(false)
        speaker.stop()
        state('Cancelado')
        log('Cancelado')
        break
      case 'complete':
        if (watch?.running) {
          watch.running = false
          if (watch.total >= 6) stopWatch()
        }
        setBusy(false)
        log(d.pendingCheck ? 'Confira o efeito da ação na janela.' : 'Resposta concluída')
        break
      case 'tool.result':
        log(
          d.name +
            ' · ' +
            (d.ok
              ? d.verified === false
                ? 'entrada enviada, verificação pendente'
                : 'retornou resultado'
              : 'falhou'),
        )
        if (!busy) state(d.ok ? 'Concluído' : 'Erro')
        break
      case 'highlight':
        log('Destaque · ' + d.shape)
        break
      case 'file':
        log('Arquivo criado · ' + d.name)
        break
    }
  }
  async function refresh() {
    const items = await call('sources')
    $('sources').replaceChildren(
      new Option('Escolha uma fonte…', ''),
      ...items.map((s) => new Option((s.kind === 'window' ? 'Janela · ' : '') + s.name, s.id)),
    )
  }
  function tab(t) {
    for (const b of document.querySelectorAll('.tab')) {
      const selected = b.dataset.tab === t
      b.classList.toggle('selected', selected)
      $(b.dataset.tab).hidden = !selected
    }
    if (t === 'screen' && !meta) safe(refresh)()
    if (t === 'log') metrics()
  }
  for (const b of document.querySelectorAll('.tab')) b.onclick = () => tab(b.dataset.tab)
  on('yes', () => call('authorize', { id: approval, ok: true }))
  on('no', () => call('authorize', { id: approval, ok: false }))
  on('compact', () => call('compact'))
  on('panic', () => call('panic'))
  on('quit', () => call('quit'))
  on('mic', () => (mic.stream || mic.starting ? mic.stop() : mic.start(false)))
  $('ptt').onpointerdown = (e) => {
    if (mic.stream || mic.starting) return
    speaker.stop()
    pttId = e.pointerId
    $('ptt').setPointerCapture(pttId)
    mic.start(true)
  }
  $('ptt').onpointerup = (e) => {
    if (e.pointerId === pttId) mic.release()
    pttId = null
  }
  $('ptt').onpointercancel = () => mic.stop()
  on('send', () => send())
  $('question').onkeydown = (e) => {
    if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
      e.preventDefault()
      if (!busy) $('send').click()
    }
  }
  document.onkeydown = (e) => {
    if (e.key === 'Escape') {
      if (approval) $('no').click()
      else {
        speaker.stop()
        call('abort')
      }
    }
  }
  on('legacy', () => call('legacy'))
  on('quiet', quiet)
  on('testVoice', () => speaker.say('Olá, sou o Jarvis. Estou pronto para ajudar.'))
  on('choose', () => tab('screen'))
  on('endCapture', () => (vision.current ? call('stopCapture') : tab('screen')))
  on('refresh', refresh)
  $('region').onchange = () => ($('crop').hidden = !$('region').checked)
  on('startCapture', async () => {
    const id = $('sources').value
    if (!id) throw Error('Escolha uma janela ou monitor.')
    const [x, y, w, h] = [...$('crop').querySelectorAll('input')].map((el) =>
      Math.round(Number(el.value) * 10),
    )
    await vision.start(id, $('region').checked ? { x, y, w, h } : null)
  })
  on('stopCapture', () => call('stopCapture'))
  on('ocr', async () => {
    const result = await call('ocr', { frame: meta.frame })
    $('ocrText').textContent = result.text || 'Nenhum texto encontrado.'
    $('ocrText').hidden = false
  })
  on('mark', () => {
    marking = !marking
    $('preview').classList.toggle('aim', marking)
    if (marking) notice('Clique no ponto da prévia que deseja indicar.')
  })
  on('preview', async (e) => {
    if (!marking || !meta) return
    const r = e.currentTarget.getBoundingClientRect(),
      scale = Math.min(r.width / meta.width, r.height / meta.height)
    const x = Math.floor((e.clientX - r.left - r.width / 2) / scale + meta.width / 2),
      y = Math.floor((e.clientY - r.top - r.height / 2) / scale + meta.height / 2)
    marking = false
    $('preview').classList.remove('aim')
    if (x < 0 || y < 0 || x >= meta.width || y >= meta.height) return
    await call('highlight_element', {
      frame: meta.frame,
      x: Math.max(x - 23, 0),
      y: Math.max(y - 20, 0),
      width: Math.min(46, meta.width - Math.max(x - 23, 0)),
      height: Math.min(40, meta.height - Math.max(y - 20, 0)),
      shape: $('shape').value,
    })
  })
  function setMcp(active) {
    mcp = !!active
    $('connect').classList.toggle('active', mcp)
    $('connect').textContent = mcp ? 'Desligar MCP' : 'Ativar MCP · 10 min'
    $('mcpBadge').textContent = mcp ? 'MCP ativo' : 'MCP desligado'
  }
  on('connect', async () => setMcp(await call('mcp')))
  on('configure', async () => {
    const r = await call('codex')
    if (r) notice('MCP cadastrado. Reinicie o Codex.' + (r.backup ? ' Cópia em ' + r.backup : ''))
  })
  on('newChat', () => {
    stopWatch()
    chat = fresh()
    chats.unshift(chat)
    resetChat()
  })
  $('chats').onchange = () => {
    stopWatch()
    chat = chats.find((c) => c.id === $('chats').value)
    resetChat()
  }
  on('rename', () => {
    const input = document.createElement('input')
    input.value = chat.title
    input.maxLength = 64
    const select = $('chats')
    select.hidden = true
    select.after(input)
    input.select()
    input.onblur = () => {
      chat.title = input.value.trim() || chat.title
      select.selectedOptions[0].textContent = chat.title
      input.remove()
      select.hidden = false
      persist()
    }
    input.onkeydown = (e) => {
      if (e.key === 'Enter') input.blur()
      if (e.key === 'Escape') {
        input.value = chat.title
        input.blur()
      }
    }
  })
  on('drop', () => {
    if (!confirm('Excluir a conversa selecionada?')) return
    chats = chats.filter((c) => c !== chat)
    if (!chats.length) chats = [fresh()]
    chat = chats[0]
    resetChat()
    persist()
  })
  on('load', async () => {
    const saved = await call('load')
    if (!saved.length) return notice('Nenhum histórico salvo.')
    chats = [...chats.filter((c) => c.messages.length && !saved.some((s) => s.id === c.id)), ...saved]
    chat = chats[0]
    resetChat()
  })
  on('export', () =>
    call(
      'export',
      chats.map(({ title, messages }) => ({ title, messages })),
    ),
  )
  on('erase', async () => {
    if (await call('erase')) {
      $('remember').checked = false
      notice('Histórico do disco removido.')
    }
  })
  $('remember').onchange = () => {
    if (
      $('remember').checked &&
      !confirm(
        'Guardar os textos desta sessão? Isso substituirá o histórico anterior. Para mantê-lo, clique em Carregar antes.',
      )
    )
      $('remember').checked = false
    else persist()
  }
  on('chatBridge', async () => {
    const text = $('question').value
    if (!text && !images.length) throw Error('Escreva uma mensagem ou anexe uma imagem.')
    if (images.length > 1 || docs.length || (text && images.length))
      throw Error('A ponte manual aceita uma imagem ou um texto por vez.')
    if (await call('chatgpt', { text, image: images[0] }))
      notice('Cole com Ctrl + V na conversa desejada.')
  })
  function clearAttachments() {
    images = []
    docs = []
    attachments = []
    $('attachments').replaceChildren()
  }
  function picture(img, w, h) {
    const c = document.createElement('canvas'),
      s = Math.min(1, 1280 / w, 900 / h)
    c.width = w * s
    c.height = h * s
    c.getContext('2d').drawImage(img, 0, 0, c.width, c.height)
    return c.toDataURL('image/jpeg', 0.86).split(',')[1]
  }
  async function attach(file) {
    if (file.size > 100 * 1024 * 1024) throw Error('Limite de 100 MB por anexo local.')
    if (file.type.startsWith('video/')) {
      const video = document.createElement('video')
      video.muted = true
      const url = URL.createObjectURL(file),
        frames = []
      try {
        const wait = (name) =>
          new Promise((ok, fail) => {
            const timer = setTimeout(() => fail(Error('Vídeo incompatível.')), 8000)
            video['on' + name] = () => {
              clearTimeout(timer)
              ok()
            }
            video.onerror = () => {
              clearTimeout(timer)
              fail(Error('Codec não suportado.'))
            }
          })
        const loaded = wait('loadeddata')
        video.src = url
        await loaded
        for (const i of [0.1, 0.36, 0.64, 0.9]) {
          const sought = wait('seeked')
          video.currentTime = i * video.duration
          await sought
          frames.push(picture(video, video.videoWidth, video.videoHeight))
        }
        images.push(...frames)
        return file.name + ' · 4 quadros sem áudio'
      } finally {
        URL.revokeObjectURL(url)
      }
    }
    if (file.type.startsWith('image/')) {
      const img = await createImageBitmap(file)
      try {
        images.push(picture(img, img.width, img.height))
      } finally {
        img.close()
      }
      return file.name
    }
    if (file.size > 35000) throw Error('O anexo de texto deve ter até 35 KB.')
    const text = await file.text()
    if (/[\0\uFFFD]/.test(text)) throw Error('Formato não suportado. Use UTF-8.')
    docs.push('[Arquivo anexado: ' + file.name + ']\n' + text)
    return file.name
  }
  on('attach', () => $('files').click())
  $('files').onchange = safe(async () => {
    const files = [...$('files').files]
    $('files').value = ''
    try {
      for (const file of files) attachments.push(await attach(file))
      if (images.length > 7 || docs.join('').length > 42000)
        throw Error('Até 7 imagens e 42 mil caracteres.')
    } catch (e) {
      clearAttachments()
      throw e
    }
    $('attachments').replaceChildren(
      btn('Remover todos ×', clearAttachments),
      document.createTextNode(' ' + attachments.join(' · ')),
    )
  })
  const metrics = safe(async () => {
    if ($('log').hidden) return
    const m = await call('diagnostics')
    $('metric').textContent =
      'CPU ' +
      m.cpu +
      '% · RAM ' +
      m.ram +
      ' MiB · GPU ' +
      (m.gpuLoad === null ? 'indisponível' : m.gpuLoad + '%') +
      ' · RAM do processo gráfico ' +
      (m.gpuRam || '—') +
      ' MiB · Idade do quadro ' +
      (m.latency ?? '—') +
      ' ms'
  })
  setInterval(metrics, 2500)
  function settings(d) {
    info = d
    $('root').textContent = d.project ? 'Pasta · ' + d.project : 'Nenhuma pasta autorizada.'
    $('codexInfo').textContent =
      (d.codex ? 'CLI do Codex detectada.' : 'CLI do Codex ausente.') +
      ' O MCP só responde quando ativado e pede autorização por pedido.'
    $('configure').disabled = !d.codex
    $('shortcuts').textContent =
      'Ctrl + Alt + Espaço alterna o painel. Ctrl + Alt + Esc interrompe tudo. Ctrl + Alt + T abre Visão. Ctrl + Alt + M alterna o microfone.' +
      (d.shortcuts.length ? ' Indisponíveis: ' + d.shortcuts.join(', ') : '')
    $('skills').replaceChildren()
    for (const m of d.skills) {
      const row = document.createElement('div')
      row.className = 'row'
      row.textContent = m.name + ' ' + m.version
      const act = async (action) => settings(await call('skills', { action, name: m.name }))
      row.append(
        btn(m.enabled ? 'Desativar' : 'Ativar', () => act('toggle')),
        btn('Remover', () => act('remove')),
      )
      if (m.enabled) row.append(btn('Executar', () => send(m.name)))
      $('skills').append(row)
    }
  }
  for (const k of ['project', 'project2', 'removeProject'])
    on(k, async () => settings(await call(k === 'project2' ? 'project' : k)))
  on('install', async () => settings(await call('skills', { action: 'install' })))
  const notes = {
    Observador: 'Consulta dados autorizados, sem controle de entrada.',
    Guia: 'Pode explicar e apontar, sem clicar.',
    Copiloto: 'Permite controle da janela e arquivos com revisão.',
    Autônomo: 'Encadeia até seis etapas, mantendo as confirmações.',
    Desenvolvedor: 'Prioriza Codex. Gravações em disco passam pelo Jarvis.',
    Privado: 'Usa o Ollama local e encerra o MCP.',
    Simulação: 'Somente plano textual. Ferramentas bloqueadas.',
    Automático: 'Escolhe o provedor e mantém as permissões de Guia.',
  }
  $('mode').onchange = safe(async () => {
    await call('mode', $('mode').value)
    watchMode()
    $('modeBadge').textContent = $('mode').value
    $('modeNote').textContent = notes[$('mode').value]
  })
  window.jarvis.on(handle)
  window.jarvis.command((key) => {
    if (['full', 'mini'].includes(key)) {
      document.body.classList.toggle('mini', key === 'mini')
      $('compact').textContent = key === 'mini' ? '+' : '−'
    }
    if (key === 'mic') $('mic').click()
    if (key === 'vision') tab('screen')
    if (key === 'mcp-off') setMcp(false)
    if (key === 'panic') {
      capture(false)
      mic.stop()
      speaker.stop()
      clearAttachments()
      setMcp(false)
    }
    if (key === 'interrupt') quiet()
  })
  safe(async () => {
    const d = await call('init')
    settings(d)
    resetChat()
    $('mode').replaceChildren(...d.modes.map((m) => new Option(m, m)))
    $('mode').value = 'Guia'
    $('modeNote').textContent = notes.Guia
    for (const name of d.tools) {
      const l = document.createElement('label'),
        b = document.createElement('input')
      b.type = 'checkbox'
      b.checked = true
      b.value = name
      l.className = 'check'
      l.append(b, document.createTextNode(name))
      $('permissions').append(l)
    }
    $('permissions').onchange = safe(() =>
      call(
        'deny',
        [...$('permissions').querySelectorAll('input:not(:checked)')].map((b) => b.value),
      ),
    )
    if (!d.whisper) {
      $('mic').disabled = $('ptt').disabled = true
      notice('Modelo de voz ausente. Confira o pacote de instalação.')
    }
  })()
})()

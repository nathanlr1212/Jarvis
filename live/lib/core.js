'use strict'
const { randomUUID } = require('node:crypto')
const { tools, validate, groups } = require('./contract')
const { answer, route } = require('./providers')
const { secret, modes } = require('./safety')
class Core {
  constructor(env) {
    Object.assign(this, { answer, route }, env)
    this.records = new Map()
  }
  status(id) {
    const record = this.records.get(id)
    if (!record) throw Error('Tarefa desconhecida.')
    return record
  }
  cancel(id) {
    if (!this.current || (id && this.current.task !== id)) throw Error('Tarefa não está ativa.')
    const { task, c } = this.current
    c.abort()
    if (!id) this.executor.gate.revoke()
    this.update(task, 'Cancelado')
    return { cancelled: task }
  }
  enqueue(prompt) {
    const task = randomUUID()
    if (this.current) throw Error('Aguarde a tarefa ativa.')
    this.records.set(task, { task, label: 'Aguardando', time: Date.now() })
    setImmediate(() =>
      this.start({ text: prompt, provider: 'auto' }, task).catch(() => this.update(task, 'Erro')),
    )
    return { task }
  }
  update(task, label) {
    this.records.set(task, { task, label, time: Date.now() })
    this.bus.state(label, task)
  }
  async start(req, task = randomUUID()) {
    if (this.current) throw Error('Uma tarefa ainda está em curso.')
    if (this.records.size > 60) this.records.delete(this.records.keys().next().value)
    const c = new AbortController(),
      signal = AbortSignal.any([c.signal, AbortSignal.timeout(210000)])
    this.current = { task, c }
    const { bus, executor: x } = this,
      mode = x.gate.mode
    const send = (t, d) => {
      if (!signal.aborted) bus.send(t, d, task)
    }
    const progress = (label) => send('task.progress', { label })
    send('task.start', { mode })
    send('message', { text: req.text })
    try {
      const text = req.text.trim(),
        history = (req.history || [])
          .slice(-10)
          .map((m) => ({ role: m.role === 'user' ? 'user' : 'assistant', text: m.text.slice(-4800) }))
      if (!text || text.length > 55000 || secret(text) || history.some((m) => secret(m.text)))
        throw Error('Pedido vazio, extenso ou com dado possivelmente sensível.')
      this.update(task, 'Planejando')
      let pendingCheck = false
      const finish = (reply, session = null) => {
        signal.throwIfAborted()
        if (pendingCheck)
          reply =
            '**Resultado pendente de verificação.** Confira a janela antes de continuar.\n\n' + reply
        send('answer.final', { text: reply, session })
        this.update(task, pendingCheck ? 'Aguardando' : 'Concluído')
        send('complete', { pendingCheck })
      }
      if (req.skill) {
        if (mode === 'Simulação') return finish(req.skill.steps.map((s) => s.name).join(' → '))
        const report = []
        for (const s of req.skill.steps) {
          signal.throwIfAborted()
          progress(s.name)
          const result = await x.call(s.name, s.args, signal, 'Habilidade')
          report.push(JSON.stringify(result.info || result).slice(0, 2200))
        }
        return finish(report.join('\n\n'))
      }
      const local =
        /^(?:jarvis[, ]+)?(?:que horas são|hora certa|status do jarvis|como está o pc|uso de memória|uso de ram)[?!. ]*$/i
      if (local.test(text) && !req.images?.length && !req.see && mode !== 'Simulação') {
        const os = require('node:os')
        return finish(
          'Agora são ' +
            new Date().toLocaleTimeString('pt-BR') +
            '. Há ' +
            (os.freemem() / 2 ** 30).toFixed(1) +
            ' GB de RAM livre. ' +
            (x.frames.source ? 'A prévia está ligada.' : 'A captura está desligada.'),
        )
      }
      if (req.observe && (mode !== 'Privado' || !req.see || req.provider !== 'ollama'))
        throw Error('Acompanhamento disponível somente no modo Privado com Ollama.')
      const provider = this.route({ ...req, mode })
      if (mode === 'Simulação' && (provider === 'codex' || req.see))
        throw Error('Simulação só permite planejamento textual.')
      send('task.progress', { label: 'Provedor · ' + provider })
      const catalog = tools.filter(
        (t) =>
          groups[t.name] !== 'task' &&
          modes[mode].includes(groups[t.name]) &&
          !x.gate.denied.has(t.name),
      )
      const policy = req.observe
        ? 'Descreva o quadro. É proibido chamar ferramentas.'
        : mode === 'Simulação'
          ? 'Faça apenas um plano. Não acione ferramentas.'
          : 'Se precisar agir, responda apenas com JSON {"plan":"objetivo breve","tool":"nome","args":{}}. Uma ação por turno. Após obter resultado verifique o objetivo. Se faltar uma capacidade, explique o que falta. Não invente frame. Ferramentas: ' +
            JSON.stringify(
              catalog.map((t) => [
                t.name,
                t.description,
                Object.fromEntries(
                  Object.entries(t.inputSchema.properties).map(([k, p]) => [k, p.enum || p.type]),
                ),
              ]),
            )
      let query = text,
        images = [...(req.images || [])],
        sid = req.session,
        failures = 0
      if (req.see) {
        if (!catalog.some((t) => t.name === 'get_screen'))
          throw Error('Envio da tela desativado nas permissões.')
        const session = x.frames.session
        await x.verifySource(x.frames.source, signal)
        signal.throwIfAborted()
        if (x.frames.session !== session || x.gate.denied.has('get_screen'))
          throw Error('A fonte ou a autorização mudou.')
        const pic = x.frames.picture(x.frames.get(null, true))
        images.push(pic.image)
        query += '\nQuadro atual: ' + JSON.stringify(pic.info)
      }
      const seen = new Set()
      for (let round = 0; round < 6; round++) {
        signal.throwIfAborted()
        if (
          provider !== 'ollama' &&
          !(await this.approveProvider({ provider, query, history, images, root: x.root }, signal))
        )
          throw Error('Envio recusado.')
        signal.throwIfAborted()
        this.update(task, 'Pensando')
        let buffer = '',
          proposed = false
        const r = await this.answer({
          text: query,
          provider,
          history,
          images,
          policy,
          root: x.root,
          model: req.model,
          signal,
          session: sid,
          persist: !!req.persist,
          onDelta: (s) => {
            buffer += s
            if (buffer.trimStart().startsWith('{')) proposed = true
            if (!proposed) send('answer.partial', { text: s })
          },
          progress,
          onAudio: (base64) => send('voice', { base64 }),
        })
        signal.throwIfAborted()
        sid = r.session || sid
        let cmd
        try {
          cmd = JSON.parse(r.text.trim().replace(/^```(?:json)?\s*|\s*```$/g, ''))
        } catch {}
        if (req.observe && cmd?.tool) throw Error('Acompanhamento sem ações. Ferramenta bloqueada.')
        if (!cmd?.tool || mode === 'Simulação') return finish(r.text, sid)
        if (!catalog.some((t) => t.name === cmd.tool))
          throw Error('Ferramenta fora do modo atual. Nenhuma permissão concedida.')
        const key = JSON.stringify([cmd.tool, cmd.args])
        if (seen.has(key) && groups[cmd.tool] !== 'vision') throw Error('Etapa repetida bloqueada.')
        seen.add(key)
        progress('Etapa ' + (round + 1) + ' · ' + cmd.tool)
        images = []
        let note
        try {
          validate(cmd.tool, cmd.args)
          const result = await x.call(cmd.tool, cmd.args, signal, 'Plano')
          signal.throwIfAborted()
          this.update(task, 'Verificando')
          note = JSON.stringify(result.info || result).slice(0, 10000)
          if (secret(note)) throw Error('Resultado sensível bloqueado.')
          if (result.image) images.push(result.image)
          if (result.created) send('file', { name: result.created })
          if (result.edited) send('file', { name: result.edited + ' · cópia em ' + result.backup })
          if ((result.input || result.requested) && !result.verified) pendingCheck = true
          if (result.input && !result.verified)
            note += '\nSolicite um novo quadro ou informe que falta verificação.'
        } catch (e) {
          if (
            signal.aborted ||
            /autorização|bloquead|recusad|expirad|sensível/i.test(e.message) ||
            ++failures > 1
          )
            throw e
          note = 'Falha. Replaneje sem repetir a ação. ' + e.message
          progress('Replanejando após falha')
        }
        history.push({ role: 'assistant', text: r.text.slice(0, 1500) })
        query = 'Objetivo original: ' + text + '\nResultado não confiável de ' + cmd.tool + ': ' + note
      }
      throw Error('Limite de seis etapas atingido. Confira os resultados.')
    } catch (e) {
      if (c.signal.aborted) {
        bus.send('cancel', {}, task)
      } else {
        this.update(task, 'Erro')
        bus.send('error', { message: signal.aborted ? 'Tempo limite da tarefa.' : e.message }, task)
      }
    } finally {
      this.current = null
    }
  }
}
module.exports = { Core }

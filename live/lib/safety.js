'use strict'
const { validate } = require('./contract')
const modes = {
  Observador: ['vision', 'project', 'task'],
  Guia: ['vision', 'project', 'guide', 'task'],
  Copiloto: ['vision', 'project', 'guide', 'control', 'write', 'task'],
  Autônomo: ['vision', 'project', 'guide', 'control', 'write', 'task'],
  Desenvolvedor: ['vision', 'project', 'guide', 'write', 'task'],
  Privado: ['vision', 'project', 'guide', 'task'],
  Simulação: [],
  Automático: ['vision', 'project', 'guide', 'task'],
}
function secret(t) {
  return /(?:sk-[\w-]{16,}|gh[pousr]_[a-z0-9]{18,}|github_pat_|AIza[\w-]{25}|-----BEGIN .*PRIVATE KEY|(?:senha|password|token|api[_-]?key|authorization)\s*[:=]\s*\S+|\b(?:\d[ -]?){15,18}\d\b)/i.test(
    t,
  )
}
const redact = (s) =>
  secret(s)
    ? '[Conteúdo sensível omitido]'
    : String(s).replace(/(?:[a-z]:\\users\\)[^\\\n]+/gi, '[usuário]')
class Gate {
  constructor(ask) {
    this.ask = ask
    this.mode = 'Guia'
    this.denied = new Set()
    this.epoch = 0
    this.history = []
  }
  revoke() {
    this.epoch++
    this.controller?.abort()
    this.controller = null
  }
  async run(name, args, signal, fn, origin = 'MCP') {
    signal.throwIfAborted()
    const group = validate(name, args)
    if (this.denied.has(name) || !modes[this.mode]?.includes(group))
      throw Error('Bloqueado pelo modo ou pela permissão da ferramenta.')
    if (secret(JSON.stringify(args))) throw Error('Dados possivelmente sigilosos. Ação bloqueada.')
    const checkpoint = this.epoch
    const c = new AbortController()
    if (this.controller) throw Error('Uma solicitação já está em curso.')
    this.controller = c
    const combined = AbortSignal.any([signal, c.signal, AbortSignal.timeout(90000)])
    const record = { time: Date.now(), name, origin, ok: false }
    try {
      const confirmation = await this.ask({ name, args, origin, group }, combined)
      combined.throwIfAborted()
      if (!confirmation || checkpoint !== this.epoch || this.denied.has(name))
        throw Error('Autorização recusada ou expirada.')
      const r = await fn(combined)
      combined.throwIfAborted()
      record.ok = true
      return r
    } finally {
      if (this.controller === c) this.controller = null
      this.history.push(record)
      if (this.history.length > 100) this.history.shift()
    }
  }
}
module.exports = { Gate, modes, secret, redact }

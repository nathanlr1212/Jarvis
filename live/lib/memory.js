'use strict'
const fs = require('node:fs'),
  path = require('node:path')
const { secret } = require('./safety')
class Memory {
  constructor(dir, crypto) {
    this.dir = dir
    this.crypto = crypto
    this.file = path.join(dir, 'historico.dat')
  }
  list() {
    if (!fs.existsSync(this.file)) return []
    return JSON.parse(this.crypto.decryptString(fs.readFileSync(this.file)))
  }
  replace(chats) {
    if (!Array.isArray(chats) || chats.length > 60 || !this.crypto.isEncryptionAvailable())
      throw Error('Histórico local indisponível ou limite de 60 conversas.')
    const clean = chats.map((c) => ({
      id: String(c.id),
      title: String(c.title).slice(0, 80),
      messages: c.messages
        .slice(-80)
        .map((m) => ({
          role: m.role === 'user' ? 'user' : 'assistant',
          text: String(m.text).slice(0, 20000),
        })),
    }))
    const data = JSON.stringify(clean)
    if (data.length > 3000000 || secret(data))
      throw Error('Histórico não salvo. Verifique dados sensíveis e tamanho.')
    fs.mkdirSync(this.dir, { recursive: true })
    fs.writeFileSync(this.file + '.tmp', this.crypto.encryptString(data))
    fs.renameSync(this.file + '.tmp', this.file)
  }
  clear() {
    for (const file of [this.file, this.file + '.tmp']) fs.rmSync(file, { force: true })
  }
}
module.exports = { Memory }

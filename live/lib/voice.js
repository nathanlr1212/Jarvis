'use strict'
const { spawn } = require('node:child_process')
const { join } = require('node:path')
const { createInterface } = require('node:readline')
class Voice {
  constructor(dir) {
    this.dir = dir
  }
  decode(pcm) {
    if (!Buffer.isBuffer(pcm) || pcm.length > 480000 || pcm.length < 6400 || this.pending)
      throw Error('Áudio inválido ou reconhecimento ocupado.')
    if (!this.child) {
      const p = (this.child = spawn(join(this.dir, 'Whisper.exe'), [], {
        cwd: this.dir,
        windowsHide: true,
        stdio: ['pipe', 'pipe', 'ignore'],
      }))
      p.stdin.on('error', () => {})
      const fail = () => {
        if (p === this.child) this.stop()
      }
      p.on('error', fail).on('close', fail)
      createInterface({ input: p.stdout }).on('line', (line) => {
        if (p !== this.child || !this.pending) return
        const pending = this.pending
        clearTimeout(pending.timer)
        this.pending = null
        pending.resolve(Buffer.from(line, 'base64').toString('utf8').trim())
      })
    }
    return new Promise((resolve, reject) => {
      this.pending = { resolve, reject, timer: setTimeout(() => this.stop(), 25000) }
      this.child.stdin.write(pcm.toString('base64') + '\n')
    })
  }
  stop() {
    if (this.pending) {
      clearTimeout(this.pending.timer)
      this.pending.reject(Error('Reconhecimento interrompido. Confira o pacote de voz.'))
      this.pending = null
    }
    this.child?.kill()
    this.child = null
  }
}
module.exports = { Voice }

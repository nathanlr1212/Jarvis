'use strict'
class Speaker {
  constructor(el, state, err) {
    Object.assign(this, { el, state, err })
    this.version = 0
    speechSynthesis.onvoiceschanged = () => this.list()
    this.list()
  }
  list() {
    const select = this.el('voices'),
      old = select.value
    this.voices = speechSynthesis
      .getVoices()
      .filter((v) => v.localService && /^pt[-_]BR/i.test(v.lang))
      .sort(
        (a, b) =>
          Number(/Daniel|Thiago|Felipe|Antonio|Antônio|Ricardo|Male\b/i.test(b.name)) -
          Number(/Daniel|Thiago|Felipe|Antonio|Antônio|Ricardo|Male\b/i.test(a.name)),
      )
    select.replaceChildren(...this.voices.map((v) => new Option(v.name, v.voiceURI)))
    if (!this.voices.length) select.add(new Option('Sem voz local pt-BR instalada', ''))
    if (this.voices.some((v) => v.voiceURI === old)) select.value = old
  }
  stop() {
    this.version++
    speechSynthesis.cancel()
    if (this.ctx) {
      this.ctx.close().catch(() => {})
      this.ctx = null
    }
    this.next = 0
    if (this.speaking) this.state('Aguardando')
    this.speaking = false
  }
  say(text) {
    this.stop()
    const v = this.voices.find((v) => v.voiceURI === this.el('voices').value)
    if (!v) return this.err('Instale uma voz local pt-BR nas opções de fala do Windows.')
    const s = new SpeechSynthesisUtterance(
      text.replace(/```[\s\S]*?```/g, 'Bloco de código na tela.').slice(0, 5200),
    )
    s.voice = v
    s.lang = 'pt-BR'
    s.rate = Number(this.el('speed').value)
    s.volume = Number(this.el('volume').value)
    const epoch = this.version
    s.onstart = () => {
      if (epoch === this.version) {
        this.speaking = true
        this.state('Falando')
      }
    }
    s.onend = () => {
      if (epoch === this.version) {
        this.speaking = false
        this.state('Aguardando')
      }
    }
    s.onerror = () => {
      if (epoch === this.version) {
        s.onend()
        this.err('Falha ao reproduzir a voz do Windows.')
      }
    }
    speechSynthesis.speak(s)
  }
  play(b64) {
    const bytes = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0))
    const samples = new Int16Array(bytes.buffer, 0, Math.floor(bytes.length / 2))
    const ctx = (this.ctx ??= new AudioContext())
    ctx.resume().catch(() => {})
    const audio = ctx.createBuffer(1, samples.length, 24000)
    audio.copyToChannel(
      Float32Array.from(samples, (x) => x / 32768),
      0,
    )
    const source = ctx.createBufferSource(),
      gain = ctx.createGain()
    source.buffer = audio
    gain.gain.value = Number(this.el('volume').value)
    source.playbackRate.value = Number(this.el('speed').value)
    source.connect(gain).connect(ctx.destination)
    const start = Math.max(this.next || 0, ctx.currentTime + 0.015)
    this.next = start + audio.duration / source.playbackRate.value
    source.start(start)
    this.state('Falando')
    this.speaking = true
    source.onended = () => {
      if (this.ctx === ctx && ctx.currentTime + 0.02 >= this.next) {
        this.speaking = false
        this.state('Aguardando')
      }
    }
  }
}
class Mic {
  constructor(call, callbacks) {
    Object.assign(this, { call, ...callbacks })
    this.quietAudio = callbacks.quiet
    this.generation = 0
    this.reset()
  }
  reset() {
    this.blocks = []
    this.voiced = this.quiet = 0
  }
  async start(ptt) {
    if (this.stream || this.starting) return
    this.starting = true
    const gen = ++this.generation
    this.ptt = ptt
    this.reset()
    try {
      const stream = await navigator.mediaDevices.getUserMedia({
        audio: {
          channelCount: 1,
          echoCancellation: true,
          noiseSuppression: true,
          autoGainControl: true,
        },
        video: false,
      })
      if (gen !== this.generation) {
        stream.getTracks().forEach((t) => t.stop())
        return
      }
      this.stream = stream
      this.indicator(true)
      const ctx = (this.ctx = new AudioContext({ sampleRate: 16000 }))
      await ctx.audioWorklet.addModule('audio.js')
      if (gen !== this.generation) return
      const work = new AudioWorkletNode(ctx, 'pcm')
      this.input = ctx.createMediaStreamSource(stream)
      this.input.connect(work)
      work.connect(ctx.destination)
      work.port.onmessage = (ev) => {
        if (this.stream && gen === this.generation) this.feed(new Int16Array(ev.data))
      }
      stream.getTracks()[0].onended = () => this.stop()
      await ctx.resume()
    } catch {
      this.stop()
      this.error('O microfone não iniciou. Verifique as permissões e o dispositivo do Windows.')
    } finally {
      this.starting = false
    }
  }
  feed(block) {
    const power = Math.sqrt(block.reduce((s, n) => s + n * n, 0) / block.length) / 32768
    if (this.speaker.speaking && power > 0.08) {
      this.loud = (this.loud || 0) + 1
      if (this.loud >= 7) this.quietAudio()
    } else this.loud = 0
    if (this.speaker.speaking) return
    if (power > 0.014) {
      this.voiced++
      this.quiet = 0
    } else this.quiet++
    this.blocks.push(block)
    if (!this.voiced && this.blocks.length > 12) this.blocks.shift()
    if (this.voiced > 15 && this.blocks.length % 65 === 0 && !this.busy) this.decode(false)
    if (this.blocks.length >= 690 || (!this.ptt && this.quiet >= 30 && this.voiced)) {
      if (this.voiced >= 9) this.decode(true)
      this.reset()
    }
  }
  async decode(final) {
    const gen = this.generation
    const pcm = new Int16Array(this.blocks.length * 320)
    this.blocks.forEach((b, i) => pcm.set(b, i * 320))
    if (this.busy) {
      if (!final) return
      await this.busy.catch(() => {})
      if (gen !== this.generation) return
    }
    if (pcm.length < 3200) return
    try {
      const task = (this.busy = this.call('decode', pcm.buffer))
      const text = await task
      if (this.busy === task) this.busy = null
      if (gen === this.generation && text) this.transcript(text, final, this.ptt)
    } catch (e) {
      this.busy = null
      if (gen === this.generation) {
        this.stop()
        this.error(e.message)
      }
    }
  }
  release() {
    if (!this.ptt) return
    if (!this.stream) {
      this.stop()
      return
    }
    const task = this.decode(true)
    const gen = this.generation
    this.close()
    task.finally(() => {
      if (this.generation === gen) this.stop()
    })
  }
  close() {
    this.stream?.getTracks().forEach((t) => t.stop())
    this.stream = null
    this.ctx?.close().catch(() => {})
    this.ctx = null
    this.indicator(false)
  }
  stop() {
    this.generation++
    this.ptt = false
    this.close()
    this.reset()
    this.call('micOff').catch(() => {})
  }
}
window.Mic = Mic
window.Speaker = Speaker

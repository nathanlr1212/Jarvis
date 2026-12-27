'use strict'
class Vision {
  constructor(video, canvas, call, report) {
    Object.assign(this, { video, canvas, call, report })
    this.epoch = 0
  }
  stop() {
    ++this.epoch
    clearTimeout(this.timer)
    this.video.srcObject?.getTracks().forEach((t) => t.stop())
    this.video.srcObject = null
    this.canvas.width = 1
    this.canvas.height = 1
    this.current = null
  }
  async start(id, crop, resume = null) {
    this.stop()
    const epoch = this.epoch
    const { session, name } = await this.call('select', { id, crop, resume })
    let stream
    try {
      stream = await navigator.mediaDevices.getDisplayMedia({
        video: {
          width: { ideal: 1280, max: 1280 },
          height: { ideal: 720, max: 720 },
          frameRate: { ideal: 30, max: 30 },
        },
        audio: false,
      })
      if (epoch !== this.epoch) {
        stream.getTracks().forEach((t) => t.stop())
        return
      }
      const [track] = stream.getVideoTracks()
      this.video.srcObject = stream
      await this.video.play()
      this.current = { id, crop, session, name }
      track.onended = () => {
        if (epoch !== this.epoch) return
        if (!resume) this.start(id, crop, session).catch((e) => this.fail(e))
        else this.fail(Error('A captura foi interrompida.'))
      }
      track.onmute = () => {
        if (epoch === this.epoch) this.fail(Error('Fonte de vídeo suspensa.'))
      }
      const sample = async () => {
        if (epoch !== this.epoch) return
        try {
          const { videoWidth: w, videoHeight: h } = this.video
          if (track.readyState !== 'live' || track.muted || !w || !h) throw Error('Fonte sem imagem.')
          const rect = crop ? detailRect(w, h, crop).rect : { x: 0, y: 0, width: w, height: h }
          const time = Date.now(),
            c = this.canvas
          const scale = Math.min(1, 1280 / rect.width, 720 / rect.height)
          const width = Math.floor(rect.width * scale),
            height = Math.floor(rect.height * scale)
          if (width < 2 || height < 2) throw Error('Região pequena demais.')
          if (c.width !== width || c.height !== height) {
            c.width = width
            c.height = height
          }
          c.getContext('2d', { alpha: false }).drawImage(
            this.video,
            rect.x,
            rect.y,
            rect.width,
            rect.height,
            0,
            0,
            width,
            height,
          )
          const blob = await new Promise((r) => c.toBlob(r, 'image/jpeg', 0.88))
          const bytes = await blob.arrayBuffer()
          if (epoch !== this.epoch) return
          const meta = await this.call('frame', { session, time, bytes })
          if (epoch !== this.epoch) return
          if (meta) this.report(meta)
          this.timer = setTimeout(sample, meta?.delta ? 285 : 780)
        } catch (e) {
          if (epoch === this.epoch) this.fail(e)
        }
      }
      await sample()
      return track.getSettings()
    } catch (e) {
      stream?.getTracks().forEach((t) => t.stop())
      if (epoch === this.epoch) this.fail(e)
      throw e
    }
  }
  fail(e) {
    this.stop()
    this.call('stopCapture').catch(() => {})
    this.report(null, e)
  }
}
window.Vision = Vision

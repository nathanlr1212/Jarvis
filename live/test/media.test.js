'use strict'
const { test } = require('node:test'),
  assert = require('node:assert/strict')
const fs = require('node:fs'),
  { join } = require('node:path'),
  { JSDOM } = require('jsdom')
const { setTimeout: delay } = require('node:timers/promises')
function page(t, source, url = 'https://localhost.invalid/') {
  const dom = new JSDOM(source, { url, runScripts: 'outside-only' })
  t.after(() => dom.window.close())
  return dom.window
}
const ui = (file) => fs.readFileSync(join(__dirname, '../ui', file), 'utf8')
test('cursor no DOM usa a forma e o número indicados', (t) => {
  for (const shape of ['cursor', 'circle', 'number', 'arrow']) {
    const w = page(t, ui('cursor.html'), 'https://localhost.invalid/?shape=' + shape + '&number=8')
    w.eval(ui('cursor.js'))
    assert.equal(w.document.querySelector('#spot').className, shape)
    assert.equal(w.document.querySelector('b').textContent, '8')
  }
})
test('perda do vídeo tenta a mesma fonte uma vez e a segunda perda desliga', async (t) => {
  const w = page(t, ''),
    tracks = [],
    select = [],
    errors = [],
    frames = []
  let shutdown = 0
  w.navigator.mediaDevices = {
    async getDisplayMedia({ video, audio }) {
      assert.equal(audio, false)
      assert.equal(video.frameRate.max, 30)
      const track = {
        readyState: 'live',
        getSettings: () => ({}),
        stop() {
          this.readyState = 'ended'
        },
      }
      tracks.push(track)
      return { getVideoTracks: () => [track], getTracks: () => [track] }
    },
  }
  w.eval(ui('vision.js'))
  const video = { play: async () => {}, videoWidth: 1920, videoHeight: 1080 }
  const canvas = {
    getContext: () => ({ drawImage() {} }),
    toBlob: (r) => r({ arrayBuffer: () => new ArrayBuffer(30) }),
  }
  const vision = new w.Vision(
    video,
    canvas,
    async (name, args) => {
      if (name === 'select') {
        select.push(args)
        return { session: 'id' + select.length, name: 'Fonte de teste' }
      }
      if (name === 'frame') {
        frames.push(args.session)
        return { delta: 1 }
      }
      if (name === 'stopCapture') shutdown++
    },
    (meta, err) => {
      if (err) errors.push(err.message)
    },
  )
  await vision.start('window:42', null)
  assert.equal(canvas.width, 1280)
  assert.equal(canvas.height, 720)
  tracks[0].onended()
  await delay(20)
  assert.equal(select[1].id, select[0].id)
  assert.equal(select[1].resume, 'id1')
  assert.deepEqual(frames, ['id1', 'id2'])
  tracks[1].onended()
  assert.equal(shutdown, 1)
  assert.equal(tracks.length, 2)
  assert.equal(errors.length, 1)
  assert.equal(video.srcObject, null)
})
test('sinal de voz interrompe reprodução e o silêncio fecha a fala', async (t) => {
  const w = page(t, '')
  w.eval(ui('voice.js') + '\nwindow.MicTest=Mic;')
  let interrupted = 0
  const speaker = { speaking: true },
    transcripts = []
  const mic = new w.MicTest(
    async (name, input) => {
      assert.equal(name, 'decode')
      assert(input.byteLength > 6400)
      return 'teste de voz'
    },
    {
      speaker,
      quiet: () => {
        speaker.speaking = false
        interrupted++
      },
      transcript: (text, final) => transcripts.push([text, final]),
      error: (e) => assert.fail(e),
      indicator: () => {},
    },
  )
  mic.stream = {}
  for (let i = 0; i < 22; i++) mic.feed(new Int16Array(320).fill(8000))
  for (let i = 0; i < 32; i++) mic.feed(new Int16Array(320))
  await delay(15)
  assert.equal(interrupted, 1)
  assert.deepEqual(transcripts, [['teste de voz', true]])
})

'use strict'
// Independent, deliberately limited stdio entry point. No named pipe, no network.
const { endpoint } = require('./mcp'),
  { run } = require('./runner')
const { capturesOff } = require('../vendor/windows-capture')
const { randomUUID } = require('node:crypto'),
  { join } = require('node:path')
const { createInterface } = require('node:readline')
let controller
const processLine = endpoint(
  async (name, args, signal) => {
    if (name !== 'get_screen' || capturesOff()) throw Error('A captura não está disponível.')
    if (controller) throw Error('Uma solicitação já está em revisão.')
    controller = new AbortController()
    try {
      const line = await run(join(__dirname, '..', 'runtime', 'WindowPicker.exe'), [], {
        visible: true,
        timeout: 57000,
        limit: 4500000,
        signal: AbortSignal.any([signal, controller.signal]),
      })
      const { width, height, time, image } = JSON.parse(line)
      if (!image || Date.now() - time > 13000) throw Error('Quadro vencido.')
      return {
        image,
        info: { width, height, time, frame: randomUUID(), source: 'window', single: true },
      }
    } catch {
      throw Error('Imagem recusada ou indisponível. Nenhuma imagem entregue.')
    } finally {
      controller = null
    }
  },
  (q) => process.stdout.write(JSON.stringify(q) + '\n'),
  ['get_screen'],
)
createInterface({ input: process.stdin })
  .on('line', processLine)
  .on('close', () => controller?.abort())

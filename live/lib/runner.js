'use strict'
const { spawn } = require('node:child_process')
const { StringDecoder } = require('node:string_decoder')
function run(
  exe,
  args,
  {
    input = '',
    signal,
    timeout = 15000,
    cwd,
    env = process.env,
    onLine,
    visible = false,
    limit = 1048576,
  } = {},
) {
  return new Promise((resolve, reject) => {
    const abort = AbortSignal.any([AbortSignal.timeout(timeout), ...(signal ? [signal] : [])])
    abort.throwIfAborted()
    const p = spawn(exe, args, { windowsHide: !visible, shell: false, cwd, env, signal: abort })
    const decoder = new StringDecoder('utf8')
    let out = '',
      tail = '',
      size = 0
    p.stdin.on('error', () => {})
    p.stderr.resume()
    p.on('error', () => reject(Error('Processo indisponível ou cancelado.')))
    p.stdout.on('data', (d) => {
      if ((size += d.length) > limit) {
        p.kill()
        return reject(Error('Saída acima do limite.'))
      }
      const chunk = decoder.write(d)
      out += chunk
      if (onLine) {
        const lines = (tail + chunk).split('\n')
        tail = lines.pop()
        for (const l of lines) onLine(l)
      }
    })
    p.on('close', (code) => {
      if (code !== 0 || abort.aborted)
        return reject(Error('Processo recusado, interrompido ou encerrado com código ' + code + '.'))
      if (tail && onLine) onLine(tail)
      resolve(out + decoder.end())
    })
    p.stdin.end(input)
  })
}
module.exports = { run }

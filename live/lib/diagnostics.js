'use strict'
const { run } = require('./runner'),
  { join } = require('node:path')
async function metrics(list, gpuStatus, frame, clock = Date.now) {
  const gpu = list.filter((m) => m.type === 'GPU')
  let gpuLoad = null
  try {
    const result = await run(
      join(__dirname, '../runtime/Gpu.exe'),
      list.map((m) => String(m.pid)),
      { timeout: 2400 },
    )
    const percent = Number(result)
    if (Number.isFinite(percent) && percent >= 0 && percent <= 100) gpuLoad = percent
  } catch {
    /* Some Windows editions lack GPU performance counters. */
  }
  return {
    ram: Math.round(list.reduce((n, m) => n + m.memory.workingSetSize, 0) / 1024),
    cpu: list.reduce((n, m) => n + m.cpu.percentCPUUsage, 0).toFixed(1),
    gpuRam: gpu.length ? Math.round(gpu[0].memory.workingSetSize / 1024) : null,
    gpu: gpuStatus,
    gpuLoad,
    latency: frame ? clock() - frame.time : null,
  }
}
module.exports = { metrics }

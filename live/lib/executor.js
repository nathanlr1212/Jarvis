'use strict'
const { groups } = require('./contract')
const { tree, target, act, same } = require('./desktop')
const { inside } = require('./frames')
const { project } = require('./project')
const { setTimeout: delay } = require('node:timers/promises')
class Executor {
  constructor(env) {
    Object.assign(this, env)
  }
  async call(name, a, signal, origin = 'MCP') {
    return this.gate.run(
      name,
      a,
      signal,
      async (s) => {
        this.bus.state('Executando')
        try {
          const data = await this.exec(name, a, s)
          s.throwIfAborted()
          this.bus.send('tool.result', { name, ok: true, verified: data.verified ?? null })
          return data
        } catch (e) {
          this.bus.send('tool.result', { name, ok: false })
          throw e
        }
      },
      origin,
    )
  }
  async exec(name, a, signal) {
    const f = this.frames,
      src = f.source
    if (['project', 'write'].includes(groups[name])) return project(this.root, name, a, signal)
    switch (name) {
      case 'get_action_history':
        return { history: this.gate.history }
      case 'get_task_status':
        return this.tasks.status(a.task)
      case 'start_task':
        return this.tasks.enqueue(a.prompt)
      case 'cancel_task':
        return this.tasks.cancel(a.task)
      case 'request_confirmation':
        return { confirmed: true, singleUse: true }
      case 'list_windows':
        return { windows: await this.sources('window') }
      case 'list_monitors':
        return { monitors: await this.sources('screen') }
      case 'open_application':
        return this.launch(a.app)
      case 'get_ui_tree':
      case 'find_element': {
        const list = await tree(src, signal)
        return {
          controls:
            name === 'find_element'
              ? list.filter((c) => c.name?.toLowerCase().includes(a.name.toLowerCase()))
              : list,
        }
      }
      case 'get_active_window':
        await target(src, true, signal)
      // fall through to the same bounded capture as get_screen
      case 'get_screen':
      case 'get_region':
      case 'get_frame_metadata':
      case 'ocr':
      case 'highlight_element': {
        await this.verifySource(src, signal)
        if (!src || f.source !== src) throw Error('Selecione uma fonte no Jarvis.')
        const frame = f.get(
          a.frame,
          name !== 'get_region' && name !== 'ocr' && name !== 'highlight_element',
        )
        if (name === 'get_frame_metadata') return f.metadata(frame)
        if (name === 'highlight_element') {
          inside(a, frame.width, frame.height)
          if (f.rev !== frame.rev || !same(frame.bounds, f.get(null, true).bounds))
            throw Error('Quadro desatualizado.')
          await this.draw(frame, a)
          return { highlighted: true, frame: a.frame }
        }
        if (name === 'ocr') return this.ocr(frame, signal)
        return f.picture(frame, name === 'get_region' ? a : null)
      }
      case 'compare_frames':
        return f.compare(a.before, a.after)
      case 'wait_for_change': {
        const prior = f.get(a.frame),
          deadline = Date.now() + (a.timeout || 6000)
        while (Date.now() < deadline) {
          if (f.source !== src) throw Error('Fonte encerrada.')
          const latest = f.get(null, true)
          if (prior.rev !== latest.rev) return { changed: true, ...f.metadata(latest) }
          await delay(120, null, { signal })
        }
        return { changed: false }
      }
      default:
        if (groups[name] === 'control') return act(f, name, a, signal)
        throw Error('Ferramenta indisponível.')
    }
  }
}
module.exports = { Executor }

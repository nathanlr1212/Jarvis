'use strict'
const fs = require('node:fs'),
  path = require('node:path')
const { validate, groups } = require('./contract')
function check(m) {
  if (
    !m ||
    !/^[-a-z0-9]{2,40}$/.test(m.name) ||
    !/^\d+\.\d+\.\d+$/.test(m.version) ||
    typeof m.description !== 'string' ||
    !m.description ||
    !Number.isInteger(m.limit) ||
    m.limit < 1 ||
    m.limit > 6
  )
    throw Error('Manifesto inválido')
  for (const k of [
    'inputs',
    'outputs',
    'permissions',
    'dependencies',
    'risks',
    'success',
    'tests',
    'tools',
  ])
    if (!Array.isArray(m[k]) || !m[k].every((v) => typeof v === 'string' && v.length < 180))
      throw Error('Campo inválido ' + k)
  if (
    !m.tests.length ||
    !m.success.length ||
    !m.risks.length ||
    !Array.isArray(m.steps) ||
    !m.steps.length ||
    m.steps.length > m.limit ||
    m.dependencies.length
  )
    throw Error('Limites, testes ou dependências incompatíveis.')
  for (const { name, args } of m.steps) {
    const g = validate(name, args)
    if (g === 'task' || !m.tools.includes(name) || !m.permissions.includes(groups[name]))
      throw Error('Permissão não declarada ou recursiva')
  }
  return m
}
class Skills {
  constructor(dir) {
    this.dir = dir
  }
  file(name) {
    if (!/^[-a-z0-9]{2,40}$/.test(name)) throw Error('Nome inválido')
    return path.join(this.dir, name + '.json')
  }
  list() {
    if (!fs.existsSync(this.dir)) return []
    return fs
      .readdirSync(this.dir)
      .filter((s) => /^[-a-z0-9]{2,40}\.json$/.test(s))
      .map((f) => this.get(f.slice(0, -5)))
  }
  get(name) {
    const m = check(JSON.parse(fs.readFileSync(this.file(name), 'utf8')))
    if (m.name !== name) throw Error('Nome divergente')
    return m
  }
  save(m) {
    check(m)
    fs.mkdirSync(this.dir, { recursive: true })
    fs.writeFileSync(this.file(m.name), JSON.stringify(m, null, 2))
    return this.get(m.name)
  }
  remove(name) {
    fs.unlinkSync(this.file(name))
  }
}
module.exports = { Skills, check }

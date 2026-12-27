'use strict'
const { configure } = require('../lib/codex')
configure(undefined, true)
  .then((r) =>
    console.log(
      'MCP jarvis-janela registrado. Reinicie o Codex.',
      r.backup ? 'Backup: ' + r.backup : '',
    ),
  )
  .catch((e) => {
    console.error(e.message)
    process.exitCode = 1
  })

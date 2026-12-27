'use strict'
// Public protocol. "box" and pointer coordinates are pixels in the returned frame.
const { EventEmitter } = require('node:events')
const { randomUUID } = require('node:crypto')
const states = [
  'Aguardando',
  'Escutando',
  'Observando',
  'Pensando',
  'Falando',
  'Planejando',
  'Executando',
  'Verificando',
  'Aguardando autorização',
  'Concluído',
  'Erro',
  'Cancelado',
]
const types = new Set(
  'message transcript.partial transcript.final answer.partial answer.final task.start task.progress approval tool.result highlight capture error cancel complete state file voice metrics'.split(
    ' ',
  ),
)
class Bus extends EventEmitter {
  send(type, data = {}, task = null) {
    if (!types.has(type) || (type === 'state' && !states.includes(data.label)))
      throw Error('Evento inválido')
    this.emit('event', { v: 1, id: randomUUID(), time: Date.now(), type, data, task })
  }
  state(label, task) {
    this.send('state', { label }, task)
  }
}
const int = (minimum = 0, maximum = 32768) => ({ type: 'integer', minimum, maximum })
const str = (maxLength = 240) => ({ type: 'string', minLength: 1, maxLength })
const choice = (...values) => ({ ...str(), enum: values })
const id = str(96),
  text = str(4096),
  path = str(256),
  point = { frame: id, x: int(), y: int() },
  box = { ...point, width: int(1), height: int(1) }
const tools = [],
  groups = {}
function add(group, name, description, properties = {}, optional = []) {
  groups[name] = group
  tools.push({
    name,
    description,
    inputSchema: {
      type: 'object',
      properties,
      additionalProperties: false,
      required: Object.keys(properties).filter((k) => !optional.includes(k)),
    },
  })
}
add(
  'vision',
  'get_screen',
  'Imagem atual da fonte selecionada. Só a área autorizada, nunca troca de fonte.',
)
add('vision', 'get_region', 'Recorta uma parte do quadro indicado, em pixels.', box)
add('vision', 'get_active_window', 'Imagem da janela escolhida, somente se estiver em foco.')
add('vision', 'list_windows', 'Lista janelas visíveis e respectivos identificadores.')
add('vision', 'list_monitors', 'Lista monitores, escala e limites.')
add('vision', 'get_ui_tree', 'Controles UI Automation disponíveis na janela vinculada.')
add('vision', 'find_element', 'Procura um controle pelo nome na janela vinculada.', { name: str() })
add(
  'vision',
  'wait_for_change',
  'Aguarda mudança visual a partir de um quadro.',
  { frame: id, timeout: int(250, 15000) },
  ['timeout'],
)
add('vision', 'compare_frames', 'Compara duas imagens recentes da mesma fonte.', {
  before: id,
  after: id,
})
add('vision', 'get_frame_metadata', 'Identificador, instante e dimensões do último quadro.')
add('vision', 'ocr', 'Extrai texto localmente com o OCR do Windows.', { frame: id })
add(
  'guide',
  'highlight_element',
  'Destaca área sem mover o mouse. Use pixels do quadro.',
  { ...box, shape: choice('circle', 'arrow', 'cursor', 'number'), number: int(1, 99) },
  ['shape', 'number'],
)
for (const [name, desc, p] of [
  ['click', 'Clique simples', point],
  ['double_click', 'Clique duplo', point],
  ['right_click', 'Clique direito', point],
  ['scroll', 'Rola a página', { ...point, steps: int(-8, 8) }],
  ['drag', 'Arrasta dentro da janela', { ...point, toX: int(), toY: int() }],
  ['type_text', 'Digita texto simples no campo em foco', { frame: id, text: str(300) }],
  [
    'press_key',
    'Pressiona uma tecla de navegação',
    { frame: id, key: choice('Tab', 'Escape', 'Left', 'Right', 'Up', 'Down', 'Home', 'End', 'Enter') },
  ],
  [
    'keyboard_shortcut',
    'Atalho permitido',
    { frame: id, key: choice('Ctrl+A', 'Ctrl+C', 'Ctrl+F', 'Ctrl+Z', 'Ctrl+S') },
  ],
  [
    'open_application',
    'Abre um aplicativo permitido',
    { app: choice('bloco', 'calculadora', 'explorador', 'obs', 'chatgpt') },
  ],
  ['focus_window', 'Ativa a janela selecionada', { window: id }],
  [
    'window_action',
    'Organiza ou fecha a janela selecionada',
    {
      window: id,
      action: choice('minimize', 'maximize', 'restore', 'resize', 'close'),
      width: int(320, 4500),
      height: int(220, 3200),
    },
  ],
])
  add('control', name, desc, p, ['width', 'height'])
for (const [name, desc, p] of [
  ['start_task', 'Inicia tarefa com revisão local', { prompt: text }],
  ['cancel_task', 'Cancela a tarefa indicada', { task: id }],
  ['get_task_status', 'Estado da tarefa', { task: id }],
  ['get_action_history', 'Histórico sem argumentos'],
  [
    'request_confirmation',
    'Pede confirmação informativa e não concede permissões para outras ações',
    { reason: str(500) },
  ],
])
  add('task', name, desc, p)
for (const [name, desc, p] of [
  ['get_project_context', 'Nome da pasta escolhida e resumo Git'],
  ['list_project_files', 'Lista pasta do projeto', { path }],
  ['read_authorized_file', 'Lê texto do projeto', { path }],
  ['create_authorized_file', 'Cria um arquivo novo sem substituir', { path, content: str(50000) }],
  [
    'edit_authorized_file',
    'Substitui um trecho único em texto ou código. Salva cópia do original na mesma pasta.',
    { path, before: str(12000), after: str(24000) },
  ],
  ['move_authorized_file', 'Move um arquivo dentro do projeto', { path, destination: path }],
  ['run_approved_test', 'Executa um teste JS autorizado em subprocesso', { path }],
  ['get_git_diff', 'Consulta alterações locais rastreadas'],
  [
    'execute_approved_command',
    'Executa comando fixo autorizado',
    { command: choice('git status', 'git diff', 'node --version', 'node --check'), path },
  ],
])
  add(
    name.startsWith('get_') || name.startsWith('list_') || name.startsWith('read_')
      ? 'project'
      : 'write',
    name,
    desc,
    p,
    ['list_project_files', 'execute_approved_command'].includes(name) ? ['path'] : [],
  )
function validate(name, args) {
  const s = tools.find((t) => t.name === name)?.inputSchema
  if (
    !s ||
    !args ||
    Array.isArray(args) ||
    typeof args !== 'object' ||
    s.required.some((k) => !Object.hasOwn(args, k))
  )
    throw Error('Ferramenta ou parâmetros inválidos')
  for (const [k, v] of Object.entries(args)) {
    if (!Object.hasOwn(s.properties, k)) throw Error('Parâmetro desconhecido')
    const p = s.properties[k]
    if (
      p.type === 'integer'
        ? !Number.isSafeInteger(v) || v < p.minimum || v > p.maximum
        : !v ||
          typeof v !== 'string' ||
          v.length > p.maxLength ||
          v.includes('\0') ||
          (p.enum && !p.enum.includes(v))
    )
      throw Error('Valor inválido em ' + k)
  }
  return groups[name]
}
module.exports = { Bus, tools, groups, validate, states }

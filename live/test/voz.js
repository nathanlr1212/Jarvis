const { Voice } = require('../lib/voice')
const v = new Voice(require('node:path').resolve('runtime'))
async function test() {
  const replies = []
  for (const a of JSON.parse(require('node:fs').readFileSync(0, 'utf8')))
    replies.push(await v.decode(Buffer.from(a, 'base64')))
  console.log(JSON.stringify(replies))
  if (!replies.some((t) => /tela|grava|tudo bem/i.test(t))) throw Error('Transcrição não reconhecida')
}
test().finally(() => v.stop())

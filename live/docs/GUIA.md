# Jarvis Live 9.0 para Windows x64

**Prévia de desenvolvimento 9.0.0-next.1.** O painel e as integrações externas ainda precisam de validação em um desktop comum. A versão 7.1 continua independente. O Live funciona sem o Telinha e sem abrir portas HTTP.

## Abrir o Jarvis

- **Pacote portátil com Jarvis9.exe** — extraia o ZIP inteiro em uma pasta nova e abra Jarvis9.exe. Não mova o executável sozinho. A pasta resources contém o aplicativo e a voz. Os recursos de programação e o registro no Codex também precisam do Node.js.
- **[Código da branch](https://github.com/nathanlr1212/Jarvis/archive/refs/heads/jarvis-9-nextgen.zip)** — instale [Node.js x64](https://nodejs.org/) 22.16 ou posterior, de preferência 24 LTS. Extraia tudo e abra INICIAR-JARVIS-9.cmd. Leia a pergunta e digite S para preparar a pasta. O processo usa npm, o Electron, tar.exe e o compilador do .NET Framework 4.8 do Windows. Na primeira execução baixa a distribuição 7.1, verifica o SHA-256 do ZIP e de 14 arquivos de voz e compila os auxiliares C#. Nas seguintes reutiliza a instalação.
- Use Windows 10 ou 11 x64 atualizado, de preferência Windows 11. Não é preciso executar como administrador. Se aparecer um alerta de origem desconhecida, confira de onde veio o arquivo. Não desative as proteções do Windows.
- Feche o Jarvis 7.1 pela bandeja antes de iniciar o 9 se os atalhos coincidirem. O instalador não exclui a pasta anterior.

Abra **Conversa** e digite **Que horas são?**. Essa pergunta usa o Windows e permite verificar a interface sem conta de IA. Em **Ajustes**, escolha o provedor para conversas abertas.

## Dar visão ao Codex

Existem dois caminhos independentes. No primeiro uso, prefira o de janela única. Instale o [Codex CLI oficial](https://developers.openai.com/codex/cli/), faça login e mantenha a pasta do Jarvis em local estável. O registro usa caminhos absolutos. A presença do aplicativo ChatGPT não garante que a CLI esteja instalada.

### Uma janela, sem abrir o painel

1. Abra CONFIGURAR-VISAO-CODEX.cmd na raiz da distribuição e confirme apenas se desejar registrar o servidor local. No código-fonte, o script também prepara as dependências necessárias. Ele cadastra **jarvis-janela** via stdio.
2. Reinicie o cliente Codex que lê essa configuração. Confira o registro com `codex mcp list`. Um registro ativo não comprova que o modelo conseguiu interpretar uma imagem.
3. Abra uma janela de teste, por exemplo, um Bloco de Notas com uma palavra aleatória em fonte grande. Não escreva a palavra no pedido. Peça ao Codex “Use get_screen de jarvis-janela. Leia o texto grande que aparece e diga a cor do fundo”.
4. Escolha a janela na lista, clique em **Ver prévia**, revise e use **Enviar este quadro**. Se passar de 12 segundos, atualize a prévia. Esc cancela. Somente o quadro aprovado segue ao cliente, que pode repassá-lo ao provedor.
5. Confira a resposta contra o texto visível. Se o cliente não receber a imagem, anexe uma captura escolhida por você à sessão pelo recurso de imagem do próprio cliente. No CLI, também há a opção `codex --image "C:\caminho\teste.jpg" "Descreva a imagem"`.

### Prévia contínua, consultas e ferramentas

1. No Jarvis, pressione **Ctrl + Alt + T** e entre em **Visão**. Escolha uma janela ou monitor. Para uma região, escolha monitor e marque o recorte antes de iniciar.
2. Clique em **Iniciar prévia**. Confira a fonte, o tamanho e a hora do quadro. Para orientar sem controlar, mantenha o modo **Guia**.
3. Na mesma aba, use **Configurar Codex** uma vez e reinicie o cliente. O nome desse servidor é **jarvis-live**. Depois, use **Ativar MCP · 10 min**. Quando o prazo acabar, é necessário reativá-lo no Jarvis.
4. Peça “Use get_screen do jarvis-live e aponte para o botão com highlight_element”. Revise cada pedido no painel. A imagem chega ao cliente por consulta. Um modelo lento pode precisar de um quadro mais recente.
5. Para controlar, selecione uma **janela inteira**, escolha **Copiloto** e deixe a janela em primeiro plano. Confira o nome, a origem e os argumentos. Se clicar no painel tirar o foco do alvo, volte à janela e aprove com **Ctrl + Alt + Y** somente depois de ler o pedido. Uma mudança de foco, posição ou pixels pode invalidar a ação. O Jarvis não deve controlar uma janela diferente para contornar essa recusa.
6. Use **Parar captura** para limpar a prévia. Para encerrar as ferramentas e o microfone junto, use **Ctrl + Alt + Esc**.

O registro usa `codex mcp add` e preserva uma cópia `config.toml.jarvis-<instante>.bak` antes de modificar um config.toml existente em CODEX_HOME ou na pasta .codex do usuário. Se já houver uma entrada com o nome, revise-a manualmente. Para desfazer o registro, rode apenas o comando correspondente, `codex mcp remove jarvis-janela` ou `codex mcp remove jarvis-live`. Reinicie o cliente. Em caso de falha, compare o backup antes de restaurar para preservar mudanças posteriores.

## Conversa, voz e visão

- **Segure e fale** funciona enquanto o botão fica pressionado. O ícone do microfone alterna a escuta contínua. Com a ativação marcada, comece por “Jarvis”. Ruído e reconhecimento incorreto podem disparar uma pergunta. O áudio é transcrito pelo Whisper local. O Windows precisa permitir o microfone para aplicativos de área de trabalho.
- Escolha uma voz local pt-BR em **Ajustes**. Há preferência por nomes masculinos conhecidos entre as vozes instaladas. Ajuste velocidade e volume. Pode haver erros de reconhecimento. Use o botão de interrupção se o comando falado não responder.
- **Incluir tela** adiciona um quadro à próxima pergunta. Em **Visão**, marque **Incluir a tela nas perguntas por voz** para perguntar “Jarvis, o que é isso?” sem criar um arquivo de imagem. A opção termina ao parar a captura. Anexos pendentes requerem envio manual.
- **Acompanhar mudanças** funciona somente no modo Privado, com um modelo visual já instalado no Ollama. Quando ligado, tenta uma análise inicial e outras em caso de mudança, com intervalo mínimo de 15 segundos. O limite é de seis análises ou dois minutos. Essa rotina não executa ferramentas. A opção vem desligada.
- O vídeo local pede até 1280 × 720 a 30 FPS. Os quadros analisados têm frequência menor. A região usa a imagem do monitor localmente e recorta antes de formar o quadro de análise. Para privacidade, prefira compartilhar somente uma janela.
- **+** aceita imagens, textos UTF-8 e vídeos reproduzíveis pelo Chromium. Para vídeo, o Jarvis seleciona quatro imagens em 10%, 36%, 64% e 90% da duração. Áudio e eventos entre os quadros podem se perder. O arquivo de vídeo completo não segue ao modelo.
- **GPT** prepara um texto ou uma imagem por vez, após confirmação. O Jarvis abre o ChatGPT e substitui a área de transferência. Cole com Ctrl + V e confira a conversa antes de enviar. O Live não lê automaticamente a resposta do ChatGPT nem sincroniza seu histórico. Para os atalhos antigos de OBS e anexos, use a [versão 7.1](https://github.com/nathanlr1212/Jarvis/releases/tag/v7.1.0) em sua pasta original.

## Provedores, custos e privacidade

| Opção | Requisito e dados |
| --- | --- |
| Automático | Usa respostas locais simples. Para programação, prioriza Codex disponível. Pode selecionar a API OpenAI se houver chave. A alternativa local é Ollama. |
| Ollama | Servidor no próprio PC em 127.0.0.1:11434. Informe o nome exato de um modelo instalado. Confira se aceita imagens. O Jarvis recusa nomes de modelo contendo cloud. A configuração interna do servidor fica sob seu controle. |
| Codex CLI | Cliente oficial autenticado. O Jarvis solicita leitura em modo restrito, podendo incluir a pasta escolhida e imagens temporárias. A CLI tem configurações, limites e políticas de dados próprios. O modo de programação interno não carrega o MCP do usuário automaticamente. |
| OpenAI API e Realtime | Precisam de OPENAI_API_KEY no ambiente do processo. A API tem faturamento próprio. Uma assinatura ChatGPT não é utilizada como chave. |
| Gemini Live | Precisa de GEMINI_API_KEY e modelo habilitado. Podem existir custos e limites. |

Não cole chaves no chat ou no repositório. Revise texto, contexto, anexos e imagens antes da autorização de rede. Cada etapa adicional de uma tarefa pode gerar uma nova chamada e cobrança. Os adaptadores de áudio remoto usam pedidos por turno e reproduzem PCM recebido. O microfone local envia sua transcrição ao motor, sem transmitir o som bruto continuamente.

As conversas ficam em memória por padrão. O histórico opcional de textos usa proteção local do Windows pelo Electron. É possível carregar, renomear, excluir e exportar. O JSON exportado é legível por quem tiver acesso ao arquivo. As respostas podem reproduzir informações vistas em anexos. Apagar o histórico do painel não remove registros do provedor, do Codex, das exportações ou da área de transferência.

## Permissões, projeto e parada

| Atalho | Ação |
| --- | --- |
| Ctrl + Alt + Espaço | Alternar painel e barra compacta |
| Ctrl + Alt + M | Alternar microfone |
| Ctrl + Alt + T | Abrir Visão |
| Ctrl + Alt + Y | Aprovar apenas o pedido pendente |
| Esc no painel | Recusar autorização ou interromper |
| Ctrl + Alt + Esc | Parar tarefa, microfone, captura e servidor do painel |

O servidor independente jarvis-janela tem sua própria janela de autorização. Use Esc nessa janela para recusá-la. Parar não desfaz ações realizadas nem recupera dados já enviados.

Selecione uma pasta de projeto confiável e separada do Jarvis. Confira o diff no Git. A criação de arquivo exige destino novo. Uma edição aceita apenas trecho único e gera uma cópia .jarvis-….bak ao lado do original. Para desfazer, confira a cópia, salve edições posteriores e restaure o conteúdo anterior. Revogue a pasta ao terminar. Testes JavaScript aprovados usam subprocesso com permissões limitadas. Execute apenas código confiável. Para experimentar habilidades, instale o manifesto de exemplo em docs/inspecionar.json e revise antes de ativar.

Se o painel não abrir, rode a preparação em um terminal na pasta extraída e anote a primeira falha. Se aparecer uma janela vazia ou ERR_FAILED, use o seletor independente enquanto investiga. Não execute com a proteção do Chromium desativada.

Consulte [arquitetura e referências](ARQUITETURA.md) e [evidências de testes](TESTES.md) na pasta live/docs do código ou em resources/app/live/docs do portátil.

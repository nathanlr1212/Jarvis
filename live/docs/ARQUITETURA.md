# Arquitetura do Jarvis Live

A versão 9 é uma aplicação paralela em live/. O executável da 7.1 e os arquivos anteriores permanecem separados. A interface usa Electron com isolamento de contexto, sandbox do renderer, navegação externa bloqueada e uma ponte de operações enumeradas em preload.js. O processo principal coordena janelas, permissões, bandeja e auxiliares x64. O servidor stdio faz parte do projeto e não depende de um túnel.

## Contratos e cobertura

| Módulo | Interface pública e responsabilidade | Evidência e lacuna |
| --- | --- | --- |
| Live | main.js, preload.js, ui/live.js. IPC live para pedidos e event para respostas. Tema escuro, barra compacta, histórico e revisão de ações | test/ui.test.js no DOM. Falta validação do compositor nativo |
| Core | lib/core.js. Core.start, cancel, status e enqueue. Uma tarefa ativa, limite de 210 s, até seis rodadas. | test/engine.test.js cobre cancelamento, etapas e recuperação |
| Brain | Core.start seleciona o contexto, chama providers.route e interpreta um pedido de ferramenta por rodada | Teste com respostas controladas. A qualidade do planejamento depende do modelo |
| Executor | lib/executor.js. Executor.call passa pelo Gate antes de despachar. lib/desktop.js usa Windows.exe, Controls.exe e UI Automation. lib/project.js limita caminhos e tipos | test/native.js, testes de sintaxe, execução e cópia. Controle completo de aplicativos ainda pendente |
| MCP | lib/mcp.js. endpoint, host e relay conectam stdio a um named pipe com nome aleatório. lib/window-mcp.js é uma alternativa de ferramenta única. | SDK externo e confirmação de registro em perfil isolado |
| Vision | lib/capture.js, lib/frames.js e ui/vision.js. Seleção, verificação da origem, recorte, OCR e destaque | test/media.test.js e test/native.js. Monitores físicos com escalas diferentes ainda pendentes |
| Voice | ui/voice.js, ui/audio.js, lib/voice.js e native/Whisper.cs. PCM mono 16 kHz, reconhecimento local parcial e final e síntese pelo Windows ou PCM 24 kHz | test/voz.py e test/media.test.js com entradas sintéticas |
| Providers | lib/providers.js. route escolhe o provedor e answer recebe history, images, signal e funções de progresso. Ollama NDJSON, OpenAI Responses SSE, WebSockets para Realtime e Gemini Live | Resposta parcial de Ollama com transporte de teste. Sem autenticação real nos serviços |
| Codex Bridge | lib/codex.js. find, configure e codex. CLI JSON por subprocesso, imagem temporária, pasta selecionada, leitura restrita e sessão opcional | Configuração real, sem inferência autenticada. O histórico da CLI é externo ao histórico local |
| ChatGPT Bridge | main.js, ação chatgpt. Aceita um texto ou imagem, com confirmação e colagem manual. Ação legacy confere o executável 7.1 por tamanho e hash | Sem endpoints privados. A validação interativa continua pendente |
| Memory | lib/memory.js. Memory.list, replace e clear. JSON cifrado local pelo safeStorage, até 60 conversas de 80 mensagens | Teste com cifrador substituto. Falta validar o armazenamento do Windows com a conta real |
| Skills | lib/skills.js. check e Skills.save, get, remove e list. Manifestos JSON com até seis passos e permissões declaradas | test/engine.test.js em pasta temporária. Sem instalação autônoma de código |
| Safety | lib/safety.js. Gate.run, revoke, modes, secret e redact. Revisão individual, invalidação e limites | Casos negativos de parâmetros, arquivos, cancelamento, credenciais e expiração |
| Diagnostics | lib/diagnostics.js. metrics agrega memória e CPU dos processos Electron. Gpu.exe consulta o maior contador de motor disponível. A latência mostrada é a idade do último quadro | A prova nativa mede o próprio validador. GPU não disponível nesse ambiente |

## Fluxo dos dados

O contrato em lib/contract.js emite objetos com v, id, time, type, data e task. Os eventos incluem message, transcript.partial, transcript.final, answer.partial, answer.final, task.start, task.progress, approval, tool.result, highlight, capture, error, cancel, complete, state, file, voice e metrics. A transcrição passa pelo manipulador de eventos na interface. O painel consulta métricas por IPC. Eventos de progresso descrevem as etapas públicas, sem cadeia de raciocínio do modelo.

O Core envia ao provedor somente as ferramentas disponíveis naquele modo. Aceita um objeto com tool e args, verifica o esquema e pede autorização antes de cada uso. A saída de ferramenta volta ao modelo como dado sem autoridade. O motor limita repetições de ações, admite uma falha recuperável e interrompe o ciclo diante de recusa. Um clique enviado não comprova o objetivo. O retorno visual deve ser conferido. Se a confirmação estiver pendente, a resposta recebe aviso.

O servidor principal oferece **37 ferramentas** com esquemas em tools/list.

- Visão e guia incluem get_screen, get_region, get_active_window, list_windows, list_monitors, get_ui_tree, find_element, wait_for_change, compare_frames, get_frame_metadata, ocr e highlight_element.
- Controle inclui click, double_click, right_click, scroll, drag, type_text, press_key, keyboard_shortcut, open_application, focus_window e window_action.
- Tarefas incluem start_task, get_task_status, cancel_task, request_confirmation e get_action_history.
- Projeto inclui get_project_context, list_project_files, read_authorized_file, create_authorized_file, edit_authorized_file, move_authorized_file, run_approved_test, get_git_diff e execute_approved_command.

As imagens MCP usam content de tipo image, JPEG em base64, e structuredContent com os dados do quadro. Coordenadas partem do canto superior esquerdo em pixels da imagem. A prévia mantém no máximo vinte amostras por até 16 segundos em RAM. O quadro mais recente deve ter até 2,5 segundos para novas consultas. O recorte mede milésimos da imagem internamente. A grade de luminância 256 × 160 detecta mudanças. A amostragem espaça leituras por 285 ou 780 ms após processar cada quadro. Em caso de perda, há uma tentativa com a mesma identidade. Bloqueio do Windows e suspensão encerram a sessão. O seletor independente usa PrintWindow, com prévia explícita, e não captura um monitor inteiro como alternativa.

## Limites de confiança

- Observador permite consultas. Guia acrescenta indicações. Automático roteia modelos sob os mesmos limites do Guia. Copiloto e Autônomo permitem entradas e alterações com revisão individual. Desenvolvedor permite escritas revisadas. Privado usa Ollama e encerra o MCP do painel. Simulação limita o motor a planejamento textual.
- Não há shell livre. Os comandos enumerados são git status, git diff, node --version e node --check. O teste JS autorizado usa permissões do Node. Esse mecanismo não é um isolamento para código hostil. O Codex CLI possui sandbox próprio e acesso de leitura determinado pela instalação. Não selecione projetos não confiáveis ou com segredos.
- Os filtros heurísticos de texto, o bloqueio de janelas protegidas e a checagem de foco podem falhar. Não há mascaramento automático garantido de senhas nas imagens. A revisão humana é indispensável. Não existe permissão permanente ou acesso remoto pela internet.
- A pausa em caso de interação do usuário depende de verificações de foco, geometria, conteúdo e entrada. Não há interceptação global do teclado. Ações já aceitas pelo Windows podem persistir após o cancelamento.
- Mensagens de diagnóstico de programas externos podem estar no idioma do sistema. Não há proteção contra outro processo malicioso da mesma conta do Windows.

## Origens e licenças

Foi feito inventário dos arquivos rastreados e leitura automatizada de fontes textuais, com revisão manual focada nos fluxos de captura, áudio, overlays, MCP, permissões e empacotamento. Não houve auditoria manual linha por linha de todos os repositórios.

- [Jarvis 7.1](https://github.com/nathanlr1212/Jarvis/tree/998cbc1d330316a4b6eba20092d3441498f8c056) fornece o modelo local, bibliotecas e ícone. As licenças originais permanecem em Licencas.
- [Opensky](https://github.com/saadkamal/opensky/tree/41390cca2cb6357dc5de4d981423de0e1828cd76) é a referência principal. Foram reutilizados vendor/screen-sample.js, vendor/windows-capture.js e vendor/windows-helper.cs. O worklet ui/audio.js foi adaptado para tolerar ausência de entrada. O transporte de áudio ao vivo aproveita os padrões estudados. MIT, Saad Kamal e colaboradores. Consulte vendor/LICENSE-Opensky.
- [Freefall](https://github.com/walidboulanouar/freefall/tree/b619728a38d37d1a084d00f8411d0ddbf82c67bb) inspirou a adaptação do FrameGate para JavaScript e a separação das camadas de controle. MIT, colaboradores do Freefall. Consulte vendor/LICENSE-Freefall.

### Interfaces consultadas

[Codex MCP](https://developers.openai.com/codex/mcp/) · [CLI](https://developers.openai.com/codex/cli/reference/) · [Ferramentas MCP](https://modelcontextprotocol.io/specification/2025-06-18/server/tools) · [Desktop Capturer](https://www.electronjs.org/docs/latest/api/desktop-capturer) · [Ollama](https://docs.ollama.com/api/chat) · [Gemini Live](https://ai.google.dev/api/live) · [OpenAI Realtime](https://developers.openai.com/api/docs/guides/realtime/).

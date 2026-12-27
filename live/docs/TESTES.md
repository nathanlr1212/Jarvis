# Validação da prévia 9.0.0-next.1

Em 26/12/2026 foi extraído um arquivo Git limpo da revisão 15aa4a1 em pasta temporária separada. Ambiente Windows x64 gerenciado, Node 24.19.0, Codex CLI 0.180.0 em perfil de teste. Nenhuma chave de provedor, microfone pessoal ou gravação da área de trabalho do usuário foi utilizada.

## Reprodução no Windows

A partir da pasta live do código, em PowerShell, execute cada etapa separadamente e pare em caso de erro.

```powershell
npm.cmd ci --ignore-scripts --no-audit --no-fund
node scripts/prepare.js
npm.cmd test
npm.cmd run proof
npm.cmd audit --omit=dev
npm.cmd run smoke
npm.cmd run package
```

Para repetir a preparação sem baixar o ZIP da voz novamente, informe o caminho do arquivo original como primeiro argumento de scripts/prepare.js. O teste limpo usou o arquivo oficial 7.1 já baixado, com verificação de SHA-256. O compilador emitiu dois avisos CS1702 para System.Memory e System.Threading.Tasks.Extensions. A configuração de redirecionamento veio da 7.1 e o teste de reconhecimento executou. A auditoria npm de dependências de produção relatou zero vulnerabilidades conhecidas nessa execução. Isso não cobre o Windows, os componentes externos ou toda a aplicação.

A prova nativa cria sua própria janela WinForms, verifica PID, caminho do binário e identificador do botão antes de interagir. Ela salva em .smoke somente os próprios quadros e o relatório. A prova Electron usa uma janela sintética diferente. Nenhum dos testes exige enviar imagens a um serviço externo.

## Resultados e o que falta

**22 de 22 testes automáticos passaram** em cerca de 2,2 s na cópia limpa. Os testes de integração com objetos substitutos comprovam o fluxo do código nas condições testadas. A coluna de pendências delimita o que ainda pode falhar no computador real.

| Aceitação | Evidência obtida | Pendente |
| --- | --- | --- |
| 1. Português e voz | Pergunta local em português com resposta na interface de teste. Whisper reconheceu “Jarvis, o que é isso?” e “Jarvis, gravar tela” em voz sintética. Houve erro para “parar gravação”. | Microfone físico, precisão em ruído, voz do Windows e diálogo remoto |
| 2. Janela | PrintWindow produziu imagem 616 × 349. A imagem da área cliente chegou ao SDK com 600 × 310. OCR WinRT encontrou “Continuar”. | Monitor inteiro, dois monitores físicos e conteúdo acelerado |
| 3. Codex e imagem | SDK MCP oficial em stdio recebeu image/jpeg com metadados. Foi possível ler o identificador e os botões na imagem decodificada. Os dois registros estavam habilitados no Codex CLI em CODEX_HOME de teste, com backup. | Inferência da imagem dentro de uma sessão autenticada do Codex. O guia traz o teste cego |
| 4. Apontar | DOM validou as quatro formas e número. Mapeamento testado com dois monitores simulados e DPI diferentes. | Sobreposição visível sobre uma aplicação real |
| 5. Ação | BM_CLICK no botão da janela de teste. O MCP recusou um clique sem permissão. | Clique autorizado de ponta a ponta via UI Automation. A tentativa direta de InvokePattern excedeu o tempo no ambiente |
| 6. Verificação visual | O botão verde “Continuar” mudou para “Confirmado” amarelo, com o mesmo identificador. wait_for_change detectou a mudança e compare_frames retornou 0,004443359375. | Validação semântica por modelo externo |
| 7. Projeto | Em pasta temporária, o teste de soma falhou, edit_authorized_file corrigiu o operador, a cópia preservou o original, node --check e o teste passaram. | Sessão de programação autenticada. A aprovação desse ensaio foi fornecida pelo teste |
| 8. Habilidade | Manifesto declarativo isolado com validação, atualização, ativação e remoção. | Criação de código novo pelo Codex em ambiente isolado e auditoria automatizada |
| 9 e 10. Etapas e recuperação | Respostas controladas provocaram falha, replanejamento e criação de arquivo verificada. O teste de vídeo reconectou uma vez à mesma fonte e desligou na segunda perda. | Planejamento com rede, reconexão em hardware real e tarefas longas |
| 11. Recusa | Permissões, origem alterada, segredo, arquivo existente, link e parâmetros inválidos foram bloqueados. | Testes reais de telas protegidas e troca de foco sob carga |
| 12. Cancelamento | Interrupção antes de envio, cancelamento MCP, silêncio e interrupção de áudio com sinal PCM sintético. | Teclas globais e alto-falantes no desktop real |
| 13. Sem Telinha | SDK, pipe local, seletor nativo e processamento de quadros rodam sem serviços do Telinha. | Experiência inteira em uma instalação física |
| 14. Painel | O HTML do painel foi testado em jsdom com o Core real, Markdown sanitizado, tabela, código e modo compacto. | O smoke test gráfico Electron falhou com ERR_FAILED (-2) no ambiente gerenciado. Não foi validado um ciclo completo pelo painel real |

### Recursos medidos

No ensaio nativo limpo, abrir o cliente MCP e ler a primeira imagem levou **323 ms**. O validador Node consumiu **1.078 ms de CPU em 4.178 ms** de ensaio e **176 MiB de memória residente** na medição final. O contador de GPU ficou indisponível. Esses dados incluem o cliente de teste, codificação em JavaScript e leitura de imagens. Não medem o painel Electron em uso contínuo e não representam um benchmark do Ryzen 5 5600GT ou da Vega.

### Próxima rodada manual

No Windows de destino, abra a bandeja, teste os atalhos, use dados fictícios e valide a suspensão e o encerramento. Verifique a seleção de dois monitores com escalas de 100% e 150%, uma janela em movimento, OCR, um destaque e a troca de foco durante a confirmação. Faça o teste de palavra aleatória do guia. Teste fala, interrupção, cancelamento e revogação antes de ligar qualquer provedor cobrado. Registre CPU, RAM, GPU, FPS efetivo e idade dos quadros em repouso e durante cinco minutos de uso.

O teste opcional de voz usa Python, numpy, onnxruntime, espeakng_loader e um modelo Piper pt_BR-cadu-medium.onnx com JSON correspondente. Execute `python test/voz.py <caminho-do-modelo>` dentro de live. O modelo de síntese de teste não é distribuído.

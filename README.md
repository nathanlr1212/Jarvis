# Jarvis Live 9.0 · Windows x64

**Prévia de desenvolvimento em português brasileiro** · branch `jarvis-9-nextgen`

[Baixar o código da versão 9](https://github.com/nathanlr1212/Jarvis/archive/refs/heads/jarvis-9-nextgen.zip) · [Guia de uso](live/docs/GUIA.md) · [Resultados dos testes](live/docs/TESTES.md) · [Arquitetura e créditos](live/docs/ARQUITETURA.md)

O Live reúne conversa, reconhecimento local de voz, prévia de janela, monitor ou região e ferramentas para orientar e agir no Windows. A visão do Codex usa MCP local com aprovação. A versão 9 independe do Telinha. O histórico, a observação periódica e o microfone são opcionais.

1. Extraia a pasta completa. Com o Node.js x64 22.16 ou posterior e o .NET Framework 4.8, abra **INICIAR-JARVIS-9.cmd**. A primeira preparação usa internet. Mantenha o Windows com as proteções normais e use uma conta comum.
2. Para compartilhar uma janela com o Codex CLI mesmo sem o painel, abra **CONFIGURAR-VISAO-CODEX.cmd**. Confira o registro, reinicie o cliente e peça uma imagem pela ferramenta get_screen do jarvis-janela. Você escolhe e revisa cada quadro.
3. No painel, use **Ctrl + Alt + Espaço** para alternar o tamanho, **Ctrl + Alt + T** para Visão e **Ctrl + Alt + Esc** para parar. Para conversas abertas, configure Ollama, Codex ou um provedor de API.

**Estado da validação** — 22 testes passaram, incluindo uma correção de código e o fluxo do painel no DOM. A prova nativa retornou imagens JPEG, detectou uma mudança visual e leu texto por OCR. O teste gráfico do Electron falhou no ambiente gerenciado. O Codex autenticado, o microfone físico, a GPU e os serviços remotos ainda precisam de validação. O [relatório](live/docs/TESTES.md) separa as evidências por requisito.

---

## Versão anterior preservada · JARVIS 7.1 para Windows x64

[**Baixar JARVIS71-Windows-x64.zip**](https://github.com/nathanlr1212/Jarvis/releases/download/v7.1.0/JARVIS71-Windows-x64.zip) · [Guia de uso](LEIA-ME.txt) · [Telinha e MCP](docs/MCP.md) · [Privacidade](SECURITY.md)

Esta prévia portátil reúne atalhos para o ChatGPT, comandos de voz em português, gravação pelo OBS e compartilhamento de tela pelo Telinha. O ZIP de **Releases** traz o aplicativo, o modelo de voz local e as bibliotecas. O botão **Code → Download ZIP** baixa o código-fonte para desenvolvimento.

1. Feche a versão anterior pela bandeja. Extraia o ZIP inteiro em uma pasta nova e abra `JARVIS7.exe` sem privilégios de administrador.
2. Pressione **Ctrl + Alt + T**. No Telinha, clique em **Compartilhar tela**, selecione a janela, aba ou monitor e mantenha **Prévia no JARVIS** ativa.
3. No aplicativo ChatGPT para Windows, clique no campo de mensagem vazio da conversa desejada e pressione **Ctrl + Alt + U** para vincular.
4. Para anexar um quadro da prévia, pressione **Ctrl + Alt + G**. Confira o destino e siga as confirmações. **Ctrl + Alt + Esc** revoga o acesso.

A prévia é local. O ChatGPT só recebe o quadro que você envia ou autoriza pelo MCP. A sessão do Telinha dura 30 minutos. O microfone e o convite pela internet começam desligados.

**Requisitos** Windows 10 ou 11 x64, .NET Framework 4.8 e bibliotecas de execução Visual C++ x64. O pacote não é assinado digitalmente. OBS Studio e o aplicativo oficial ChatGPT para Windows são instalações externas. Telinha usa Edge ou Chrome. A síntese depende das vozes disponíveis no Windows.

## O que está integrado

- Desktop WPF com 12 abas, barra flutuante, bandeja e atalhos. Personalização parcial na sessão.
- Microfone desligado ao iniciar, reconhecimento local Whisper e NAudio, controle de nível, frase de ativação, botão para falar, síntese do Windows, silêncio e interrupção. O áudio da própria síntese é bloqueado para o reconhecedor enquanto fala. Não há cancelamento acústico completo. O reconhecimento usa frases e variações, não interpreta qualquer instrução livre como ação.
- ChatGPT pelo app oficial. A ponte usa a interface visível, área de transferência e acessibilidade do Windows. Testar conexão verifica o campo local. Não autentica a conta nem comprova que o modelo respondeu. A vinculação identifica a janela, título e controle, sem identificador privado de conversa. Duas conversas podem ter o mesmo título e campo. Confira o destino. Cancele se mudar. O navegador serve para abrir o site, sem envio automático.
- O pedido de texto ou voz desconhecido com ativação vai para revisão. Para uma resposta falada, use ChatGPT Voz ou copie a resposta, importe em ChatGPT e escolha Ouvir. Não há leitura automática das respostas. No modo nativo, a escuta local é desligada para evitar conflito.
- OBS local via WebSocket com alternativa limitada pela acessibilidade. Envio automático opcional após comando, checagem de arquivo, miniaturas e transcrição separada. Os quadros são seis amostras espaçadas no tempo. Se o anexo não for confirmado no modo automático, o aplicativo pode abrir uma prévia para revisão. A leitura varia com codecs. Não há reenvio automático de mensagens.
- Telinha adaptado de https://github.com/nathanlr1212/Telinha em bc4e2a52965119be621956f494a3828486b80626. Rust, Axum, captura autorizada pelo navegador, WebRTC, salas, áudio, perfis de 480p a 1080p, estatísticas e convite externo opcional. O JARVIS recebe a imagem da fonte escolhida quando a prévia está habilitada, acompanha dados agregados, permite trocar perfil e solicita parada. A prévia de monitor na aba é local e independente do vídeo da sala. O Telinha não transmite diretamente ao modelo.
- Scripts em pasta autorizada. Lista com caminhos relativos, editor UTF-8, seleção, prévia colorida das primeiras 6.500 posições, comparação por linha, backup, restauração e aplicação local após revisão. Salve alterações antes de fechar. Para levar uma resposta ao editor, copie-a no ChatGPT e use Importar texto copiado e Ver no editor. Revise a primeira cerca de código extraída. Arquivos novos são criados com o texto do editor atual.
- MCP por stdio em dois modos exclusivos. O modo Telinha só oferece get_telinha_frame e requer confirmação visual. O modo geral tem 34 ferramentas. Leia docs/MCP.md. Sem API de cobrança por tokens nesta compilação. Não inclui uma assinatura de serviço ou infraestrutura de túnel.
- A Central informa CPU e RAM. A GPU não é medida. Estado, rascunhos, histórico e aliases da sessão não são sincronizados.

## Roblox Studio

Feche o Studio. Em Plugins, localize a pasta de plugins locais e copie src/RobloxPlugin/Jarvis7.plugin.lua para ela, normalmente em %LOCALAPPDATA%\Roblox\Plugins. Reabra o Studio e use JARVIS 7. Selecione um script no Explorer. O painel permite ver código, árvore, algumas propriedades ou erros do Output. Selecione o texto no plugin, use Ctrl+A e Ctrl+C e escolha Arquivos > Ler código copiado no editor. Na volta, selecione o script original, carregue-o, cole a proposta e use Revisar e Aplicar. O plugin não executa o jogo nem usa HTTP. A transferência entre Studio e o aplicativo é manual. Teste numa cópia.

## Referências oficiais

- https://help.openai.com/pt-br/articles/8400551-chatgpt-image-inputs-faq
- https://help.openai.com/pt-br/articles/20001274-chatgpt-voice
- https://create.roblox.com/docs/reference/engine/classes/ScriptEditorService
- https://developers.openai.com/api/docs/guides/custom-mcp-server

Veja BUILD.md, SECURITY.md e docs/TESTES.md para instruções, resultados e limites.

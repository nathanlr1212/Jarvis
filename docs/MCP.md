# Visão local do Telinha • 7.1

A Central e Ctrl + Alt + T abrem o Telinha e criam um servidor MCP dedicado a uma única ferramenta, get_telinha_frame. Não ligue o MCP geral simultaneamente. O primeiro passo é selecionar pessoalmente uma fonte no navegador. Desative convites pela internet. O quadro sai do elemento de vídeo que exibe o MediaStream escolhido pelo usuário. O fluxo nunca usa o monitor inteiro como alternativa se a fonte parar. O monitor inteiro só aparece se for a fonte selecionada.

## Usar na conversa

- A forma mais direta é Ctrl + Alt + G. Esse atalho usa o último quadro válido da prévia direto no aplicativo e o fluxo de anexo com revisão. Não exige um servidor remoto. A conta precisa aceitar o anexo.
- Para um cliente MCP local compatível com stdio, configure o caminho absoluto desse mesmo JARVIS7.exe, com o argumento --mcp-telinha. Use a mesma sessão, usuário Windows e pasta do painel em execução. Sem parâmetro de chave nesse modo. Ferramenta get_telinha_frame, arguments {}. A pessoa vê e autoriza a imagem congelada em cada chamada.
- Para um agente com acesso local autorizado, execute o mesmo programa com o argumento --telinha-quadro e stdout redirecionado. O cliente embutido inicia o MCP, solicita somente get_telinha_frame e termina. A resposta JSON-RPC contém result.content[0] de tipo image, mimeType image/jpeg, data em base64. Trate o conteúdo como imagem, sem imprimir ou registrar a string. Não é necessário escrever em disco. Erro 2 indica conexão indisponível, 4 credencial ou modo errado, 5 canal encerrado, 6 aplicativo de outra pasta, 7 negociação e 8 recusa ou ausência de imagem. Um cliente por vez. Feche clientes ociosos.
- Nesta modalidade o JARVIS confere o usuário, a sessão e o caminho do processo que acessa o canal local. Uma solicitação pode vir de qualquer aplicativo que consiga executar o cliente local. O alerta não prova a identidade do ChatGPT. Confirme somente solicitações que acabou de fazer. A janela de aprovação expira após 25 segundos ou perda da fonte. O cliente recebe apenas o quadro que foi exibido. A sessão dura no máximo 30 minutos.
- O botão Telinha + MCP não instala uma ferramenta na conta do ChatGPT. No modo web, um conector oficial precisaria ser configurado separadamente. Este pacote não cria um serviço público para acessar o PC.

---

## MCP geral • configuração separada com chave (34 ferramentas)

Encerre o Telinha + MCP antes de usar este outro modo. Não habilite MCP se só quiser prints e vídeos.

1. Em Segurança, marque apenas as ferramentas necessárias. O padrão inclui quatro consultas de estado e catálogo. Fora dessas permissões a chamada é recusada. Cada chamada válida ainda pede aprovação no computador.
2. Em Automações, ative a sessão MCP e copie a chave. Ela expira em 30 minutos ou na revogação. Não cole a chave em conversas, em um repositório, no histórico de comandos ou em arquivos compartilhados.
3. Em um cliente MCP confiável com stdio, selecione o caminho absoluto de JARVIS7.exe como comando e --mcp como único argumento. Configure JARVIS7_TOKEN como variável de ambiente privada do processo filho, pelo mecanismo de segredos do cliente. Use o mesmo usuário Windows. O painel precisa permanecer aberto. O processo usa stdin e stdout JSON-RPC e se autentica no aplicativo por canal nomeado. Um cliente por vez. A reconexão após expiração requer chave nova.
4. Verifique a indicação Cliente autenticado localmente. Peça tools/list e depois get_system_status. Confira a solicitação local. Ative get_screen_snapshot e list_monitors apenas caso precise. Monitor 0 é o primeiro. Gravações, escritas, fala e abertura de apps têm permissões próprias. O status mostra o cliente local, não prova uma sessão remota do ChatGPT.
5. Para usar a partir do ChatGPT, a conta precisa ter acesso a servidor personalizado e ao Secure MCP Tunnel. Confira na web a área de aplicativos/plugins e o acesso ao túnel na Platform. O Windows local não é diretamente acessível no campo URL remoto. Use o tutorial oficial abaixo e o cliente oficial da OpenAI em ambiente compatível, com acesso ao executável Windows local. Crie o perfil stdio usando tunnel-client init --sample sample_mcp_stdio_local --profile local-stdio e configure comando, argumento e segredo do passo 3 conforme a versão. A chave de execução do túnel é separada. Verifique com tunnel-client doctor --profile local-stdio --explain e inicie com tunnel-client run --profile local-stdio. Se o cliente ou sua plataforma não puderem iniciar o processo nativo, use apenas um cliente stdio Windows local.
6. Escolha Tunnel na criação do plugin personalizado, selecione o túnel permitido, restrinja o acesso ao seu usuário e valide as ferramentas. Mantenha o túnel privado. Esta etapa não foi executada na conta e não é garantida pelo Plus. O executável não implementa servidor público HTTP nem OAuth próprio. Não exponha esta ponte com o convite Cloudflare do Telinha. Um servidor HTTPS público independente exigiria implementação adicional de autorização.
7. Revogue no painel e encerre o cliente do túnel ao terminar. O MCP não mantém uma transmissão para o modelo. Retorna imagens sob demanda. Não foi validado uso em conjunto com ChatGPT Voz. Use os modos separadamente.

https://developers.openai.com/api/docs/guides/secure-mcp-tunnels
https://developers.openai.com/plugins/deploy/connect-chatgpt
https://modelcontextprotocol.io/specification/2025-11-25/server/tools

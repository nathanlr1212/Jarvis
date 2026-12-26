# Validação 7.1

- Compilação x64 do Telinha e oito testes Rust aprovados. O JavaScript da fonte passou em verificação de sintaxe e testes isolados com uma trilha simulada. Foram verificados redimensionamento, trilha encerrada, silenciada ou trocada, prévia desativada, espectador e isolamento de origem.
- Integração com duas instâncias do JARVIS e o executável real do motor em modo de diagnóstico, sem abrir a câmera ou a tela. Uma imagem JPEG gerada de 960 × 540 percorreu POST em /desktop, stdout do Rust, decodificação do WPF, canal autenticado local e retorno JSON-RPC por stdio. A amostra recebida foi idêntica. O teste aceitou somente dados sintéticos e simulou aprovação e recusa. Também verificou chave errada, origem inválida, ferramenta adicional bloqueada, descarte de quadro atrasado e encerramento.
- A captura via navegador com o seletor real do usuário, o vínculo de um cliente à conta ChatGPT e o upload de um quadro real precisam de validação no PC. A prévia local não equivale a um compartilhamento contínuo com o modelo.

## Histórico da versão 7.0 • 26 de dezembro de 2026

## Resultados observados

- Compilação WPF x64 concluída com dois avisos de unificação de assemblies. As 12 abas foram carregadas. Prévia e recorte testados com pixels sintéticos, registro dos sete atalhos antigos e bandeja em sessão de teste.
- Janela WPF simulada com UI Automation. Nome e campo reconhecidos, botão acionado uma vez, arquivo divergente e texto de terceiro recusados. O teste não colou, anexou nem enviou conteúdo à conta real.
- MCP local entre dois processos. A chave errada foi recusada, uma sessão válida inicializou, listou as 34 ferramentas e rejeitou parâmetro extra. O teste não executou as 34 ações reais. Proteções básicas de caminhos, comparação de código e resolução do vídeo também foram exercitadas.
- OBS simulado com 46 requisições e autenticação. Gravação, caminho de saída, mudança de cena e bloqueios de estado. Interface simulada com quatro bloqueios adicionais. Sem gravação real, microfone aberto ou upload à conta.
- Telinha compilado em Rust x64. Oito testes da base passaram. O JavaScript passou na verificação sintática. A transmissão entre dispositivos, perfil, controle pelo painel e túnel externo não foram validados em uso real.
- O plugin compilou com Luau 0.751. Não foi instalado nem executado em um jogo.
- O modelo Whisper foi carregado e recebeu fala sintética. “Parar gravação” acionou Stop em duas amostras neurais de vozes diferentes na fase de ajuste. No último ensaio com Cadu, 3 de 7 comandos foram identificados, incluindo a parada curta, salvar sem enviar e captura. Uma frase negativa foi ignorada. Houve erros com a palavra Jarvis e outras pronúncias. Os testes não estimam o desempenho com sua voz. Prefira Ctrl + Alt + E para um teste confiável da rotina de parada.
- Memória do processo no autoteste de interface e MCP, sem Whisper carregado ou jogo em execução. WorkingSet MiB=110 Peak MiB=111 CPU ms=7156. O tempo de CPU é acumulado durante o teste. Não mede uso em repouso. A prévia guarda três imagens completas em memória e aumenta o consumo. O impacto em FPS, GPU e a latência do microfone não foram medidos em jogos.

## Teste privado recomendado

Abra uma conversa vazia e use Ctrl + Alt + U na caixa de mensagem. Use um print sem dados pessoais. Confira o rascunho e o resultado. Grave alguns segundos de uma janela de teste no OBS. Use Parar e enviar com a opção automática desmarcada. Confira o nome do vídeo antes da confirmação. Só então habilite o modo automático se desejar. O resultado depende da interface, do foco, do codec e da aceitação do anexo pela conta. Não houve validação ponta a ponta com ChatGPT real.

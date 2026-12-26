# Atalhos para ChatGPT e OBS

Utilitário pessoal para Windows x64 com .NET Framework 4.8. Abra Atalhos.exe com dois cliques, com o ChatGPT e o OBS no mesmo usuário e no mesmo nível de permissão. Não precisa instalar Python para usar. Este aplicativo independente não contém um modelo de voz, não grava o microfone e não pede chave da OpenAI.

| Atalho | Função |
| --- | --- |
| Win + Alt + J | Traz a janela do ChatGPT para a frente. |
| Win + Alt + V | Procura o controle de início de voz no ChatGPT aberto. |
| Ctrl + Alt + P | Abre uma prévia do monitor onde está o ponteiro. |
| Ctrl + Alt + R | Consulta o OBS e pede confirmação para iniciar ou parar a gravação. |

## Conversa e prints

Deixe a conversa desejada aberta no aplicativo do ChatGPT. Se houver várias janelas, o utilitário procura a primeira janela visível do ChatGPT na ordem do Windows. Se não encontrar o aplicativo, abre o site padrão. A página pode abrir em outra conversa. O recurso de voz depende da conta, do acesso ao microfone e da versão do ChatGPT. Se o controle estiver indisponível ou não for identificado, selecione Iniciar voz no próprio ChatGPT. O atalho não ativa escuta contínua.

Para enviar uma imagem, arraste para recortar ou mantenha a tela inteira. Esc cancela. Copiar substitui a área de transferência do Windows. Anexar ao ChatGPT também tenta colar na caixa de mensagem identificada do aplicativo. Confira o destino e o anexo. Se não aparecer, pressione Ctrl + V. Você decide quando enviar. O utilitário não salva capturas em disco e não publica imagens no GitHub.

## Gravação no OBS

Abra o OBS, confira a prévia, a cena e o mixer. Na fonte Captura de monitor, selecione o monitor desejado caso esteja em branco. Para gravar sua voz, confirme se o medidor de uma entrada de microfone se move quando você fala. Clique em Conectar. Quando o aplicativo mostrar o estado da gravação, use Gravar, Parar ou Ctrl + Alt + R. Confira o indicador do OBS. Não há comando de transmissão ao vivo.

O aplicativo reconhece os controles de gravação do OBS por acessibilidade do Windows. Pode ser necessário restaurar a janela do OBS e mostrar o painel Controles. Se o servidor WebSocket 5.x já estiver habilitado, Conectar e os comandos de gravação tentam usar a porta e a autenticação do arquivo de configuração do OBS, na própria máquina. A conexão é feita apenas com 127.0.0.1. O utilitário não ativa servidor, não muda o firewall nem exporta a senha. Mantenha a autenticação do OBS ligada.

O ChatGPT não recebe comandos de controle do OBS por esta integração. O utilitário atende aos botões e atalhos locais. A gravação usa as fontes já configuradas no OBS e permanece no computador.

## Segundo plano

Bandeja mantém os atalhos ativos. Clique no ícone para voltar. O X encerra o utilitário e não encerra gravações existentes. A inicialização com o Windows é opcional. Desmarque antes de mover o executável.

## Compilar e testar

Execute build.cmd. O comando Atalhos.exe --test verifica atalhos, bandeja, reconhecimento de rótulos e recorte de uma imagem sintética. Atalhos.exe --status-obs só consulta o estado do WebSocket local. Para testar o protocolo em um servidor simulado, instale a biblioteca websockets em um ambiente Python de teste e execute python test_obs.py. O teste não grava vídeo nem áudio.

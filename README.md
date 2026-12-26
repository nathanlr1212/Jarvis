# Atalhos 5 para ChatGPT e OBS

Abra **Atalhos5.exe** com dois cliques no Windows x64 com .NET Framework 4.8. Use o mesmo usuário e nível de permissão para os três aplicativos. Se o Atalhos antigo ainda estiver aberto, feche-o pelo X. A versão 5 tenta recuperar os atalhos ocupados. Python só é usado em um teste de desenvolvimento.

| Atalho | Ação |
| --- | --- |
| Win + Alt + V | Procura o botão de voz no ChatGPT aberto. |
| Win + Alt + J | Volta ao ChatGPT. |
| Ctrl + Alt + P | Mostra a tela onde está o ponteiro para revisão e recorte. |
| Ctrl + Alt + I | Faz um print só da janela do Brave. |
| Ctrl + Alt + B | Abre o OBS e tenta selecionar a cena ChatGPT, sem gravar. |
| Ctrl + Alt + R | Consulta o estado da gravação e pede confirmação para iniciar ou parar. |
| Ctrl + Alt + D | Coloca o cursor no campo Comando. |

## Usar o Brave

1. Abra uma janela do Brave e deixe visível a aba que você quer mostrar.
2. Pressione **Ctrl + Alt + B**. Confira a prévia da cena **ChatGPT** no OBS. Se houver um aviso do OBS, resolva-o antes de tentar de novo.
3. Confira o mixer e pressione **Ctrl + Alt + R** se quiser gravar. Aceite a confirmação apenas se a cena e o áudio estiverem certos. O mesmo atalho pede confirmação para parar.

A cena local usa uma captura de janela chamada **Brave - ChatGPT**, ajustada ao quadro com proporção preservada e travada. As outras fontes estão ocultas nessa cena. A fonte do Brave captura imagem e cursor. O áudio do navegador e o microfone não foram ativados. Para incluir som, confira no OBS as propriedades da fonte e o medidor do mixer.

Quando você muda de aba, a nova aba aparece. Se fechar ou reabrir a janela, o OBS pode encontrar outra janela do Brave pelo executável. Confira a prévia. Se ficar preta, restaure o Brave, abra as propriedades da fonte e confira a janela escolhida. Para recriar essa configuração em outro computador, adicione uma fonte de captura de janela com o mesmo nome à cena ChatGPT, selecione o Brave, escolha correspondência por executável e use Ctrl + F com a fonte selecionada.

O aplicativo procura os controles do OBS pela acessibilidade do Windows. Se o OBS não expuser a lista de cenas, selecione ChatGPT manualmente. O aplicativo procura impedir a troca enquanto detecta gravação, transmissão ou câmera virtual ativa. O OBS e seus plugins podem ter outras saídas. Confira o estado no próprio OBS. Os botões Gravar e Parar atuam sobre a gravação atual do OBS, seja qual for a cena. O aplicativo não inicia transmissões.

Se o OBS WebSocket 5.x já estiver habilitado, os controles do OBS tentam usar a configuração e a autenticação locais, em 127.0.0.1. Por esse caminho, o atalho do Brave também verifica o tipo da fonte, o executável e se há outras fontes visíveis. A verificação pela interface é limitada aos controles e nomes acessíveis. O utilitário não ativa o servidor, não altera o firewall e não exporta a senha.

## Voz e comandos

**Win + Alt + V** usa a conversa de voz do próprio ChatGPT. Deixe a conversa desejada aberta. Se o botão de voz não for identificado, inicie a voz pelo ChatGPT. Se o aplicativo estiver fechado, o atalho abre o site, que pode estar em outra conversa.

Para ditar um comando no painel, use **Ctrl + Alt + D**, depois **Win + H** se o ditado do Windows estiver disponível. Dite ou digite uma frase e confirme com **Enter** ou **Executar**. Esc limpa o campo. O ditado segue as configurações de voz do Windows e pode usar serviços online. Os comandos são interpretados no computador por uma lista de frases. O Atalhos não mantém o microfone aberto, não lê conversas do ChatGPT e não recebe automaticamente o que você fala no modo de voz.

| Exemplo | Resultado |
| --- | --- |
| ChatGPT, captura o Brave | Prepara a cena no OBS. |
| Print do Brave | Abre a revisão da janela. |
| Tira um print | Abre a revisão da tela. |
| Iniciar voz | Procura o botão de voz do ChatGPT. |
| Iniciar gravação | Pede confirmação para começar. |
| Parar gravação | Pede confirmação para parar. |

## Prints e privacidade

Com mais de uma janela do Brave, use Ctrl + Alt + I com a janela desejada em primeiro plano. Se a captura falhar ou voltar preta, o aplicativo avisa e não troca para captura do monitor. Vídeos protegidos podem ficar pretos mesmo com o resto da página visível.

Arraste para recortar. Restaurar desfaz o recorte e Esc cancela. Copiar ou Ctrl + C substitui a área de transferência do Windows. Anexar ao ChatGPT tenta colar na caixa de mensagem identificada do aplicativo. Se não aparecer, use Ctrl + V. Revise a conversa e o anexo antes de enviar. O aplicativo não envia mensagens automaticamente nem grava prints em disco.

## Bandeja e testes

Bandeja mantém os atalhos ativos. Clique no ícone para voltar. O X fecha o utilitário sem encerrar a gravação do OBS. A inicialização com o Windows é opcional. Para trocar a versão que inicia com o Windows, marque a opção na nova versão. Desmarque antes de mover o arquivo.

Execute build.cmd para compilar. Atalhos5.exe --test testa rótulos, registro dos atalhos, comandos, bandeja e recorte sintético. Atalhos5.exe --test-controls verifica a seleção de cena numa janela de teste isolada. Para o protocolo, instale websockets 17.4 num ambiente Python 3.11 ou mais recente e rode python test_obs.py. O teste usa um servidor simulado na porta local 54671. Os testes não capturam o microfone nem iniciam uma gravação real.

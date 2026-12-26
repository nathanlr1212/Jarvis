# Jarvis 3.0 para Windows x64

Abra Jarvis.exe. Os componentes de voz estão integrados ao arquivo. A execução de voz usa o Python 3.14 de 64 bits instalado em %LOCALAPPDATA%\Programs\Python\Python314 e a instalação local de OpenAI Whisper com o modelo %USERPROFILE%\.cache\whisper\base.pt.

## Conversa

Use Abrir ChatGPT e selecione Iniciar voz na página do ChatGPT. Se solicitado, permita o microfone no navegador. A conversa é feita pelo ChatGPT, conforme a disponibilidade da conta. Este botão abre o site sem enviar o comando local ou o áudio.

## Painel e atalhos

- Win + Alt + J mostra ou oculta o painel.
- Win + Alt + V abre o painel e inicia ou interrompe a captura local quando o microfone estiver disponível.
- Ctrl + Alt + P abre a prévia do monitor onde está o ponteiro.
- Bandeja deixa o Jarvis disponível em segundo plano. Clique no ícone para voltar. O X encerra o aplicativo. Um segundo clique no executável traz a sessão existente para frente.
- Iniciar com o Windows é opcional. Marque apenas depois de deixar o executável na pasta definitiva. Desmarque antes de mover ou excluir o arquivo.

## Prints

Clique em Capturar tela, use o atalho ou dite “tirar um print” e confirme com Enter. O painel se oculta e o monitor do ponteiro é capturado. Arraste para recortar. Use Esc para descartar ou selecione Copiar. Copiar e abrir ChatGPT também abre o site no navegador. Use Ctrl + V na conversa desejada, confira o anexo e envie. A prévia fica na memória e copiar substitui a área de transferência do Windows. O app não envia a captura sozinho.

## Comandos do PC

1. Clique em Testar voz para conferir a reprodução. É possível desmarcar Respostas faladas.
2. Escolha uma entrada. Para o microfone do PC, use High Definition Audio. Para o celular conectado pelo DroidCam, use DroidCam Audio.
3. Clique em Falar, espere Ouvindo e diga “Que horas são?”. A barra indica o volume. Clique em Parar ou aguarde até oito segundos.
4. Confira o texto e pressione Enter. Também aceita “oi”, “abrir Discord”, “abrir OBS”, “preparar gravação” e “abrir ChatGPT”. O OBS não começa a gravar automaticamente.

Se Falar não abrir o microfone, clique em Ditar no navegador. Na página local, escolha Gravar, permita o acesso e fale por até oito segundos. O navegador usa a entrada configurada nele. A sessão local aceita uma gravação e aguarda até dois minutos e meio pelo início da transcrição. O botão Cancelar no Jarvis encerra o serviço local. Para interromper a captura do navegador, clique em Parar na página ou feche a guia.

Sem sinal? Confira o dispositivo de entrada nas configurações de som, as permissões do Windows para aplicativos de área de trabalho e o botão físico de mudo. Atualize a lista com a seta circular. O ditado Windows + H no campo de texto é uma alternativa se estiver disponível.

O Jarvis processa o áudio localmente, em memória. Salva a preferência de entrada e caminhos personalizados em %LOCALAPPDATA%\JarvisDesktop. Não mantém o microfone aberto em segundo plano. Usa eSpeak NG para respostas sintéticas e sounddevice para captura. A transcrição pode errar. A conversa no site tem permissões próprias.

## Compilação

Use Windows x64, .NET Framework 4.8, Python 3.14 x64. Na pasta do projeto, instale as dependências locais e compile.

    python -m pip install --target sd sounddevice==0.5.6 cffi==2.1.1 pycparser==3.12
    python -m pip install --target voz espeakng-loader==0.2.4
    build.cmd

O arquivo Jarvis.ico está incluído. Para recriá-lo use python icon.py. O build incorpora os módulos de som. Execute Jarvis.exe --test para listar entradas e testar comandos locais, ou --test --audio-test para também testar a síntese, a transcrição de uma frase sintética e a reprodução de uma frase. Os resultados ficam em test-result.txt. Execute python -B -X utf8 testMic.py após compilar para testar a ponte local com uma frase sintetizada. Esses testes dispensam o uso do microfone. Os componentes de terceiros mantêm suas licenças originais.

- https://github.com/espeak-ng/espeak-ng
- https://github.com/thewh1teagle/espeakng-loader
- https://github.com/spatialaudio/python-sounddevice
- https://github.com/openai/whisper


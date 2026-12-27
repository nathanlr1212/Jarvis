@echo off
setlocal
cd /d "%~dp0resources\app\live" || exit /b 1
echo Jarvis - visao de janela para o Codex CLI
echo Registra jarvis-janela com get_screen. Cada quadro exige revisao.
echo O aplicativo cria uma copia do config.toml existente.
echo Para desfazer, execute codex mcp remove jarvis-janela.
choice /C SN /M "Registrar o servidor local"
if errorlevel 2 exit /b 0
node.exe scripts\vision.js
if errorlevel 1 echo Confira Node.js x64, o Codex CLI e as instrucoes no LEIA-ME.md.
pause

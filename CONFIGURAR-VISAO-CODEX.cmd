@echo off
setlocal
cd /d "%~dp0live" || exit /b 1
echo Jarvis - visao de janela para o Codex
echo Registra apenas get_screen no Codex CLI deste usuario.
echo Cria backup de config.toml. Cada quadro exige selecao e aprovacao na tela.
echo Requer Node.js x64 e Codex CLI. Para remover use codex mcp remove jarvis-janela.
choice /C SN /M "Continuar"
if errorlevel 2 exit /b 0
if not exist "node_modules\koffi\package.json" (
 call npm.cmd ci --ignore-scripts --no-audit --no-fund
 if errorlevel 1 goto :erro
)
node.exe scripts\build.js || goto :erro
node.exe scripts\vision.js || goto :erro
pause
exit /b 0
:erro
echo Configuracao interrompida. Confira os requisitos em live\docs\GUIA.md.
pause
exit /b 1
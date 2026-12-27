@echo off
setlocal
cd /d "%~dp0live" || exit /b 1
where.exe node.exe >nul 2>nul || goto :node
node.exe -e "const [a,b]=process.versions.node.split('.').map(Number);if(a<22||(a===22&&b<16)||process.arch!=='x64')process.exit(1)" || goto :node
if exist "runtime\pronto-9.0.0-next.1" if exist "node_modules\electron\dist\electron.exe" if exist "runtime\Windows.exe" goto :abrir
echo Jarvis Live 9.0 - preparacao local para Windows x64
echo O pacote usa Node, Electron e o modelo de voz da versao 7.1.
echo A primeira execucao baixa dependencias do npm e GitHub. Sem administrador.
choice /C SN /M "Preparar esta pasta"
if errorlevel 2 exit /b 0
call npm.cmd ci --ignore-scripts --no-audit --no-fund || goto :erro
node.exe scripts\prepare.js || goto :erro
:abrir
start "" "%~dp0live\node_modules\electron\dist\electron.exe" "%~dp0live"
exit /b 0
:node
echo Instale o Node.js LTS x64, versao 22.16 ou posterior, em https://nodejs.org/ e tente novamente.
pause
exit /b 1
:erro
echo A preparacao falhou. Confira a internet, o espaco livre e o .NET Framework 4.8.
pause
exit /b 1
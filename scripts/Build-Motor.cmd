@echo off
cd /d "%~dp0.."
cargo build --locked --release --manifest-path src\Telinha\Cargo.toml --target-dir target
if errorlevel 1 exit /b 1
copy /y target\release\telalink.exe Motor\Telinha.exe

@echo off
setlocal
cd /d "%~dp0"

set CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%windir%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" goto nocsc

echo Mengompilasi...
"%CSC%" /nologo /target:winexe /optimize+ /out:BelSekolah.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll *.cs
if errorlevel 1 goto gagal

echo.
echo BERHASIL: BelSekolah.exe sudah dibuat di folder ini.
echo Jalankan BelSekolah.exe untuk memulai.
pause
exit /b 0

:nocsc
echo csc.exe tidak ditemukan. Pastikan .NET Framework 4.x terpasang (bawaan Windows 10/11).
pause
exit /b 1

:gagal
echo.
echo GAGAL dikompilasi. Salin/foto pesan error di atas dan kirim ke Claude.
pause
exit /b 1

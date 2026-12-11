@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "SMALLTOY_CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%SMALLTOY_CSC%" /nologo /optimize+ /codepage:65001 /target:winexe /out:SmallToy.exe /win32icon:tray.ico /win32manifest:app.manifest /reference:System.Drawing.dll,System.Windows.Forms.dll,System.Xml.Linq.dll Tray.cs worldtime\*.cs
set "SMALLTOY_BUILD_RESULT=%ERRORLEVEL%"
popd
exit /b %SMALLTOY_BUILD_RESULT%

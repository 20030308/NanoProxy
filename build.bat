@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist dist mkdir dist
if not exist core.exe (echo missing core.exe & exit /b 1)
if not exist ui.tgz (echo missing ui.tgz & exit /b 1)
if not exist geoip.metadb (echo missing geoip.metadb & exit /b 1)
if not exist GeoSite.dat (echo missing GeoSite.dat & exit /b 1)
if not exist hero.gif (echo missing hero.gif & exit /b 1)
%CSC% /nologo /target:winexe /optimize+ /out:dist\NanoProxy.exe /win32manifest:app.asinvoker.manifest ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll ^
  NanoProxy.cs Ui.cs Form.cs Sub.cs ^
  /res:core.exe,core.exe /res:blank.yaml,nano.yaml /res:ui.tgz,ui.tgz ^
  /res:geoip.metadb,geoip.metadb /res:GeoSite.dat,GeoSite.dat /res:hero.gif,hero.gif
if errorlevel 1 exit /b 1
echo built dist\NanoProxy.exe

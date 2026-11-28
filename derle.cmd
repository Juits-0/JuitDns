@echo off
cd /d "%~dp0"
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /win32manifest:app.manifest /r:System.Web.Extensions.dll /out:juitdns.exe juitdns.cs
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /win32manifest:app.manifest /r:System.Web.Extensions.dll /out:juitdns_yurt.exe juitdns_yurt.cs

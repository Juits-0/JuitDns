@echo off
cd /d "%~dp0"
set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /win32manifest:app.manifest /r:System.Web.Extensions.dll
%CSC% /out:juitdns.exe juitdns.cs
%CSC% /define:KASPERSKY /out:kasperskyjuitdns.exe juitdns.cs
%CSC% /out:juitdns_yurt.exe juitdns_yurt.cs

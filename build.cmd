@echo off
rem Windows ile gelen C# derleyicisini kullanir / uses the C# compiler that ships with Windows
setlocal
set F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%F%\csc.exe" /nologo /target:winexe /optimize+ /out:"%~dp0FpsUnlocker.exe" /win32icon:"%~dp0src\icon.ico" /win32manifest:"%~dp0src\app.manifest" /lib:"%F%","%F%\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll "%~dp0src\FpsUnlocker.cs"

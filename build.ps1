param([switch]$Release)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$framework = "C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$kit = "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\10.0.26100.0\Windows.winmd"
$compiler = "C:\Program Files\dotnet\sdk\$((dotnet --version))\Roslyn\bincore\csc.dll"
$refs = 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xml','System.Web.Extensions','Facades\System.Runtime','Facades\System.Runtime.InteropServices.WindowsRuntime','Facades\System.Threading.Tasks','Facades\System.Collections','Facades\System.Runtime.Extensions','Facades\System.ObjectModel','Facades\System.IO' | ForEach-Object { "/r:$framework\$_.dll" }
$sources = Get-ChildItem -Filter '*.cs' | Where-Object { !$Release -or $_.Name -notin 'Tests.cs','Checks.cs' } | ForEach-Object { $_.FullName }
$args2 = if ($Release) { '/target:winexe','/out:RTD.exe','/main:RTD.PanelApp','/optimize+' } else { '/target:exe','/out:Test.exe','/main:RTD.Tests' }
dotnet $compiler /nologo /langversion:latest /codepage:65001 /nostdlib /platform:x64 @refs /r:$kit /r:C:\Windows\Microsoft.NET\Framework64\v4.0.30319\System.Runtime.WindowsRuntime.dll @args2 @sources
exit $LASTEXITCODE

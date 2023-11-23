$PSScriptRoot = ($MyInvocation.MyCommand.Path | Split-Path | Resolve-Path).ProviderPath

Remove-Item "$PSScriptRoot\Packages\Ssz.Utils" -Recurse -ErrorAction Ignore
Copy-Item -Path "$PSScriptRoot\..\Ssz.Utils\Ssz.Utils\bin\Release" -Destination "$PSScriptRoot\Packages\Ssz.Utils" -Recurse

dotnet-outdated -u:prompt

Read-Host -Prompt "Press Enter to exit"
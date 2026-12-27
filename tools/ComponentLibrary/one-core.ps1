# Forces what fails only on a busy machine: runs some of the storybook's browser tests with the server and the browsers on one core,
# together with six loops that want the same core. Nobody else's core is touched. The loops are stopped at the end, and end by themselves
# after twenty minutes at the latest. Build first.
#
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/ComponentLibrary/one-core.ps1 -Tree <your worktree> -Out <a file of yours, whole path>
#                  -Filter "FullyQualifiedName~AMenuInADialogIsTheFirstToGo" [-Times 2] [-Burn 6] [-AtOnce 2]
#
# The suite's classes run side by side, eight at once. Eight on one core that six loops want too is slower than any machine there is,
# so here it's two.
param([Parameter(Mandatory)][string]$Tree, [Parameter(Mandatory)][string]$Filter, [Parameter(Mandatory)][string]$Out, [int]$Times = 1, [int]$Burn = 6, [int]$AtOnce = 2)
Set-Content -Path $Out -Value 'start' -Encoding utf8
$loops = @()
for ($i = 0; $i -lt $Burn; $i++) {
    $loop = Start-Process powershell.exe -WindowStyle Hidden -PassThru -ArgumentList '-NoProfile', '-Command', '$end = (Get-Date).AddMinutes(20); while ((Get-Date) -lt $end) { for ($n = 0; $n -lt 100000; $n++) { } }'
    $loop.ProcessorAffinity = [IntPtr]1
    $loops += $loop
}
(Get-Process -Id $PID).ProcessorAffinity = [IntPtr]1
try {
    for ($i = 1; $i -le $Times; $i++) {
        $started = Get-Date
        & dotnet test (Join-Path $Tree 'ScoreTracker\ScoreTracker.Tests.E2E\ScoreTracker.Tests.E2E.csproj') --no-build --nologo --filter $Filter -- "xUnit.MaxParallelThreads=$AtOnce" | Out-File -FilePath $Out -Append -Encoding utf8
        "== run $i took $([int]((Get-Date) - $started).TotalSeconds) s" | Out-File -FilePath $Out -Append -Encoding utf8
    }
}
finally {
    foreach ($loop in $loops) { Stop-Process -Id $loop.Id -Force -Confirm:$false -ErrorAction SilentlyContinue }
}

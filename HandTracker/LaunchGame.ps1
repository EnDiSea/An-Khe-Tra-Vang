param(
    [switch] $TestSim,
    [switch] $Preview,
    [switch] $KeyboardOnly
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$game = Join-Path $project 'Build\AnKheTraVang.exe'
$venv = Join-Path $project '.venv'
$projectPython = Join-Path $venv 'Scripts\python.exe'

if (-not (Test-Path -LiteralPath $game -PathType Leaf)) {
    Write-Host 'Build\AnKheTraVang.exe was not found. In Unity, run An Khe > Build Windows Player.'
    exit 1
}

function Find-TrackerPython {
    if (Test-Path -LiteralPath $projectPython -PathType Leaf) { return $projectPython }
    $launcher = Get-Command py.exe -ErrorAction SilentlyContinue
    if ($launcher) {
        foreach ($version in '3.12', '3.11', '3.10') {
            $candidate = & $launcher.Source "-$version" -c 'import sys; print(sys.executable)' 2>$null
            if ($LASTEXITCODE -eq 0 -and $candidate) { return $candidate }
        }
    }
    $pathPython = Get-Command python.exe -ErrorAction SilentlyContinue
    if ($pathPython) {
        & $pathPython.Source -c 'import sys; sys.exit(sys.version_info[:2] not in ((3, 10), (3, 11), (3, 12)))'
        if ($LASTEXITCODE -eq 0) { return $pathPython.Source }
    }
    throw 'Install Python 3.10, 3.11, or 3.12 to use HandTracker.'
}

function Start-Tracker {
    $trackerPython = Find-TrackerPython
    if (-not $TestSim) {
        if (-not (Test-Path -LiteralPath $projectPython -PathType Leaf)) {
            & $trackerPython -m venv $venv
            if ($LASTEXITCODE -ne 0) { throw 'Could not create the HandTracker environment.' }
        }
        $trackerPython = $projectPython
        & $trackerPython -c "import importlib.util, sys; sys.exit(not all(importlib.util.find_spec(m) for m in ('cv2', 'mediapipe')))"
        if ($LASTEXITCODE -ne 0) {
            Write-Host 'Installing MediaPipe and OpenCV for the first run...'
            & $trackerPython -m pip install --disable-pip-version-check -r (Join-Path $PSScriptRoot 'requirements.txt') | Out-Host
            if ($LASTEXITCODE -ne 0) { throw 'Could not install the HandTracker dependencies.' }
        }
    }

    $entry = Join-Path $PSScriptRoot 'hand_tracker.py'
    $trackerArgs = '"' + $entry + '" --parent-pipe'
    if ($TestSim) { $trackerArgs += ' --test-sim' }
    if ($Preview) { $trackerArgs += ' --preview' }
    $info = [System.Diagnostics.ProcessStartInfo]::new($trackerPython, $trackerArgs)
    $info.WorkingDirectory = $project
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    return [System.Diagnostics.Process]::Start($info)
}

$trackerProcess = $null
try {
    if (-not $KeyboardOnly) {
        try { $trackerProcess = Start-Tracker }
        catch { Write-Warning "HandTracker could not start. Keyboard is available. $($_.Exception.Message)" }
    }
    $player = Start-Process -FilePath $game -WorkingDirectory (Split-Path -Parent $game) -WindowStyle Normal -PassThru
    $player.WaitForExit()
    exit $player.ExitCode
}
finally {
    if ($trackerProcess) {
        if (-not $trackerProcess.HasExited) {
            try { $trackerProcess.StandardInput.Close() }
            catch [System.IO.IOException] { }
            if (-not $trackerProcess.WaitForExit(2000)) {
                try { $trackerProcess.Kill() }
                catch [System.InvalidOperationException] { }
                $trackerProcess.WaitForExit()
            }
        }
        $trackerProcess.Dispose()
    }
}

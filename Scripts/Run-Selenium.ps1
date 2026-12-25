#requires -Version 5.1
<#
.SYNOPSIS
    Seeds the Development database, starts the app when needed, and runs the
    real-data Selenium journeys with the E2E gate enabled.

.DESCRIPTION
    The Selenium write journeys create real records through the UI and verify
    them again, while the Reports journey is a read-only page check; all share
    one gate, so this runner needs a live app backed by the Development
    database.

    The script:
      1. builds the solution (unless -SkipBuild),
      2. seeds the database (unless -SkipSeed) with
         `dotnet run --project MyERP.Web -- --seed`,
      3. reuses an app already listening on -BaseUrl, or starts one in the
         background and waits for /Account/Login to answer,
      4. runs the Selenium project with MYERP_E2E=1, MYERP_E2E_WRITES=1,
         MYERP_E2E_BASE_URL and MYERP_E2E_BROWSER set, writing a TRX file
         (the journeys sign in with MYERP_E2E_EMAIL/MYERP_E2E_PASSWORD, or the
         seeded administrator when those are unset),
      5. prints per-class pass/fail/skipped counts from the TRX,
      6. stops only the app it started and restores the caller's environment.

    It fails when any test fails or when any test is skipped, because a skipped
    journey under this script means the gate is misconfigured.

.EXAMPLE
    .\Scripts\Run-Selenium.ps1

.EXAMPLE
    .\Scripts\Run-Selenium.ps1 -Browser edge

.EXAMPLE
    .\Scripts\Run-Selenium.ps1 -SkipBuild -Filter "FullyQualifiedName~PosJourneyTests"

.NOTES
    Writes accumulate in the Development database: unique `E2E <guid>` rows, so
    reruns never collide. Start the app yourself and pass -SkipSeed to reuse it.
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5164",
    [ValidateSet("chrome", "edge")]
    [string]$Browser = "chrome",
    [switch]$SkipBuild,
    [switch]$SkipSeed,
    [string]$Filter
)

$ErrorActionPreference = "Stop"
$script:LastDotNetExitCode = 0

$repoRoot = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repoRoot "MyERP.slnx"
$webProject = Join-Path $repoRoot "MyERP.Web"
$webAssembly = Join-Path $webProject "bin/Debug/net10.0/MyERP.Web.dll"
$testProject = Join-Path $repoRoot "tests/MyERP.SeleniumTests/MyERP.SeleniumTests.csproj"
$trxPath = Join-Path $repoRoot "tests/MyERP.SeleniumTests/TestResults/selenium.trx"
$logPath = Join-Path ([IO.Path]::GetTempPath()) "myerp-e2e-app.log"
$errorLogPath = "$logPath.err"

$BaseUrl = $BaseUrl.TrimEnd('/')

# Windows PowerShell turns a native tool's stderr (xUnit prints [FAIL] there)
# into a terminating error under $ErrorActionPreference = "Stop". Run every
# `dotnet` call with stderr tolerated and inspect $LASTEXITCODE instead.
function Invoke-DotNet {
    param([string[]]$Arguments)

    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = "Continue"

    try {
        & dotnet @Arguments
        $script:LastDotNetExitCode = $LASTEXITCODE
    }
    finally {
        $ErrorActionPreference = $previousPreference
    }
}

function Test-AppReady {
    try {
        $request = @{
            Uri                = "$BaseUrl/Account/Login"
            UseBasicParsing    = $true
            TimeoutSec         = 5
            MaximumRedirection = 5
        }

        # PowerShell 6+ can ignore the local ASP.NET development certificate.
        if ($PSVersionTable.PSVersion.Major -ge 6) {
            $request.SkipCertificateCheck = $true
        }

        $response = Invoke-WebRequest @request
        return $response.StatusCode -eq 200 -and $response.Content -match "Sign in"
    }
    catch {
        return $false
    }
}

function Wait-AppReady([int]$Seconds = 90) {
    $deadline = (Get-Date).AddSeconds($Seconds)

    while ((Get-Date) -lt $deadline) {
        if (Test-AppReady) { return $true }
        Start-Sleep -Milliseconds 750
    }

    return $false
}

function Write-TrxSummary([string]$Path) {
    [xml]$trx = Get-Content -Path $Path -Raw

    $ns = New-Object System.Xml.XmlNamespaceManager($trx.NameTable)
    $ns.AddNamespace("t", "http://microsoft.com/schemas/VisualStudio/TeamTest/2010")

    $classByTest = @{}
    foreach ($unitTest in $trx.SelectNodes("//t:TestDefinitions/t:UnitTest", $ns)) {
        $classByTest[$unitTest.id] = $unitTest.TestMethod.className
    }

    $rows = foreach ($result in $trx.SelectNodes("//t:Results/t:UnitTestResult", $ns)) {
        [pscustomobject]@{
            Class   = $classByTest[$result.testId]
            Outcome = $result.outcome
        }
    }

    $rows | Group-Object Class | ForEach-Object {
        $group = $_
        [pscustomobject]@{
            Class   = $group.Name
            Passed  = @($group.Group | Where-Object { $_.Outcome -eq "Passed" }).Count
            Failed  = @($group.Group | Where-Object { $_.Outcome -eq "Failed" }).Count
            Skipped = @($group.Group | Where-Object { $_.Outcome -eq "NotExecuted" }).Count
        }
    } | Format-Table -AutoSize | Out-String | Write-Host
}

$previousEnvironment = @{}
foreach ($name in "MYERP_E2E", "MYERP_E2E_WRITES", "MYERP_E2E_BASE_URL", "MYERP_E2E_BROWSER") {
    $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, "Process")
}

$startedApp = $null
$exitCode = 0

try {
    if (-not $SkipBuild) {
        Write-Host "==> Building $solution" -ForegroundColor Cyan
        Invoke-DotNet @("build", $solution, "-v", "q", "-nologo")
        if ($script:LastDotNetExitCode -ne 0) { throw "Build failed." }
    }

    if (-not $SkipSeed) {
        Write-Host "==> Seeding the Development database" -ForegroundColor Cyan
        Invoke-DotNet @("run", "--project", $webProject, "--no-build", "--", "--seed")
        if ($script:LastDotNetExitCode -ne 0) {
            throw "Seeding failed. Check ConnectionStrings:DefaultConnection in MyERP.Web user secrets."
        }
    }

    if (Test-AppReady) {
        Write-Host "==> Reusing the app already listening on $BaseUrl" -ForegroundColor Yellow
        Write-Host "    Restart it if you changed app code since it was started." -ForegroundColor Yellow
    }
    else {
        if (-not (Test-Path $webAssembly)) {
            throw "Missing $webAssembly. Run without -SkipBuild first."
        }

        Write-Host "==> Starting MyERP.Web on $BaseUrl" -ForegroundColor Cyan

        $oldEnvironment = $env:ASPNETCORE_ENVIRONMENT
        $oldUrls = $env:ASPNETCORE_URLS

        $env:ASPNETCORE_ENVIRONMENT = "Development"
        $env:ASPNETCORE_URLS = $BaseUrl

        try {
            $startedApp = Start-Process -FilePath "dotnet" `
                -ArgumentList "`"$webAssembly`"" `
                -WorkingDirectory $webProject `
                -PassThru `
                -WindowStyle Hidden `
                -RedirectStandardOutput $logPath `
                -RedirectStandardError $errorLogPath
        }
        finally {
            $env:ASPNETCORE_ENVIRONMENT = $oldEnvironment
            $env:ASPNETCORE_URLS = $oldUrls
        }

        if (-not (Wait-AppReady 90)) {
            Write-Host "==> The app did not become ready. Latest log lines:" -ForegroundColor Red
            if (Test-Path $logPath) { Get-Content $logPath -Tail 30 }
            if (Test-Path $errorLogPath) { Get-Content $errorLogPath -Tail 30 }
            throw "The app did not start on $BaseUrl."
        }
    }

    $env:MYERP_E2E = "1"
    $env:MYERP_E2E_WRITES = "1"
    $env:MYERP_E2E_BASE_URL = $BaseUrl
    $env:MYERP_E2E_BROWSER = $Browser

    Remove-Item $trxPath -ErrorAction SilentlyContinue

    Write-Host "==> Running real-data browser journeys ($Browser) against $BaseUrl" -ForegroundColor Cyan

    $testArguments = @(
        "test", $testProject,
        "--logger", "trx;LogFileName=selenium.trx",
        "--logger", "console;verbosity=normal"
    )
    if ($Filter) { $testArguments += @("--filter", $Filter) }

    Invoke-DotNet $testArguments
    $exitCode = $script:LastDotNetExitCode

    if (-not (Test-Path $trxPath)) {
        Write-Host "==> No TRX was produced at $trxPath" -ForegroundColor Red
        if ($exitCode -eq 0) { $exitCode = 1 }
    }
    else {
        Write-Host ""
        Write-Host "==> Per-class results" -ForegroundColor Cyan
        Write-TrxSummary $trxPath
        Write-Host "    TRX: $trxPath"

        [xml]$trx = Get-Content -Path $trxPath -Raw
        $ns = New-Object System.Xml.XmlNamespaceManager($trx.NameTable)
        $ns.AddNamespace("t", "http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
        $skipped = @($trx.SelectNodes(
            "//t:Results/t:UnitTestResult[@outcome='NotExecuted']", $ns)).Count

        if ($skipped -gt 0) {
            Write-Host "==> $skipped test(s) were skipped." -ForegroundColor Red
            Write-Host "    A skipped journey under this runner means the E2E gate is misconfigured." -ForegroundColor Red
            $exitCode = 1
        }
    }
}
catch {
    Write-Host "==> $($_.Exception.Message)" -ForegroundColor Red
    $exitCode = 1
}
finally {
    foreach ($name in $previousEnvironment.Keys) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], "Process")
    }

    if ($startedApp -and -not $startedApp.HasExited) {
        Write-Host "==> Stopping the app this script started" -ForegroundColor Cyan
        Stop-Process -Id $startedApp.Id -Force -ErrorAction SilentlyContinue
    }
}

exit $exitCode

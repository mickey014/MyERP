#requires -Version 5.1
<#
.SYNOPSIS
    Read-only smoke check for MyERP Phase 1-12 routes.

.DESCRIPTION
    Builds the solution (unless -SkipBuild is set), signs in as the seeded
    administrator, then checks that the important GET routes respond with
    HTTP 200 and the expected page marker.

    The app must already be running and seeded. Start it in another terminal:
        dotnet run --project MyERP.Web

.EXAMPLE
    .\Scripts\Smoke-Test.ps1

.EXAMPLE
    .\Scripts\Smoke-Test.ps1 -BaseUrl https://localhost:7025 -SkipBuild

.NOTES
    Writes (create/edit/deactivate/adjust) are covered manually in
    docs/SMOKE-TESTS.md because they need antiforgery tokens and form input.
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = "http://localhost:5164",
    [switch]$SkipBuild,
    [string]$Email = "admin@businesserp.local",
    [string]$Password = "Admin#12345"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $repoRoot "MyERP.slnx"

if (-not $SkipBuild) {
    Write-Host "==> Building $solution" -ForegroundColor Cyan

    & dotnet build $solution
    if ($LASTEXITCODE -ne 0) {
        Write-Host "BUILD FAILED - smoke test stopped." -ForegroundColor Red
        exit 1
    }
}

$checks = @(
    @{ Name = "Home -> Modules";          Path = "/";                 Contains = "Select a module to continue." },
    @{ Name = "Modules launcher";         Path = "/Modules";          Contains = "Select a module to continue." },
    @{ Name = "Admin users";              Path = "/Admin/Users";      Contains = "Who can sign in" },
    @{ Name = "Admin user create form";   Path = "/Admin/Users/Create"; Contains = "Give someone access" },
    @{ Name = "Admin audit log";          Path = "/Admin/AuditLog"; Contains = "Who changed what" },
    @{ Name = "Change password form";     Path = "/Account/ChangePassword"; Contains = "Change password" },
    @{ Name = "Reports overview";         Path = "/Reports";          Contains = "How the business is doing." },
    @{ Name = "Reports sales";            Path = "/Reports/Sales";    Contains = "Sales report" },
    @{ Name = "Reports inventory";        Path = "/Reports/Inventory"; Contains = "Inventory report" },
    @{ Name = "Reports pipeline";         Path = "/Reports/Pipeline"; Contains = "Pipeline report" },
    @{ Name = "Reports customers";        Path = "/Reports/Customers"; Contains = "Customers report" },
    @{ Name = "POS dashboard";            Path = "/POS";              Contains = "POS Dashboard" },
    @{ Name = "CRM dashboard";            Path = "/CRM";              Contains = "CRM Dashboard" },
    @{ Name = "POS categories";           Path = "/POS/Categories";   Contains = "Add Category" },
    @{ Name = "POS products";             Path = "/POS/Products";     Contains = "Add Product" },
    @{ Name = "POS inventory";            Path = "/POS/Inventory";    Contains = "Current stock on hand" },
    @{ Name = "POS terminal";              Path = "/POS/Terminal";     Contains = "Current Sale" },
    @{ Name = "POS sales";                 Path = "/POS/Sales";        Contains = "Every transaction rung up at the Terminal." },
    @{ Name = "POS payments";              Path = "/POS/Payments";     Contains = "Every payment recorded against a sale, across all methods." },
    @{ Name = "POS returns";               Path = "/POS/Returns";      Contains = "Look up a sale by invoice number to process a return." },
    @{ Name = "CRM customers";            Path = "/CRM/Customers";   Contains = "Add Customer" },
    @{ Name = "CRM leads";                Path = "/CRM/Leads";        Contains = "Add Lead" },
    @{ Name = "CRM opportunities";         Path = "/CRM/Opportunities"; Contains = "Add Opportunity" },
    @{ Name = "CRM activities"; Path = "/CRM/Activities"; Contains = "Log Activity" },
    @{ Name = "CRM follow-ups"; Path = "/CRM/FollowUps";  Contains = "Schedule Follow-up" }
)

$failures = 0
$passed = 0
$script:webSession = New-Object Microsoft.PowerShell.Commands.WebRequestSession

function New-RequestParameters([string]$Uri, [int]$TimeoutSec = 30) {
    $request = @{
        Uri                = $Uri
        UseBasicParsing    = $true
        MaximumRedirection = 5
        TimeoutSec         = $TimeoutSec
        WebSession         = $script:webSession
    }

    # PowerShell 6+ can ignore the local ASP.NET development certificate.
    if ($PSVersionTable.PSVersion.Major -ge 6) {
        $request.SkipCertificateCheck = $true
    }

    return $request
}

function Connect-App {
    Write-Host "==> Signing in as $Email" -ForegroundColor Cyan

    try {
        $loginParams = New-RequestParameters "$BaseUrl/Account/Login"
        $loginPage = Invoke-WebRequest @loginParams
    }
    catch {
        Write-Host "FAIL  Sign in - $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }

    $tokenMatch = [regex]::Match(
        $loginPage.Content,
        '<input[^>]*name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    if (-not $tokenMatch.Success) {
        Write-Host "FAIL  Sign in - antiforgery token not found on the login page." -ForegroundColor Red
        exit 1
    }

    $body = @{
        Email                       = $Email
        Password                    = $Password
        RememberMe                  = "false"
        ReturnUrl                   = ""
        __RequestVerificationToken  = $tokenMatch.Groups[1].Value
    }
    $post = New-RequestParameters "$BaseUrl/Account/Login"
    $post.Method = "Post"
    $post.Body = $body

    try {
        $response = Invoke-WebRequest @post
    }
    catch {
        Write-Host "FAIL  Sign in - $($_.Exception.Message)" -ForegroundColor Red
        exit 1
    }

    if ($response.StatusCode -ne 200 -or $response.Content -notmatch [regex]::Escape("Select a module to continue.")) {
        Write-Host "FAIL  Sign in - the app did not reach /Modules after login." -ForegroundColor Red
        exit 1
    }

    Write-Host "PASS  Sign in" -ForegroundColor Green
    Write-Host ""
}

function Test-Route([string]$Name, [string]$Path, [string]$Contains) {
    $url = "$BaseUrl$Path"

    try {
        $request = New-RequestParameters $url
        $response = Invoke-WebRequest @request
        $ok = $response.StatusCode -eq 200

        if ($ok -and $Contains) {
            $ok = $response.Content -match [regex]::Escape($Contains)
        }

        if ($ok) {
            $script:passed++
            Write-Host ("PASS  {0,-38} {1}" -f $Name, $Path) -ForegroundColor Green
        }
        else {
            $script:failures++
            $reason = if ($response.StatusCode -ne 200) {
                "HTTP $($response.StatusCode)"
            } else {
                "page marker not found: $Contains"
            }
            Write-Host ("FAIL  {0,-38} {1} - {2}" -f $Name, $Path, $reason) -ForegroundColor Red
        }

        return $response
    }
    catch {
        $script:failures++
        Write-Host ("FAIL  {0,-38} {1} - {2}" -f $Name, $Path, $_.Exception.Message) -ForegroundColor Red
        return $null
    }
}

Write-Host "==> Checking $BaseUrl" -ForegroundColor Cyan
Write-Host ""

Connect-App

foreach ($check in $checks) {
    $null = Test-Route -Name $check.Name -Path $check.Path -Contains $check.Contains
}

# --- Form pages, discovered from the list pages (ids are database-dependent) ---

$productsPage = Test-Route -Name "POS products list (for edit link)" -Path "/POS/Products" -Contains "Add Product"
if ($productsPage) {
    $editMatch = [regex]::Match($productsPage.Content, '/POS/Products/Edit/(\d+)')
    if ($editMatch.Success) {
        $null = Test-Route -Name "POS product edit form" -Path "/POS/Products/Edit/$($editMatch.Groups[1].Value)" -Contains "Save changes"
    }
}

$null = Test-Route -Name "POS product create form" -Path "/POS/Products/Create" -Contains "Create product"

$salesPage = Test-Route -Name "POS sales list (for details link)" -Path "/POS/Sales" -Contains "Every transaction rung up at the Terminal."
if ($salesPage) {
    $saleMatch = [regex]::Match($salesPage.Content, '/POS/Sales/Details/(\d+)')
    if ($saleMatch.Success) {
        $null = Test-Route -Name "POS sale details" -Path "/POS/Sales/Details/$($saleMatch.Groups[1].Value)" -Contains "Totals"
    }
}

$inventoryPage = Test-Route -Name "POS inventory list (for adjust link)" -Path "/POS/Inventory" -Contains "Current stock on hand"
if ($inventoryPage) {
    $adjustMatch = [regex]::Match($inventoryPage.Content, '/POS/Inventory/Adjust/(\d+)')
    if ($adjustMatch.Success) {
        $null = Test-Route -Name "POS stock adjust form" -Path "/POS/Inventory/Adjust/$($adjustMatch.Groups[1].Value)" -Contains "Apply adjustment"
    }
}

$customersPage = Test-Route -Name "CRM customers list (for profile link)" -Path "/CRM/Customers" -Contains "Add Customer"
if ($customersPage) {
    $profileMatch = [regex]::Match($customersPage.Content, '/CRM/Customers/Details/(\d+)')
    if ($profileMatch.Success) {
        $null = Test-Route -Name "CRM customer profile" -Path "/CRM/Customers/Details/$($profileMatch.Groups[1].Value)" -Contains "Add Note"
    }
}

$null = Test-Route -Name "CRM customer create form" -Path "/CRM/Customers/Create" -Contains "Create customer"

$leadsPage = Test-Route -Name "CRM leads list (for edit link)" -Path "/CRM/Leads" -Contains "Add Lead"
if ($leadsPage) {
    $leadMatch = [regex]::Match($leadsPage.Content, '/CRM/Leads/Edit/(\d+)')
    if ($leadMatch.Success) {
        $null = Test-Route -Name "CRM lead edit form" -Path "/CRM/Leads/Edit/$($leadMatch.Groups[1].Value)" -Contains "Save changes"
    }
}

$null = Test-Route -Name "CRM lead create form" -Path "/CRM/Leads/Create" -Contains "Lead name"

$opportunitiesPage = Test-Route -Name "CRM opportunities board (for edit link)" -Path "/CRM/Opportunities" -Contains "Add Opportunity"
if ($opportunitiesPage) {
    $opportunityMatch = [regex]::Match($opportunitiesPage.Content, '/CRM/Opportunities/Edit/(\d+)')
    if ($opportunityMatch.Success) {
        $null = Test-Route -Name "CRM opportunity edit form" -Path "/CRM/Opportunities/Edit/$($opportunityMatch.Groups[1].Value)" -Contains "Save changes"
    }
}

$null = Test-Route -Name "CRM opportunity create form" -Path "/CRM/Opportunities/Create" -Contains "Add opportunity"

$activitiesPage = Test-Route -Name "CRM activities list (for edit link)" -Path "/CRM/Activities" -Contains "Log Activity"
if ($activitiesPage) {
    $activityMatch = [regex]::Match($activitiesPage.Content, '/CRM/Activities/Edit/(\d+)')
    if ($activityMatch.Success) {
        $null = Test-Route -Name "CRM activity edit form" -Path "/CRM/Activities/Edit/$($activityMatch.Groups[1].Value)" -Contains "Save changes"
    }
}

$null = Test-Route -Name "CRM activity create form" -Path "/CRM/Activities/Create" -Contains "Log Activity"

$followUpsPage = Test-Route -Name "CRM follow-ups list (for edit link)" -Path "/CRM/FollowUps" -Contains "Schedule Follow-up"
if ($followUpsPage) {
    $followUpMatch = [regex]::Match($followUpsPage.Content, '/CRM/FollowUps/Edit/(\d+)')
    if ($followUpMatch.Success) {
        $null = Test-Route -Name "CRM follow-up edit form" -Path "/CRM/FollowUps/Edit/$($followUpMatch.Groups[1].Value)" -Contains "Save changes"
    }
}

$null = Test-Route -Name "CRM follow-up create form" -Path "/CRM/FollowUps/Create" -Contains "Schedule Follow-up"

Write-Host ""
Write-Host ("Result: {0} passed, {1} failed." -f $passed, $failures) -ForegroundColor Cyan
Write-Host "Manual write tests: docs/SMOKE-TESTS.md" -ForegroundColor DarkGray

if ($failures -gt 0) {
    exit 1
}

exit 0

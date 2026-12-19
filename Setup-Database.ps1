# Local development only. Back up both databases; do not delete them.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" } }
$previous = $env:SeedSettings__Enabled
try {
    $env:SeedSettings__Enabled = 'false'
    Run-Dotnet restore
    Run-Dotnet tool restore
    Run-Dotnet build --no-restore
    Run-Dotnet ef migrations list --context AppDbContext --project LabSphere.Infrastructure --startup-project LabSphere.Web -- --environment Development
    Run-Dotnet ef migrations list --context AppIdentityDbContext --project LabSphere.Infrastructure --startup-project LabSphere.Web -- --environment Development
    $ready = Read-Host 'Have you verified both database migration histories match the supplied files, and backed up both databases? Enter YES'
    if ($ready -cne 'YES') { Write-Host 'No schema changes made.'; exit 0 }
    Run-Dotnet ef database update --context AppDbContext --project LabSphere.Infrastructure --startup-project LabSphere.Web -- --environment Development
    Run-Dotnet ef database update --context AppIdentityDbContext --project LabSphere.Infrastructure --startup-project LabSphere.Web -- --environment Development
    Run-Dotnet test
} finally { $env:SeedSettings__Enabled = $previous }

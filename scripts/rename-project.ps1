# rename-project.ps1
param (
    [Parameter(Mandatory=$true)]
    [string]$NewName
)

$OldName = "CompanyTemplate"
Write-Host "Renaming project from $OldName to $NewName..." -ForegroundColor Cyan

# Ensure we are in the correct root directory
$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$rootDir = (Get-Item $scriptPath).Parent.FullName
Set-Location $rootDir

# 1. Update text content inside all source files
$TextExtensions = @("*.cs", "*.csproj", "*.sln", "*.slnx", "*.json", "*.html", "*.ts", "*.tsx", "*.css", "*.ps1")
$FilesToEdit = Get-ChildItem -Path . -Recurse -Include $TextExtensions -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notlike "*\bin\*" -and $_.FullName -notlike "*\obj\*" -and $_.FullName -notlike "*\node_modules\*" -and $_.FullName -notlike "*\.git\*" -and $_.FullName -notlike "*\.vs\*" }

foreach ($file in $FilesToEdit) {
    $content = Get-Content -Raw -Path $file.FullName -ErrorAction SilentlyContinue
    if ($content -match $OldName) {
        Write-Host "Replacing contents in: $($file.FullName)"
        $content = $content -replace $OldName, $NewName
        Set-Content -Path $file.FullName -Value $content
    }
}

# 2. Rename directories containing the old name (depth-first to prevent losing parent paths)
$DirsToRename = Get-ChildItem -Path . -Directory -Recurse -Filter "*$OldName*" -ErrorAction SilentlyContinue | 
                Sort-Object @{Expression={$_.FullName.Length}; Descending=$true}

foreach ($dir in $DirsToRename) {
    $parent = Split-Path -Parent $dir.FullName
    $newNameDir = $dir.Name -replace $OldName, $NewName
    $targetPath = Join-Path $parent $newNameDir
    Write-Host "Renaming folder: $($dir.FullName) -> $targetPath"
    Rename-Item -Path $dir.FullName -NewName $newNameDir
}

# 3. Rename files containing the old name
$FilesToRename = Get-ChildItem -Path . -File -Recurse -Filter "*$OldName*" -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notlike "*\node_modules\*" }

foreach ($file in $FilesToRename) {
    $newNameFile = $file.Name -replace $OldName, $NewName
    Write-Host "Renaming file: $($file.FullName) -> $newNameFile"
    Rename-Item -Path $file.FullName -NewName $newNameFile
}

Write-Host "Rename completed successfully! Please run 'dotnet build' to verify namespaces." -ForegroundColor Green

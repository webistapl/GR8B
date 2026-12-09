# Automatyczna nazwa migracji: "Mig_YYYYMMDD_HHmm"
$timestamp = Get-Date -Format "yyyyMMdd_HHmm"
$MigrationName = "Mig_$timestamp"

# Konfiguracja projektu
$project = "GR8B"
$startupProject = "GR8B"
$context = "AppDbContext"

Write-Host ">>> Automatyczna nazwa migracji: '$MigrationName'"

Write-Host ">>> Próba usunięcia ostatniej migracji (jeśli nie została zastosowana)..."

try {
    Remove-Migration -Project $project -StartupProject $startupProject -Context $context -Force
    Write-Host "✔️ Usunięto ostatnią migrację."
}
catch {
    Write-Host "ℹ️ Nie można usunąć migracji (być może została już zastosowana lub nie istnieje)."
}

Write-Host ">>> Tworzenie nowej migracji: '$MigrationName'..."
try {
    Add-Migration $MigrationName -Project $project -StartupProject $startupProject -Context $context
    Write-Host "✔️ Migracja '$MigrationName' utworzona."
}
catch {
    Write-Host "❌ Błąd przy tworzeniu migracji: $($_.Exception.Message)"
    exit 1
}

Write-Host ">>> Aktualizacja bazy danych..."
try {
    Update-Database -Project $project -StartupProject $startupProject -Context $context
    Write-Host "✅ Baza danych zaktualizowana."
}
catch {
    Write-Host "❌ Błąd przy aktualizacji bazy: $($_.Exception.Message)"
    exit 1
}

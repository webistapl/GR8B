param (
    [string]$ModelsPath = "./Models",
    [string]$OutputPath = "./Models/Extensions",
    [string]$Namespace = "Gr8B.Models"
)

if (!(Test-Path $OutputPath)) {
    New-Item -ItemType Directory -Path $OutputPath | Out-Null
}

$files = Get-ChildItem -Path $ModelsPath -Filter *.cs -Recurse

foreach ($file in $files) {
    $lines = Get-Content $file.FullName
    $classLine = $lines | Where-Object { $_ -match 'public partial class (\w+)' }

    if ($classLine) {
        $className = [regex]::Match($classLine, 'class (\w+)').Groups[1].Value
        $extFile = Join-Path $OutputPath "$className.Extensions.cs"

        if (-not (Test-Path $extFile)) {
            Write-Host "▶️ Generating extension for class '$className'..."

            @"
using Gr8B.Infrastructure.Attributes;

namespace $Namespace;

public partial class $className
{
    [EntityAppField]
    public string? AppNote { get; set; }
}
"@ | Out-File -Encoding UTF8 $extFile
        } else {
            Write-Host "⚠️  Skipping '$className' - extension already exists."
        }
    }
}



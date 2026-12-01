$ErrorActionPreference = "Stop"

Write-Host "Сборка решения..."
dotnet build Lab5_HttpMicroservices.sln -c Release

$procs = @()
try {
    $procs += Start-Process dotnet -ArgumentList "run --no-build -c Release --project MasterProgulov.HistoryService --urls http://localhost:5100" -PassThru

    $teachers = @(
        @{ Subject = "Calculus"; Port = 5101 },
        @{ Subject = "LinearAlgebra"; Port = 5102 },
        @{ Subject = "DiscreteMath"; Port = 5103 },
        @{ Subject = "Programming"; Port = 5104 },
        @{ Subject = "Physics"; Port = 5105 },
        @{ Subject = "English"; Port = 5106 }
    )

    foreach ($t in $teachers) {
        $env:Teacher__Subject = $t.Subject
        $env:Teacher__HistoryServiceUrl = "http://localhost:5100"
        $procs += Start-Process dotnet -ArgumentList "run --no-build -c Release --project MasterProgulov.TeacherService --urls http://localhost:$($t.Port)" -PassThru
    }

    Start-Sleep -Seconds 3
    Write-Host "Запуск консольного клиента студента..."
    dotnet run --no-build -c Release --project MasterProgulov.StudentClient
}
finally {
    Write-Host "Остановка всех сервисов..."
    foreach ($p in $procs) {
        if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force }
    }
}

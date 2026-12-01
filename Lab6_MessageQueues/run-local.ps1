$ErrorActionPreference = "Stop"

Write-Host "Убедитесь, что RabbitMQ запущен на localhost:5672 (например: docker compose up -d rabbitmq)"
Write-Host "Сборка решения..."
dotnet build Lab6_MessageQueues.sln -c Release

$procs = @()
try {
    $procs += Start-Process dotnet -ArgumentList "run --no-build -c Release --project MasterProgulov.HistoryService --urls http://localhost:5200" -PassThru

    $teachers = @(
        @{ Subject = "Calculus"; Port = 5201 },
        @{ Subject = "LinearAlgebra"; Port = 5202 },
        @{ Subject = "DiscreteMath"; Port = 5203 },
        @{ Subject = "Programming"; Port = 5204 },
        @{ Subject = "Physics"; Port = 5205 },
        @{ Subject = "English"; Port = 5206 }
    )

    foreach ($t in $teachers) {
        $env:Teacher__Subject = $t.Subject
        $env:Teacher__HistoryServiceUrl = "http://localhost:5200"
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

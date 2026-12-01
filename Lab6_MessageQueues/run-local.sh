#!/usr/bin/env bash
set -euo pipefail

echo "Убедитесь, что RabbitMQ запущен локально на localhost:5672 (например: docker compose up -d rabbitmq)"
echo "Сборка решения..."
dotnet build Lab6_MessageQueues.sln -c Release

PIDS=()
cleanup() {
  echo "Остановка всех сервисов..."
  for pid in "${PIDS[@]}"; do
    kill "$pid" 2>/dev/null || true
  done
}
trap cleanup EXIT

dotnet run --no-build -c Release --project MasterProgulov.HistoryService --urls http://localhost:5200 &
PIDS+=($!)

SUBJECTS=("Calculus:5201" "LinearAlgebra:5202" "DiscreteMath:5203" "Programming:5204" "Physics:5205" "English:5206")
for entry in "${SUBJECTS[@]}"; do
  SUBJECT="${entry%%:*}"
  PORT="${entry##*:}"
  Teacher__Subject="$SUBJECT" Teacher__HistoryServiceUrl="http://localhost:5200"     dotnet run --no-build -c Release --project MasterProgulov.TeacherService --urls "http://localhost:$PORT" &
  PIDS+=($!)
done

sleep 3
echo "Запуск консольного клиента студента..."
dotnet run --no-build -c Release --project MasterProgulov.StudentClient

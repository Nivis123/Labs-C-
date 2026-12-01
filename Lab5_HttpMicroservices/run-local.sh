#!/usr/bin/env bash
set -euo pipefail

echo "Сборка решения..."
dotnet build Lab5_HttpMicroservices.sln -c Release

PIDS=()
cleanup() {
  echo "Остановка всех сервисов..."
  for pid in "${PIDS[@]}"; do
    kill "$pid" 2>/dev/null || true
  done
}
trap cleanup EXIT

dotnet run --no-build -c Release --project MasterProgulov.HistoryService --urls http://localhost:5100 &
PIDS+=($!)

SUBJECTS=("Calculus:5101" "LinearAlgebra:5102" "DiscreteMath:5103" "Programming:5104" "Physics:5105" "English:5106")
for entry in "${SUBJECTS[@]}"; do
  SUBJECT="${entry%%:*}"
  PORT="${entry##*:}"
  Teacher__Subject="$SUBJECT" Teacher__HistoryServiceUrl="http://localhost:5100"     dotnet run --no-build -c Release --project MasterProgulov.TeacherService --urls "http://localhost:$PORT" &
  PIDS+=($!)
done

sleep 3
echo "Запуск консольного клиента студента..."
dotnet run --no-build -c Release --project MasterProgulov.StudentClient

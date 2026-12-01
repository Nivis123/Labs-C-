FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MasterProgulov.Core/MasterProgulov.Core.csproj MasterProgulov.Core/
COPY MasterProgulov.Contracts/MasterProgulov.Contracts.csproj MasterProgulov.Contracts/
COPY MasterProgulov.Messaging/MasterProgulov.Messaging.csproj MasterProgulov.Messaging/
COPY MasterProgulov.HistoryService/MasterProgulov.HistoryService.csproj MasterProgulov.HistoryService/
RUN dotnet restore MasterProgulov.HistoryService/MasterProgulov.HistoryService.csproj

COPY MasterProgulov.Core/ MasterProgulov.Core/
COPY MasterProgulov.Contracts/ MasterProgulov.Contracts/
COPY MasterProgulov.Messaging/ MasterProgulov.Messaging/
COPY MasterProgulov.HistoryService/ MasterProgulov.HistoryService/
RUN dotnet publish MasterProgulov.HistoryService/MasterProgulov.HistoryService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MasterProgulov.HistoryService.dll"]

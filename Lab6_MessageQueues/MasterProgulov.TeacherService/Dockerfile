FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY MasterProgulov.Core/MasterProgulov.Core.csproj MasterProgulov.Core/
COPY MasterProgulov.Contracts/MasterProgulov.Contracts.csproj MasterProgulov.Contracts/
COPY MasterProgulov.Messaging/MasterProgulov.Messaging.csproj MasterProgulov.Messaging/
COPY MasterProgulov.TeacherService/MasterProgulov.TeacherService.csproj MasterProgulov.TeacherService/
RUN dotnet restore MasterProgulov.TeacherService/MasterProgulov.TeacherService.csproj

COPY MasterProgulov.Core/ MasterProgulov.Core/
COPY MasterProgulov.Contracts/ MasterProgulov.Contracts/
COPY MasterProgulov.Messaging/ MasterProgulov.Messaging/
COPY MasterProgulov.TeacherService/ MasterProgulov.TeacherService/
RUN dotnet publish MasterProgulov.TeacherService/MasterProgulov.TeacherService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MasterProgulov.TeacherService.dll"]

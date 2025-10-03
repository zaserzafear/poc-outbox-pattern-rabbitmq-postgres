# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS base
USER $APP_UID
WORKDIR /app


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Packages.props", "."]
COPY ["Directory.Build.props", "."]
COPY ["Unjai.WorkerService.Outbox/Unjai.WorkerService.Outbox.csproj", "Unjai.WorkerService.Outbox/"]
COPY ["Unjai.Application/Unjai.Application.csproj", "Unjai.Application/"]
COPY ["Unjai.Contracts/Unjai.Contracts.csproj", "Unjai.Contracts/"]
COPY ["Unjai.Domain/Unjai.Domain.csproj", "Unjai.Domain/"]
COPY ["Unjai.Infrastructure/Unjai.Infrastructure.csproj", "Unjai.Infrastructure/"]
COPY ["Unjai.Platform.ServiceDefaults/Unjai.Platform.ServiceDefaults.csproj", "Unjai.Platform.ServiceDefaults/"]
RUN dotnet restore "./Unjai.WorkerService.Outbox/Unjai.WorkerService.Outbox.csproj"
COPY . .
WORKDIR "/src/Unjai.WorkerService.Outbox"
RUN dotnet build "./Unjai.WorkerService.Outbox.csproj" -c $BUILD_CONFIGURATION -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Unjai.WorkerService.Outbox.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Unjai.WorkerService.Outbox.dll"]
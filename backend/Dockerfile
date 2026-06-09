# Base runtime image for ASP.NET Core 9
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

# SDK build image
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy project files and restore dependencies
COPY ["HTruyen.Api/HTruyen.Api.csproj", "HTruyen.Api/"]
COPY ["HTruyen.Application/HTruyen.Application.csproj", "HTruyen.Application/"]
COPY ["HTruyen.Domain/HTruyen.Domain.csproj", "HTruyen.Domain/"]
COPY ["HTruyen.Infrastructure/HTruyen.Infrastructure.csproj", "HTruyen.Infrastructure/"]
RUN dotnet restore "HTruyen.Api/HTruyen.Api.csproj"

# Copy the remaining source files
COPY . .
WORKDIR "/src/HTruyen.Api"
RUN dotnet build "HTruyen.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Publish stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "HTruyen.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Final runtime image
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HTruyen.Api.dll"]

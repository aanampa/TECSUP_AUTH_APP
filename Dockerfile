# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj and restore dependencies
COPY ["AuthProject/AuthProject.csproj", "AuthProject/"]
RUN dotnet restore "AuthProject/AuthProject.csproj"

# Copy everything else and build
COPY AuthProject/. AuthProject/
WORKDIR "/src/AuthProject"
RUN dotnet build "AuthProject.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "AuthProject.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "AuthProject.dll"]

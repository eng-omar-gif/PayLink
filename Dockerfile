
# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /src

# Copy the solution and all project files
COPY . .

# Restore NuGet dependencies
RUN dotnet restore PayLink.sln

# Publish the API
RUN dotnet publish PayLink/PayLink.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore


# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app

# Copy published application from build stage
COPY --from=build /app/publish .

# Configure ASP.NET Core
ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "PayLink.Api.dll"]

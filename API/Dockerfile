# # Stage 1: Build
# FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
# WORKDIR /src

# COPY *.csproj ./
# RUN dotnet restore

# # ✅ Explicitly copy appsettings.json
# COPY appsettings.json ./appsettings.json

# # Copy the remaining source code
# COPY . ./

# RUN dotnet publish -c Release -o /app/publish

# # Stage 2: Runtime
# FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
# WORKDIR /app
# COPY --from=build /app/publish .

# EXPOSE 80
# ENTRYPOINT ["dotnet", "API.dll"]

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy the project file and restore dependencies
COPY API.csproj ./
RUN dotnet restore

# Copy everything else including appsettings.json
COPY . ./

# Publish the project
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Copy published files
COPY --from=build /app/publish .

EXPOSE 80
ENTRYPOINT ["dotnet", "API.dll"]

# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY CustomerOrderApi/CustomerOrderApi.csproj CustomerOrderApi/
RUN dotnet restore CustomerOrderApi/CustomerOrderApi.csproj
COPY . .
WORKDIR /src/CustomerOrderApi
RUN dotnet publish -c Release -o /app/publish --no-restore

# Этап запуска
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CustomerOrderApi.dll"]
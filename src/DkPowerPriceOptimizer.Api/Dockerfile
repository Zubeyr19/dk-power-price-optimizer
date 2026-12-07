# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY DkPowerPriceOptimizer.Api.csproj ./
RUN dotnet restore DkPowerPriceOptimizer.Api.csproj

COPY . ./
RUN dotnet publish DkPowerPriceOptimizer.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "DkPowerPriceOptimizer.Api.dll"]

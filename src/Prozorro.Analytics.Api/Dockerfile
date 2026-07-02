FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/Prozorro.Analytics.Api/Prozorro.Analytics.Api.csproj src/Prozorro.Analytics.Api/
RUN dotnet restore src/Prozorro.Analytics.Api/Prozorro.Analytics.Api.csproj

COPY src/Prozorro.Analytics.Api/ src/Prozorro.Analytics.Api/
RUN dotnet publish src/Prozorro.Analytics.Api/Prozorro.Analytics.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Prozorro.Analytics.Api.dll"]

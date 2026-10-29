FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Geimingas.slnx ./
COPY src/Geimingas.Api/Geimingas.Api.csproj src/Geimingas.Api/
COPY src/Geimingas.Client/Geimingas.Client.csproj src/Geimingas.Client/
COPY src/Geimingas.Contracts/Geimingas.Contracts.csproj src/Geimingas.Contracts/
RUN dotnet restore src/Geimingas.Api/Geimingas.Api.csproj
COPY src/ src/
RUN dotnet publish src/Geimingas.Api/Geimingas.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Geimingas.Api.dll"]

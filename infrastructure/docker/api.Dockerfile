FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY backend/ backend/
RUN dotnet restore backend/PantryPal.API/PantryPal.API.csproj
RUN dotnet publish backend/PantryPal.API/PantryPal.API.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out ./
RUN mkdir /app/keys && chown app:app /app/keys
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
ENTRYPOINT ["dotnet", "PantryPal.API.dll"]

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY VodkaSessionLauncher.Core/VodkaSessionLauncher.Core.csproj VodkaSessionLauncher.Core/
COPY VodkaSessionRelay/VodkaSessionRelay.csproj VodkaSessionRelay/
RUN dotnet restore VodkaSessionRelay/VodkaSessionRelay.csproj

COPY VodkaSessionLauncher.Core/ VodkaSessionLauncher.Core/
COPY VodkaSessionRelay/ VodkaSessionRelay/
RUN dotnet publish VodkaSessionRelay/VodkaSessionRelay.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:10000
ENV PORT=10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "VodkaSessionRelay.dll"]

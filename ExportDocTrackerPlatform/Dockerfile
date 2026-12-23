FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ExportDocTrackerPlatform/ExportDocTrackerPlatform.csproj ExportDocTrackerPlatform/
COPY ExportDocTrackerPlatform.BLL/ExportDocTrackerPlatform.BLL.csproj ExportDocTrackerPlatform.BLL/
COPY ExportDocTrackerPlatform.DAL/ExportDocTrackerPlatform.DAL.csproj ExportDocTrackerPlatform.DAL/
RUN dotnet restore ExportDocTrackerPlatform/ExportDocTrackerPlatform.csproj

COPY . .
WORKDIR /src/ExportDocTrackerPlatform
RUN dotnet publish ExportDocTrackerPlatform.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 libfreetype6 liblept5 libtesseract5 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .
RUN mkdir -p /app/uploads

ENTRYPOINT ["dotnet", "ExportDocTrackerPlatform.dll"]

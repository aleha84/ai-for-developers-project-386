FROM node:26.14.0-alpine AS web

WORKDIR /src/frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build


FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS api

WORKDIR /src
COPY backend/Directory.Build.props backend/
COPY backend/CallCalendar.Api/CallCalendar.Api.csproj backend/CallCalendar.Api/
RUN dotnet restore backend/CallCalendar.Api/CallCalendar.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/CallCalendar.Api/CallCalendar.Api.csproj \
    --configuration Release \
    --output /out \
    --no-restore \
    /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0.4 AS final

WORKDIR /app

COPY --from=api /out ./
COPY --from=web /src/frontend/dist ./wwwroot

ENV ASPNETCORE_ENVIRONMENT=Production
ENV PORT=8080

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "CallCalendar.Api.dll"]

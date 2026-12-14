FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json ./
COPY backend/ backend/
ARG PROJECT
RUN dotnet restore "$PROJECT" --locked-mode -p:WarningsNotAsErrors=NU1903
RUN dotnet publish "$PROJECT" --no-restore --configuration Release --output /out

FROM mcr.microsoft.com/dotnet/aspnet:11.0
ARG INSTALL_FFMPEG=false
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && if [ "$INSTALL_FFMPEG" = true ]; then apt-get install -y --no-install-recommends ffmpeg; fi \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /out/ ./
USER $APP_UID
ENTRYPOINT ["dotnet"]

# ComMP API image. Product-neutral: the container picks its product with COMMP_PRODUCT
# and gets every secret from the environment (deploy/compose.yml). Only the Caddy container
# reaches port 8080, so X-Forwarded-For/Proto from it are trusted. Build from the repo root:
#   docker build -f deploy/api.Dockerfile -t commp-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# .editorconfig carries the analyzer settings (generated migrations are excluded from analysis).
COPY .editorconfig ./
COPY backend/ backend/
RUN dotnet publish backend/src/ComMP.Api/ComMP.Api.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Non-secret product configuration and seed files. Local development files never ship.
COPY deployments/ /app/deployments/
RUN find /app/deployments -name 'appsettings.Development.json' -delete \
    && rm -rf /app/deployments/*/compose \
    && mkdir -p /data/storage && chown -R app:app /data
ENV ASPNETCORE_ENVIRONMENT=Demo \
    ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    COMMP_DEPLOYMENTS_DIR=/app/deployments
USER app
VOLUME /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "ComMP.Api.dll"]

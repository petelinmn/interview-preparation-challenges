# Один Dockerfile на все сервисы: сервис выбирается аргументом SERVICE.
#   docker build --build-arg SERVICE=Catalog -t shop/catalog .
# Контекст сборки - папка dotnet-microservices/ (нужны Directory.Build.props и общая библиотека).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG SERVICE
WORKDIR /src
COPY Directory.Build.props ./
COPY src/Shop.BuildingBlocks/ src/Shop.BuildingBlocks/
COPY src/Shop.${SERVICE}/ src/Shop.${SERVICE}/
# BuildingBlocks не зависит от других сервисов, поэтому достаточно двух проектов.
RUN dotnet publish src/Shop.${SERVICE}/Shop.${SERVICE}.csproj -c Release -o /app --no-self-contained \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS run
ARG SERVICE
WORKDIR /app
COPY --from=build /app .
# Не root: образ aspnet содержит пользователя app.
USER app
ENV ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0 \
    SERVICE_DLL=Shop.${SERVICE}.dll
ENTRYPOINT ["sh", "-c", "exec dotnet $SERVICE_DLL"]

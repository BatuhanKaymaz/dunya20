# 1) ön yüz
FROM node:24-slim AS istemci
WORKDIR /derle/istemci
COPY istemci/package.json istemci/package-lock.json ./
RUN npm ci
COPY istemci/ ./
RUN mkdir -p /derle/src/Dunya20.Web && npm run build

# 2) sunucu
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS sunucu
WORKDIR /derle
COPY Dunya20.sln ./
COPY src/ src/
COPY tests/ tests/
RUN dotnet restore src/Dunya20.Web
COPY --from=istemci /derle/src/Dunya20.Web/wwwroot src/Dunya20.Web/wwwroot
RUN dotnet publish src/Dunya20.Web -c Release -o /yayin --no-restore

# 3) çalışma
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /uygulama
COPY --from=sunucu /yayin ./
ENV ASPNETCORE_ENVIRONMENT=Production
# Render PORT verir; yoksa 8080. Bağlantı dizesi ConnectionStrings__Postgres ortam değişkeninden gelir.
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Dunya20.Web.dll"]

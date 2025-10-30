#!/usr/bin/env bash
set -euo pipefail

# Parâmetros POSICIONAIS obrigatórios
DbHost="${1:?DbHost ausente}"       # Ex: safescribeserver.postgres.database.azure.com
DbPort="${2:?DbPort ausente}"       # Ex: 5432
DbName="${3:?DbName ausente}"       # Ex: safescribe_db
DbUser="${4:?DbUser ausente}"       # Ex: hzlnca@safescribeserver
DbPass="${5:?DbPass ausente}"       # Ex: SenhaTop123455@

# ================================
# Criação das tabelas do SafeScribe.API
# ================================
echo "Criando Script de Banco..."
cat > cria_objetos.sql <<'SQL'
CREATE TABLE IF NOT EXISTS "UserRoles" (
  "Id" SERIAL PRIMARY KEY,
  "RoleName" VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS "Users" (
  "Id" SERIAL PRIMARY KEY,
  "Username" VARCHAR(200) NOT NULL UNIQUE,
  "PasswordHash" VARCHAR(200) NOT NULL,
  "RoleId" INT NOT NULL,
  FOREIGN KEY ("RoleId") REFERENCES "UserRoles"("Id") ON DELETE CASCADE
);

CREATE TABLE IF NOT EXISTS "Notes" (
  "Id" SERIAL PRIMARY KEY,
  "Title" VARCHAR(200) NOT NULL,
  "Content" TEXT NOT NULL,
  "OwnerId" INT NOT NULL,
  FOREIGN KEY ("OwnerId") REFERENCES "Users"("Id") ON DELETE CASCADE
);
SQL

echo "Executando cria_objetos.sql..."
PGPASSWORD="$DbPass" psql \
  -h "$DbHost" \
  -p "$DbPort" \
  -U "$DbUser" \
  -d "$DbName" \
  -f cria_objetos.sql

echo "[OK] Tabelas do SafeScribe.API criadas com sucesso"

# ================================
# Provisionamento da WebApp .NET
# ================================
rg="rg-api-dotnet"
location="brazilsouth"
plan="planApiDotnet"
app="webapp-safescribe"
runtime="dotnet:8"
sku="F1"

echo "Criando Grupo de Recursos..."
az group create --name "$rg" --location "$location" 1>/dev/null

echo "Criando Plano de Serviço..."
az appservice plan create --name "$plan" --resource-group "$rg" --location "$location" --sku "$sku" 1>/dev/null

echo "Criando Serviço de Aplicativo..."
az webapp create --resource-group "$rg" --plan "$plan" --runtime "$runtime" --name "$app" 1>/dev/null

# Configuração de logs
app_logging="$(az webapp log show -g "$rg" -n "$app" --query 'applicationLogs.fileSystem.level' -o tsv 2>/dev/null || true)"
ws_logging="$(az webapp log show -g "$rg" -n "$app" --query 'httpLogs.fileSystem.enabled' -o tsv 2>/dev/null || true)"
det_errors="$(az webapp log show -g "$rg" -n "$app" --query 'detailedErrorMessages.enabled' -o tsv 2>/dev/null || true)"
failed_req="$(az webapp log show -g "$rg" -n "$app" --query 'failedRequestsTracing.enabled' -o tsv 2>/dev/null || true)"

if [ "$app_logging" != "Information" ] || [ "$ws_logging" != "true" ] || [ "$det_errors" != "true" ] || [ "$failed_req" != "true" ]; then
  echo "Habilitando Logs do Serviço de Aplicativo..."
  az webapp log config \
    --resource-group "$rg" \
    --name "$app" \
    --application-logging filesystem \
    --web-server-logging filesystem \
    --level information \
    --detailed-error-messages true \
    --failed-request-tracing true 1>/dev/null
else
  echo "Logs já configurados"
fi

echo "[OK] WebApp e Banco PostgreSQL prontos"
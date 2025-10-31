#!/usr/bin/env bash
set -euo pipefail

# Parâmetros POSICIONAIS obrigatórios
DbHost="${1:?DbHost ausente}"
DbName="${2:?DbName ausente}"
DbUser="${3:?DbUser ausente}"
DbPass="${4:?DbPass ausente}"

# ================================
# Criação das tabelas do SafeScribe.API (SQL Server)
# ================================
echo "Criando Script de Banco..."
cat > cria_objetos.sql <<'SQL'
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Users')
BEGIN
  CREATE TABLE Users (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Username NVARCHAR(200) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role NVARCHAR(100) NOT NULL
  );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Notes')
BEGIN
  CREATE TABLE Notes (
    Id INT PRIMARY KEY IDENTITY(1,1),
    Title NVARCHAR(200) NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    UserId INT NOT NULL FOREIGN KEY REFERENCES Users(Id) ON DELETE CASCADE
  );
END
SQL

echo "Executando cria_objetos.sql..."
sqlcmd -S "$DbHost,1433" -d "$DbName" -U "$DbUser" -P "$DbPass" -i cria_objetos.sql

echo "[OK] Tabelas do SafeScribe.API criadas com sucesso"

# ================================
# Provisionamento da WebApp .NET
# ================================
rg="rg-api-dotnet"
location="brazilsouth"
plan="planApiDotnet"
app="webapp-safescribe"
runtime="dotnet:9"
sku="F1"

echo "Criando Grupo de Recursos..."
az group create --name "$rg" --location "$location" 1>/dev/null

echo "Criando Plano de Serviço..."
az appservice plan create --name "$plan" --resource-group "$rg" --location "$location" --sku "$sku" 1>/dev/null

echo "Criando Serviço de Aplicativo..."
az webapp create --resource-group "$rg" --plan "$plan" --runtime "$runtime" --name "$app" 1>/dev/null

# Configuração de logs
echo "Habilitando Logs do Serviço de Aplicativo..."
az webapp log config \
  --resource-group "$rg" \
  --name "$app" \
  --application-logging filesystem \
  --web-server-logging filesystem \
  --level information \
  --detailed-error-messages true \
  --failed-request-tracing true 1>/dev/null

echo "[OK] WebApp provisionado e tabelas criadas no SQL Server"
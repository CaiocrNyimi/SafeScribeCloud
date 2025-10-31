using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using System.Text;
using SafeScribe.API.Services;
using SafeScribe.API.Middleware;
using SafeScribe.API.DTOs;
using SafeScribe.API.Data;

var builder = WebApplication.CreateBuilder(args);

// Adiciona os serviços de controllers
builder.Services.AddControllers();

// ==============================
// 🔐 JWT via variáveis de ambiente
// ==============================
var jwtKey = builder.Configuration["JWT_KEY"];
var jwtIssuer = builder.Configuration["JWT_ISSUER"];
var jwtAudience = builder.Configuration["JWT_AUDIENCE"];

if (string.IsNullOrEmpty(jwtKey) || string.IsNullOrEmpty(jwtIssuer) || string.IsNullOrEmpty(jwtAudience))
    throw new InvalidOperationException("Variáveis de ambiente JWT não configuradas.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// ==============================
// 🗄️ Banco via variável de ambiente
// ==============================
var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION");

if (string.IsNullOrEmpty(connectionString))
    throw new InvalidOperationException("Variável de ambiente DB_CONNECTION não configurada.");

builder.Services.AddDbContext<SafeScribeDbContext>(options =>
    options.UseSqlServer(connectionString));

// ==============================
// Serviços e Swagger
// ==============================
builder.Services.AddSingleton<ITokenBlacklistService, InMemoryTokenBlacklistService>();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Insira o token JWT no formato: Bearer {seu_token}"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    options.MapType<UserRegisterDto>(() => new OpenApiSchema
    {
        Example = new OpenApiObject
        {
            ["username"] = new OpenApiString("admin_user"),
            ["password"] = new OpenApiString("senhaForte456"),
            ["role"] = new OpenApiString("Admin")
        }
    });

    options.MapType<LoginRequestDto>(() => new OpenApiSchema
    {
        Example = new OpenApiObject
        {
            ["username"] = new OpenApiString("admin_user"),
            ["password"] = new OpenApiString("senhaForte456")
        }
    });

    options.MapType<NoteCreateDto>(() => new OpenApiSchema
    {
        Example = new OpenApiObject
        {
            ["title"] = new OpenApiString("Minha primeira nota"),
            ["content"] = new OpenApiString("Conteúdo secreto da nota.")
        }
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseMiddleware<JwtBlacklistMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();
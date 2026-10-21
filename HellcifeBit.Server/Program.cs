using System.Text;
using HellcifeBit.Server.Data;
using HellcifeBit.Server.Hubs;
using HellcifeBit.Server.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ── Banco de Dados (SQLite) ───────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada!")));

// ── Autenticação JWT ──────────────────────────────────────────────────────────
// FIX: lança exceção se a chave não estiver configurada — sem fallback silencioso para chave pública
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT Key não configurada! Defina 'Jwt:Key' em appsettings.json ou variável de ambiente.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };

        // FIX: permite que o SignalR receba o token JWT via query string (WebSocket)
        // Sem isso, conexões WebSocket não conseguem se autenticar via Bearer token.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path        = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/gamehub"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<GerenciadorSalas>();

// ── CORS ──────────────────────────────────────────────────────────────────────
// FIX: CORS restritivo por ambiente. Em Development: qualquer origem.
// Em Production: adicione as origens reais em appsettings.Production.json.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5000", "https://localhost:5001"]; // fallback dev only

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            // Em dev, qualquer origem local é permitida
            policy.SetIsOriginAllowed(origin => new Uri(origin).Host == "localhost")
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials();
        }
    });
});

var app = builder.Build();

// ── Inicialização do Banco ────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    // Usa EnsureCreated em dev (sem migrations ativas).
    // Em produção com migrations: trocar por db.Database.Migrate()
    db.Database.EnsureCreated();

    // Garante que o usuário Mestre (GM) sempre tenha a senha válida "hellcife2026"
    var gm = db.Usuarios.FirstOrDefault(u => u.Email == "gm@hellcife.com" || u.Apelido == "HellcifeGM");
    if (gm != null)
    {
        gm.SenhaHash = BCrypt.Net.BCrypt.HashPassword("hellcife2026");
        gm.IsMestre = true;
        db.SaveChanges();
    }
}

// ── Pipeline HTTP ─────────────────────────────────────────────────────────────
app.UseCors("CorsPolicy");
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<GameHub>("/gamehub");
app.MapFallbackToFile("index.html");

app.Run();

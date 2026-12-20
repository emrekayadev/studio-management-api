// API başlarken depolamayı, servisleri, tarayıcı erişimini ve HTTP yollarını ayarlar.
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudioManagement.Controllers;
using StudioManagement.Repositories;
using StudioManagement.Services;
using Npgsql;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Production, Render ve container internete açık kabul edilir.
var isPublic = !builder.Environment.IsDevelopment()
    || builder.Configuration.GetValue<bool>("Demo:Public")
    || Environment.GetEnvironmentVariable("RENDER") == "true"
    || Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true";
var provider = builder.Configuration["Storage:Provider"] ?? "Memory";
if (provider is not ("Memory" or "Postgres"))
    throw new InvalidOperationException("Storage:Provider yalnızca Memory veya Postgres olabilir.");
// Canlıda ilk yönetici hesabını yalnızca kurulum kodunu bilen oluşturabilir.
if (isPublic && (builder.Configuration["Setup:Code"]?.Trim().Length ?? 0) < 10)
    throw new InvalidOperationException("Canlı yayın için Setup__Code ortam değişkeni en az 10 karakter olmalıdır.");

var port = Environment.GetEnvironmentVariable("PORT");
if (port is not null)
{
    if (!int.TryParse(port, out var portNumber) || portNumber < 1024 || portNumber > 65535)
        throw new InvalidOperationException("PORT 1024-65535 arasında bir sayı olmalıdır.");
    builder.WebHost.UseUrls($"http://0.0.0.0:{portNumber}");
}

builder.Services.AddControllers(options => options.Filters.Add<ApiExceptionFilter>())
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = 400,
                Title = "Giriş geçersiz. Alanları ve JSON biçimini kontrol edin."
            });
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Swagger'daki Authorize düğmesi: login yanıtındaki token buraya yapıştırılır.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http, Scheme = "bearer", Description = "POST /api/auth/login yanıtındaki token"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

// Varsayılan kural: giriş yapılmadan hiçbir uç çalışmaz. Açık uçlar [AllowAnonymous] ile tek tek işaretlenir,
// yalnızca yöneticiye ait olanlar [Authorize(Roles = ...)] ile ayrılır.
builder.Services.AddAuthentication(TokenAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, TokenAuthenticationHandler>(TokenAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddSingleton<StudioClock>();
// Memory geçicidir ve uygulama yeniden başlayınca sıfırlanır; Postgres veriyi kalıcı saklar.
if (provider == "Memory")
{
    builder.Services.AddSingleton<IStudioRepository>(services =>
        new MockStudioRepository(services.GetRequiredService<StudioClock>(), isPublic));
    builder.Services.AddSingleton<IStaffRepository, MockStaffRepository>();
}
else
{
    // Bağlantı JSON dosyasından veya komut satırından alınmaz.
    var secretConfiguration = new ConfigurationBuilder();
    if (builder.Environment.IsDevelopment()) secretConfiguration.AddUserSecrets<Program>(optional: true);
    secretConfiguration.AddEnvironmentVariables();
    var connectionString = secretConfiguration.Build().GetConnectionString("StudioDatabase");
    if (string.IsNullOrWhiteSpace(connectionString))
        throw new InvalidOperationException("Postgres seçildi: ConnectionStrings__StudioDatabase ortam değişkenini veya ConnectionStrings:StudioDatabase user-secret değerini ayarlayın.");
    try
    {
        var settings = new NpgsqlConnectionStringBuilder(connectionString)
        {
            IncludeErrorDetail = false,
            LogParameters = false
        };
        builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(settings.ConnectionString));
        builder.Services.AddSingleton<IStudioRepository, PostgresStudioRepository>();
        builder.Services.AddSingleton<IStaffRepository, PostgresStaffRepository>();
    }
    catch (ArgumentException)
    {
        throw new InvalidOperationException("PostgreSQL bağlantı biçimi geçersiz. Backend bağlantı ayarını kontrol edin.");
    }
}
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<SessionRegistrationService>();
builder.Services.AddScoped<RoomService>();
builder.Services.AddScoped<LessonTypeService>();
builder.Services.AddScoped<TrainerService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<MemberLessonService>();
builder.Services.AddScoped<MembershipFeeService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<PublicProgramService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<StaffService>();

var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddPolicy("React", policy =>
    policy.WithOrigins(origins).WithMethods("GET", "POST", "PUT", "DELETE").WithHeaders("Content-Type", "Authorization").SetPreflightMaxAge(TimeSpan.FromHours(1))));

var app = builder.Build();
if (provider == "Postgres")
{
    try
    {
        // Eksik şema veya ulaşılamayan DB, ilk öğrenci isteğini beklemeden anlaşılır hata verir.
        var repository = (PostgresStudioRepository)app.Services.GetRequiredService<IStudioRepository>();
        repository.CheckConnection();
    }
    catch (Exception error) when (error is NpgsqlException or ArgumentException or TimeoutException)
    {
        throw new InvalidOperationException("PostgreSQL bağlantısı/şeması doğrulanamadı. Bağlantıyı, backend rolü yetkilerini ve database/01_schema.sql ile 02_upgrade.sql kurulumunu kontrol edin. Bellek moduna geçilmedi.");
    }
}
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors("React");
app.UseAuthentication();
app.UseAuthorization();
// Barındırma hizmetinin "uygulama ayakta mı?" kontrolü; veri döndürmez.
app.MapGet("/health", () => "ok").AllowAnonymous().ExcludeFromDescription();
app.MapControllers();
app.Run();

using System.Text.Json.Serialization;
using Helse.Api;
using Helse.Api.Configuration;
using Helse.Api.Data;
using Helse.Api.Data.Helpers;
using Helse.Api.Data.Services;
using Helse.Api.Jobs;
using Helse.Api.Logic;
using Helse.Api.Services;
using Helse.Api.Services.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using WideLogs;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = 100 * 1000 * 1000);

// Add services to the container.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi("helseapi");

//services cors
builder.Services.AddCors(p => p.AddPolicy("corsapp", builder => builder.WithOrigins("*").AllowAnyMethod().AllowAnyHeader()));

builder.AddDatabase();

var config = builder.Configuration.GetRequiredSection("Jwt");
var issuer = config["Issuer"] ?? throw new InvalidOperationException("Jwt issuer missing");
var audience = config["Audience"] ?? throw new InvalidOperationException("Jwt audience missing");
var keyConfig = config["Key"] ?? throw new InvalidOperationException("Jwt key missing");

var key = AuthLogic.GenerateKey(keyConfig);

builder.Services.AddSingleton((_) => new TokenConfig(issuer, audience, key)
{
    Validity = config.GetValue<long>("Validity"),
    RefreshValidity = config.GetValue<long>("RefreshValidity"),
    KeepAliveRefreshValidity = config.GetValue<long>("KeepAliveRefreshValidity"),
});

builder.Services.AddTransient<SlowQueryLogInterceptor>();
builder.Services.AddHybridCache();

builder.Services.AddScoped<WideRequest>();

builder.Services.AddSingleton<TokenService>()
    .AddTransient<IUserRepo, UserRepo>()
    .AddTransient<ISettingsRepo, SettingsRepo>()
    .AddTransient<IHealthRepo, HealthRepo>()
    .AddTransient<IMetricRepo, MetricRepo>()
    .AddTransient<IEventRepo, EventRepo>()
    .AddTransient<IStatsRepo, StatsRepo>()
    .AddTransient<ICommonRepo, CommonRepo>()
    .AddTransient<IFilesRepo, FilesRepo>();

builder.Services.AddTransient<IRequestService, RequestService>()
    .AddTransient<ITokenService, TokenService>()
    .AddTransient<IUserService, UserService>()
    .AddTransient<IEventService, EventService>()
    .AddTransient<IMetricService, MetricService>();

builder.Services.AddTransient<IAuthenticator, Authenticator>()
    .AddTransient<IProxyAuthenticator, ProxyAuthenticator>()
    .AddTransient<IOauthAuthenticator, OauthAuthenticator>()
    .AddTransient<IPasswordAuthenticator, PasswordAuthenticator>();

builder.Services.AddAuthentication(options =>
  {
      options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
      options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
      options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
  })
  .AddJwtBearer((o) =>
  {
      o.TokenValidationParameters = new TokenValidationParameters
      {
          ValidIssuer = issuer,
          ValidAudience = audience,
          IssuerSigningKey = key,
          ValidateIssuer = true,
          ValidateAudience = true,
          ValidateLifetime = true,
          LifetimeValidator = TokenService.ValidateLifetime,
          ValidateIssuerSigningKey = false,
          ClockSkew = TimeSpan.Zero
      };
  });

builder.Services.AddAuthorizationBuilder()
    .SetDefaultPolicy(new AuthorizationPolicyBuilder()
            .RequireClaim("token", ["access", "refresh"])
            .Build());

builder.Services.Configure<DatabaseConfig>(builder.Configuration.GetSection(DatabaseConfig.Name));
builder.Services.AddHostedService<MigrationService>();
builder.Services.AddHostedService<EventNotificationService>();
builder.Services.AddHostedService<ImporterService>()
    .AddSingleton<IJobQueue, JobQueue>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();

var app = builder.Build();

app.Use(LoggingMiddleware.Log);

app.MapOpenApi("/openapi/{documentName}.json");
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/helseapi.json", "api"));

app.UseCors("corsapp");
app.UseAuthentication();
app.UseAuthorization();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGroup("/api")
    .MapAuth()
    .MapPerson()
    .MapPatients()
    .MapCommon()
    .MapFiles()
    .MapMetrics()
    .MapEvents()
    .MapAdmin()
    .MapImports();

app.Run();

public partial class Program { }
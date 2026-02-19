using BankMore.JwtExtensions.Extensions;
using BankMore.JwtExtensions.Security;
using BankMore.ServiceDefaults;
using BankMore.Transfer.Application.Clients.Accounts.Api;
using BankMore.Transfer.Application.Extensions;
using BankMore.Transfer.Application.Shared;
using BankMore.Transfer.Domain.Common;
using BankMore.Transfer.Infrastructure.DbContexts;
using BankMore.Transfer.Infrastructure.Extensions;
using BankMore.Transfer.Infrastructure.Http;
using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Refit;

var runningInContainer =
    string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);

Env.NoClobber().TraversePath().Load(runningInContainer ? ".env" : ".env.kestrel");

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

var connectionString = builder.Configuration.GetConnectionString("Transfers")
    ?? throw new InvalidOperationException("Connection string 'Transfers' não encontrada.");

builder.Services.AddDbContext<BankMoreTransferContext>(options =>
    options.UseOracle(connectionString));

builder.Services.AddRepositories();
builder.Services.AddApplicationServices();

builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblyContaining<IRequestCommand>();
});

builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<AuthenticationDelegatingHandler>();

var accountApiBaseUrl = builder.Configuration["Services:AccountApi:BaseUrl"]
    ?? throw new InvalidOperationException("Missing config: Services:AccountApi:BaseUrl");

builder.Services.AddRefitClient<IAccountApiClient>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(accountApiBaseUrl))
    .AddHttpMessageHandler<AuthenticationDelegatingHandler>();

builder.Services.AddJwtAuth(builder.Configuration);
builder.Services.AddAuthorizationBuilder();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        var bearerScheme = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Informe o token JWT no header: Authorization: Bearer {token}"
        };

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = bearerScheme;

        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });

        return Task.CompletedTask;
    });
});

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(opt =>
    {
        opt.SwaggerEndpoint("/openapi/v1.json", "BankMore Transfer API V1");
    });
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BankMoreTransferContext>();
    await db.Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

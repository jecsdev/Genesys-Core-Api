using Genesis_Core_Api.Data;
using Genesis_Core_Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Connection String
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
builder.Services.AddOptions<Genesis_Core_Api.Configuration.InstallationOptions>()
    .BindConfiguration("Installation")
    .Validate(options => Enum.IsDefined(options.Companies), "Invalid company mode.")
    .ValidateOnStart();

builder.Services.AddScoped<Genesis_Core_Api.CustomFields.FieldValues>();
builder.Services.AddScoped<Genesis_Core_Api.CustomFields.FieldFilters>();
builder.Services.AddScoped<Genesis_Core_Api.CustomFields.FieldExport>();

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter());
});
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins(
            "http://localhost:3000",
            "http://10.0.0.3:3000",
            "https://*.vercel.app"
        )
        .WithOrigins(builder.Configuration.GetSection("Installation:WebOrigins").Get<string[]>() ?? [])
        .SetIsOriginAllowedToAllowWildcardSubdomains() 
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

// JWT
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"]!;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidAudience = jwtSettings["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            RoleClaimType = ClaimTypes.Role
        };
    });


builder.Services.AddAuthorization(options =>
{
    // Deny anonymous access by default. Public endpoints must opt in explicitly.
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

var app = builder.Build();

// Seed usuario admin
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    db.Database.Migrate();

    var installation = scope.ServiceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<Genesis_Core_Api.Configuration.InstallationOptions>>().Value;
    if (installation.Companies == Genesis_Core_Api.Configuration.CompanyMode.Disabled && db.Affiliates.Any(affiliate => affiliate.CompanyId != null))
        throw new InvalidOperationException("Companies cannot be disabled while affiliates are assigned to companies.");
    if (!installation.DependentsEnabled && db.Dependents.Any())
        throw new InvalidOperationException("Dependents cannot be disabled while dependent records exist.");

    if (!db.Users.Any())
    {
        var adminConfig = config.GetSection("AdminSeed");
        db.Users.Add(new User
        {
            FullName = adminConfig["FullName"]!,
            Username = adminConfig["Username"]!,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminConfig["Password"]!),
            Role = UserRole.Administrator
        });
        db.SaveChanges();
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
}

app.UseHttpsRedirection();
app.UseCors("AllowReact");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

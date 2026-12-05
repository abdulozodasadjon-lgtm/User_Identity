using Domain.Entities;
using Infrastructure;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "User Identity API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Введите JWT-токен в формате: Bearer {ваш_токен}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    await database.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
    const string adminRoleName = "Admin";

    if (!await roleManager.RoleExistsAsync(adminRoleName))
    {
        var roleResult = await roleManager.CreateAsync(new IdentityRole<int>(adminRoleName));
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not create the {adminRoleName} role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
    var adminEmails = builder.Configuration
        .GetSection("Authentication:AdminEmails")
        .Get<string[]>()?
        .Where(email => !string.IsNullOrWhiteSpace(email))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .ToArray() ?? [];

    foreach (var email in adminEmails)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !user.EmailConfirmed || await userManager.IsInRoleAsync(user, adminRoleName))
        {
            continue;
        }

        var roleResult = await userManager.AddToRoleAsync(user, adminRoleName);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not grant the {adminRoleName} role to configured user {user.Id}: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }

        logger.LogInformation("Granted {RoleName} role to configured user {UserId}.", adminRoleName, user.Id);
    }
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "User Identity API v1");
    });
}

app.MapControllers();

await app.RunAsync();
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Shop.Api.Auth;
using Shop.Api.Errors;
using Shop.Api.Services;
using Shop.DAL.Data;
using Shop.DAL.Entities;

namespace Shop.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // === Параметри JWT ===
        var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
        var jwt = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
        if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
        {
            throw new InvalidOperationException("Jwt:Key не задано або він коротший за 32 байти. Перевірте User Secrets.");
        }

        builder.Services.Configure<JwtOptions>(jwtSection);
        builder.Services.AddSingleton<TokenService>();
        builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        // === Автентифікація й авторизація ===
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // клейми лишаються sub, email, role
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    NameClaimType = AppClaims.Email,
                    RoleClaimType = AppClaims.Role,
                };
            });

        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(RoleNames.Admin))
            .AddPolicy(Policies.StaffOnly, policy => policy.RequireRole(RoleNames.Admin, RoleNames.Staff));

        // === Реєстрація служб ===
        builder.Services.AddControllers()
            .AddJsonOptions(options => // статус у JSON записується рядком
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        builder.Services.AddOpenApi(options =>
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<AppExceptionHandler>();
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

        // Singleton: служба не має стану, тому одного екземпляра досить
        builder.Services.AddSingleton<PriceFormatter>();

        var app = builder.Build();

        // === Конвеєр middleware ===
        // Обробник помилок стоїть першим, щоб перехоплювати винятки всіх наступних компонентів
        app.UseExceptionHandler();
        app.UseStatusCodePages(); // ProblemDetails для 401 і 403

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference(options =>
                options.AddPreferredSecuritySchemes(["Bearer"]));
        }

        app.UseHttpsRedirection();
        app.UseAuthentication(); // хто це?
        app.UseAuthorization();  // чи можна?
        app.MapControllers();

        app.Run();
    }
}

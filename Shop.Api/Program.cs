using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Shop.Api.Services;
using Shop.DAL.Data;

namespace Shop.Api;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // === Реєстрація служб ===
        builder.Services.AddControllers();
        builder.Services.AddOpenApi();
        builder.Services.AddProblemDetails();
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

        // Singleton: служба не має стану, тому одного екземпляра досить
        builder.Services.AddSingleton<PriceFormatter>();

        var app = builder.Build();

        // === Конвеєр middleware ===
        // Обробник помилок стоїть першим, щоб перехоплювати винятки всіх наступних компонентів
        app.UseExceptionHandler();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        app.UseHttpsRedirection();
        app.MapControllers();

        app.Run();
    }
}

using Shared.Data;
using Shared.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using WebApi.Authentication;
using WebApi.Extensions;

namespace WebApi;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddControllers();

        builder.Services.AddApplicationServices();

        if (builder.Environment.IsDevelopment())
        {
            var issuer = new DevelopmentJwtIssuer();
            builder.Services.AddSingleton(issuer);
            builder.Services.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, issuer.ConfigureValidation);
        }

        builder.Services.AddCorsPolicy();

        builder.Services.AddApiDocs();

        var app = builder.Build();

        var repository = app.Services.GetRequiredService<IRepository<Order, Guid>>();
        await SeedOrdersAsync(repository);

        app.UseApplicationPipeline();

        await app.RunAsync();
    }

    private static async Task SeedOrdersAsync(IRepository<Order, Guid> repository)
    {
        List<Order> orders =
        [
            new("Ромашка", 1200m, "Доставка после 18:00"),
            new("Ромашка", 3500m, "Самовывоз со склада"),
            new("Ромашка", 2100m, "Доставка до офиса"),
            new("Вектор", 4800m, "Позвонить перед доставкой"),
            new("Вектор", 950m, "Самовывоз в пятницу"),
            new("Маяк", 7200m, "Нужен счёт на оплату"),
            new("Маяк", 1600m, "Доставка утром"),
            new("Орбита", 5400m, "Получит представитель"),
            new("Орбита", 890m, "Клиент попросил отменить заказ"),
            new("Альфа", 3100m, "Самовывоз")
        ];

        orders[2].ConfirmOrder();
        orders[3].ConfirmOrder();

        orders[5].ConfirmOrder();
        orders[5].ShipOrder();

        orders[8].CancelOrder();

        await repository.AddRangeAsync(orders, CancellationToken.None);
    }
}

using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Shop.Core.Orders;

namespace Shop.Web;

/// <summary>
/// Демонстраційний вебзастосунок «Shop» — об'єкт тестування для ЛР 8, 9, 10, 15.
/// Метод Build винесено окремо, щоб UI-тести могли запустити справжній Kestrel на випадковому порту.
/// </summary>
public static class ShopApp
{
    public const string DemoEmail = "student@example.test";
    public const string DemoPassword = "demo-password";

    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.LoginPath = "/login";
                o.Events.OnRedirectToLogin = ctx =>
                {
                    if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 401;
                    else ctx.Response.Redirect(ctx.RedirectUri);
                    return Task.CompletedTask;
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();
        builder.Services.AddSingleton<CustomerDirectory>();
        configure?.Invoke(builder);

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        MapPages(app);
        MapApi(app);
        return app;
    }

    private static void MapPages(WebApplication app)
    {
        app.MapGet("/", () => Results.Redirect("/login"));
        app.MapGet("/login", () => Html(Pages.Login(error: null)));
        app.MapPost("/login", async (HttpContext ctx) =>
        {
            var form = await ctx.Request.ReadFormAsync();
            var email = form["email"].ToString().Trim();
            var password = form["password"].ToString();

            string? error = null;
            if (email.Length == 0 || password.Length == 0) error = "Email and password are required";
            else if (!email.Equals(DemoEmail, StringComparison.OrdinalIgnoreCase) || password != DemoPassword)
                error = "Invalid email or password";

            if (error is not null)
                return Html(Pages.Login(error, email), HttpStatusCode.Unauthorized);

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Email, email)], CookieAuthenticationDefaults.AuthenticationScheme);
            await ctx.SignInAsync(new ClaimsPrincipal(identity));
            return Results.Redirect("/dashboard");
        });
        app.MapPost("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync();
            return Results.Redirect("/login");
        });
        app.MapGet("/dashboard", (ClaimsPrincipal user) => Html(Pages.Dashboard(user.FindFirstValue(ClaimTypes.Email)!)))
            .RequireAuthorization();
    }

    private static void MapApi(WebApplication app)
    {
        var api = app.MapGroup("/api");

        // Затримка відповіді навмисно змінна: це «пастка» для тестів із фіксованими паузами (ЛР 9, 12).
        api.MapGet("/me", async (ClaimsPrincipal user, IConfiguration config) =>
        {
            var max = config.GetValue("Shop:MaxGreetingDelayMs", 600);
            await Task.Delay(Random.Shared.Next(0, Math.Max(1, max)));
            return Results.Ok(new { email = user.FindFirstValue(ClaimTypes.Email) });
        }).RequireAuthorization();

        api.MapGet("/customers/{id:long}", (long id, CustomerDirectory customers) =>
            customers.Find(id) is { } c ? Results.Ok(c) : Results.Problem(statusCode: 404, title: "Customer not found"));

        api.MapGet("/orders", (long? customerId, IOrderStore store) => Results.Ok(store.List(customerId)));

        api.MapGet("/orders/{id:int}", (int id, IOrderStore store) =>
            store.Find(id) is { } o ? Results.Ok(o) : Results.Problem(statusCode: 404, title: "Order not found"));

        api.MapPost("/orders", (CreateOrderRequest? request, IOrderStore store, CustomerDirectory customers) =>
        {
            var errors = OrderValidator.Validate(request, id => customers.Find(id) is not null);
            if (errors.Count > 0) return Results.ValidationProblem(errors);

            var lines = request!.Lines!
                .Select(l => new OrderLine(l.Sku!, l.Quantity, Catalog.Prices[l.Sku!]))
                .ToList();
            var order = store.Create(request.CustomerId, lines);
            return Results.Created($"/api/orders/{order.Id}", order);
        });
    }

    private static IResult Html(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        Results.Content(body, "text/html; charset=utf-8", statusCode: (int)status);
}

public sealed record CustomerDto(long Id, string Name, string Email);

/// <summary>Довідник клієнтів демонстраційного API (тільки читання).</summary>
public sealed class CustomerDirectory
{
    private readonly Dictionary<long, CustomerDto> _items = new()
    {
        [1] = new(1, "Олена Коваль", "olena@example.test"),
        [42] = new(42, "Ігор Петренко", "ihor@example.test"),
    };

    public CustomerDto? Find(long id) => _items.GetValueOrDefault(id);
}

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Shop.Web;

namespace Shop.UiTests.Infrastructure;

/// <summary>
/// Запускає справжній Kestrel на вільному порту — браузер не може звертатися до in-memory TestServer.
/// Один сервер на всю колекцію UI-тестів.
/// </summary>
public sealed class LiveServerFixture : IAsyncLifetime
{
    private WebApplication? _app;

    public Uri BaseUrl { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _app = ShopApp.Build(["--urls", "http://127.0.0.1:0", "--environment", "Testing"]);
        await _app.StartAsync();
        var address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
        BaseUrl = new Uri(address.Replace("[::]", "127.0.0.1"));
    }

    public async Task DisposeAsync()
    {
        if (_app is null) return;
        // Спершу коректна зупинка (дочекатися запитів «у польоті»), потім звільнення DI-контейнера.
        // Без StopAsync запит від браузера, що ще не закрився, падав з ObjectDisposedException.
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class UiCollection : ICollectionFixture<LiveServerFixture>
{
    public const string Name = "UI";
}

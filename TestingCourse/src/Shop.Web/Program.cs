using Shop.Web;

var app = ShopApp.Build(args);
app.Run();

/// <summary>Потрібен для WebApplicationFactory&lt;Program&gt; в інтеграційних тестах.</summary>
public partial class Program;

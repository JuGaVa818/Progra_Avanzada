var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var apiBaseUrl = builder.Configuration["ParqueoApi:BaseUrl"]
    ?? throw new InvalidOperationException(
        "Configure ParqueoApi:BaseUrl para conectar con Parqueo.Api.");
builder.Services.AddHttpClient("ParqueoApi", client =>
    client.BaseAddress = new Uri(apiBaseUrl, UriKind.Absolute));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Monitoreo/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.MapGet("/", () => Results.Redirect("/monitoreo"));
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Monitoreo}/{action=Index}/{id?}");

app.Run();

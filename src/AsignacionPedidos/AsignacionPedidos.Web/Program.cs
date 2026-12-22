using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddSession();

// Conexión a MongoDB
builder.Services.AddSingleton<IMongoDatabase>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var client = new MongoClient(config["MongoDb:ConnectionString"]);
    return client.GetDatabase(config["MongoDb:DatabaseName"]);
});

// Repositorios y Módulos 5 y 6
builder.Services.AddScoped<IRepositorioConfiguracion, RepositorioConfiguracionMongo>();
builder.Services.AddScoped<AsignacionPedidos.Web.Services.ModuloConfiguracion>();
builder.Services.AddScoped<AsignacionPedidos.Web.Services.ModuloInterfaz>();
builder.Services.AddScoped<RepositorioPedidosHibrido>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseSession();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
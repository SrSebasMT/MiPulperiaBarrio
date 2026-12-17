using MiPulperiaBarrio.BusinessLogic;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess;
using MiPulperiaBarrio.DataAccess.Infraestructura;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Hubs;
using MiPulperiaBarrio.Servicios;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Ingrese un valor válido.");
});
builder.Services.AddSingleton(_ =>
{
    var conexion = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Pulperia")
        ?? throw new InvalidOperationException("Falta la conexión Pulperia."));
    if (string.IsNullOrEmpty(conexion.Password) && builder.Configuration["PostgreSQL:HostedPassword"] is { } password)
        conexion.Password = password;
    return new ContextoBD(conexion.ConnectionString);
});
builder.Services.AddScoped<ICatalogoRepository, Catalogos>();
builder.Services.AddScoped<IConsultaRepository, Consultas>();
builder.Services.AddScoped<ICatalogoService, CatalogoService>();
builder.Services.AddScoped<IConsultaService, ConsultaService>();
builder.Services.AddScoped<IMovimientoRepository, Movimientos>();
builder.Services.AddScoped<IMovimientoService, MovimientoService>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<ICircuitoReservasClientes, CircuitoReservasClientes>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<ICircuitosSucursales, CircuitosSucursales>();
builder.Services.AddHostedService<EstadoSucursales>();
builder.Services.AddHostedService<VencimientoReservas>();

var app = builder.Build();
app.UseExceptionHandler("/error");
app.UseStaticFiles();
app.MapControllers();
app.MapHub<SucursalesHub>("/hubs/sucursales");
await app.RunAsync();

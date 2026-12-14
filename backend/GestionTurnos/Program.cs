using GestionTurnos.Aplicacion;
using GestionTurnos.Infra;
using GestionTurnos.WebApi;

// Raíz de composición: el único punto que conoce a Infra
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddInfra();
builder.Services.AddScoped<ColaboradorService>();
builder.Services.AddScoped<TurnoService>();
builder.Services.AddScoped<ListadoDeTurnos>();
builder.Services.AddScoped<ImportacionDeTurnos>();
builder.Services.AddScoped<ExportacionDeTurnos>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.MapOpenApi();
app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Gestor de turnos"));
app.MapControllers();
app.MapHealthChecks("/health");

await app.Services.AplicarMigracionesAsync();
await app.RunAsync();

public partial class Program;

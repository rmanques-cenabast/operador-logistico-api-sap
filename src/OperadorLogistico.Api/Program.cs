using OperadorLogistico.Infrastructure.Sap;

var builder = WebApplication.CreateBuilder(args);

// Configurar rutas de controladores en minúsculas (lowercase URLs)
builder.Services.AddRouting(options => options.LowercaseUrls = true);

// Configuración de Controllers
builder.Services.AddControllers();

// Registro de la Infraestructura SAP pasando la configuración
builder.Services.AddSapInfrastructure(builder.Configuration);

var app = builder.Build();

app.UseHttpsRedirection();

// Cabeceras de seguridad HTTP (HSTS, no-cache, nosniff)
app.Use(async (context, next) =>
{
    context.Response.Headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
    context.Response.Headers["Pragma"] = "no-cache";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});

// Middleware para validar x-api-key en .NET
app.Use(async (context, next) =>
{
    // Omitir validación en endpoints de salud y prueba de conexión a SAP
    var path = context.Request.Path.Value ?? string.Empty;
    if (path == "/" || 
        path == "/health" || 
        path.EndsWith("/probar-conexion", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }

    var expectedKey = app.Configuration["Authentication:ApiKey"];
    if (string.IsNullOrEmpty(expectedKey))
    {
        await next();
        return;
    }

    if (!context.Request.Headers.TryGetValue("x-api-key", out var extractedKey) || extractedKey != expectedKey)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { status = "error", message = "Acceso no autorizado." });
        return;
    }

    await next();
});

app.UseAuthorization();
app.MapControllers();

app.Run();

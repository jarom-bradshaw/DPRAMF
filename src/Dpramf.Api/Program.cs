var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "DPRAMF API");
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.Run();

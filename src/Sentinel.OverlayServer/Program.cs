var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Loopback only: the overlay endpoint must never be exposed to the LAN.
app.Urls.Add("http://127.0.0.1:47631");
app.MapGet("/health", () => Results.Ok(new
{
    application = "Sentinel Overlay Server",
    status = "scaffold-only",
    utc = DateTimeOffset.UtcNow
}));
app.MapGet("/overlay", () => Results.Content(
    "<!doctype html><html><head><meta charset=\"utf-8\"><title>Sentinel Overlay</title></head>" +
    "<body style=\"background:transparent;color:white;font:16px sans-serif\">Sentinel overlay — awaiting telemetry</body></html>",
    "text/html"));
await app.RunAsync();

namespace ClinicaDental.Api.Middleware;

public sealed class CabecerasSeguridadMiddleware
{
    private readonly RequestDelegate _siguiente;

    public CabecerasSeguridadMiddleware(RequestDelegate siguiente) => _siguiente = siguiente;

    public async Task InvokeAsync(HttpContext contexto)
    {
        var headers = contexto.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "SAMEORIGIN";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
        headers["Content-Security-Policy"] =
            "default-src 'self'; img-src 'self' data:; style-src 'self' 'unsafe-inline'; script-src 'self' https://challenges.cloudflare.com; frame-src https://www.openstreetmap.org https://challenges.cloudflare.com;";

        await _siguiente(contexto);
    }
}

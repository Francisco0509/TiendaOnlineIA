using System.Net;
using System.Net.Mail;

namespace TiendaOnline.Web.Services;

public interface ICorreoService
{
    Task EnviarConfirmacionOrdenAsync(string correoDestino, string nombreCliente, string numeroOrden, decimal total, string metodoPago);
}

public class SmtpCorreoService : ICorreoService
{
    private readonly IConfiguration _config;
    private readonly ILogger<SmtpCorreoService> _logger;

    public SmtpCorreoService(IConfiguration config, ILogger<SmtpCorreoService> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task EnviarConfirmacionOrdenAsync(
        string correoDestino,
        string nombreCliente,
        string numeroOrden,
        decimal total,
        string metodoPago)
    {
        var host = _config["Smtp:Host"];
        var portStr = _config["Smtp:Port"];
        var user = _config["Smtp:User"];
        var pass = _config["Smtp:Password"];
        var from = _config["Smtp:From"] ?? "no-reply@tienda.local";

        if (string.IsNullOrWhiteSpace(host) || !int.TryParse(portStr, out var port))
        {
            _logger.LogWarning(
                "SMTP no configurado. Confirmación simulada para {Correo} | Orden: {NumeroOrden} | Total: {Total:C} | Pago: {MetodoPago}",
                correoDestino, numeroOrden, total, metodoPago);
            return;
        }

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true
        };

        if (!string.IsNullOrWhiteSpace(user) && !string.IsNullOrWhiteSpace(pass))
        {
            client.Credentials = new NetworkCredential(user, pass);
        }

        var cuerpo = $@"
Hola {nombreCliente},

¡Gracias por tu compra! Hemos registrado tu orden {numeroOrden}.

- Método de pago: {metodoPago}
- Total de la orden: {total:C}

Puedes consultar el estado y seguimiento de tu pedido desde tu cuenta en la tienda.
";

        using var mail = new MailMessage(from, correoDestino)
        {
            Subject = $"Confirmación de orden {numeroOrden}",
            Body = cuerpo,
            IsBodyHtml = false
        };

        await client.SendMailAsync(mail);
    }
}
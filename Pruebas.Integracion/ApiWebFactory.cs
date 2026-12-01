using Abstracciones.Seguridad;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace Pruebas.Integracion;

/// <summary>
/// Levanta el API completo en memoria usando TestServer (sin abrir puertos reales ni depender de SQL Server).
/// Desactiva las migraciones automáticas y reemplaza IUsuarioDA por un simulacro en memoria.
/// </summary>
public class ApiWebFactory : WebApplicationFactory<Program>
{
    public Mock<IUsuarioDA> UsuariosMock { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Evita conectar a LocalDB al arrancar el host en memoria y configura una clave JWT exclusiva de pruebas.
        builder.UseSetting("Base:MigrarAlIniciar", "false");
        builder.UseSetting("Almacenamiento:Tickets", "Memoria");
        builder.UseSetting("Jwt:Clave", "clave-ficticia-exclusiva-para-pruebas-integracion-256bits");

        builder.ConfigureTestServices(servicios =>
        {
            servicios.RemoveAll<IUsuarioDA>();
            servicios.AddScoped(_ => UsuariosMock.Object);
        });
    }
}

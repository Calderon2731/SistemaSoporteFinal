using System.Net;
using System.Net.Http.Json;
using Abstracciones.Clientes;
using Abstracciones.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Pruebas.Integracion;

/// <summary>
/// Pruebas de integración del pipeline HTTP real del API en memoria (enrutamiento, autenticación,
/// autorización y ManejadorExcepcionesGlobal -> RFC 9457 ProblemDetails).
/// </summary>
public class SeguridadIntegracionTests : IClassFixture<ApiWebFactory>
{
    private readonly ApiWebFactory _factory;
    private readonly HttpClient _cliente;

    public SeguridadIntegracionTests(ApiWebFactory factory)
    {
        _factory = factory;
        _cliente = factory.CreateClient();
    }

    [Fact]
    public async Task Login_ConCredencialesIncorrectas_Devuelve401ConProblemDetails()
    {
        // Arrange: el usuario existe en el simulacro, pero se enviará una contraseña incorrecta.
        _factory.UsuariosMock
            .Setup(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Usuario
            {
                Id = 1,
                Correo = "admin@soporte.local",
                Nombre = "Administrador",
                ClaveHash = HasherPassword.Hashear("ClaveCorrecta123!"),
                Rol = RolUsuario.Admin,
                Activo = true
            });

        var cuerpo = new LoginDto { Correo = "admin@soporte.local", Password = "ClaveIncorrecta!" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/auth/login", cuerpo);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);

        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problema);
        Assert.Equal(401, problema.Status);
        Assert.False(string.IsNullOrWhiteSpace(problema.Title));
        Assert.False(string.IsNullOrWhiteSpace(problema.Detail));
    }

    [Fact]
    public async Task RutaProtegida_SinToken_Devuelve401()
    {
        // Arrange: PUT /api/clientes/{id} exige [Authorize(Roles = "Admin,Supervisor")].
        var cuerpo = new ClienteActualizarDto
        {
            Nombre = "Ana Pérez",
            Correo = "ana@ejemplo.com",
            Telefono = "88880001",
            Empresa = "Café Aurora"
        };

        // Act
        var respuesta = await _cliente.PutAsJsonAsync("/api/clientes/1", cuerpo);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}

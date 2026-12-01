using Abstracciones.Seguridad;
using Flujo.Seguridad;
using Moq;

namespace Pruebas;

/// <summary>
/// Pruebas unitarias de AutenticacionFlujo. IUsuarioDA e IGeneradorToken son simulacros (Moq):
/// no hay base de datos ni generación real de JWT.
/// </summary>
public class AutenticacionFlujoTests
{
    private readonly Mock<IUsuarioDA> _usuarios = new();
    private readonly Mock<IGeneradorToken> _generador = new();
    private readonly AutenticacionFlujo _flujo;

    public AutenticacionFlujoTests()
    {
        _flujo = new AutenticacionFlujo(_usuarios.Object, _generador.Object);
    }

    private static Usuario UsuarioValido(bool activo = true) => new()
    {
        Id = 1,
        Correo = "admin@soporte.local",
        Nombre = "Administrador",
        ClaveHash = HasherPassword.Hashear("Soporte2026!"),
        Rol = RolUsuario.Admin,
        Activo = activo
    };

    [Fact]
    public async Task IniciarSesion_ConCredencialesValidas_DevuelveSesionYGeneraTokenUnaVez()
    {
        // Arrange
        var usuario = UsuarioValido();
        var expira = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        _usuarios.Setup(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(usuario);
        _generador.Setup(g => g.Generar(usuario))
                  .Returns(("jwt-simulado-123", expira));

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = "Soporte2026!" };

        // Act
        var sesion = await _flujo.IniciarSesionAsync(dto, CancellationToken.None);

        // Assert
        Assert.Equal("jwt-simulado-123", sesion.Token);
        Assert.Equal("Admin", sesion.Rol);
        Assert.Equal("admin@soporte.local", sesion.Correo);
        _generador.Verify(g => g.Generar(usuario), Times.Once);
    }

    [Fact]
    public async Task IniciarSesion_ConCorreoInexistente_LanzaCredencialesInvalidasYNoGeneraToken()
    {
        // Arrange
        _usuarios.Setup(u => u.ObtenerPorCorreoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                 .ReturnsAsync((Usuario?)null);

        var dto = new LoginDto { Correo = "noexiste@soporte.local", Password = "Soporte2026!" };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConContrasenaIncorrecta_LanzaCredencialesInvalidas()
    {
        // Arrange
        var usuario = UsuarioValido();
        _usuarios.Setup(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(usuario);

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = "ClaveEquivocada!" };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConUsuarioInactivo_LanzaCredencialesInvalidas()
    {
        // Arrange
        var usuario = UsuarioValido(activo: false);
        _usuarios.Setup(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(usuario);

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = "Soporte2026!" };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generador.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_NormalizaCorreoAntesDeConsultarDA()
    {
        // Arrange
        var usuario = UsuarioValido();
        _usuarios.Setup(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
                 .ReturnsAsync(usuario);
        _generador.Setup(g => g.Generar(usuario))
                  .Returns(("jwt-simulado-123", DateTime.UtcNow.AddHours(1)));

        var dto = new LoginDto { Correo = "  ADMIN@Soporte.LOCAL  ", Password = "Soporte2026!" };

        // Act
        await _flujo.IniciarSesionAsync(dto, CancellationToken.None);

        // Assert
        _usuarios.Verify(u => u.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()), Times.Once);
    }
}

using Abstracciones.Seguridad;

namespace Pruebas;

/// <summary>
/// Pruebas unitarias de HasherPassword. Es una función pura, por lo que no necesita simulacros (Moq).
/// Patrón de cada prueba: Arrange (preparar) / Act (ejecutar) / Assert (verificar).
/// </summary>
public class HasherPasswordTests
{
    [Fact]
    public void Hashear_NoDevuelveContrasenaEnTextoPlano()
    {
        // Arrange
        const string clave = "Soporte2026!";

        // Act
        var hash = HasherPassword.Hashear(clave);

        // Assert
        Assert.NotEqual(clave, hash);
        Assert.DoesNotContain(clave, hash);
    }

    [Fact]
    public void Hashear_DosLlamadasConMismaContrasena_GeneranHashesDistintos()
    {
        // Arrange
        const string clave = "Soporte2026!";

        // Act
        // Cada llamada genera una sal (salt) aleatoria de 16 bytes con RandomNumberGenerator.GetBytes(16),
        // por lo que PBKDF2 deriva un hash distinto aunque la contraseña sea exactamente la misma.
        var primerHash = HasherPassword.Hashear(clave);
        var segundoHash = HasherPassword.Hashear(clave);

        // Assert
        Assert.NotEqual(primerHash, segundoHash);
    }

    [Fact]
    public void Verificar_ConContrasenaCorrecta_DevuelveTrue()
    {
        // Arrange
        const string clave = "Soporte2026!";
        var hash = HasherPassword.Hashear(clave);

        // Act
        var esValida = HasherPassword.Verificar(clave, hash);

        // Assert
        Assert.True(esValida);
    }

    [Fact]
    public void Verificar_ConContrasenaIncorrecta_DevuelveFalse()
    {
        // Arrange
        var hash = HasherPassword.Hashear("Soporte2026!");

        // Act
        var esValida = HasherPassword.Verificar("ClaveIncorrecta!", hash);

        // Assert
        Assert.False(esValida);
    }

    [Fact]
    public void Verificar_ConHashDeFormatoCorrupto_DevuelveFalse()
    {
        // Arrange
        const string hashCorrupto = "abc";

        // Act
        var esValida = HasherPassword.Verificar("Soporte2026!", hashCorrupto);

        // Assert
        Assert.False(esValida);
    }
}

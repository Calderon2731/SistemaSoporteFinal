using Abstracciones.Etiquetas;
using Abstracciones.Excepciones;
using Flujo.Etiquetas;
using Moq;

namespace Pruebas;

/// <summary>
/// Pruebas unitarias de EtiquetaFlujo. IEtiquetaDA es un simulacro (Moq): no hay base de datos ni HTTP.
/// </summary>
public class EtiquetaFlujoTests
{
    private readonly Mock<IEtiquetaDA> _da = new();
    private readonly EtiquetaFlujo _flujo;

    public EtiquetaFlujoTests()
    {
        _flujo = new EtiquetaFlujo(_da.Object);
    }

    [Fact]
    public async Task Crear_RecortaEspaciosDelNombreYDejaColorEnMinuscula()
    {
        // Arrange
        _da.Setup(d => d.ObtenerPorNombreAsync("Urgente", It.IsAny<CancellationToken>()))
           .ReturnsAsync((Etiqueta?)null);
        _da.Setup(d => d.AgregarAsync(It.IsAny<Etiqueta>(), It.IsAny<CancellationToken>()))
           .ReturnsAsync((Etiqueta e, CancellationToken _) =>
           {
               e.Id = 10;
               return e;
           });

        var dto = new EtiquetaCrearDto { Nombre = "  Urgente  ", Color = "#FF8800" };

        // Act
        var resultado = await _flujo.CrearAsync(dto, CancellationToken.None);

        // Assert
        Assert.Equal("Urgente", resultado.Nombre);
        Assert.Equal("#ff8800", resultado.Color);
    }

    [Fact]
    public async Task Crear_ConNombreRepetido_LanzaConflictoYNoLlamaAgregar()
    {
        // Arrange
        _da.Setup(d => d.ObtenerPorNombreAsync("Facturación", It.IsAny<CancellationToken>()))
           .ReturnsAsync(new Etiqueta { Id = 1, Nombre = "Facturación", Color = "#0d6efd" });

        var dto = new EtiquetaCrearDto { Nombre = "  Facturación ", Color = "#0d6efd" };

        // Act & Assert
        await Assert.ThrowsAsync<ConflictoException>(() =>
            _flujo.CrearAsync(dto, CancellationToken.None));

        _da.Verify(d => d.AgregarAsync(It.IsAny<Etiqueta>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Obtener_SiNoExiste_LanzaNoEncontrado()
    {
        // Arrange
        _da.Setup(d => d.ObtenerPorIdAsync(999, It.IsAny<CancellationToken>()))
           .ReturnsAsync((Etiqueta?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _flujo.ObtenerAsync(999, CancellationToken.None));
    }
}

using ConviTEC.Core.Servicios;
using Xunit;

namespace ConviTEC.Tests.Servicios;

// MemoriaIds guarda cada id en el arreglo circular y en la tabla hash. Estas pruebas revisan que las
// dos sigan de acuerdo cuando se olvida el más viejo (las básicas están en DespachadorTests.cs).
public class MemoriaIdsConTablaHashTests
{
    [Fact]
    public void AlOlvidarElMasViejo_SaleTambienDeLaTabla()
    {
        var memoria = new MemoriaIds(3);
        memoria.Agregar("a");
        memoria.Agregar("b");
        memoria.Agregar("c");

        memoria.Agregar("d");   // pisa la casilla de "a"

        Assert.False(memoria.Contiene("a"));
        Assert.True(memoria.Contiene("b"));
        Assert.True(memoria.Contiene("c"));
        Assert.True(memoria.Contiene("d"));
        Assert.Equal(3, memoria.Cantidad);
    }

    [Fact]
    public void UnIdOlvidado_SePuedeVolverAGuardar()
    {
        var memoria = new MemoriaIds(2);
        memoria.Agregar("a");
        memoria.Agregar("b");
        memoria.Agregar("c");   // olvida "a"

        Assert.True(memoria.Agregar("a"));   // ahora olvida "b"
        Assert.False(memoria.Contiene("b"));
        Assert.True(memoria.Contiene("c"));
        Assert.True(memoria.Contiene("a"));
    }

    [Fact]
    public void MilIdsEnUnaMemoriaDeDiez_SoloQuedanLosUltimosDiez()
    {
        var memoria = new MemoriaIds(10);
        for (int i = 0; i < 1000; i++)
            memoria.Agregar("id-" + i);

        Assert.Equal(10, memoria.Cantidad);
        for (int i = 0; i < 990; i++)
            Assert.False(memoria.Contiene("id-" + i));
        for (int i = 990; i < 1000; i++)
            Assert.True(memoria.Contiene("id-" + i));
    }

    [Fact]
    public void Contiene_NuloODesconocido_DevuelveFalse()
    {
        var memoria = new MemoriaIds(3);
        memoria.Agregar("a");

        Assert.False(memoria.Contiene(null!));
        Assert.False(memoria.Contiene("nada"));
    }
}

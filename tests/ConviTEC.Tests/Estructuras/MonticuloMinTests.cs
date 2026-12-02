using ConviTEC.Core.Estructuras;

namespace ConviTEC.Tests.Estructuras;

public class MonticuloMinTests
{
    [Fact]
    public void InsertaMasQueLaCapacidadYExtraeEnOrden()
    {
        var monticulo = new MonticuloMin<int>((a, b) => a.CompareTo(b), 2);
        foreach (int valor in new[] { 8, -2, 4, 4, 0, 12, 1 }) monticulo.Insertar(valor);

        Assert.Equal(7, monticulo.Cantidad);
        Assert.Equal(-2, monticulo.VerMin());
        int[] extraidos = new int[7];
        for (int i = 0; i < extraidos.Length; i++) extraidos[i] = monticulo.ExtraerMin();
        Assert.Equal(new[] { -2, 0, 1, 4, 4, 8, 12 }, extraidos);
        Assert.True(monticulo.EstaVacio);
    }

    [Fact]
    public void ConstruirDesdeArregloNoModificaElOriginal()
    {
        int[] original = { 9, 3, 7, 1, 2, 8 };
        var monticulo = new MonticuloMin<int>((a, b) => a.CompareTo(b));
        monticulo.Insertar(-1);
        monticulo.Construir(original);

        Assert.Equal(new[] { 9, 3, 7, 1, 2, 8 }, original);
        Assert.Equal(6, monticulo.Cantidad);
        Assert.Equal(new[] { 1, 2, 3, 7, 8, 9 },
            Enumerable.Range(0, 6).Select(_ => monticulo.ExtraerMin()));
    }

    [Fact]
    public void ExtraerDeVacioLanzaExcepcionControlada()
    {
        var monticulo = new MonticuloMin<int>((a, b) => a.CompareTo(b));
        Assert.Throws<InvalidOperationException>(() => monticulo.VerMin());
        Assert.Throws<InvalidOperationException>(() => monticulo.ExtraerMin());
        monticulo.Construir(Array.Empty<int>());
        Assert.True(monticulo.EstaVacio);
    }

    [Fact]
    public void ComparadorPropioDefineLaPrioridad()
    {
        var monticulo = new MonticuloMin<string>((a, b) => b.Length.CompareTo(a.Length));
        monticulo.Insertar("a");
        monticulo.Insertar("abc");
        monticulo.Insertar("ab");

        Assert.Equal("abc", monticulo.ExtraerMin());
        Assert.Equal("ab", monticulo.ExtraerMin());
        Assert.Equal("a", monticulo.ExtraerMin());
    }
}

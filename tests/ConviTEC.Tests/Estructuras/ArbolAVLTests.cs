using ConviTEC.Core.Estructuras;

namespace ConviTEC.Tests.Estructuras;

public class ArbolAVLTests
{
    [Fact]
    public void InsercionAscendenteMantieneAlturaLogaritmicaYOrden()
    {
        var arbol = new ArbolAVL<int, int>();
        for (int i = 0; i < 1000; i++) Assert.True(arbol.Insertar(i, i));

        Assert.Equal(1000, arbol.Cantidad);
        Assert.True(arbol.Altura < 1.44 * Math.Log2(arbol.Cantidad + 2));
        Assert.Equal(Enumerable.Range(0, 1000), arbol.Inorden());
    }

    [Fact]
    public void InsercionEnOrdenMezcladoMantieneBusquedasYAltura()
    {
        var arbol = new ArbolAVL<int, int>();
        for (int i = 0; i < 1000; i++)
            Assert.True(arbol.Insertar((i * 37) % 1000, i));

        Assert.True(arbol.Altura < 1.44 * Math.Log2(arbol.Cantidad + 2));
        for (int clave = 0; clave < 1000; clave++)
            Assert.True(arbol.IntentarObtener(clave, out _));
        int[] claves = new int[1000];
        int indice = 0;
        arbol.RecorrerInorden((clave, _) => claves[indice++] = clave);
        Assert.Equal(Enumerable.Range(0, 1000), claves);
    }

    [Theory]
    [InlineData(30, 20, 10)]
    [InlineData(10, 20, 30)]
    [InlineData(30, 10, 20)]
    [InlineData(10, 30, 20)]
    public void RotaEnLosCuatroCasos(int a, int b, int c)
    {
        var arbol = new ArbolAVL<int, int>();
        arbol.Insertar(a, a);
        arbol.Insertar(b, b);
        arbol.Insertar(c, c);

        Assert.Equal(2, arbol.Altura);
        Assert.Equal(new[] { 10, 20, 30 }, arbol.ValoresEnOrden());
    }

    [Fact]
    public void VacioDuplicadoYClaveAusenteTienenRespuestaControlada()
    {
        var arbol = new ArbolAVL<string, string>();
        Assert.Empty(arbol.Inorden());
        Assert.False(arbol.IntentarObtener("P001", out _));
        Assert.Null(arbol.Buscar("P001"));
        Assert.False(arbol.Eliminar("P001"));

        Assert.True(arbol.Insertar("P001", "original"));
        Assert.False(arbol.Insertar("P001", "otro"));
        Assert.Equal(1, arbol.Cantidad);
        Assert.Equal("original", arbol.Buscar("P001"));
    }

    [Fact]
    public void EliminarRaizConDosHijosConservaArbolOrdenado()
    {
        var arbol = new ArbolAVL<int, int>();
        foreach (int clave in new[] { 40, 20, 60, 10, 30, 50, 70, 45, 55 })
            arbol.Insertar(clave, clave);

        Assert.True(arbol.Eliminar(40));
        Assert.False(arbol.Eliminar(40));
        Assert.Equal(8, arbol.Cantidad);
        Assert.Equal(new[] { 10, 20, 30, 45, 50, 55, 60, 70 }, arbol.Inorden());
        Assert.True(arbol.Altura < 1.44 * Math.Log2(arbol.Cantidad + 2));
    }

    [Fact]
    public void EliminarTodosLosNodosMantieneBusquedaCoherente()
    {
        var arbol = new ArbolAVL<int, int>();
        for (int i = 0; i < 200; i++) arbol.Insertar(i, i);

        for (int i = 0; i < 200; i += 2) Assert.True(arbol.Eliminar(i));
        Assert.Equal(100, arbol.Cantidad);
        for (int i = 0; i < 200; i++)
            Assert.Equal(i % 2 == 1, arbol.IntentarObtener(i, out _));
        Assert.True(arbol.Altura < 1.44 * Math.Log2(arbol.Cantidad + 2));
    }
}

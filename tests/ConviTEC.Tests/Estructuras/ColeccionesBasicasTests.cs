using System;
using ConviTEC.Core.Estructuras;

namespace ConviTEC.Tests.Estructuras;

public class ColeccionesBasicasTests
{
    [Fact]
    public void ListaDinamicaCreceYRemueveSinPerderElOrden()
    {
        ListaDinamica<int> lista = new(1);
        for (int i = 0; i < 10; i++)
            lista.Agregar(i);

        Assert.True(lista.Capacidad >= 10);
        Assert.Equal(10, lista.Cantidad);
        Assert.Equal(0, lista.RemoverEn(0));
        Assert.Equal(5, lista.RemoverEn(4));
        Assert.Equal(9, lista.RemoverEn(lista.Cantidad - 1));
        Assert.Equal(new[] { 1, 2, 3, 4, 6, 7, 8 }, lista.ComoArreglo());

        int[] copia = lista.ComoArreglo();
        copia[0] = -1;
        Assert.Equal(1, lista.Obtener(0));
    }

    [Fact]
    public void ListaDinamicaControlaIndicesInvalidosYVacia()
    {
        ListaDinamica<int> lista = new();
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.Obtener(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.RemoverEn(0));
        lista.Agregar(42);
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.Obtener(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.RemoverEn(1));
        Assert.Equal(42, lista.RemoverEn(0));
        Assert.Empty(lista.ComoArreglo());
    }

    [Fact]
    public void ListaEnlazadaRemueveCabezaCentroYCola()
    {
        ListaEnlazada<string> lista = new();
        Assert.False(lista.Remover("ausente"));
        lista.AgregarAlFinal("A");
        lista.AgregarAlFinal("B");
        lista.AgregarAlFinal("C");
        lista.AgregarAlFinal("D");

        Assert.True(lista.Remover("A"));
        Assert.True(lista.Remover("C"));
        Assert.True(lista.Remover("D"));
        Assert.Equal(1, lista.Cantidad);
        Assert.Equal(new[] { "B" }, lista.ComoArreglo());

        string recorrido = string.Empty;
        lista.Recorrer(valor => recorrido += valor);
        Assert.Equal("B", recorrido);

        Assert.True(lista.Remover("B"));
        Assert.Empty(lista.ComoArreglo());
        lista.AgregarAlFinal("nuevo");
        Assert.Equal(new[] { "nuevo" }, lista.ComoArreglo());
    }

    [Fact]
    public void ListaEnlazadaRemueveSoloPrimeraOcurrencia()
    {
        ListaEnlazada<int> lista = new();
        lista.AgregarAlFinal(7);
        lista.AgregarAlFinal(7);
        Assert.True(lista.Remover(7));
        Assert.Equal(1, lista.Cantidad);
        Assert.Equal(7, lista.ComoArreglo()[0]);
    }

    [Fact]
    public void ListaDinamicaReemplazaPorPosicionSinCambiarLaCantidad()
    {
        ListaDinamica<string> lista = new();
        lista.Agregar("a");
        lista.Agregar("b");
        lista.Agregar("c");

        Assert.Equal("b", lista.Reemplazar(1, "B"));
        Assert.Equal(new[] { "a", "B", "c" }, lista.ComoArreglo());
        Assert.Equal(3, lista.Cantidad);
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.Reemplazar(3, "x"));
        Assert.Throws<ArgumentOutOfRangeException>(() => lista.Reemplazar(-1, "x"));
    }
}

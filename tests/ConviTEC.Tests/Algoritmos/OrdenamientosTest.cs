using ConviTEC.Core.Algoritmos;

namespace ConviTEC.Tests.Algoritmos;

public class OrdenamientosTests
{
    private sealed record Elemento(int Clave, string Id);

    [Fact]
    public void MergeSortOrdenaInvertidoConDuplicados()
    {
        int[] datos = { 5, 4, 4, 3, 2, 1 };

        Ordenamientos.MergeSort(datos, (a, b) => a.CompareTo(b));

        Assert.Equal(new[] { 1, 2, 3, 4, 4, 5 }, datos);
    }

    [Fact]
    public void MergeSortConservaElOrdenDeElementosEmpatados()
    {
        Elemento[] datos =
        {
            new(2, "a"), new(1, "b"), new(2, "c"), new(1, "d"), new(2, "e")
        };

        Ordenamientos.MergeSort(datos, (a, b) => a.Clave.CompareTo(b.Clave));

        Assert.Equal(new[] { "b", "d", "a", "c", "e" }, datos.Select(x => x.Id));
    }

    [Fact]
    public void MergeSortAceptaVacioYUnElemento()
    {
        int[] vacio = Array.Empty<int>();
        int[] uno = { 42 };

        Ordenamientos.MergeSort(vacio, (a, b) => a.CompareTo(b));
        Ordenamientos.MergeSort(uno, (a, b) => a.CompareTo(b));

        Assert.Empty(vacio);
        Assert.Equal(42, Assert.Single(uno));
    }
}

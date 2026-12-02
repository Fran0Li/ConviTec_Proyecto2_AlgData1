using ConviTEC.Core.Estructuras;

namespace ConviTEC.Tests.Estructuras;

public class TablaHashTests
{
    private sealed class ClaveColision
    {
        public int Id { get; }

        public ClaveColision(int id) => Id = id;

        public override bool Equals(object? obj) => obj is ClaveColision otra && Id == otra.Id;

        public override int GetHashCode() => 3;
    }

    [Fact]
    public void ColisionesActualizacionYEliminacionConservanLasOtrasClaves()
    {
        TablaHash<ClaveColision, string> tabla = new(8);
        tabla.Poner(new ClaveColision(1), "uno");
        tabla.Poner(new ClaveColision(2), "dos");
        tabla.Poner(new ClaveColision(3), "tres");

        Assert.True(tabla.Obtener(new ClaveColision(2), out string valor));
        Assert.Equal("dos", valor);
        tabla.Poner(new ClaveColision(2), "DOS");
        Assert.Equal(3, tabla.Cantidad);
        Assert.True(tabla.Obtener(new ClaveColision(2), out valor));
        Assert.Equal("DOS", valor);

        Assert.True(tabla.Quitar(new ClaveColision(2)));
        Assert.False(tabla.Obtener(new ClaveColision(2), out _));
        Assert.True(tabla.Contiene(new ClaveColision(1)));
        Assert.True(tabla.Contiene(new ClaveColision(3)));
        Assert.True(tabla.Quitar(new ClaveColision(3)));
        Assert.True(tabla.Quitar(new ClaveColision(1)));
        Assert.False(tabla.Quitar(new ClaveColision(1)));
        Assert.Equal(0, tabla.Cantidad);
    }

    [Fact]
    public void CrecimientoConservaTodosLosValoresYClaveAusenteDevuelveFalso()
    {
        TablaHash<int, int> tabla = new(1);
        for (int i = 0; i < 100; i++)
            tabla.Poner(i, i * 10);

        Assert.True(tabla.Capacidad > 1);
        Assert.Equal(100, tabla.Cantidad);
        for (int i = 0; i < 100; i++)
        {
            Assert.True(tabla.Obtener(i, out int valor));
            Assert.Equal(i * 10, valor);
        }

        Assert.False(tabla.Obtener(1000, out int ausente));
        Assert.Equal(0, ausente);
        Assert.False(tabla.Contiene(1000));
    }

    [Fact]
    public void RecorrerVisitaCadaParUnaVez()
    {
        TablaHash<string, int> tabla = new();
        tabla.Poner("A", 10);
        tabla.Poner("B", 20);
        tabla.Poner("A", 30);

        int suma = 0;
        int visitados = 0;
        tabla.Recorrer((_, valor) => { suma += valor; visitados++; });

        Assert.Equal(2, visitados);
        Assert.Equal(50, suma);
    }
}

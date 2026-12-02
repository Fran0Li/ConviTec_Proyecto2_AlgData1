using ConviTEC.Core.Contratos;
using ConviTEC.Core.Mensajes;
using ConviTEC.Core.Modelos;
using ConviTEC.Core.Servicios;
using ConviTEC.Persistencia;

namespace ConviTEC.Tests.Servicios;

// Ejecuta el contrato común de reservas contra el AVL real y la persistencia real.
public class ServicioInventarioRealTests : ContratoInventarioReservasTests, IDisposable
{
    private readonly List<string> carpetas = new List<string>();

    protected override IInventarioReservas Crear(params (string Codigo, int Cantidad)[] productos)
    {
        Producto[] catalogo = new Producto[productos.Length];
        LineaInventario[] inicial = new LineaInventario[productos.Length];
        for (int i = 0; i < productos.Length; i++)
        {
            catalogo[i] = new Producto(productos[i].Codigo, productos[i].Codigo, "", "", 100);
            inicial[i] = new LineaInventario(productos[i].Codigo, productos[i].Cantidad, 0);
        }
        return new ServicioInventario(catalogo, inicial, Repositorio());
    }

    [Fact]
    public void Incorporar_PersisteYNoReduceLoReservado()
    {
        RepositorioSedeArchivos repo = Repositorio();
        Producto[] catalogo = { new Producto("P1", "Uno", "", "", 100) };
        ServicioInventario inv = new ServicioInventario(catalogo,
            new[] { new LineaInventario("P1", 10, 0) }, repo);
        Assert.True(inv.Reservar(new[] { new LineaReserva("P1", 4) }, out _));

        inv.IncorporarUnidades("P1", 3);

        Assert.Equal(9, inv.Disponible("P1"));
        Assert.Equal(13, repo.LeerInventario()[0].Cantidad);
        Assert.Equal(4, repo.LeerInventario()[0].Reservado);
    }

    [Fact]
    public void CopiaGlobal_ActualizaParcialYReemplazaPorMensajes()
    {
        RepositorioSedeArchivos repo = Repositorio();
        Producto[] catalogo = {
            new Producto("P1", "Uno", "", "", 100),
            new Producto("P2", "Dos", "", "", 200)
        };
        ServicioInventario local = new ServicioInventario(catalogo,
            new[] { new LineaInventario("P1", 5, 0) }, repo);
        ServicioInventarioGlobal global = new ServicioInventarioGlobal("LIB", new[] { "LIB", "SJO" },
            catalogo, local, new InventarioDeSede[0], repo);
        Assert.Equal(5, global.Disponible("LIB", "P1"));
        Assert.Equal(0, global.Disponible("SJO", "P1"));

        global.ReemplazarSede("SJO", new[] { new LineaMensaje("P1", 7), new LineaMensaje("P2", 8) });
        global.ActualizarSede("SJO", new[] { new LineaMensaje("P1", 3) });
        Assert.Equal(3, global.Disponible("SJO", "P1"));
        Assert.Equal(8, global.Disponible("SJO", "P2"));
        Assert.Equal(3, repo.LeerInventarioGlobal()[0].Lineas[0].Cantidad);

        global.ReemplazarSede("SJO", new[] { new LineaMensaje("P2", 2) });
        Assert.Equal(0, global.Disponible("SJO", "P1"));
        Assert.Equal(2, global.Disponible("SJO", "P2"));
    }

    private RepositorioSedeArchivos Repositorio()
    {
        string carpeta = Path.Combine(Path.GetTempPath(), "convitec-a-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(carpeta);
        carpetas.Add(carpeta);
        return new RepositorioSedeArchivos(carpeta);
    }

    public void Dispose()
    {
        for (int i = 0; i < carpetas.Count; i++)
            if (Directory.Exists(carpetas[i])) Directory.Delete(carpetas[i], true);
    }
}

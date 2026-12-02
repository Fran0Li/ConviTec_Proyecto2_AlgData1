using ConviTEC.Core.Modelos;
using ConviTEC.Core.Servicios;
using ConviTEC.Persistencia;

namespace ConviTEC.Tests.Servicios;

public class ServicioEstadisticasTests : IDisposable
{
    private readonly string carpeta = Path.Combine(Path.GetTempPath(), "convitec-estadisticas-" + Guid.NewGuid().ToString("N"));
    private readonly RepositorioSedeArchivos repositorio;
    private readonly ServicioEstadisticas servicio;

    public ServicioEstadisticasTests()
    {
        Directory.CreateDirectory(carpeta);
        repositorio = new RepositorioSedeArchivos(carpeta);
        servicio = new ServicioEstadisticas(repositorio);
    }

    public void Dispose()
    {
        if (Directory.Exists(carpeta))
            Directory.Delete(carpeta, true);
    }

    [Fact]
    public void ProductoEstrella_UsaIngresosMientrasMasVendidosUsaUnidades()
    {
        Pedido pedido = Entregado("LIB-0001", 5,
            Detalle("P001", "Agua", 10, 100m),
            Detalle("P002", "Café", 2, 1000m));
        repositorio.GuardarVentas(new[] { Venta.DesdePedido(pedido) });

        EstadisticaProducto? estrella = servicio.ProductoEstrella();
        EstadisticaProducto[] masVendidos = servicio.MasVendidos();

        Assert.NotNull(estrella);
        Assert.Equal("P002", estrella.CodigoProducto);
        Assert.Equal(2000m, estrella.Ingresos);
        Assert.Equal(new[] { "P001", "P002" }, masVendidos.Select(p => p.CodigoProducto));
        Assert.Equal(10, masVendidos[0].UnidadesVendidas);
    }

    [Fact]
    public void ProductoEstrella_YMasVendidos_DesempatanPorCodigo()
    {
        Pedido pedido = Entregado("LIB-0001", 5,
            Detalle("P020", "Segundo", 2, 500m),
            Detalle("P010", "Primero", 2, 500m));
        repositorio.GuardarVentas(new[] { Venta.DesdePedido(pedido) });

        Assert.Equal("P010", servicio.ProductoEstrella()!.CodigoProducto);
        Assert.Equal(new[] { "P010", "P020" }, servicio.MasVendidos().Select(p => p.CodigoProducto));
    }

    [Fact]
    public void PeoresPedidos_ExcluyePendientes_YOrdenaPorRendimiento()
    {
        Pedido lento = Entregado("LIB-0001", 20, Detalle("P001", "Agua", 1, 100m));
        Pedido rapido = Entregado("LIB-0002", 5, Detalle("P001", "Agua", 1, 100m));
        Pedido pendiente = new Pedido("LIB-0003", "LIB", "Liberia", DateTime.Now,
            new[] { Detalle("P001", "Agua", 1, 1m) });
        pendiente.Confirmar();
        repositorio.GuardarPedidos(new[] { rapido, pendiente, lento });

        Assert.Equal(new[] { "LIB-0001" }, servicio.PeoresPedidos(1).Select(p => p.Id));
        Assert.Equal(new[] { "LIB-0001", "LIB-0002" }, servicio.PeoresPedidos(10).Select(p => p.Id));
    }

    [Fact]
    public void HistorialVentas_YEstadisticas_LeenCambiosRecientes()
    {
        Assert.Empty(servicio.HistorialVentas());
        Assert.Null(servicio.ProductoEstrella());
        Assert.Empty(servicio.MasVendidos());

        Pedido antiguo = Entregado("LIB-0001", 10, Detalle("P001", "Agua", 1, 100m));
        Pedido reciente = Entregado("LIB-0002", 10, Detalle("P002", "Café", 1, 200m));
        Venta ventaAntigua = Venta.DesdePedido(antiguo);
        Venta ventaReciente = Venta.DesdePedido(reciente);
        ventaAntigua.Fecha = new DateTime(2026, 11, 1);
        ventaReciente.Fecha = new DateTime(2026, 11, 2);
        repositorio.GuardarVentas(new[] { ventaAntigua, ventaReciente });

        Assert.Equal(new[] { ventaReciente.Id, ventaAntigua.Id }, servicio.HistorialVentas().Select(v => v.Id));
        Assert.Equal("P002", servicio.ProductoEstrella()!.CodigoProducto);
    }

    private static DetallePedido Detalle(string codigo, string nombre, int cantidad, decimal precio)
    {
        return new DetallePedido(codigo, nombre, cantidad, precio, "LIB");
    }

    private static Pedido Entregado(string id, int minutos, params DetallePedido[] detalles)
    {
        Pedido pedido = new Pedido(id, "LIB", "Liberia", new DateTime(2026, 11, 1), detalles);
        pedido.Confirmar();
        pedido.MarcarEntregado(new DateTime(2026, 11, 1, 10, 0, 0), minutos);
        return pedido;
    }
}

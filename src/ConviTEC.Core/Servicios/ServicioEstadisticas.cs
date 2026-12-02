using System;
using ConviTEC.Core.Algoritmos;
using ConviTEC.Core.Contratos;
using ConviTEC.Core.Estructuras;
using ConviTEC.Core.Modelos;

namespace ConviTEC.Core.Servicios;

// Resultado de las estadísticas de ventas de un producto.
public class EstadisticaProducto
{
    public string CodigoProducto { get; }
    public string NombreProducto { get; }
    public int UnidadesVendidas { get; internal set; }
    public decimal Ingresos { get; internal set; }

    public EstadisticaProducto(string codigoProducto, string nombreProducto)
    {
        CodigoProducto = codigoProducto;
        NombreProducto = nombreProducto;
    }
}

// Calcula las estadísticas a partir de los archivos de la sede; cada consulta lee los datos actuales.
public class ServicioEstadisticas
{
    private readonly IRepositorioSede repositorio;

    public ServicioEstadisticas(IRepositorioSede repositorio)
    {
        this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
    }

    public Venta[] HistorialVentas()
    {
        Venta[] ventas = repositorio.LeerVentas();
        Ordenamientos.MergeSort(ventas, (a, b) =>
        {
            int fecha = b.Fecha.CompareTo(a.Fecha);
            return fecha != 0 ? fecha : string.CompareOrdinal(a.Id, b.Id);
        });
        return ventas;
    }

    // El producto estrella genera más ingresos; si hay empate gana el código menor.
    public EstadisticaProducto? ProductoEstrella()
    {
        TablaHash<string, EstadisticaProducto> totales = AcumularProductos();
        EstadisticaProducto? estrella = null;
        totales.Recorrer((_, producto) =>
        {
            if (estrella == null || producto.Ingresos > estrella.Ingresos ||
                (producto.Ingresos == estrella.Ingresos &&
                 string.CompareOrdinal(producto.CodigoProducto, estrella.CodigoProducto) < 0))
                estrella = producto;
        });
        return estrella;
    }

    // Orden descendente por unidades y, ante un empate, ascendente por código.
    public EstadisticaProducto[] MasVendidos()
    {
        TablaHash<string, EstadisticaProducto> totales = AcumularProductos();
        EstadisticaProducto[] resultado = new EstadisticaProducto[totales.Cantidad];
        int indice = 0;
        totales.Recorrer((_, producto) => resultado[indice++] = producto);
        Ordenamientos.MergeSort(resultado, (a, b) =>
        {
            int unidades = b.UnidadesVendidas.CompareTo(a.UnidadesVendidas);
            return unidades != 0 ? unidades : string.CompareOrdinal(a.CodigoProducto, b.CodigoProducto);
        });
        return resultado;
    }

    // El montículo deja primero los pedidos entregados con menor ingreso por minuto de traslado.
    public Pedido[] PeoresPedidos(int k)
    {
        if (k <= 0)
            throw new ArgumentOutOfRangeException(nameof(k), "La cantidad debe ser mayor que cero.");

        Pedido[] pedidos = repositorio.LeerPedidos();
        MonticuloMin<Pedido> monticulo = new MonticuloMin<Pedido>((a, b) =>
        {
            int rendimiento = a.Rendimiento.CompareTo(b.Rendimiento);
            return rendimiento != 0 ? rendimiento : string.CompareOrdinal(a.Id, b.Id);
        });

        int entregados = 0;
        for (int i = 0; i < pedidos.Length; i++)
        {
            if (pedidos[i].Estado == EstadoPedido.Entregado)
            {
                monticulo.Insertar(pedidos[i]);
                entregados++;
            }
        }

        int cantidad = Math.Min(k, entregados);
        Pedido[] resultado = new Pedido[cantidad];
        for (int i = 0; i < cantidad; i++)
            resultado[i] = monticulo.ExtraerMin();
        return resultado;
    }

    private TablaHash<string, EstadisticaProducto> AcumularProductos()
    {
        TablaHash<string, EstadisticaProducto> totales = new TablaHash<string, EstadisticaProducto>();
        Venta[] ventas = repositorio.LeerVentas();

        for (int i = 0; i < ventas.Length; i++)
        {
            DetallePedido[] detalles = ventas[i].Detalles;
            for (int j = 0; j < detalles.Length; j++)
            {
                DetallePedido detalle = detalles[j];
                if (!totales.Obtener(detalle.CodigoProducto, out var acumulado))
                {
                    acumulado = new EstadisticaProducto(detalle.CodigoProducto, detalle.NombreProducto);
                    totales.Poner(detalle.CodigoProducto, acumulado);
                }

                // Un mismo producto puede aparecer en varias ventas y provenir de distintas sedes.
                acumulado!.UnidadesVendidas = checked(acumulado.UnidadesVendidas + detalle.Cantidad);
                acumulado.Ingresos += detalle.Subtotal;
            }
        }
        return totales;
    }
}

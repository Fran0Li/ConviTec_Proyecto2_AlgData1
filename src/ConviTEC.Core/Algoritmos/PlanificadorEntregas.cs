using System;
using ConviTEC.Core.Estructuras;
using ConviTEC.Core.Grafo;
using ConviTEC.Core.Modelos;

namespace ConviTEC.Core.Algoritmos;

// Planificador voraz: desde donde está el vehículo, va al destino pendiente más cercano
// (Dijkstra) y repite desde ahí hasta entregar todo lo alcanzable.
//
// Los pedidos que faltan por entregar van en una ListaEnlazada (rol A, diseño Tabla 10). En cada parada
// se quitan los pedidos de ese destino, que pueden estar en cualquier posición: en una lista enlazada
// quitar es cambiar un enlace, sin correr los demás elementos como pasaría en un arreglo.
public class PlanificadorEntregas
{
    private readonly GrafoDistribucion grafo;

    public PlanificadorEntregas(GrafoDistribucion grafo)
    {
        this.grafo = grafo ?? throw new ArgumentNullException(nameof(grafo));
    }

    // Recorrido completo de una salida
    public Recorrido Planificar(Sede sede, Pedido[] pedidos, DateTime salida)
    {
        if (sede == null)
            throw new ArgumentNullException(nameof(sede));
        if (pedidos == null)
            throw new ArgumentNullException(nameof(pedidos));
        if (!grafo.ExisteUbicacion(sede.Ubicacion))
            throw new ArgumentException("La sede '" + sede.Ubicacion + "' no está en la red de distribución.", nameof(sede));

        ListaEnlazada<Pedido> pendientes = Pendientes(pedidos);
        // Las paradas se van agregando en el orden en que se visitan (ListaDinamica, diseño Tabla 10).
        var paradas = new ListaDinamica<ParadaRecorrido>();
        string actual = grafo.NombreDe(grafo.IndiceDe(sede.Ubicacion));
        int acumulado = 0;

        ParadaRecorrido? parada = SiguienteParada(actual, pendientes, acumulado);
        while (parada != null)
        {
            paradas.Agregar(parada);
            actual = parada.Destino;
            acumulado = parada.TiempoAcumulado;
            parada = SiguienteParada(actual, pendientes, acumulado);
        }

        var recorrido = new Recorrido();
        recorrido.CodigoSede = sede.Codigo;
        recorrido.UbicacionInicial = sede.Ubicacion;
        recorrido.FechaSalida = salida;
        recorrido.Paradas = paradas.ComoArreglo();
        // Lo que quedó en la lista no se pudo entregar (destino inexistente o inalcanzable).
        recorrido.IdsPedidosNoAlcanzables = Ids(pendientes.ComoArreglo());
        return recorrido;
    }

    // Un solo paso ("calcular el siguiente punto de entrega"): la próxima parada desde la
    // ubicación actual, o null si no queda nada alcanzable. TiempoAcumulado = TiempoTramo.
    public ParadaRecorrido? SiguienteEntrega(string ubicacionActual, Pedido[] pedidos)
    {
        if (pedidos == null)
            throw new ArgumentNullException(nameof(pedidos));
        if (!grafo.ExisteUbicacion(ubicacionActual))
            throw new ArgumentException("La ubicación '" + ubicacionActual + "' no está en la red de distribución.", nameof(ubicacionActual));

        string actual = grafo.NombreDe(grafo.IndiceDe(ubicacionActual));
        return SiguienteParada(actual, Pendientes(pedidos), 0);
    }

    // Dijkstra desde "actual" y elige el pedido pendiente más cercano.
    // En empate gana el primero de la lista. Quita de la lista los de ese destino.
    private ParadaRecorrido? SiguienteParada(string actual, ListaEnlazada<Pedido> pendientes, int acumulado)
    {
        ResultadoDijkstra dijkstra = Dijkstra.Calcular(grafo, actual);
        Pedido[] pedidos = pendientes.ComoArreglo();

        int elegido = -1;
        int mejorTiempo = 0;
        for (int i = 0; i < pedidos.Length; i++)
        {
            if (!grafo.ExisteUbicacion(pedidos[i].Destino))
                continue;

            int tiempo = dijkstra.TiempoHasta(pedidos[i].Destino);
            if (tiempo == ResultadoDijkstra.Inalcanzable)
                continue;

            if (elegido == -1 || tiempo < mejorTiempo)
            {
                elegido = i;
                mejorTiempo = tiempo;
            }
        }

        if (elegido == -1)
            return null;

        string destino = grafo.NombreDe(grafo.IndiceDe(pedidos[elegido].Destino));

        var parada = new ParadaRecorrido();
        parada.Destino = destino;
        parada.Camino = dijkstra.CaminoHasta(destino);
        parada.TiempoTramo = mejorTiempo;
        parada.TiempoAcumulado = acumulado + mejorTiempo;
        parada.IdsPedidos = EntregarTodosEn(destino, pendientes);
        return parada;
    }

    // Quita de la lista todos los pedidos con ese destino y devuelve sus ids
    private string[] EntregarTodosEn(string destino, ListaEnlazada<Pedido> pendientes)
    {
        int indiceDestino = grafo.IndiceDe(destino);
        Pedido[] actuales = pendientes.ComoArreglo();
        var ids = new ListaDinamica<string>();
        for (int i = 0; i < actuales.Length; i++)
        {
            if (grafo.IndiceDe(actuales[i].Destino) == indiceDestino)
            {
                pendientes.Remover(actuales[i]);
                ids.Agregar(actuales[i].Id);
            }
        }
        return ids.ComoArreglo();
    }

    // Arma la lista con los pedidos que están Pendientes, en el orden en que llegaron
    private static ListaEnlazada<Pedido> Pendientes(Pedido[] pedidos)
    {
        var lista = new ListaEnlazada<Pedido>();
        for (int i = 0; i < pedidos.Length; i++)
        {
            if (EsPendiente(pedidos[i]))
                lista.AgregarAlFinal(pedidos[i]);
        }
        return lista;
    }

    private static string[] Ids(Pedido[] pedidos)
    {
        string[] ids = new string[pedidos.Length];
        for (int i = 0; i < pedidos.Length; i++)
            ids[i] = pedidos[i].Id;
        return ids;
    }

    private static bool EsPendiente(Pedido pedido)
    {
        return pedido != null && pedido.Estado == EstadoPedido.Pendiente;
    }
}
using ConviTEC.Core.Contratos;
using ConviTEC.Core.Mensajes;
using ConviTEC.Core.Modelos;
using ConviTEC.Core.Servicios;

namespace ConviTEC.Tests.Servicios;

// Pruebas de lo que hace el rol C al arrancar la sede y cada 30 segundos (diseño 5.10, pasos 3 a 5).
// La sede es LIM. El bus es falso: se puede hacer fallar la conexión y se guarda a quién le entrega
// los mensajes, para meter mensajes "como si llegaran de RabbitMQ".
public class ConexionMensajeriaTests
{
    private DateTime ahora = new DateTime(2026, 12, 2, 10, 0, 0);
    private readonly InventarioFalso inventario = new InventarioFalso(("P040", 10));
    private readonly InventarioGlobalFalso global = new InventarioGlobalFalso("LIB", "ALA", "SJO", "LIM")
        .Producto("P040", "Agua 600 ml", 500m);
    private readonly RegistroReservasFalso registroReservas = new RegistroReservasFalso();
    private readonly RegistroPedidosFalso registroPedidos = new RegistroPedidosFalso();
    private readonly BusConInicio bus = new BusConInicio();
    private readonly List<string> avisos = new List<string>();
    private readonly ServicioReservas reservas;
    private readonly ConexionMensajeria conexion;

    public ConexionMensajeriaTests()
    {
        reservas = new ServicioReservas("LIM", inventario, registroReservas, bus, () => ahora, _ => { });
        conexion = Crear(reservas, bus);
    }

    // Arma la parte del rol C de la sede sobre los mismos inventario y registros (los "archivos").
    private ConexionMensajeria Crear(ServicioReservas servicioReservas, IBusMensajes conBus)
    {
        var pedidos = new ServicioPedidos("LIM", "Limón", inventario, global, registroPedidos,
            ServicioPedidosTests.Rutas(), conBus, TimeSpan.FromSeconds(10), () => ahora, _ => { });
        var sincronizacion = new ServicioSincronizacion("LIM", inventario, global, conBus, _ => { });
        return new ConexionMensajeria("LIM", conBus, servicioReservas, pedidos, sincronizacion, avisos.Add);
    }

    // Una reserva que SJO le pidió a LIM, apartada y pendiente.
    private async Task ApartarParaSjoAsync(string idReserva, int cantidad)
    {
        await bus.LlegaAsync(Sobre.ParaSede("SJO", "LIM",
            new SolicitudReserva(idReserva, "SJO-0001", new[] { new LineaMensaje("P040", cantidad) })));
    }

    // Así queda un pedido si la sede se apaga mientras espera reservas: Registrado y con lo local apartado.
    private Pedido PedidoAMedias()
    {
        var pedido = new Pedido("LIM-0007", "LIM", "San José", ahora, new[]
        {
            new DetallePedido("P040", "Agua 600 ml", 2, 500m, "LIM"),
            new DetallePedido("P040", "Agua 600 ml", 3, 500m, "SJO")
        });
        registroPedidos.Guardar(pedido);
        inventario.Reservar(new[] { new LineaReserva("P040", 2) }, out _);
        return pedido;
    }

    private T[] Enviados<T>() where T : ContenidoMensaje =>
        bus.Enviados.Where(s => s.Contenido is T).Select(s => (T)s.Contenido).ToArray();

    [Fact]
    public async Task Iniciar_ConRabbitMQ_CancelaLoPendienteYPideSincronizacion()
    {
        Pedido pedido = PedidoAMedias();

        await conexion.IniciarAsync();

        Assert.True(conexion.BusIniciado);
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.Equal(0, inventario.Reservado("P040"));
        // Como el bus se conectó antes de cancelar, el aviso a SJO sí salió.
        Assert.Equal("LIM-0007-SJO", Assert.Single(Enviados<LiberarReserva>()).IdReserva);
        Assert.Single(Enviados<SolicitudSincronizacion>());
        // Y anuncia su propio inventario a las que ya estaban encendidas.
        Assert.Equal("P040", Assert.Single(Assert.Single(Enviados<ActualizacionInventario>()).Lineas).Codigo);
    }

    [Fact]
    public async Task Iniciar_SinRabbitMQ_NoLanzaYCancelaIgualLoLocal()
    {
        Pedido pedido = PedidoAMedias();
        bus.FallarAlConectar = true;

        await conexion.IniciarAsync();

        Assert.False(conexion.BusIniciado);
        Assert.Equal(EstadoPedido.Cancelado, pedido.Estado);
        Assert.Equal(0, inventario.Reservado("P040"));
        Assert.Empty(bus.Enviados);   // no hay a quién mandarle nada; lo de SJO vence solo a los 5 min
        Assert.Contains(avisos, a => a.Contains("modo local"));
    }

    [Fact]
    public async Task Iniciar_LiberaLasReservasQueVencieronConLaSedeApagada()
    {
        await conexion.IniciarAsync();
        await ApartarParaSjoAsync("SJO-0001-LIM", 4);
        Assert.Equal(4, inventario.Reservado("P040"));

        // La sede se apaga y vuelve 6 minutos después: servicios nuevos, mismos archivos.
        ahora = ahora.AddMinutes(6);
        var otroBus = new BusConInicio();
        var reservasNuevas = new ServicioReservas("LIM", inventario, registroReservas, otroBus, () => ahora, _ => { });
        await Crear(reservasNuevas, otroBus).IniciarAsync();

        Assert.Equal(0, inventario.Reservado("P040"));
        Assert.Equal(EstadoReserva.Liberada, registroReservas.Buscar("SJO-0001-LIM")!.Estado);
    }

    [Fact]
    public async Task Revisar_LiberaLasVencidasYNoLasRecientes()
    {
        await conexion.IniciarAsync();
        await ApartarParaSjoAsync("SJO-0001-LIM", 4);
        ahora = ahora.AddMinutes(3);
        await ApartarParaSjoAsync("SJO-0002-LIM", 1);

        ahora = ahora.AddMinutes(2);   // la primera cumple 5 min; la segunda, 2
        await conexion.RevisarAsync();

        Assert.Equal(1, inventario.Reservado("P040"));
        Assert.Equal(EstadoReserva.Liberada, registroReservas.Buscar("SJO-0001-LIM")!.Estado);
        Assert.Equal(EstadoReserva.Pendiente, registroReservas.Buscar("SJO-0002-LIM")!.Estado);
    }

    [Fact]
    public async Task Revisar_SiRabbitMQLlegaDespues_SeConectaYPideSincronizacion()
    {
        bus.FallarAlConectar = true;
        await conexion.IniciarAsync();
        Assert.False(conexion.BusIniciado);

        bus.FallarAlConectar = false;   // ahora sí levantaron RabbitMQ
        await conexion.RevisarAsync();

        Assert.True(conexion.BusIniciado);
        Assert.Single(Enviados<SolicitudSincronizacion>());
        Assert.Single(Enviados<ActualizacionInventario>());

        // Ya conectada, las siguientes revisiones no vuelven a conectar ni a pedir sincronización.
        await conexion.RevisarAsync();
        Assert.Equal(1, bus.VecesIniciado);
        Assert.Single(Enviados<SolicitudSincronizacion>());
    }

    [Fact]
    public async Task LosMensajesQueLleganVanAlServicioQueCorresponde()
    {
        await conexion.IniciarAsync();

        // Una SolicitudReserva la atiende ServicioReservas (contesta con RespuestaReserva).
        await ApartarParaSjoAsync("SJO-0001-LIM", 2);
        RespuestaReserva respuesta = Assert.Single(Enviados<RespuestaReserva>());
        Assert.True(respuesta.Aceptada);

        // Una SolicitudSincronizacion la atiende ServicioSincronizacion (contesta con EstadoInventario).
        await bus.LlegaAsync(Sobre.ParaTodas("ALA", new SolicitudSincronizacion()));
        Assert.Single(Enviados<EstadoInventario>());
    }

    [Fact]
    public void Constructor_DatosFaltantes_LanzaExcepcion()
    {
        var pedidos = new ServicioPedidos("LIM", "Limón", inventario, global, registroPedidos,
            ServicioPedidosTests.Rutas(), bus);
        var sincronizacion = new ServicioSincronizacion("LIM", inventario, global, bus, _ => { });

        Assert.Throws<ArgumentException>(() => new ConexionMensajeria("", bus, reservas, pedidos, sincronizacion));
        Assert.Throws<ArgumentNullException>(() => new ConexionMensajeria("LIM", null!, reservas, pedidos, sincronizacion));
    }
}

// Bus falso que se puede hacer fallar al conectar y que guarda a quién entregarle los mensajes.
public class BusConInicio : IBusMensajes
{
    private Func<Sobre, Task>? alRecibir;

    public List<Sobre> Enviados { get; } = new List<Sobre>();
    public bool FallarAlConectar { get; set; }
    public int VecesIniciado { get; private set; }

    public bool Conectado => alRecibir != null;

    public Task IniciarAsync(Func<Sobre, Task> alRecibir)
    {
        if (FallarAlConectar)
            throw new InvalidOperationException("No se pudo conectar a RabbitMQ (falso).");
        this.alRecibir = alRecibir;
        VecesIniciado++;
        return Task.CompletedTask;
    }

    public Task EnviarAsync(Sobre sobre)
    {
        if (alRecibir == null)
            throw new InvalidOperationException("No hay conexión con RabbitMQ (falso).");
        Enviados.Add(sobre);
        return Task.CompletedTask;
    }

    public Task DetenerAsync() => Task.CompletedTask;

    // Simula que RabbitMQ le entrega un mensaje a la sede.
    public Task LlegaAsync(Sobre sobre) => alRecibir!(sobre);
}

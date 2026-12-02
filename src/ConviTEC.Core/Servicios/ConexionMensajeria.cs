using System;
using System.Threading.Tasks;
using ConviTEC.Core.Contratos;

namespace ConviTEC.Core.Servicios;

// Junta las tres piezas del rol C con el bus de la sede: un solo despachador que reparte los
// mensajes entre reservas (sede dueña), pedidos (sede receptora) y sincronización del inventario.
// También hace lo que le toca al rol C cuando la sede arranca (diseño 5.10, pasos 3 a 5) y la
// revisión periódica. La clase MensajeriaSede (proyecto Sede) solo la llama al arrancar, cada
// 30 segundos y al apagar.
//
// Vive en Core y recibe IBusMensajes, no BusRabbitMQ, para poder probarla sin RabbitMQ.
public class ConexionMensajeria
{
    private readonly IBusMensajes bus;
    private readonly ServicioReservas reservas;
    private readonly ServicioPedidos pedidos;
    private readonly ServicioSincronizacion sincronizacion;
    private readonly Despachador despachador;
    private readonly Action<string> registrar;
    private bool busIniciado;

    public ConexionMensajeria(string codigoSede, IBusMensajes bus, ServicioReservas reservas,
                              ServicioPedidos pedidos, ServicioSincronizacion sincronizacion,
                              Action<string>? registrar = null)
    {
        if (string.IsNullOrWhiteSpace(codigoSede))
            throw new ArgumentException("Falta el código de la sede.", nameof(codigoSede));
        this.bus = bus ?? throw new ArgumentNullException(nameof(bus));
        this.reservas = reservas ?? throw new ArgumentNullException(nameof(reservas));
        this.pedidos = pedidos ?? throw new ArgumentNullException(nameof(pedidos));
        this.sincronizacion = sincronizacion ?? throw new ArgumentNullException(nameof(sincronizacion));
        this.registrar = registrar ?? Console.WriteLine;

        // Cada servicio anota en la tabla del despachador los tipos de mensaje que atiende.
        despachador = new Despachador(codigoSede, registrar: this.registrar);
        reservas.RegistrarEn(despachador);
        pedidos.RegistrarEn(despachador);
        sincronizacion.RegistrarEn(despachador);
    }

    // True si el bus ya se conectó a RabbitMQ al menos una vez. Si es false, la sede está en modo
    // local (Tabla 16) y RevisarAsync sigue intentando conectarse.
    public bool BusIniciado => busIniciado;

    // Lo que hace el rol C al arrancar la sede, después de que se leyeron los archivos.
    // No lanza aunque RabbitMQ no esté: en ese caso la sede sigue en modo local.
    public async Task IniciarAsync()
    {
        // Paso 3: las reservas que vencieron mientras la sede estaba apagada se devuelven al inventario.
        int vencidas = reservas.LiberarVencidas();
        if (vencidas > 0)
            registrar("Arranque: se liberaron " + vencidas + " reservas vencidas.");

        // Se conecta ANTES del paso 4 para que el LiberarReserva de los pedidos cancelados sí llegue
        // a las otras sedes. Si llega un mensaje mientras tanto, el candado de ServicioPedidos lo ordena.
        await IntentarConectarAsync();

        // Paso 4: los pedidos que se quedaron esperando reservas cuando la sede se apagó se cancelan.
        int cancelados = await pedidos.CancelarPedidosEnEsperaAsync();
        if (cancelados > 0)
            registrar("Arranque: se cancelaron " + cancelados + " pedidos que esperaban reservas.");

        // Paso 5: pedir a las demás su inventario para poner al día la copia global, y anunciarles el
        // propio para que las que ya estaban encendidas también se enteren de esta sede.
        if (busIniciado)
            await SincronizarAsync();
    }

    // Se llama cada 30 segundos. Libera las reservas que pasaron sus 5 minutos y, si RabbitMQ no
    // estaba cuando la sede arrancó, vuelve a intentar conectarse. Así no importa en qué orden se
    // levanten RabbitMQ y las sedes.
    public async Task RevisarAsync()
    {
        int vencidas = reservas.LiberarVencidas();
        if (vencidas > 0)
            registrar("Se liberaron " + vencidas + " reservas vencidas.");

        if (!busIniciado && await IntentarConectarAsync())
            await SincronizarAsync();
    }

    // Al apagar la sede: deja de recibir mensajes y cierra la conexión.
    public Task DetenerAsync() => bus.DetenerAsync();

    private async Task SincronizarAsync()
    {
        await sincronizacion.PedirSincronizacionAsync();
        await sincronizacion.AnunciarInventarioAsync();
    }

    private async Task<bool> IntentarConectarAsync()
    {
        try
        {
            await bus.IniciarAsync(despachador.ProcesarAsync);
            busIniciado = true;
            registrar("Conectada a RabbitMQ.");
            return true;
        }
        catch (Exception e)
        {
            registrar("Sin RabbitMQ, la sede sigue en modo local: " + e.Message);
            return false;
        }
    }
}

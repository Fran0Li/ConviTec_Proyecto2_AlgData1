using System;
using System.Threading;
using System.Threading.Tasks;
using ConviTEC.Core.Servicios;
using ConviTEC.Mensajeria;
using Microsoft.Extensions.Hosting;

namespace ConviTEC.Sede.Arranque;

// Activa la sincronización cuando arranca la API y la detiene al salir.
public class MensajeriaInventario : IHostedService
{
    private readonly string codigoSede;
    private readonly BusRabbitMQ bus;
    private readonly ServicioSincronizacion sincronizacion;

    public MensajeriaInventario(string codigoSede, BusRabbitMQ bus, ServicioSincronizacion sincronizacion)
    {
        this.codigoSede = codigoSede;
        this.bus = bus;
        this.sincronizacion = sincronizacion;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Despachador despachador = new Despachador(codigoSede);
        sincronizacion.RegistrarEn(despachador);
        try
        {
            await bus.IniciarAsync(despachador.ProcesarAsync);
            await sincronizacion.PedirSincronizacionAsync();
        }
        catch (Exception ex)
        {
            // La API local sigue disponible si RabbitMQ todavía no está encendido.
            Console.Error.WriteLine("Sincronización no disponible: " + ex.Message);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => bus.DetenerAsync();
}

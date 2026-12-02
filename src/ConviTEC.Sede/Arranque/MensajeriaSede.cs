using System;
using System.Threading;
using System.Threading.Tasks;
using ConviTEC.Core.Servicios;
using Microsoft.Extensions.Hosting;

namespace ConviTEC.Sede.Arranque;

// Arranca y apaga la mensajería de la sede junto con la API (rol C).
// ASP.NET llama a StartAsync antes de empezar a atender peticiones y a StopAsync al cerrar la sede.
// Lo que hace cada paso está en ConexionMensajeria (Core); aquí solo va el temporizador.
public class MensajeriaSede : IHostedService
{
    // Cada cuánto se revisan las reservas vencidas y se reintenta RabbitMQ si no estaba.
    public static readonly TimeSpan Intervalo = TimeSpan.FromSeconds(30);

    private readonly ConexionMensajeria conexion;
    private readonly Action<string> registrar;
    private readonly CancellationTokenSource apagar = new CancellationTokenSource();
    private Task? revisiones;

    public MensajeriaSede(ConexionMensajeria conexion, Action<string> registrar)
    {
        this.conexion = conexion ?? throw new ArgumentNullException(nameof(conexion));
        this.registrar = registrar ?? throw new ArgumentNullException(nameof(registrar));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await conexion.IniciarAsync();
        // La revisión periódica corre aparte; StartAsync no la espera para no frenar el arranque.
        revisiones = RevisarCadaRatoAsync(apagar.Token);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        apagar.Cancel();
        if (revisiones != null)
            await revisiones;
        await conexion.DetenerAsync();
    }

    private async Task RevisarCadaRatoAsync(CancellationToken token)
    {
        using var temporizador = new PeriodicTimer(Intervalo);
        try
        {
            while (await temporizador.WaitForNextTickAsync(token))
            {
                try
                {
                    await conexion.RevisarAsync();
                }
                catch (Exception e)
                {
                    // Un error en una revisión no debe apagar el temporizador: se intenta en la siguiente.
                    registrar("Error en la revisión periódica: " + e.Message);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal: la sede se está apagando.
        }
    }
}

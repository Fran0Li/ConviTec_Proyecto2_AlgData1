using System;
using System.Threading.Tasks;
using ConviTEC.Core.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace ConviTEC.Sede.Controllers;

[ApiController]
[Route("api/inventario")]
public class InventarioController : ControllerBase
{
    private readonly ServicioInventario inventario;
    private readonly ServicioSincronizacion sincronizacion;

    public InventarioController(ServicioInventario inventario, ServicioSincronizacion sincronizacion)
    {
        this.inventario = inventario;
        this.sincronizacion = sincronizacion;
    }

    [HttpGet]
    public IActionResult Consultar() => Ok(inventario.ConsultarLocal());

    [HttpPost("entradas")]
    public async Task<IActionResult> Incorporar([FromBody] EntradaInventario? entrada)
    {
        if (entrada == null) return BadRequest(new { mensaje = "Indique el producto y la cantidad." });
        try
        {
            inventario.IncorporarUnidades(entrada.Codigo, entrada.Cantidad);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
        catch (OverflowException)
        {
            return BadRequest(new { mensaje = "La cantidad excede el máximo permitido." });
        }
        bool difundido = await sincronizacion.DifundirCambiosAsync(new[] { entrada.Codigo });
        return Ok(new { mensaje = "Unidades incorporadas al inventario local.", difundido });
    }
}

public class EntradaInventario
{
    public string Codigo { get; set; } = "";
    public int Cantidad { get; set; }
}

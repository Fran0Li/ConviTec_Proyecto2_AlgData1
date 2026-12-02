using ConviTEC.Core.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace ConviTEC.Sede.Controllers;

[ApiController]
[Route("api/estadisticas")]
public class EstadisticasController : ControllerBase
{
    private readonly ServicioEstadisticas estadisticas;

    public EstadisticasController(ServicioEstadisticas estadisticas)
    {
        this.estadisticas = estadisticas;
    }

    [HttpGet("producto-estrella")]
    public IActionResult ProductoEstrella()
    {
        return Ok(estadisticas.ProductoEstrella());
    }

    [HttpGet("mas-vendidos")]
    public IActionResult MasVendidos()
    {
        return Ok(estadisticas.MasVendidos());
    }

    [HttpGet("peores-pedidos")]
    public IActionResult PeoresPedidos([FromQuery] int k = 5)
    {
        if (k <= 0)
            return BadRequest(new { mensaje = "La cantidad k debe ser mayor que cero." });
        return Ok(estadisticas.PeoresPedidos(k));
    }
}

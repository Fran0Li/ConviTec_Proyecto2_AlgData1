using ConviTEC.Core.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace ConviTEC.Sede.Controllers;

[ApiController]
[Route("api/ventas")]
public class VentasController : ControllerBase
{
    private readonly ServicioEstadisticas estadisticas;

    public VentasController(ServicioEstadisticas estadisticas)
    {
        this.estadisticas = estadisticas;
    }

    [HttpGet]
    public IActionResult Historial()
    {
        return Ok(estadisticas.HistorialVentas());
    }
}

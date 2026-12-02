using ConviTEC.Core.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace ConviTEC.Sede.Controllers;

[ApiController]
[Route("api/catalogo")]
public class CatalogoController : ControllerBase
{
    private readonly ServicioInventarioGlobal global;

    public CatalogoController(ServicioInventarioGlobal global) => this.global = global;

    [HttpGet]
    [HttpGet("/api/productos")]
    public IActionResult Consultar() => Ok(global.ConsultarGlobal());
}

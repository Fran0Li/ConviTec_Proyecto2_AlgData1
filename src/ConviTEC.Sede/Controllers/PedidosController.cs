using System.Threading.Tasks;
using ConviTEC.Core.Modelos;
using ConviTEC.Core.Servicios;
using ConviTEC.Persistencia;
using Microsoft.AspNetCore.Mvc;

namespace ConviTEC.Sede.Controllers;

// Pedidos de la sede (RF-06 a RF-13, 5.8 del diseño).
//   POST /api/pedidos             registrar un pedido; responde { aceptado, mensaje, pedido } (rol C)
//   GET /api/pedidos              historial, el más reciente primero
//   GET /api/pedidos/pendientes   pendientes de entrega, en orden de llegada
//   GET /api/pedidos/{id}         un pedido, o 404 con mensaje
[ApiController]
[Route("api/pedidos")]
public class PedidosController : ControllerBase
{
    private readonly RegistroPedidosArchivo registro;
    private readonly ServicioPedidos pedidos;

    public PedidosController(RegistroPedidosArchivo registro, ServicioPedidos pedidos)
    {
        this.registro = registro;
        this.pedidos = pedidos;
    }

    // Registra un pedido. El controlador solo revisa que la petición venga completa; todo lo demás
    // (productos del catálogo, ruta con Dijkstra, a qué sedes pedir, reservas y tiempo límite) lo
    // decide ServicioPedidos, y la respuesta ya trae la decisión.
    //   400  la petición está incompleta o mal escrita (mensaje en español)
    //   200  aceptado = true: el pedido quedó Pendiente y se descontaron los inventarios
    //   200  aceptado = false: se rechazó o se canceló por reglas del negocio, con la explicación
    // Puede tardar hasta 10 s si espera respuestas de otras sedes (D-03).
    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] SolicitudPedido? solicitud)
    {
        string? error = Validar(solicitud);
        if (error != null)
            return BadRequest(new { mensaje = error });

        ResultadoPedido resultado = await pedidos.RegistrarAsync(solicitud!.Destino, solicitud.Lineas!);
        return Ok(resultado);
    }

    // Devuelve el problema de la petición, o null si está completa.
    private static string? Validar(SolicitudPedido? solicitud)
    {
        if (solicitud == null)
            return "Indique el destino y los productos del pedido.";
        if (string.IsNullOrWhiteSpace(solicitud.Destino))
            return "Indique el punto de entrega.";
        if (solicitud.Lineas == null || solicitud.Lineas.Length == 0)
            return "El pedido debe tener al menos un producto.";
        for (int i = 0; i < solicitud.Lineas.Length; i++)
        {
            LineaPedido? linea = solicitud.Lineas[i];
            if (linea == null || string.IsNullOrWhiteSpace(linea.CodigoProducto))
                return "La línea " + (i + 1) + " no indica el producto.";
            if (linea.Cantidad <= 0)
                return "La cantidad de " + linea.CodigoProducto + " debe ser un número entero mayor que cero.";
        }
        return null;
    }

    [HttpGet]
    public IActionResult Historial()
    {
        Pedido[] todos = registro.Todos();   // en orden de registro
        Pedido[] masRecienteAntes = new Pedido[todos.Length];
        for (int i = 0; i < todos.Length; i++)
            masRecienteAntes[i] = todos[todos.Length - 1 - i];
        return Ok(masRecienteAntes);
    }

    [HttpGet("pendientes")]
    public IActionResult Pendientes()
    {
        return Ok(registro.Pendientes());
    }

    [HttpGet("{id}")]
    public IActionResult Obtener(string id)
    {
        Pedido? pedido = registro.Buscar(id);
        if (pedido == null)
            return NotFound(new { mensaje = "No existe el pedido " + id + " en esta sede." });
        return Ok(pedido);
    }
}

// Lo que manda la página al registrar un pedido:
// { "destino": "Cartago", "lineas": [ { "codigoProducto": "P040", "cantidad": 3 } ] }
public class SolicitudPedido
{
    public string Destino { get; set; } = "";
    public LineaPedido[]? Lineas { get; set; }
}

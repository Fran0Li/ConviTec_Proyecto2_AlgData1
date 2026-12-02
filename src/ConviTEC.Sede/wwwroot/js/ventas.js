(async function () {
  await Api.encabezado("ventas");
  try {
    const ventas = await Api.pedir("/api/ventas");
    Api.tabla(document.getElementById("ventas"), [
      { titulo: "Venta", valor: function (v) { return v.id; } },
      { titulo: "Pedido", valor: function (v) { return v.idPedido; } },
      { titulo: "Fecha", valor: function (v) { return Api.fecha(v.fecha); } },
      { titulo: "Total", numero: true, valor: function (v) { return Api.moneda(v.montoTotal); } }
    ], ventas, "Todavía no hay ventas registradas.");
  } catch (e) {
    Api.mostrarMensaje(document.getElementById("mensaje"), e.message, "error");
  }
})();

(async function () {
  await Api.encabezado("estadisticas");
  try {
    const estrella = await Api.pedir("/api/estadisticas/producto-estrella");
    const vendidos = await Api.pedir("/api/estadisticas/mas-vendidos");
    const peores = await Api.pedir("/api/estadisticas/peores-pedidos?k=5");

    document.getElementById("estrella").replaceChildren(
      Api.el("p", estrella
        ? estrella.nombreProducto + " (" + estrella.codigoProducto + "): " + Api.moneda(estrella.ingresos)
        : "Todavía no hay ventas registradas."));

    Api.tabla(document.getElementById("mas-vendidos"), [
      { titulo: "Código", valor: function (p) { return p.codigoProducto; } },
      { titulo: "Producto", valor: function (p) { return p.nombreProducto; } },
      { titulo: "Unidades", numero: true, valor: function (p) { return p.unidadesVendidas; } },
      { titulo: "Ingresos", numero: true, valor: function (p) { return Api.moneda(p.ingresos); } }
    ], vendidos, "Todavía no hay productos vendidos.");

    Api.tabla(document.getElementById("peores-pedidos"), [
      { titulo: "Pedido", valor: function (p) { return p.id; } },
      { titulo: "Destino", valor: function (p) { return p.destino; } },
      { titulo: "Total", numero: true, valor: function (p) { return Api.moneda(p.montoTotal); } },
      { titulo: "Ingreso por minuto", numero: true, valor: function (p) { return Api.moneda(p.rendimiento); } }
    ], peores, "Todavía no hay pedidos entregados.");
  } catch (e) {
    Api.mostrarMensaje(document.getElementById("mensaje"), e.message, "error");
  }
})();

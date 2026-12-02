(async function () {
  await Api.encabezado("catalogo");
  try {
    const productos = await Api.pedir("/api/catalogo");
    Api.tabla(document.getElementById("catalogo"), [
      { titulo: "Código", valor: function (p) { return p.codigo; } },
      { titulo: "Producto", valor: function (p) { return p.nombre; } },
      { titulo: "Categoría", valor: function (p) { return p.categoria; } },
      { titulo: "Precio", numero: true, valor: function (p) { return Api.moneda(p.precio); } },
      { titulo: "Disponible por sede", valor: function (p) {
        return p.sedes.map(function (s) { return s.codigoSede + ": " + s.disponible; }).join(", ");
      } }
    ], productos, "El catálogo está vacío.");
  } catch (e) {
    Api.mostrarMensaje(document.getElementById("mensaje"), e.message, "aviso");
  }
})();

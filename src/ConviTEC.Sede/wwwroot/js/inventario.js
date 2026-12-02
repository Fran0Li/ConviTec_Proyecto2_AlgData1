(async function () {
  await Api.encabezado("inventario");
  const mensaje = document.getElementById("mensaje");
  const formulario = document.getElementById("entrada-inventario");
  const selector = document.getElementById("codigo-producto");

  async function cargar() {
    const lineas = await Api.pedir("/api/inventario");
    selector.replaceChildren();
    lineas.forEach(function (l) {
      const opcion = document.createElement("option");
      opcion.value = l.codigo;
      opcion.textContent = l.codigo + " · " + l.nombre;
      selector.appendChild(opcion);
    });
    Api.tabla(document.getElementById("inventario"), [
      { titulo: "Código", valor: function (l) { return l.codigo; } },
      { titulo: "Producto", valor: function (l) { return l.nombre; } },
      { titulo: "Precio", numero: true, valor: function (l) { return Api.moneda(l.precio); } },
      { titulo: "Existencias", numero: true, valor: function (l) { return l.cantidad; } },
      { titulo: "Reservado", numero: true, valor: function (l) { return l.reservado; } },
      { titulo: "Disponible", numero: true, valor: function (l) { return l.disponible; } }
    ], lineas, "No hay productos en el inventario.");
  }

  formulario.addEventListener("submit", async function (evento) {
    evento.preventDefault();
    try {
      const respuesta = await Api.pedir("/api/inventario/entradas", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ codigo: selector.value, cantidad: Number(document.getElementById("cantidad-entrada").value) })
      });
      Api.mostrarMensaje(mensaje, respuesta.difundido ? respuesta.mensaje :
        respuesta.mensaje + " No se pudo difundir ahora; las otras sedes actualizarán su copia en la próxima sincronización.", "aviso");
      await cargar();
    } catch (e) {
      Api.mostrarMensaje(mensaje, e.message, "error");
    }
  });

  try { await cargar(); }
  catch (e) { Api.mostrarMensaje(mensaje, e.message, "aviso"); }
})();

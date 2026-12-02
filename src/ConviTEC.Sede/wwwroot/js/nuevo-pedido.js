// Página de nuevo pedido. Solo junta lo que el dependiente escribió, lo envía a POST /api/pedidos
// y muestra la respuesta tal como viene. No valida, no suma ni decide si el pedido es posible:
// eso lo hace el servidor (ServicioPedidos y el controlador). Regla PR-17.
(async function () {
  await Api.encabezado("nuevo-pedido");

  const mensaje = document.getElementById("mensaje");
  const resultado = document.getElementById("resultado");
  const selDestino = document.getElementById("destino");
  const contenedorCatalogo = document.getElementById("catalogo");
  const formulario = document.getElementById("form-pedido");
  const btnEnviar = document.getElementById("btnEnviar");
  const btnLimpiar = document.getElementById("btnLimpiar");

  // Un campo de cantidad por producto del catálogo: [{ codigo, campo }].
  let entradas = [];

  async function cargarDestinos() {
    const destinos = await Api.pedir("/api/destinos");
    selDestino.replaceChildren();
    const vacio = document.createElement("option");
    vacio.value = "";
    vacio.textContent = "Elija un destino…";
    selDestino.appendChild(vacio);

    // Se muestra lo que calculó el servidor. Los destinos sin ruta se pueden elegir: el servidor los rechaza con su explicación.
    destinos.forEach(function (d) {
      const opcion = document.createElement("option");
      opcion.value = d.nombre;
      opcion.textContent = d.alcanzable
        ? d.nombre + " (" + d.tiempo + " min)"
        : d.nombre + " (sin ruta desde esta sede)";
      selDestino.appendChild(opcion);
    });
  }

  async function cargarCatalogo() {
    entradas = [];
    const productos = await Api.pedir("/api/catalogo");
    Api.tabla(contenedorCatalogo, [
      { titulo: "Código", valor: function (p) { return p.codigo; } },
      { titulo: "Producto", valor: function (p) { return p.nombre; } },
      { titulo: "Precio", numero: true, valor: function (p) { return Api.moneda(p.precio); } },
      { titulo: "Disponible por sede", valor: function (p) {
        return p.sedes.map(function (s) { return s.codigoSede + ": " + s.disponible; }).join(", ");
      } },
      { titulo: "Cantidad", numero: true, valor: function (p) {
        const campo = document.createElement("input");
        campo.type = "number";
        campo.step = "1";
        campo.className = "cantidad";
        campo.setAttribute("aria-label", "Cantidad de " + p.nombre);
        entradas.push({ codigo: p.codigo, campo: campo });
        return campo;
      } }
    ], productos, "El catálogo está vacío.");
  }

  // Las líneas son los productos donde se escribió algo. El servidor revisa que sean cantidades válidas.
  function leerLineasDelFormulario() {
    const lineas = [];
    entradas.forEach(function (e) {
      if (e.campo.value.trim() !== "") {
        lineas.push({ codigoProducto: e.codigo, cantidad: Number(e.campo.value) });
      }
    });
    return lineas;
  }

  function limpiarCantidades() {
    entradas.forEach(function (e) { e.campo.value = ""; });
  }

  function mostrarResultado(r) {
    resultado.replaceChildren();
    resultado.appendChild(Api.el("div", r.mensaje, "mensaje " + (r.aceptado ? "ok" : "aviso")));

    if (r.pedido) {
      const tarjeta = Api.el("div", "", "tarjeta");
      const linea = Api.el("p", "Pedido " + r.pedido.id + " · estado ");
      linea.appendChild(Api.etiqueta(r.pedido.estado));
      tarjeta.appendChild(linea);
      tarjeta.appendChild(Api.el("p", "Total: " + Api.moneda(r.pedido.montoTotal)));
      const enlace = Api.el("a", "Ver el detalle del pedido");
      enlace.href = "pedido.html?id=" + encodeURIComponent(r.pedido.id);
      tarjeta.appendChild(enlace);
      resultado.appendChild(tarjeta);
    }
  }

  async function enviarPedido(evento) {
    evento.preventDefault();
    mensaje.replaceChildren();
    resultado.replaceChildren();
    btnEnviar.disabled = true;
    btnEnviar.textContent = "Enviando…";

    try {
      const respuesta = await Api.pedir("/api/pedidos", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ destino: selDestino.value, lineas: leerLineasDelFormulario() })
      });
      mostrarResultado(respuesta);

      if (respuesta.aceptado) {
        // Se vuelve a pedir el catálogo para mostrar la disponibilidad que quedó (y se vacían las cantidades).
        selDestino.value = "";
        await cargarCatalogo();
      }
    } catch (e) {
      // 400: el servidor explicó qué falta (destino, productos, cantidades).
      Api.mostrarMensaje(mensaje, e.message);
    } finally {
      btnEnviar.disabled = false;
      btnEnviar.textContent = "Enviar pedido";
    }
  }

  formulario.addEventListener("submit", enviarPedido);
  btnLimpiar.addEventListener("click", limpiarCantidades);

  try {
    await cargarDestinos();
    await cargarCatalogo();
  } catch (e) {
    Api.mostrarMensaje(mensaje, e.message);
    btnEnviar.disabled = true;
  }
})();

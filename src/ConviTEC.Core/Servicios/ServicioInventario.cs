using System;
using ConviTEC.Core.Contratos;
using ConviTEC.Core.Estructuras;
using ConviTEC.Core.Modelos;

namespace ConviTEC.Core.Servicios;

// Inventario de UNA sede: el AVL permite consultar por código y enumerar en orden.
public class ServicioInventario : IInventarioReservas
{
    private readonly object candado = new object();
    private readonly IRepositorioSede repositorio;
    private readonly ArbolAVL<string, Producto> catalogo = new ArbolAVL<string, Producto>();
    private ArbolAVL<string, LineaInventario> existencias;

    public ServicioInventario(Producto[] productos, LineaInventario[] inicial, IRepositorioSede repositorio)
    {
        this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        if (productos == null) throw new ArgumentNullException(nameof(productos));
        if (inicial == null) throw new ArgumentNullException(nameof(inicial));
        for (int i = 0; i < productos.Length; i++)
        {
            Producto producto = productos[i] ?? throw new FormatException("Hay un producto vacío en el catálogo.");
            if (string.IsNullOrWhiteSpace(producto.Codigo) || !catalogo.Insertar(producto.Codigo, producto))
                throw new FormatException("Código de producto vacío o duplicado: " + producto.Codigo + ".");
        }
        existencias = Construir(inicial);
    }

    public ItemInventario[] ConsultarLocal()
    {
        lock (candado)
        {
            Producto[] productos = catalogo.ValoresEnOrden();
            ItemInventario[] resultado = new ItemInventario[productos.Length];
            for (int i = 0; i < productos.Length; i++)
            {
                Producto p = productos[i];
                existencias.IntentarObtener(p.Codigo, out LineaInventario? linea);
                resultado[i] = new ItemInventario
                {
                    Codigo = p.Codigo, Nombre = p.Nombre, Descripcion = p.Descripcion,
                    Categoria = p.Categoria, Precio = p.Precio,
                    Cantidad = linea?.Cantidad ?? 0, Reservado = linea?.Reservado ?? 0
                };
            }
            return resultado;
        }
    }

    public void IncorporarUnidades(string codigoProducto, int cantidad)
    {
        if (string.IsNullOrWhiteSpace(codigoProducto)) throw new ArgumentException("Falta el código.", nameof(codigoProducto));
        if (cantidad <= 0) throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser positiva.");
        lock (candado)
        {
            if (!catalogo.IntentarObtener(codigoProducto, out _))
                throw new ArgumentException("No existe el producto " + codigoProducto + ".", nameof(codigoProducto));
            LineaInventario[] copia = CopiarExistencias();
            int i = Indice(copia, codigoProducto);
            if (i < 0)
            {
                LineaInventario[] mayor = new LineaInventario[copia.Length + 1];
                Array.Copy(copia, mayor, copia.Length);
                mayor[copia.Length] = new LineaInventario(codigoProducto, cantidad, 0);
                copia = mayor;
            }
            else
                copia[i].Cantidad = checked(copia[i].Cantidad + cantidad);
            GuardarYPublicar(copia);
        }
    }

    public bool Reservar(LineaReserva[] lineas, out string motivo)
    {
        Agrupar(lineas, out string[] codigos, out int[] cantidades);
        lock (candado)
        {
            for (int i = 0; i < codigos.Length; i++)
            {
                if (!existencias.IntentarObtener(codigos[i], out LineaInventario? linea))
                {
                    motivo = "No existe el producto " + codigos[i] + ".";
                    return false;
                }
                int disponible = linea!.Cantidad - linea.Reservado;
                if (cantidades[i] > disponible)
                {
                    motivo = "No hay suficientes unidades de " + codigos[i] +
                        " (pide " + cantidades[i] + ", hay " + disponible + ").";
                    return false;
                }
            }
            LineaInventario[] copia = CopiarExistencias();
            for (int i = 0; i < codigos.Length; i++)
                copia[Indice(copia, codigos[i])].Reservado += cantidades[i];
            GuardarYPublicar(copia);
            motivo = "";
            return true;
        }
    }

    public void Confirmar(LineaReserva[] lineas) => CerrarReserva(lineas, true);

    public void Liberar(LineaReserva[] lineas) => CerrarReserva(lineas, false);

    public int Disponible(string codigoProducto)
    {
        lock (candado)
        {
            if (!existencias.IntentarObtener(codigoProducto, out LineaInventario? linea))
                throw new ArgumentException("No existe el producto " + codigoProducto + ".", nameof(codigoProducto));
            return linea!.Cantidad - linea.Reservado;
        }
    }

    public LineaInventario[] Existencias()
    {
        lock (candado) return CopiarExistencias();
    }

    private void CerrarReserva(LineaReserva[] lineas, bool confirmar)
    {
        Agrupar(lineas, out string[] codigos, out int[] cantidades);
        lock (candado)
        {
            // Primero se comprueban todas las líneas; así nunca queda una operación a medias.
            for (int i = 0; i < codigos.Length; i++)
            {
                if (!existencias.IntentarObtener(codigos[i], out LineaInventario? linea) ||
                    linea!.Reservado < cantidades[i] || linea.Cantidad < cantidades[i])
                    throw new InvalidOperationException("No existe una reserva suficiente de " + codigos[i] + ".");
            }
            LineaInventario[] copia = CopiarExistencias();
            for (int i = 0; i < codigos.Length; i++)
            {
                LineaInventario linea = copia[Indice(copia, codigos[i])];
                linea.Reservado -= cantidades[i];
                if (confirmar) linea.Cantidad -= cantidades[i];
            }
            GuardarYPublicar(copia);
        }
    }

    private static void Agrupar(LineaReserva[] lineas, out string[] codigos, out int[] cantidades)
    {
        if (lineas == null || lineas.Length == 0)
            throw new ArgumentException("La reserva debe contener productos.", nameof(lineas));
        string[] temporalCodigos = new string[lineas.Length];
        int[] temporalCantidades = new int[lineas.Length];
        int distintos = 0;
        for (int i = 0; i < lineas.Length; i++)
        {
            if (lineas[i] == null || string.IsNullOrWhiteSpace(lineas[i].CodigoProducto) || lineas[i].Cantidad <= 0)
                throw new ArgumentException("La reserva tiene una línea inválida.", nameof(lineas));
            string codigo = lineas[i].CodigoProducto;
            int j = 0;
            while (j < distintos && temporalCodigos[j] != codigo) j++;
            if (j == distintos) temporalCodigos[distintos++] = codigo;
            temporalCantidades[j] = checked(temporalCantidades[j] + lineas[i].Cantidad);
        }
        codigos = new string[distintos];
        cantidades = new int[distintos];
        Array.Copy(temporalCodigos, codigos, distintos);
        Array.Copy(temporalCantidades, cantidades, distintos);
    }

    private static ArbolAVL<string, LineaInventario> Construir(LineaInventario[] lineas)
    {
        ArbolAVL<string, LineaInventario> arbol = new ArbolAVL<string, LineaInventario>();
        for (int i = 0; i < lineas.Length; i++)
        {
            LineaInventario? l = lineas[i];
            if (l == null || string.IsNullOrWhiteSpace(l.Codigo) || l.Cantidad < 0 ||
                l.Reservado < 0 || l.Reservado > l.Cantidad ||
                !arbol.Insertar(l.Codigo, new LineaInventario(l.Codigo, l.Cantidad, l.Reservado)))
                throw new FormatException("Línea de inventario inválida o duplicada en la posición " + (i + 1) + ".");
        }
        return arbol;
    }

    private LineaInventario[] CopiarExistencias()
    {
        LineaInventario[] actuales = existencias.ValoresEnOrden();
        LineaInventario[] copia = new LineaInventario[actuales.Length];
        for (int i = 0; i < actuales.Length; i++)
            copia[i] = new LineaInventario(actuales[i].Codigo, actuales[i].Cantidad, actuales[i].Reservado);
        return copia;
    }

    private static int Indice(LineaInventario[] lineas, string codigo)
    {
        for (int i = 0; i < lineas.Length; i++)
            if (lineas[i].Codigo == codigo) return i;
        return -1;
    }

    private void GuardarYPublicar(LineaInventario[] copia)
    {
        // La memoria solo cambia después de una escritura completa y correcta.
        ArbolAVL<string, LineaInventario> nuevo = Construir(copia);
        repositorio.GuardarInventario(nuevo.ValoresEnOrden());
        existencias = nuevo;
    }
}

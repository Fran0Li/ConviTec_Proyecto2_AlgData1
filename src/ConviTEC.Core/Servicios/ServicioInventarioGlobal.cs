using System;
using ConviTEC.Core.Contratos;
using ConviTEC.Core.Estructuras;
using ConviTEC.Core.Mensajes;
using ConviTEC.Core.Modelos;

namespace ConviTEC.Core.Servicios;

// Copia local de las otras sedes; nunca abre las carpetas de datos de ellas.
public class ServicioInventarioGlobal : IInventarioGlobal
{
    private readonly object candado = new object();
    private readonly string codigoLocal;
    private readonly string[] sedes;
    private readonly IInventarioReservas local;
    private readonly IRepositorioSede repositorio;
    private readonly ArbolAVL<string, Producto> catalogo = new ArbolAVL<string, Producto>();
    private InventarioDeSede[] copia;
    private ArbolAVL<string, int[]> cantidades;

    public ServicioInventarioGlobal(string codigoLocal, string[] sedes, Producto[] productos,
        IInventarioReservas local, InventarioDeSede[] inicial, IRepositorioSede repositorio)
    {
        if (string.IsNullOrWhiteSpace(codigoLocal)) throw new ArgumentException("Falta la sede local.", nameof(codigoLocal));
        if (sedes == null || sedes.Length == 0) throw new ArgumentException("Faltan las sedes conocidas.", nameof(sedes));
        if (productos == null) throw new ArgumentNullException(nameof(productos));
        if (inicial == null) throw new ArgumentNullException(nameof(inicial));
        this.local = local ?? throw new ArgumentNullException(nameof(local));
        this.repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        this.codigoLocal = codigoLocal;
        this.sedes = new string[sedes.Length];
        bool encontroLocal = false;
        for (int i = 0; i < sedes.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(sedes[i])) throw new ArgumentException("Una sede no tiene código.", nameof(sedes));
            for (int j = 0; j < i; j++)
                if (sedes[i] == sedes[j]) throw new ArgumentException("Sede duplicada: " + sedes[i] + ".", nameof(sedes));
            this.sedes[i] = sedes[i];
            if (sedes[i] == codigoLocal) encontroLocal = true;
        }
        if (!encontroLocal) throw new ArgumentException("La sede local debe figurar entre las sedes.", nameof(sedes));
        for (int i = 0; i < productos.Length; i++)
        {
            Producto p = productos[i] ?? throw new FormatException("El catálogo tiene un producto vacío.");
            if (string.IsNullOrWhiteSpace(p.Codigo) || !catalogo.Insertar(p.Codigo, p))
                throw new FormatException("Código de producto vacío o duplicado: " + p.Codigo + ".");
        }
        copia = CrearCopiaInicial(inicial);
        cantidades = ConstruirIndice(copia);
    }

    public string[] Sedes()
    {
        lock (candado) return (string[])sedes.Clone();
    }

    public int Disponible(string codigoSede, string codigoProducto)
    {
        if (string.IsNullOrWhiteSpace(codigoSede) || string.IsNullOrWhiteSpace(codigoProducto)) return 0;
        if (codigoSede == codigoLocal)
        {
            try { return local.Disponible(codigoProducto); }
            catch (ArgumentException) { return 0; }
        }
        lock (candado)
        {
            int i = IndiceSede(codigoSede);
            if (i < 0 || !cantidades.IntentarObtener(codigoProducto, out int[]? stock)) return 0;
            return stock![i];
        }
    }

    public Producto? BuscarProducto(string codigoProducto)
    {
        if (string.IsNullOrWhiteSpace(codigoProducto)) return null;
        lock (candado)
        {
            if (!catalogo.IntentarObtener(codigoProducto, out Producto? p)) return null;
            return new Producto(p!.Codigo, p.Nombre, p.Descripcion, p.Categoria, p.Precio);
        }
    }

    public ItemCatalogoGlobal[] ConsultarGlobal()
    {
        lock (candado)
        {
            Producto[] productos = catalogo.ValoresEnOrden();
            ItemCatalogoGlobal[] resultado = new ItemCatalogoGlobal[productos.Length];
            for (int i = 0; i < productos.Length; i++)
            {
                Producto p = productos[i];
                cantidades.IntentarObtener(p.Codigo, out int[]? stock);
                DisponibilidadSede[] porSede = new DisponibilidadSede[sedes.Length];
                for (int j = 0; j < sedes.Length; j++)
                    porSede[j] = new DisponibilidadSede
                    {
                        CodigoSede = sedes[j],
                        Disponible = sedes[j] == codigoLocal ? Disponible(codigoLocal, p.Codigo) : stock![j]
                    };
                resultado[i] = new ItemCatalogoGlobal
                {
                    Codigo = p.Codigo, Nombre = p.Nombre, Descripcion = p.Descripcion,
                    Categoria = p.Categoria, Precio = p.Precio, Sedes = porSede
                };
            }
            return resultado;
        }
    }

    public void ActualizarSede(string codigoSede, LineaMensaje[] lineas) => CambiarSede(codigoSede, lineas, false);

    public void ReemplazarSede(string codigoSede, LineaMensaje[] lineas) => CambiarSede(codigoSede, lineas, true);

    private void CambiarSede(string codigoSede, LineaMensaje[] lineas, bool reemplazar)
    {
        if (lineas == null) throw new ArgumentNullException(nameof(lineas));
        lock (candado)
        {
            if (codigoSede == codigoLocal || IndiceSede(codigoSede) < 0)
                throw new ArgumentException("La actualización debe provenir de otra sede conocida.", nameof(codigoSede));
            InventarioDeSede[] nuevaCopia = Clonar(copia);
            int posicion = IndiceCopia(nuevaCopia, codigoSede);
            LineaMensaje[] nuevas = reemplazar ? new LineaMensaje[0] : nuevaCopia[posicion].Lineas;
            for (int i = 0; i < lineas.Length; i++)
            {
                LineaMensaje? l = lineas[i];
                if (l == null || string.IsNullOrWhiteSpace(l.Codigo) || l.Cantidad < 0)
                    throw new ArgumentException("Hay una línea de inventario remoto inválida.", nameof(lineas));
                int j = IndiceLinea(nuevas, l.Codigo);
                if (j < 0)
                {
                    LineaMensaje[] mayor = new LineaMensaje[nuevas.Length + 1];
                    Array.Copy(nuevas, mayor, nuevas.Length);
                    mayor[nuevas.Length] = new LineaMensaje(l.Codigo, l.Cantidad);
                    nuevas = mayor;
                }
                else nuevas[j] = new LineaMensaje(l.Codigo, l.Cantidad);
            }
            nuevaCopia[posicion].Lineas = nuevas;
            ArbolAVL<string, int[]> nuevoIndice = ConstruirIndice(nuevaCopia);
            // Si falla la escritura, la copia visible todavía conserva el estado anterior.
            repositorio.GuardarInventarioGlobal(nuevaCopia);
            copia = nuevaCopia;
            cantidades = nuevoIndice;
        }
    }

    private InventarioDeSede[] CrearCopiaInicial(InventarioDeSede[] inicial)
    {
        InventarioDeSede[] baseCopia = new InventarioDeSede[sedes.Length - 1];
        bool[] cargada = new bool[baseCopia.Length];
        int k = 0;
        for (int i = 0; i < sedes.Length; i++)
            if (sedes[i] != codigoLocal) baseCopia[k++] = new InventarioDeSede(sedes[i], new LineaMensaje[0]);
        for (int i = 0; i < inicial.Length; i++)
        {
            InventarioDeSede? entrada = inicial[i];
            if (entrada == null || entrada.CodigoSede == codigoLocal || IndiceCopia(baseCopia, entrada.CodigoSede) < 0)
                throw new FormatException("La copia global contiene una sede inválida.");
            int j = IndiceCopia(baseCopia, entrada.CodigoSede);
            if (cargada[j])
                throw new FormatException("La copia global repite la sede " + entrada.CodigoSede + ".");
            baseCopia[j].Lineas = ClonarLineas(entrada.Lineas);
            cargada[j] = true;
        }
        return baseCopia;
    }

    private ArbolAVL<string, int[]> ConstruirIndice(InventarioDeSede[] entradas)
    {
        ArbolAVL<string, int[]> indice = new ArbolAVL<string, int[]>();
        Producto[] productos = catalogo.ValoresEnOrden();
        for (int i = 0; i < productos.Length; i++) indice.Insertar(productos[i].Codigo, new int[sedes.Length]);
        for (int i = 0; i < entradas.Length; i++)
        {
            int sede = IndiceSede(entradas[i].CodigoSede);
            LineaMensaje[] lineas = entradas[i].Lineas;
            for (int j = 0; j < lineas.Length; j++)
            {
                if (lineas[j] == null || string.IsNullOrWhiteSpace(lineas[j].Codigo) || lineas[j].Cantidad < 0)
                    throw new FormatException("Línea inválida en la copia de " + entradas[i].CodigoSede + ".");
                if (indice.IntentarObtener(lineas[j].Codigo, out int[]? stock)) stock![sede] = lineas[j].Cantidad;
            }
        }
        return indice;
    }

    private int IndiceSede(string codigo)
    {
        for (int i = 0; i < sedes.Length; i++) if (sedes[i] == codigo) return i;
        return -1;
    }

    private static int IndiceCopia(InventarioDeSede[] entradas, string codigo)
    {
        for (int i = 0; i < entradas.Length; i++) if (entradas[i].CodigoSede == codigo) return i;
        return -1;
    }

    private static int IndiceLinea(LineaMensaje[] lineas, string codigo)
    {
        for (int i = 0; i < lineas.Length; i++) if (lineas[i].Codigo == codigo) return i;
        return -1;
    }

    private static LineaMensaje[] ClonarLineas(LineaMensaje[] lineas)
    {
        if (lineas == null) throw new FormatException("La copia global tiene líneas vacías.");
        LineaMensaje[] clon = new LineaMensaje[lineas.Length];
        for (int i = 0; i < lineas.Length; i++)
        {
            if (lineas[i] == null || string.IsNullOrWhiteSpace(lineas[i].Codigo) || lineas[i].Cantidad < 0)
                throw new FormatException("La copia global tiene una línea inválida.");
            clon[i] = new LineaMensaje(lineas[i].Codigo, lineas[i].Cantidad);
        }
        return clon;
    }

    private static InventarioDeSede[] Clonar(InventarioDeSede[] entradas)
    {
        InventarioDeSede[] clon = new InventarioDeSede[entradas.Length];
        for (int i = 0; i < entradas.Length; i++)
            clon[i] = new InventarioDeSede(entradas[i].CodigoSede, ClonarLineas(entradas[i].Lineas));
        return clon;
    }
}

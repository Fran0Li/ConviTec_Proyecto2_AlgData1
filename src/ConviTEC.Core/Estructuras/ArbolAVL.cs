using System;

namespace ConviTEC.Core.Estructuras;

/// <summary>Árbol de búsqueda balanceado por clave.</summary>
public sealed class ArbolAVL<K, V> where K : IComparable<K>
{
    private sealed class NodoAVL
    {
        public K Clave;
        public V Valor;
        public NodoAVL? Izquierdo;
        public NodoAVL? Derecho;
        public int Altura = 1;

        public NodoAVL(K clave, V valor)
        {
            Clave = clave;
            Valor = valor;
        }
    }

    private NodoAVL? _raiz;

    public int Cantidad { get; private set; }
    public int Altura => AlturaDe(_raiz);

    /// <returns>False si ya existe una clave equivalente.</returns>
    public bool Insertar(K clave, V valor)
    {
        ArgumentNullException.ThrowIfNull(clave);
        bool insertado = false;
        _raiz = Insertar(_raiz, clave, valor, ref insertado);
        if (insertado) Cantidad++;
        return insertado;
    }

    public bool IntentarObtener(K clave, out V valor)
    {
        ArgumentNullException.ThrowIfNull(clave);
        NodoAVL? actual = _raiz;
        while (actual is not null)
        {
            int comparacion = clave.CompareTo(actual.Clave);
            if (comparacion == 0)
            {
                valor = actual.Valor;
                return true;
            }

            actual = comparacion < 0 ? actual.Izquierdo : actual.Derecho;
        }

        valor = default!;
        return false;
    }

    /// <summary>Devuelve el valor, o el valor predeterminado si la clave no existe.</summary>
    public V? Buscar(K clave) => IntentarObtener(clave, out V valor) ? valor : default;

    public bool Eliminar(K clave)
    {
        ArgumentNullException.ThrowIfNull(clave);
        bool eliminado = false;
        _raiz = Eliminar(_raiz, clave, ref eliminado);
        if (eliminado) Cantidad--;
        return eliminado;
    }

    /// <summary>Entrega valores ordenados por su clave, sin ordenar el arreglo después.</summary>
    public V[] ValoresEnOrden()
    {
        V[] valores = new V[Cantidad];
        int indice = 0;
        CopiarValores(_raiz, valores, ref indice);
        return valores;
    }

    public V[] Inorden() => ValoresEnOrden();

    public void RecorrerInorden(Action<K, V> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        Recorrer(_raiz, accion);
    }

    private static NodoAVL Insertar(NodoAVL? nodo, K clave, V valor, ref bool insertado)
    {
        if (nodo is null)
        {
            insertado = true;
            return new NodoAVL(clave, valor);
        }

        int comparacion = clave.CompareTo(nodo.Clave);
        if (comparacion < 0)
            nodo.Izquierdo = Insertar(nodo.Izquierdo, clave, valor, ref insertado);
        else if (comparacion > 0)
            nodo.Derecho = Insertar(nodo.Derecho, clave, valor, ref insertado);
        // Una clave repetida conserva el valor anterior.
        return Equilibrar(nodo);
    }

    private static NodoAVL? Eliminar(NodoAVL? nodo, K clave, ref bool eliminado)
    {
        if (nodo is null) return null;

        int comparacion = clave.CompareTo(nodo.Clave);
        if (comparacion < 0)
            nodo.Izquierdo = Eliminar(nodo.Izquierdo, clave, ref eliminado);
        else if (comparacion > 0)
            nodo.Derecho = Eliminar(nodo.Derecho, clave, ref eliminado);
        else
        {
            eliminado = true;
            if (nodo.Izquierdo is null) return nodo.Derecho;
            if (nodo.Derecho is null) return nodo.Izquierdo;

            // El sucesor reemplaza al nodo; solo se cuenta una eliminación.
            NodoAVL sucesor = Minimo(nodo.Derecho);
            nodo.Clave = sucesor.Clave;
            nodo.Valor = sucesor.Valor;
            nodo.Derecho = QuitarMinimo(nodo.Derecho);
        }

        return Equilibrar(nodo);
    }

    private static NodoAVL Minimo(NodoAVL nodo)
    {
        while (nodo.Izquierdo is not null) nodo = nodo.Izquierdo;
        return nodo;
    }

    private static NodoAVL? QuitarMinimo(NodoAVL nodo)
    {
        if (nodo.Izquierdo is null) return nodo.Derecho;
        nodo.Izquierdo = QuitarMinimo(nodo.Izquierdo);
        return Equilibrar(nodo);
    }

    private static void CopiarValores(NodoAVL? nodo, V[] destino, ref int indice)
    {
        if (nodo is null) return;
        CopiarValores(nodo.Izquierdo, destino, ref indice);
        destino[indice++] = nodo.Valor;
        CopiarValores(nodo.Derecho, destino, ref indice);
    }

    private static void Recorrer(NodoAVL? nodo, Action<K, V> accion)
    {
        if (nodo is null) return;
        Recorrer(nodo.Izquierdo, accion);
        accion(nodo.Clave, nodo.Valor);
        Recorrer(nodo.Derecho, accion);
    }

    private static int AlturaDe(NodoAVL? nodo) => nodo?.Altura ?? 0;

    private static int Factor(NodoAVL nodo) => AlturaDe(nodo.Izquierdo) - AlturaDe(nodo.Derecho);

    private static void ActualizarAltura(NodoAVL nodo) =>
        nodo.Altura = 1 + Math.Max(AlturaDe(nodo.Izquierdo), AlturaDe(nodo.Derecho));

    private static NodoAVL Equilibrar(NodoAVL nodo)
    {
        ActualizarAltura(nodo);
        if (Factor(nodo) > 1)
        {
            if (Factor(nodo.Izquierdo!) < 0)
                nodo.Izquierdo = RotarIzquierda(nodo.Izquierdo!);
            return RotarDerecha(nodo);
        }

        if (Factor(nodo) < -1)
        {
            if (Factor(nodo.Derecho!) > 0)
                nodo.Derecho = RotarDerecha(nodo.Derecho!);
            return RotarIzquierda(nodo);
        }

        return nodo;
    }

    private static NodoAVL RotarIzquierda(NodoAVL nodo)
    {
        NodoAVL nuevaRaiz = nodo.Derecho!;
        nodo.Derecho = nuevaRaiz.Izquierdo;
        nuevaRaiz.Izquierdo = nodo;
        ActualizarAltura(nodo);
        ActualizarAltura(nuevaRaiz);
        return nuevaRaiz;
    }

    private static NodoAVL RotarDerecha(NodoAVL nodo)
    {
        NodoAVL nuevaRaiz = nodo.Izquierdo!;
        nodo.Izquierdo = nuevaRaiz.Derecho;
        nuevaRaiz.Derecho = nodo;
        ActualizarAltura(nodo);
        ActualizarAltura(nuevaRaiz);
        return nuevaRaiz;
    }
}

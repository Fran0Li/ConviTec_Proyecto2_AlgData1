using System;

namespace ConviTEC.Core.Estructuras;

/// <summary>Cola de prioridad mínima sobre un arreglo que crece al llenarse.</summary>
public sealed class MonticuloMin<T>
{
    private T[] _datos;
    private readonly Comparison<T> _comparar;

    public MonticuloMin(Comparison<T> comparar, int capacidadInicial = 8)
    {
        ArgumentNullException.ThrowIfNull(comparar);
        if (capacidadInicial < 1) throw new ArgumentOutOfRangeException(nameof(capacidadInicial));
        _comparar = comparar;
        _datos = new T[capacidadInicial];
    }

    public int Cantidad { get; private set; }
    public bool EstaVacio => Cantidad == 0;

    public void Insertar(T valor)
    {
        if (Cantidad == _datos.Length) Crecer();
        int indice = Cantidad++;
        while (indice > 0)
        {
            int padre = (indice - 1) / 2;
            if (_comparar(valor, _datos[padre]) >= 0) break;
            _datos[indice] = _datos[padre];
            indice = padre;
        }

        _datos[indice] = valor;
    }

    public T VerMin()
    {
        if (EstaVacio) throw new InvalidOperationException("El montículo está vacío.");
        return _datos[0];
    }

    public T ExtraerMin()
    {
        if (EstaVacio) throw new InvalidOperationException("El montículo está vacío.");
        T minimo = _datos[0];
        T ultimo = _datos[--Cantidad];
        _datos[Cantidad] = default!;
        if (Cantidad > 0) Bajar(0, ultimo);
        return minimo;
    }

    /// <summary>Reemplaza el contenido en O(n); el arreglo recibido no se modifica.</summary>
    public void Construir(T[] elementos)
    {
        ArgumentNullException.ThrowIfNull(elementos);
        _datos = new T[Math.Max(8, elementos.Length)];
        Cantidad = elementos.Length;
        for (int i = 0; i < Cantidad; i++) _datos[i] = elementos[i];
        for (int i = Cantidad / 2 - 1; i >= 0; i--)
            Bajar(i, _datos[i]);
    }

    private void Bajar(int indice, T valor)
    {
        while (true)
        {
            int izquierdo = indice * 2 + 1;
            if (izquierdo >= Cantidad) break;
            int derecho = izquierdo + 1;
            int menor = derecho < Cantidad && _comparar(_datos[derecho], _datos[izquierdo]) < 0
                ? derecho : izquierdo;
            if (_comparar(valor, _datos[menor]) <= 0) break;
            _datos[indice] = _datos[menor];
            indice = menor;
        }

        _datos[indice] = valor;
    }

    private void Crecer()
    {
        T[] nuevos = new T[checked(_datos.Length * 2)];
        for (int i = 0; i < Cantidad; i++) nuevos[i] = _datos[i];
        _datos = nuevos;
    }
}

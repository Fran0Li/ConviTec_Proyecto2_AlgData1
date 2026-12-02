using System;

namespace ConviTEC.Core.Estructuras;

/// <summary>Tabla hash propia con cubetas de nodos enlazados y crecimiento automático.</summary>
public sealed class TablaHash<K, V> where K : notnull
{
    private sealed class Nodo
    {
        public K Clave;
        public V Valor;
        public Nodo? Siguiente;

        public Nodo(K clave, V valor, Nodo? siguiente)
        {
            Clave = clave;
            Valor = valor;
            Siguiente = siguiente;
        }
    }

    private Nodo?[] cubetas;
    private int cantidad;

    public TablaHash(int capacidadInicial = 16)
    {
        if (capacidadInicial < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadInicial));

        cubetas = new Nodo[capacidadInicial];
    }

    public int Cantidad => cantidad;

    public int Capacidad => cubetas.Length;

    /// <summary>Inserta la clave o reemplaza su valor si ya existe.</summary>
    public void Poner(K clave, V valor)
    {
        ValidarClave(clave);
        int indice = Indice(clave, cubetas.Length);
        Nodo? actual = cubetas[indice];
        while (actual is not null)
        {
            if (Equals(actual.Clave, clave))
            {
                actual.Valor = valor;
                return;
            }
            actual = actual.Siguiente;
        }

        if ((cantidad + 1.0) / cubetas.Length >= 0.75)
        {
            Crecer();
            indice = Indice(clave, cubetas.Length);
        }

        cubetas[indice] = new Nodo(clave, valor, cubetas[indice]);
        cantidad++;
    }

    /// <summary>Devuelve falso y el valor predeterminado cuando la clave no existe.</summary>
    public bool Obtener(K clave, out V valor)
    {
        ValidarClave(clave);
        Nodo? actual = cubetas[Indice(clave, cubetas.Length)];
        while (actual is not null)
        {
            if (Equals(actual.Clave, clave))
            {
                valor = actual.Valor;
                return true;
            }
            actual = actual.Siguiente;
        }

        valor = default!;
        return false;
    }

    public bool Contiene(K clave) => Obtener(clave, out _);

    public bool Quitar(K clave)
    {
        ValidarClave(clave);
        int indice = Indice(clave, cubetas.Length);
        Nodo? anterior = null;
        Nodo? actual = cubetas[indice];

        while (actual is not null)
        {
            if (Equals(actual.Clave, clave))
            {
                if (anterior is null)
                    cubetas[indice] = actual.Siguiente;
                else
                    anterior.Siguiente = actual.Siguiente;

                cantidad--;
                return true;
            }

            anterior = actual;
            actual = actual.Siguiente;
        }

        return false;
    }

    public void Recorrer(Action<K, V> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        for (int i = 0; i < cubetas.Length; i++)
        {
            Nodo? actual = cubetas[i];
            while (actual is not null)
            {
                accion(actual.Clave, actual.Valor);
                actual = actual.Siguiente;
            }
        }
    }

    public void Limpiar()
    {
        cubetas = new Nodo[cubetas.Length];
        cantidad = 0;
    }

    private void Crecer()
    {
        Nodo?[] ampliadas = new Nodo[checked(cubetas.Length * 2)];
        for (int i = 0; i < cubetas.Length; i++)
        {
            Nodo? actual = cubetas[i];
            while (actual is not null)
            {
                Nodo? siguiente = actual.Siguiente;
                int nuevoIndice = Indice(actual.Clave, ampliadas.Length);
                actual.Siguiente = ampliadas[nuevoIndice];
                ampliadas[nuevoIndice] = actual;
                actual = siguiente;
            }
        }
        cubetas = ampliadas;
    }

    private static int Indice(K clave, int capacidad)
    {
        // Mezcla los bits del hash de la clave antes de elegir la cubeta.
        uint hash = unchecked((uint)clave.GetHashCode());
        hash ^= hash >> 16;
        hash *= 0x7feb352d;
        hash ^= hash >> 15;
        return (int)(hash % (uint)capacidad);
    }

    private static void ValidarClave(K clave)
    {
        if (clave is null)
            throw new ArgumentNullException(nameof(clave));
    }
}

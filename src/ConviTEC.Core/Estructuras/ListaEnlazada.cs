using System;

namespace ConviTEC.Core.Estructuras;

/// <summary>Lista simple propia para pendientes y otras secuencias de longitud variable.</summary>
public sealed class ListaEnlazada<T>
{
    private sealed class Nodo
    {
        public T Valor;
        public Nodo? Siguiente;

        public Nodo(T valor) => Valor = valor;
    }

    private Nodo? primero;
    private Nodo? ultimo;
    private int cantidad;

    public int Cantidad => cantidad;

    public void AgregarAlFinal(T valor)
    {
        Nodo nuevo = new(valor);
        if (ultimo is null)
            primero = nuevo;
        else
            ultimo.Siguiente = nuevo;

        ultimo = nuevo;
        cantidad++;
    }

    /// <summary>Quita la primera ocurrencia que sea igual al valor indicado.</summary>
    public bool Remover(T valor)
    {
        Nodo? anterior = null;
        Nodo? actual = primero;

        while (actual is not null)
        {
            if (Equals(actual.Valor, valor))
            {
                Desenlazar(anterior, actual);
                return true;
            }

            anterior = actual;
            actual = actual.Siguiente;
        }

        return false;
    }

    public void Recorrer(Action<T> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        Nodo? actual = primero;
        while (actual is not null)
        {
            accion(actual.Valor);
            actual = actual.Siguiente;
        }
    }

    public T[] ComoArreglo()
    {
        T[] copia = new T[cantidad];
        Nodo? actual = primero;
        int indice = 0;
        while (actual is not null)
        {
            copia[indice++] = actual.Valor;
            actual = actual.Siguiente;
        }
        return copia;
    }

    public void Limpiar()
    {
        primero = null;
        ultimo = null;
        cantidad = 0;
    }

    private void Desenlazar(Nodo? anterior, Nodo actual)
    {
        if (anterior is null)
            primero = actual.Siguiente;
        else
            anterior.Siguiente = actual.Siguiente;

        if (ReferenceEquals(ultimo, actual))
            ultimo = anterior;

        cantidad--;
    }
}

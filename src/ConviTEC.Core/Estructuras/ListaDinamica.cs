using System;

namespace ConviTEC.Core.Estructuras;

// <summary>Arreglo propio que aumenta su capacidad cuando se llena.</summary>
public sealed class ListaDinamica<T>
{
    private T[] elementos;
    private int cantidad;

    public ListaDinamica(int capacidadInicial = 4)
    {
        if (capacidadInicial < 1)
            throw new ArgumentOutOfRangeException(nameof(capacidadInicial));

        elementos = new T[capacidadInicial];
    }

    public int Cantidad => cantidad;

    public int Capacidad => elementos.Length;

    public T this[int indice] => Obtener(indice);

    public void Agregar(T valor)
    {
        if (cantidad == elementos.Length)
            Crecer();

        elementos[cantidad] = valor;
        cantidad++;
    }

    public T Obtener(int indice)
    {
        ValidarIndice(indice);
        return elementos[indice];
    }

    // Cambia el elemento de esa posición por otro y devuelve el que estaba. O(1).
    public T Reemplazar(int indice, T valor)
    {
        ValidarIndice(indice);
        T anterior = elementos[indice];
        elementos[indice] = valor;
        return anterior;
    }

    public T RemoverEn(int indice)
    {
        ValidarIndice(indice);
        T removido = elementos[indice];

        for (int i = indice; i < cantidad - 1; i++)
            elementos[i] = elementos[i + 1];

        cantidad--;
        elementos[cantidad] = default!; // Suelta referencias ya removidas.
        return removido;
    }

    public T[] ComoArreglo()
    {
        T[] copia = new T[cantidad];
        for (int i = 0; i < cantidad; i++)
            copia[i] = elementos[i];
        return copia;
    }

    public void Recorrer(Action<T> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);
        for (int i = 0; i < cantidad; i++)
            accion(elementos[i]);
    }

    public void Limpiar()
    {
        for (int i = 0; i < cantidad; i++)
            elementos[i] = default!;
        cantidad = 0;
    }

    private void Crecer()
    {
        T[] ampliado = new T[checked(elementos.Length * 2)];
        for (int i = 0; i < cantidad; i++)
            ampliado[i] = elementos[i];
        elementos = ampliado;
    }

    private void ValidarIndice(int indice)
    {
        if (indice < 0 || indice >= cantidad)
            throw new ArgumentOutOfRangeException(nameof(indice));
    }
}

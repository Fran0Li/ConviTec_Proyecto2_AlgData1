using System;

namespace ConviTEC.Core.Algoritmos;

public static class Ordenamientos
{
    /// <summary>Ordena el arreglo recibido de forma estable en O(n log n).</summary>
    public static void MergeSort<T>(T[] arreglo, Comparison<T> comparar)
    {
        ArgumentNullException.ThrowIfNull(arreglo);
        ArgumentNullException.ThrowIfNull(comparar);
        if (arreglo.Length < 2) return;
        T[] auxiliar = new T[arreglo.Length];
        Ordenar(arreglo, auxiliar, 0, arreglo.Length, comparar);
    }

    private static void Ordenar<T>(T[] arreglo, T[] auxiliar, int inicio, int fin,
        Comparison<T> comparar)
    {
        if (fin - inicio < 2) return;
        int medio = inicio + (fin - inicio) / 2;
        Ordenar(arreglo, auxiliar, inicio, medio, comparar);
        Ordenar(arreglo, auxiliar, medio, fin, comparar);

        int izquierda = inicio;
        int derecha = medio;
        for (int i = inicio; i < fin; i++)
        {
            // En empate se toma primero la mitad izquierda: conserva el orden previo.
            if (derecha == fin ||
                (izquierda < medio && comparar(arreglo[izquierda], arreglo[derecha]) <= 0))
                auxiliar[i] = arreglo[izquierda++];
            else
                auxiliar[i] = arreglo[derecha++];
        }

        for (int i = inicio; i < fin; i++) arreglo[i] = auxiliar[i];
    }
}

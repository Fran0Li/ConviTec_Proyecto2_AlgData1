using System;
using ConviTEC.Core.Estructuras;

namespace ConviTEC.Core.Servicios;

// Recuerda los últimos identificadores vistos. La usa el Despachador para no procesar dos veces
// el mismo mensaje (diseño 5.7, RNF-10).
//
// Usa dos estructuras que guardan los mismos ids:
//   el arreglo circular dice en qué orden llegaron, para saber cuál es el más viejo y olvidarlo;
//   la tabla hash (rol A) responde "¿ya vi este id?" en O(1) en promedio, sin recorrer el arreglo.
//
// Ejemplo con capacidad 3:   [a, b, c]  agregar d  [d, b, c]  y se quita a de la tabla
//                             ^siguiente              ^siguiente
//
// Tamaño fijo porque RabbitMQ repite un mensaje cuando no recibió su ack (por ejemplo, la sede se cayó
// justo después de procesarlo), y esa repetición llega poco después, no días más tarde. Basta recordar
// los últimos N; así la memoria no crece sin límite mientras la sede está encendida.
public class MemoriaIds
{
    private readonly string?[] ids;                   // orden de llegada
    private readonly TablaHash<string, bool> vistos;  // los mismos ids, para buscar rápido
    private int siguiente;   // casilla donde se guarda el próximo id
    private int cantidad;    // cuántas casillas están ocupadas (como mucho, la capacidad)

    public MemoriaIds(int capacidad)
    {
        if (capacidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacidad), "La capacidad debe ser mayor que cero.");
        ids = new string?[capacidad];
        // El doble de cubetas que de ids: la tabla nunca llega a su límite de carga y no tiene que crecer.
        vistos = new TablaHash<string, bool>(capacidad * 2);
    }

    public int Capacidad => ids.Length;

    public int Cantidad => cantidad;

    // True si el id está entre los recordados.
    public bool Contiene(string id)
    {
        if (id == null)
            return false;
        return vistos.Contiene(id);
    }

    // Guarda el id. Devuelve false si ya estaba (no lo guarda otra vez).
    // Si la memoria está llena, olvida el id más viejo: lo saca de la tabla y pisa su casilla.
    public bool Agregar(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));
        if (vistos.Contiene(id))
            return false;

        if (cantidad == ids.Length)
            vistos.Quitar(ids[siguiente]!);

        ids[siguiente] = id;
        vistos.Poner(id, true);
        siguiente = (siguiente + 1) % ids.Length;   // al llegar al final vuelve a la casilla 0
        if (cantidad < ids.Length)
            cantidad++;
        return true;
    }
}

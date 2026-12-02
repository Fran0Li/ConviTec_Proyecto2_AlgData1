namespace ConviTEC.Core.Modelos;

// Fila lista para mostrar el catálogo local junto con sus existencias.
public class ItemInventario
{
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Categoria { get; set; } = "";
    public decimal Precio { get; set; }
    public int Cantidad { get; set; }
    public int Reservado { get; set; }
    public int Disponible => Cantidad - Reservado;
}

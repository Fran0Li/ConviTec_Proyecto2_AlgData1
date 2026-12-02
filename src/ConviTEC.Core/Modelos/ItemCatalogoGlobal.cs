namespace ConviTEC.Core.Modelos;

public class DisponibilidadSede
{
    public string CodigoSede { get; set; } = "";
    public int Disponible { get; set; }
}

// Producto del catálogo con la última disponibilidad conocida de cada sede.
public class ItemCatalogoGlobal
{
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public string Categoria { get; set; } = "";
    public decimal Precio { get; set; }
    public DisponibilidadSede[] Sedes { get; set; } = new DisponibilidadSede[0];
}

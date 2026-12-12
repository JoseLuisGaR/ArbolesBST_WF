namespace GestorDespensaWF;

/// <summary>Unidad de medida con la que se lleva el inventario de un producto.</summary>
public enum Unidad
{
    Pieza = 1,
    Kilogramo = 2,
    Litro = 3,
    Paquete = 4
}

/// <summary>
/// Producto de la despensa. La <see cref="Clave"/> (nombre normalizado) es la llave
/// de ordenamiento del BST: "Café", " cafe " y "CAFÉ" producen la misma clave,
/// por lo que se consideran duplicados.
/// </summary>
public sealed class Producto
{
    public const decimal CantidadMaxima = 100_000m;

    public string Clave { get; }
    public string Nombre { get; }
    public decimal Cantidad { get; private set; }
    public Unidad Unidad { get; }
    public DateOnly Caducidad { get; private set; }

    public Producto(string nombre, decimal cantidad, Unidad unidad, DateOnly caducidad)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre no puede estar vacío.", nameof(nombre));
        if (cantidad <= 0 || cantidad > CantidadMaxima)
            throw new ArgumentOutOfRangeException(nameof(cantidad),
                $"La cantidad debe estar en (0, {CantidadMaxima}].");
        if (!Enum.IsDefined(typeof(Unidad), unidad))
            throw new ArgumentOutOfRangeException(nameof(unidad), "Unidad no válida.");

        Nombre = Texto.LimpiarEspacios(nombre);
        Clave = Texto.Normalizar(nombre);
        Cantidad = cantidad;
        Unidad = unidad;
        Caducidad = caducidad;
    }

    /// <summary>
    /// Suma existencias. Por seguridad alimentaria se conserva la caducidad
    /// más próxima entre el lote actual y el nuevo.
    /// </summary>
    public void Reabastecer(decimal cantidad, DateOnly caducidadLote)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser positiva.");
        if (Cantidad + cantidad > CantidadMaxima)
            throw new ArgumentOutOfRangeException(nameof(cantidad),
                $"La existencia no puede superar {CantidadMaxima}.");

        Cantidad += cantidad;
        if (caducidadLote < Caducidad)
            Caducidad = caducidadLote;
    }

    /// <summary>
    /// Descuenta existencias. Devuelve false (sin modificar nada) si se pide
    /// más de lo que hay.
    /// </summary>
    public bool Consumir(decimal cantidad)
    {
        if (cantidad <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad debe ser positiva.");
        if (cantidad > Cantidad)
            return false;

        Cantidad -= cantidad;
        return true;
    }

    public int DiasParaCaducar(DateOnly hoy) => Caducidad.DayNumber - hoy.DayNumber;

    public override string ToString() =>
        $"{Nombre,-24} {Cantidad,10:0.##} {Unidad,-10} caduca {Caducidad:yyyy-MM-dd}";
}

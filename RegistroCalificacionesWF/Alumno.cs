namespace RegistroCalificacionesWF;

/// <summary>
/// Expediente académico de un alumno. La matrícula (entero) es la clave del BST
/// y es inmutable; las calificaciones son datos satélite que no afectan el orden.
/// </summary>
public sealed class Alumno
{
    public const int MatriculaMinima = 1;
    public const int MatriculaMaxima = 99_999_999;
    public const int MaximoCalificaciones = 20;
    public const decimal CalificacionAprobatoria = 6.0m;
    public const int LongitudMaximaNombre = 60;

    private readonly List<decimal> calificaciones = new();

    public int Matricula { get; }
    public string Nombre { get; }
    public IReadOnlyList<decimal> Calificaciones => calificaciones;

    public Alumno(int matricula, string nombre)
    {
        if (matricula < MatriculaMinima || matricula > MatriculaMaxima)
            throw new ArgumentOutOfRangeException(nameof(matricula),
                $"La matrícula debe estar entre {MatriculaMinima} y {MatriculaMaxima}.");
        if (!EsNombreValido(nombre))
            throw new ArgumentException("Nombre inválido.", nameof(nombre));

        Matricula = matricula;
        Nombre = string.Join(' ', nombre.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static bool EsNombreValido(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length > LongitudMaximaNombre)
            return false;

        bool tieneLetra = false;
        foreach (char c in nombre)
        {
            if (char.IsLetter(c)) tieneLetra = true;
            else if (c is not (' ' or '\'' or '-' or '.')) return false;
        }
        return tieneLetra;
    }

    /// <summary>Calificación válida: 0 ≤ c ≤ 10 con máximo dos decimales.</summary>
    public static bool EsCalificacionValida(decimal c) =>
        c >= 0m && c <= 10m && decimal.Round(c, 2) == c;

    /// <summary>Devuelve false si ya se alcanzó el máximo de calificaciones.</summary>
    public bool AgregarCalificacion(decimal calificacion)
    {
        if (!EsCalificacionValida(calificacion))
            throw new ArgumentOutOfRangeException(nameof(calificacion),
                "La calificación debe estar entre 0 y 10 con máximo dos decimales.");
        if (calificaciones.Count >= MaximoCalificaciones)
            return false;

        calificaciones.Add(calificacion);
        return true;
    }

    /// <summary>Promedio redondeado a 2 decimales; null si no hay calificaciones.</summary>
    public decimal? Promedio
    {
        get
        {
            if (calificaciones.Count == 0) return null;
            decimal suma = 0;
            foreach (decimal c in calificaciones) suma += c;
            return Math.Round(suma / calificaciones.Count, 2, MidpointRounding.AwayFromZero);
        }
    }

    public string Estatus => Promedio switch
    {
        null => "SIN CALIF.",
        decimal p when p >= CalificacionAprobatoria => "APROBADO",
        _ => "REPROBADO"
    };

    public override string ToString()
    {
        string promedio = Promedio?.ToString("0.00") ?? "  —  ";
        return $"{Matricula,8}  {Nombre,-30} prom. {promedio,5}  {Estatus}";
    }
}

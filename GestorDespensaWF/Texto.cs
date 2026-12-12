using System.Text;

namespace GestorDespensaWF;

/// <summary>
/// Normalización y comparación de claves de texto.
/// Se implementa a mano (sin depender de la cultura del sistema operativo)
/// para que el orden del árbol sea idéntico en Windows, Linux y macOS.
/// </summary>
internal static class Texto
{
    /// <summary>Quita espacios al inicio/fin y colapsa espacios internos repetidos.</summary>
    public static string LimpiarEspacios(string texto)
    {
        ArgumentNullException.ThrowIfNull(texto);
        string[] partes = texto.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return string.Join(' ', partes);
    }

    /// <summary>
    /// Clave canónica: mayúsculas, sin acentos (Á→A, Ü→U) y con espacios limpios.
    /// La Ñ se conserva porque es una letra distinta en español.
    /// </summary>
    public static string Normalizar(string texto)
    {
        string limpio = LimpiarEspacios(texto).ToUpperInvariant();
        var sb = new StringBuilder(limpio.Length);
        foreach (char c in limpio)
        {
            sb.Append(c switch
            {
                'Á' or 'À' or 'Ä' or 'Â' => 'A',
                'É' or 'È' or 'Ë' or 'Ê' => 'E',
                'Í' or 'Ì' or 'Ï' or 'Î' => 'I',
                'Ó' or 'Ò' or 'Ö' or 'Ô' => 'O',
                'Ú' or 'Ù' or 'Ü' or 'Û' => 'U',
                _ => c
            });
        }
        return sb.ToString();
    }

    /// <summary>
    /// Orden lexicográfico con alfabeto español: la Ñ va entre N y O.
    /// Es un orden total y estricto (requisito para que el BST sea correcto).
    /// </summary>
    public static int Comparar(string a, string b)
    {
        int n = Math.Min(a.Length, b.Length);
        for (int i = 0; i < n; i++)
        {
            int pa = Peso(a[i]);
            int pb = Peso(b[i]);
            if (pa != pb)
                return pa < pb ? -1 : 1;
        }
        return a.Length.CompareTo(b.Length);
    }

    // Cada carácter recibe peso 2c+2; la Ñ recibe 2N+3, que queda entre N (2N+2) y O (2N+4).
    private static int Peso(char c) => c == 'Ñ' ? 'N' * 2 + 3 : c * 2 + 2;
}

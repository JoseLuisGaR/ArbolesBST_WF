namespace GestorDespensaWF;

/// <summary>
/// Batería de pruebas automáticas (se ejecuta con el botón «Ejecutar pruebas» del formulario).
/// Cubre recorridos, búsqueda, duplicados, los tres casos de eliminación,
/// prefijos, consumo de existencias y validación de nulos.
/// </summary>
internal static class Pruebas
{
    private static int fallos;
    private static System.Text.StringBuilder salida = new();

    // Un TextBox multilínea de WinForms necesita \r\n: se normalizan los saltos.
    private static void Linea(string texto) => salida.AppendLine(texto.Replace("\n", Environment.NewLine));

    /// <summary>Ejecuta la batería completa y devuelve (todas pasaron, reporte en texto).</summary>
    public static (bool Exito, string Reporte) Ejecutar()
    {
        fallos = 0;
        salida = new System.Text.StringBuilder();
        Linea("═══ Pruebas del Gestor de Despensa ═══\n");

        var hoy = new DateOnly(2026, 11, 2);
        ArbolDespensa arbol = ConstruirArbolEjemplo(hoy);

        Linea("── Recorridos iniciales ──");
        Secuencia("Preorden", Claves(arbol.Preorden), "LECHE CAFE ARROZ FRIJOL PAN MANZANA TORTILLAS");
        Secuencia("Inorden", Claves(arbol.Inorden), "ARROZ CAFE FRIJOL LECHE MANZANA PAN TORTILLAS");
        Secuencia("Postorden", Claves(arbol.Postorden), "ARROZ FRIJOL CAFE MANZANA TORTILLAS PAN LECHE");
        Verificar("Altura = 3 (árbol completo de 7 nodos)", arbol.Altura() == 3);

        Linea("\n── Búsqueda y normalización ──");
        Verificar("Buscar 'frijol' (minúsculas) existe", arbol.Buscar("frijol") is not null);
        Verificar("Buscar 'Café' con acento encuentra CAFE", arbol.Buscar("Café") is not null);
        Verificar("Buscar 'Azúcar' no existe", arbol.Buscar("Azúcar") is null);
        Verificar("Buscar null devuelve null", arbol.Buscar(null) is null);
        Verificar("Buscar '   ' devuelve null", arbol.Buscar("   ") is null);

        Linea("\n── Duplicados ──");
        Verificar("'  leche ' rechazado como duplicado",
            !arbol.Insertar(new Producto("  leche ", 1, Unidad.Litro, hoy)));
        Verificar("'CAFÉ' rechazado como duplicado",
            !arbol.Insertar(new Producto("CAFÉ", 1, Unidad.Paquete, hoy)));
        Verificar("Cantidad sigue en 7", arbol.Cantidad == 7);

        Linea("\n── Búsqueda por prefijo (poda O(h+k)) ──");
        arbol.Insertar(new Producto("Pasta", 3, Unidad.Paquete, hoy.AddDays(200)));
        arbol.Insertar(new Producto("Papas", 2, Unidad.Kilogramo, hoy.AddDays(15)));
        Secuencia("Prefijo 'pa'", Nombres(arbol.BuscarPorPrefijo("pa")), "PAN PAPAS PASTA");
        Secuencia("Prefijo 'zz'", Nombres(arbol.BuscarPorPrefijo("zz")), "");
        Verificar("Eliminar Pasta y Papas", arbol.Eliminar("pasta") && arbol.Eliminar("PAPAS"));

        Linea("\n── Consumo de existencias ──");
        Producto leche = arbol.Buscar("leche")!;
        Verificar("Consumir más de lo disponible se rechaza", !leche.Consumir(100));
        Verificar("Consumir 2 de 6 deja 4", leche.Consumir(2) && leche.Cantidad == 4);
        Verificar("Cantidad negativa lanza excepción",
            Lanza<ArgumentOutOfRangeException>(() => leche.Consumir(-1)));
        leche.Reabastecer(2, hoy.AddDays(1));
        Verificar("Reabastecer conserva la caducidad más próxima",
            leche.Cantidad == 6 && leche.Caducidad == hoy.AddDays(1));

        Linea("\n── Productos por caducar (≤ 7 días) ──");
        Secuencia("Por caducar", Nombres(arbol.PorCaducar(hoy, 7)), "LECHE PAN TORTILLAS");

        Linea("\n── Eliminación: caso 1 (hoja ARROZ) ──");
        Verificar("Eliminar ARROZ", arbol.Eliminar("Arroz"));
        Secuencia("Inorden", Claves(arbol.Inorden), "CAFE FRIJOL LECHE MANZANA PAN TORTILLAS");
        Verificar("Invariante BST", arbol.VerificarInvariante());

        Linea("\n── Eliminación: caso 2 (CAFE con un hijo) ──");
        Verificar("Eliminar CAFE", arbol.Eliminar("cafe"));
        Secuencia("Preorden", Claves(arbol.Preorden), "LECHE FRIJOL PAN MANZANA TORTILLAS");
        Verificar("Invariante BST", arbol.VerificarInvariante());

        Linea("\n── Eliminación: caso 3 (raíz LECHE, sucesor no es hijo directo) ──");
        Verificar("Eliminar LECHE", arbol.Eliminar("LECHE"));
        Secuencia("Preorden", Claves(arbol.Preorden), "MANZANA FRIJOL PAN TORTILLAS");
        Verificar("Invariante BST", arbol.VerificarInvariante());

        Linea("\n── Eliminación: caso 3 (raíz MANZANA, sucesor es hijo directo) ──");
        Verificar("Eliminar MANZANA", arbol.Eliminar("manzana"));
        Secuencia("Preorden", Claves(arbol.Preorden), "PAN FRIJOL TORTILLAS");
        Verificar("Invariante BST", arbol.VerificarInvariante());

        Linea("\n── Casos límite ──");
        Verificar("Eliminar inexistente devuelve false", !arbol.Eliminar("Sandía"));
        Verificar("Eliminar null devuelve false", !arbol.Eliminar(null));
        Verificar("Insertar null lanza ArgumentNullException",
            Lanza<ArgumentNullException>(() => arbol.Insertar(null!)));
        Verificar("Producto con nombre vacío lanza ArgumentException",
            Lanza<ArgumentException>(() => new Producto("  ", 1, Unidad.Pieza, hoy)));
        Verificar("Producto con cantidad 0 lanza excepción",
            Lanza<ArgumentOutOfRangeException>(() => new Producto("Sal", 0, Unidad.Pieza, hoy)));
        Verificar("Orden español: N < Ñ < O",
            Texto.Comparar("PIN", "PIÑA") < 0 && Texto.Comparar("PIÑA", "PIO") < 0);
        arbol.Vaciar();
        Verificar("Vaciar deja el árbol vacío", arbol.EstaVacio && arbol.Cantidad == 0 && arbol.Altura() == 0);

        Linea(fallos == 0
            ? "\n✔ Todas las pruebas pasaron."
            : $"\n✘ {fallos} prueba(s) fallaron.");
        return (fallos == 0, salida.ToString());
    }

    public static ArbolDespensa ConstruirArbolEjemplo(DateOnly hoy)
    {
        var arbol = new ArbolDespensa();
        // El orden de inserción produce un árbol completo de altura 3.
        arbol.Insertar(new Producto("Leche", 6, Unidad.Litro, hoy.AddDays(5)));
        arbol.Insertar(new Producto("Café", 1, Unidad.Paquete, hoy.AddDays(180)));
        arbol.Insertar(new Producto("Pan", 1, Unidad.Paquete, hoy.AddDays(3)));
        arbol.Insertar(new Producto("Arroz", 2, Unidad.Kilogramo, hoy.AddDays(365)));
        arbol.Insertar(new Producto("Frijol", 1.5m, Unidad.Kilogramo, hoy.AddDays(300)));
        arbol.Insertar(new Producto("Manzana", 8, Unidad.Pieza, hoy.AddDays(10)));
        arbol.Insertar(new Producto("Tortillas", 1, Unidad.Kilogramo, hoy.AddDays(2)));
        return arbol;
    }

    // ── Utilidades ──

    private static string Claves(Action<Action<Producto>> recorrido)
    {
        var claves = new List<string>();
        recorrido(p => claves.Add(p.Clave));
        return string.Join(" ", claves);
    }

    private static string Nombres(List<Producto> productos)
    {
        var claves = new List<string>();
        foreach (Producto p in productos)
            claves.Add(p.Clave);
        return string.Join(" ", claves);
    }

    private static void Secuencia(string etiqueta, string obtenido, string esperado)
    {
        bool ok = obtenido == esperado;
        if (!ok) fallos++;
        Linea($"{(ok ? "[OK]   " : "[FALLO]")} {etiqueta}: {obtenido}"
                          + (ok ? "" : $"   (esperado: {esperado})"));
    }

    private static void Verificar(string descripcion, bool condicion)
    {
        if (!condicion) fallos++;
        Linea($"{(condicion ? "[OK]   " : "[FALLO]")} {descripcion}");
    }

    private static bool Lanza<TExcepcion>(Action accion) where TExcepcion : Exception
    {
        try
        {
            accion();
            return false;
        }
        catch (TExcepcion)
        {
            return true;
        }
    }
}

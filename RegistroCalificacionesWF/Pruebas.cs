namespace RegistroCalificacionesWF;

/// <summary>Pruebas automáticas: botón «Ejecutar pruebas» del formulario</summary>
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
        Linea("═══ Pruebas del Registro de Calificaciones ═══\n");

        ArbolAlumnos grupo = ConstruirGrupoEjemplo();

        Linea("── Recorridos recursivos (matrícula − 2024000) ──");
        Secuencia("Preorden", Ids(grupo.Preorden), "50 30 20 40 70 60 80");
        Secuencia("Inorden", Ids(grupo.Inorden), "20 30 40 50 60 70 80");
        Secuencia("Postorden", Ids(grupo.Postorden), "20 40 30 60 80 70 50");
        Verificar("Invariante BST (cotas min/max)", grupo.VerificarInvariante());

        Linea("\n── Búsqueda y duplicados ──");
        Verificar("Buscar 2024040 existe", grupo.Buscar(2024040)?.Nombre == "Eva Mora");
        Verificar("Buscar 2024099 no existe", grupo.Buscar(2024099) is null);
        Verificar("Matrícula duplicada rechazada", !grupo.Insertar(new Alumno(2024050, "Otro Alumno")));
        Verificar("Cantidad sigue en 7", grupo.Cantidad == 7);

        Linea("\n── Validación de datos ──");
        Verificar("Matrícula 0 lanza excepción",
            Lanza<ArgumentOutOfRangeException>(() => new Alumno(0, "Ana")));
        Verificar("Nombre con dígitos lanza excepción",
            Lanza<ArgumentException>(() => new Alumno(5, "R2D2")));
        Verificar("Insertar null lanza ArgumentNullException",
            Lanza<ArgumentNullException>(() => grupo.Insertar(null!)));
        var prueba = new Alumno(1, "Prueba");
        Verificar("Calificación 10.5 lanza excepción",
            Lanza<ArgumentOutOfRangeException>(() => prueba.AgregarCalificacion(10.5m)));
        Verificar("Calificación 8.333 (3 decimales) lanza excepción",
            Lanza<ArgumentOutOfRangeException>(() => prueba.AgregarCalificacion(8.333m)));
        prueba.AgregarCalificacion(9.5m);
        prueba.AgregarCalificacion(8m);
        prueba.AgregarCalificacion(10m);
        Verificar("Promedio de 9.5, 8, 10 = 9.17", prueba.Promedio == 9.17m);
        for (int i = 3; i < Alumno.MaximoCalificaciones; i++) prueba.AgregarCalificacion(7m);
        Verificar($"Calificación #{Alumno.MaximoCalificaciones + 1} se rechaza", !prueba.AgregarCalificacion(7m));

        Linea("\n── Consulta por rango O(h+k) ──");
        Secuencia("Rango [2024025, 2024065]", Ids(grupo.Rango(2024025, 2024065)), "30 40 50 60");
        Secuencia("Rango invertido [2024065, 2024025]", Ids(grupo.Rango(2024065, 2024025)), "30 40 50 60");
        Secuencia("Rango vacío [1, 100]", Ids(grupo.Rango(1, 100)), "");

        Linea("\n── Resumen del grupo (postorden) ──");
        ResumenGrupo r = grupo.Resumen();
        Verificar("6 con calificaciones, 4 aprobados, 2 reprobados",
            r.ConCalificaciones == 6 && r.Aprobados == 4 && r.Reprobados == 2);
        Verificar("Promedio grupal = 7.38", r.PromedioGrupal == 7.38m);
        Verificar("Mejor promedio: Ana López (empate 9.5 → menor matrícula)",
            r.MejorPromedio?.Matricula == 2024050);

        Linea("\n── Respaldo en preorden ──");
        var restaurado = new ArbolAlumnos();
        grupo.Preorden(a => restaurado.Insertar(a));
        Verificar("Reinsertar en preorden reproduce la misma forma",
            Ids(restaurado.Preorden) == Ids(grupo.Preorden));

        Linea("\n── Eliminación: hoja (20) ──");
        Verificar("Eliminar 2024020", grupo.Eliminar(2024020));
        Secuencia("Inorden", Ids(grupo.Inorden), "30 40 50 60 70 80");

        Linea("\n── Eliminación: un hijo (30 → 40) ──");
        Verificar("Eliminar 2024030", grupo.Eliminar(2024030));
        Secuencia("Preorden", Ids(grupo.Preorden), "50 40 70 60 80");
        Verificar("Invariante BST", grupo.VerificarInvariante());

        Linea("\n── Eliminación: dos hijos, raíz 50 (sucesor 60 no es hijo directo) ──");
        Verificar("Eliminar 2024050", grupo.Eliminar(2024050));
        Secuencia("Preorden", Ids(grupo.Preorden), "60 40 70 80");
        Verificar("Invariante BST", grupo.VerificarInvariante());

        Linea("\n── Eliminación: dos hijos, raíz 60 (sucesor 70 es hijo directo) ──");
        Verificar("Eliminar 2024060", grupo.Eliminar(2024060));
        Secuencia("Preorden", Ids(grupo.Preorden), "70 40 80");
        Secuencia("Postorden", Ids(grupo.Postorden), "40 80 70");
        Verificar("Eliminar inexistente devuelve false", !grupo.Eliminar(2024060));
        Verificar("Cantidad = 3", grupo.Cantidad == 3);

        Linea("\n── Matrículas consecutivas → árbol degenerado → reequilibrio ──");
        var escuela = new ArbolAlumnos();
        for (int m = 1; m <= 1000; m++)
            escuela.Insertar(new Alumno(m, "Alumno"));
        Verificar("Altura antes = 1000 (degenerado)", escuela.Altura() == 1000);
        escuela.Reequilibrar();
        Verificar("Altura después = 10 = ⌈log2(1001)⌉", escuela.Altura() == 10);
        Verificar("Invariante y cantidad intactas", escuela.VerificarInvariante() && escuela.Cantidad == 1000);
        Verificar("Búsqueda tras reequilibrar", escuela.Buscar(777) is not null && escuela.Buscar(1001) is null);
        escuela.Vaciar();
        Verificar("Vaciar", escuela.EstaVacio && escuela.Cantidad == 0);

        Linea(fallos == 0 ? "\n✔ Todas las pruebas pasaron." : $"\n✘ {fallos} prueba(s) fallaron.");
        return (fallos == 0, salida.ToString());
    }

    public static ArbolAlumnos ConstruirGrupoEjemplo()
    {
        var grupo = new ArbolAlumnos();
        Agregar(grupo, 2024050, "Ana López", 9m, 10m);
        Agregar(grupo, 2024030, "Bruno Díaz", 5m, 6m);
        Agregar(grupo, 2024070, "Carla Ruiz", 8m);
        Agregar(grupo, 2024020, "Diego Sosa");
        Agregar(grupo, 2024040, "Eva Mora", 7m, 7.5m);
        Agregar(grupo, 2024060, "Félix Gil", 4.5m);
        Agregar(grupo, 2024080, "Gina Paz", 10m, 9m);
        return grupo;
    }

    private static void Agregar(ArbolAlumnos grupo, int matricula, string nombre, params decimal[] calificaciones)
    {
        var alumno = new Alumno(matricula, nombre);
        foreach (decimal c in calificaciones)
            alumno.AgregarCalificacion(c);
        grupo.Insertar(alumno);
    }

    // Muestra matrícula − 2024000 para que las secuencias sean legibles.
    private static string Ids(Action<Action<Alumno>> recorrido)
    {
        var ids = new List<string>();
        recorrido(a => ids.Add((a.Matricula - 2024000).ToString()));
        return string.Join(" ", ids);
    }

    private static string Ids(List<Alumno> alumnos)
    {
        var ids = new List<string>();
        foreach (Alumno a in alumnos)
            ids.Add((a.Matricula - 2024000).ToString());
        return string.Join(" ", ids);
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
        try { accion(); return false; }
        catch (TExcepcion) { return true; }
    }
}

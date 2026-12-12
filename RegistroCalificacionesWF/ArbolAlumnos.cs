namespace RegistroCalificacionesWF;

/// <summary>Nodo del árbol: se crea con "new" (heap) y se enlaza por referencias.</summary>
internal sealed class NodoAlumno
{
    public Alumno Dato { get; }
    public NodoAlumno? Izquierdo { get; set; }
    public NodoAlumno? Derecho { get; set; }

    public NodoAlumno(Alumno dato)
    {
        Dato = dato ?? throw new ArgumentNullException(nameof(dato));
    }

    public int Clave => Dato.Matricula;
}

/// <summary>Resumen del grupo calculado con un recorrido postorden.</summary>
public readonly record struct ResumenGrupo(
    int Alumnos, int ConCalificaciones, int Aprobados, int Reprobados,
    decimal? PromedioGrupal, Alumno? MejorPromedio);

/// <summary>
/// Registro escolar indexado por matrícula. Versión RECURSIVA clásica:
/// cada operación se define sobre la estructura recursiva del árbol
///     T ::= ∅ | (T_izq, x, T_der),   con  T_izq &lt; x &lt; T_der.
/// La profundidad de recursión es h (altura); por eso se ofrece Reequilibrar(),
/// ya que las matrículas suelen asignarse en orden creciente y degeneran el árbol.
/// </summary>
public sealed class ArbolAlumnos
{
    private NodoAlumno? raiz;

    public int Cantidad { get; private set; }
    public bool EstaVacio => raiz is null;

    // ═══════════════════════ INSERCIÓN  O(h) ═══════════════════════

    public bool Insertar(Alumno alumno)
    {
        ArgumentNullException.ThrowIfNull(alumno);
        bool insertado = false;
        raiz = InsertarRec(raiz, alumno, ref insertado);
        if (insertado) Cantidad++;
        return insertado;
    }

    private static NodoAlumno InsertarRec(NodoAlumno? nodo, Alumno alumno, ref bool insertado)
    {
        if (nodo is null)
        {
            insertado = true;
            return new NodoAlumno(alumno);              // reserva dinámica
        }

        if (alumno.Matricula < nodo.Clave)
            nodo.Izquierdo = InsertarRec(nodo.Izquierdo, alumno, ref insertado);
        else if (alumno.Matricula > nodo.Clave)
            nodo.Derecho = InsertarRec(nodo.Derecho, alumno, ref insertado);
        // igual: duplicado → no se modifica nada (insertado sigue en false)

        return nodo;
    }

    // ═══════════════════════ BÚSQUEDA  O(h) ═══════════════════════

    public Alumno? Buscar(int matricula) => BuscarRec(raiz, matricula)?.Dato;

    private static NodoAlumno? BuscarRec(NodoAlumno? nodo, int matricula)
    {
        if (nodo is null || nodo.Clave == matricula)
            return nodo;
        return matricula < nodo.Clave
            ? BuscarRec(nodo.Izquierdo, matricula)
            : BuscarRec(nodo.Derecho, matricula);
    }

    // ═══════════════════════ ELIMINACIÓN  O(h) ═══════════════════════

    public bool Eliminar(int matricula)
    {
        bool eliminado = false;
        raiz = EliminarRec(raiz, matricula, ref eliminado);
        if (eliminado) Cantidad--;
        return eliminado;
    }

    private static NodoAlumno? EliminarRec(NodoAlumno? nodo, int matricula, ref bool eliminado)
    {
        if (nodo is null)
            return null;                                // no existe

        if (matricula < nodo.Clave)
        {
            nodo.Izquierdo = EliminarRec(nodo.Izquierdo, matricula, ref eliminado);
            return nodo;
        }
        if (matricula > nodo.Clave)
        {
            nodo.Derecho = EliminarRec(nodo.Derecho, matricula, ref eliminado);
            return nodo;
        }

        eliminado = true;
        NodoAlumno? reemplazo;

        if (nodo.Izquierdo is null)
            reemplazo = nodo.Derecho;                   // caso hoja o solo hijo derecho
        else if (nodo.Derecho is null)
            reemplazo = nodo.Izquierdo;                 // solo hijo izquierdo
        else
        {
            // Dos hijos: se desengancha el mínimo del subárbol derecho (sucesor inorden)
            // y se coloca en lugar del nodo eliminado, reutilizando el mismo objeto.
            NodoAlumno sucesor = ExtraerMinimo(nodo.Derecho, out NodoAlumno? derechoRestante);
            sucesor.Izquierdo = nodo.Izquierdo;
            sucesor.Derecho = derechoRestante;
            reemplazo = sucesor;
        }

        nodo.Izquierdo = null;                          // el nodo queda inalcanzable → GC
        nodo.Derecho = null;
        return reemplazo;
    }

    /// <summary>
    /// Separa el nodo mínimo del subárbol 'nodo'. Devuelve ese nodo (sin hijos)
    /// y en 'restante' la raíz del subárbol que queda sin él.
    /// </summary>
    private static NodoAlumno ExtraerMinimo(NodoAlumno nodo, out NodoAlumno? restante)
    {
        if (nodo.Izquierdo is null)
        {
            restante = nodo.Derecho;
            nodo.Derecho = null;
            return nodo;
        }
        NodoAlumno minimo = ExtraerMinimo(nodo.Izquierdo, out NodoAlumno? izquierdoRestante);
        nodo.Izquierdo = izquierdoRestante;
        restante = nodo;
        return minimo;
    }

    // ═══════════════════════ RECORRIDOS EN PROFUNDIDAD ═══════════════════════

    public void Preorden(Action<Alumno> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        PreordenRec(raiz, visitar);
    }

    public void Inorden(Action<Alumno> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        InordenRec(raiz, visitar);
    }

    public void Postorden(Action<Alumno> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        PostordenRec(raiz, visitar);
    }

    private static void PreordenRec(NodoAlumno? n, Action<Alumno> v)
    {
        if (n is null) return;
        v(n.Dato);
        PreordenRec(n.Izquierdo, v);
        PreordenRec(n.Derecho, v);
    }

    private static void InordenRec(NodoAlumno? n, Action<Alumno> v)
    {
        if (n is null) return;
        InordenRec(n.Izquierdo, v);
        v(n.Dato);
        InordenRec(n.Derecho, v);
    }

    private static void PostordenRec(NodoAlumno? n, Action<Alumno> v)
    {
        if (n is null) return;
        PostordenRec(n.Izquierdo, v);
        PostordenRec(n.Derecho, v);
        v(n.Dato);
    }

    // ═══════════════════════ CONSULTAS DEL DOMINIO ═══════════════════════

    /// <summary>Alumnos con matrícula en [desde, hasta], ordenados. O(h + k).</summary>
    public List<Alumno> Rango(int desde, int hasta)
    {
        if (desde > hasta)
            (desde, hasta) = (hasta, desde);
        var salida = new List<Alumno>();
        RangoRec(raiz, desde, hasta, salida);
        return salida;
    }

    private static void RangoRec(NodoAlumno? n, int desde, int hasta, List<Alumno> salida)
    {
        if (n is null) return;
        if (desde < n.Clave) RangoRec(n.Izquierdo, desde, hasta, salida);     // poda izquierda
        if (desde <= n.Clave && n.Clave <= hasta) salida.Add(n.Dato);
        if (n.Clave < hasta) RangoRec(n.Derecho, desde, hasta, salida);       // poda derecha
    }

    /// <summary>
    /// Estadísticas del grupo. Se usa postorden: cada subárbol entrega su resumen
    /// antes que su raíz, que solo combina (patrón "divide y vencerás"). O(n).
    /// </summary>
    public ResumenGrupo Resumen()
    {
        Acumulado a = ResumenRec(raiz);
        decimal? promedio = a.ConCalificaciones == 0
            ? null
            : Math.Round(a.SumaPromedios / a.ConCalificaciones, 2, MidpointRounding.AwayFromZero);
        return new ResumenGrupo(a.Alumnos, a.ConCalificaciones, a.Aprobados,
                                a.ConCalificaciones - a.Aprobados, promedio, a.Mejor);
    }

    private readonly record struct Acumulado(
        int Alumnos, int ConCalificaciones, int Aprobados, decimal SumaPromedios, Alumno? Mejor);

    private static Acumulado ResumenRec(NodoAlumno? n)
    {
        if (n is null) return new Acumulado(0, 0, 0, 0m, null);

        Acumulado izq = ResumenRec(n.Izquierdo);        // I
        Acumulado der = ResumenRec(n.Derecho);          // D
        Alumno a = n.Dato;                              // R (combinar)
        decimal? p = a.Promedio;

        Alumno? mejor = MejorDe(MejorDe(izq.Mejor, der.Mejor), p is null ? null : a);
        return new Acumulado(
            izq.Alumnos + der.Alumnos + 1,
            izq.ConCalificaciones + der.ConCalificaciones + (p is null ? 0 : 1),
            izq.Aprobados + der.Aprobados + (p >= Alumno.CalificacionAprobatoria ? 1 : 0),
            izq.SumaPromedios + der.SumaPromedios + (p ?? 0m),
            mejor);
    }

    private static Alumno? MejorDe(Alumno? x, Alumno? y)
    {
        if (x is null) return y;
        if (y is null) return x;
        decimal px = x.Promedio ?? -1m;
        decimal py = y.Promedio ?? -1m;
        if (px != py) return px > py ? x : y;
        return x.Matricula < y.Matricula ? x : y;       // desempate determinista
    }

    /// <summary>Coordenadas para dibujar: columna = posición inorden, nivel = profundidad. O(n).</summary>
    public Diagrama ObtenerDiagrama()
    {
        var diagrama = new Diagrama();
        int columna = 0;
        if (raiz is not null)
            DiagramaRec(raiz, 0, ref columna, diagrama);
        return diagrama;
    }

    private static int DiagramaRec(NodoAlumno nodo, int nivel, ref int columna, Diagrama d)
    {
        int colIzq = nodo.Izquierdo is null ? -1 : DiagramaRec(nodo.Izquierdo, nivel + 1, ref columna, d);
        int propia = columna++;
        string clave = nodo.Clave.ToString();
        d.Nodos.Add(new NodoDibujo(clave, clave, propia, nivel));
        int colDer = nodo.Derecho is null ? -1 : DiagramaRec(nodo.Derecho, nivel + 1, ref columna, d);

        if (colIzq >= 0) d.Aristas.Add(new AristaDibujo(propia, nivel, colIzq, nivel + 1));
        if (colDer >= 0) d.Aristas.Add(new AristaDibujo(propia, nivel, colDer, nivel + 1));
        return propia;
    }

    /// <summary>Altura en niveles (vacío = 0). Postorden implícito. O(n).</summary>
    public int Altura() => AlturaRec(raiz);

    private static int AlturaRec(NodoAlumno? n) =>
        n is null ? 0 : 1 + Math.Max(AlturaRec(n.Izquierdo), AlturaRec(n.Derecho));

    /// <summary>
    /// Reconstruye el árbol con altura mínima ⌈log2(n+1)⌉ reutilizando los mismos nodos:
    /// (1) inorden → arreglo ordenado de nodos, (2) la mediana de cada subarreglo es la raíz.
    /// T(n) = 2T(n/2) + O(1) = O(n) tiempo; O(n) espacio auxiliar.
    /// </summary>
    public void Reequilibrar()
    {
        var nodos = new NodoAlumno[Cantidad];
        int indice = 0;
        RecolectarInorden(raiz, nodos, ref indice);
        raiz = ConstruirBalanceado(nodos, 0, indice - 1);
    }

    private static void RecolectarInorden(NodoAlumno? n, NodoAlumno[] destino, ref int i)
    {
        if (n is null) return;
        RecolectarInorden(n.Izquierdo, destino, ref i);
        destino[i++] = n;
        RecolectarInorden(n.Derecho, destino, ref i);
    }

    private static NodoAlumno? ConstruirBalanceado(NodoAlumno[] nodos, int inicio, int fin)
    {
        if (inicio > fin) return null;
        int medio = inicio + (fin - inicio) / 2;
        NodoAlumno raizSub = nodos[medio];
        raizSub.Izquierdo = ConstruirBalanceado(nodos, inicio, medio - 1);
        raizSub.Derecho = ConstruirBalanceado(nodos, medio + 1, fin);
        return raizSub;
    }

    /// <summary>
    /// Verificación estructural de la invariante con cotas abiertas (min, max) heredadas
    /// del camino desde la raíz. Usa long para representar ±∞ sin desbordar.
    /// </summary>
    public bool VerificarInvariante() =>
        Contar(raiz) == Cantidad && EsBst(raiz, long.MinValue, long.MaxValue);

    private static bool EsBst(NodoAlumno? n, long minimo, long maximo)
    {
        if (n is null) return true;
        if (n.Clave <= minimo || n.Clave >= maximo) return false;
        return EsBst(n.Izquierdo, minimo, n.Clave) && EsBst(n.Derecho, n.Clave, maximo);
    }

    private static int Contar(NodoAlumno? n) =>
        n is null ? 0 : 1 + Contar(n.Izquierdo) + Contar(n.Derecho);

    /// <summary>Libera todos los nodos cortando enlaces en postorden.</summary>
    public void Vaciar()
    {
        Liberar(raiz);
        raiz = null;
        Cantidad = 0;
    }

    private static void Liberar(NodoAlumno? n)
    {
        if (n is null) return;
        Liberar(n.Izquierdo);
        Liberar(n.Derecho);
        n.Izquierdo = null;
        n.Derecho = null;
    }
}

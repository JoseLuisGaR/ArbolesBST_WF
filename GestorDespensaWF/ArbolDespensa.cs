namespace GestorDespensaWF;

/// <summary>
/// Nodo del BST. Cada nodo se reserva en el heap con "new" (memoria dinámica);
/// los enlaces Izquierdo/Derecho son referencias que pueden ser null.
/// </summary>
internal sealed class NodoProducto
{
    public Producto Dato { get; }
    public NodoProducto? Izquierdo { get; set; }
    public NodoProducto? Derecho { get; set; }

    public NodoProducto(Producto dato)
    {
        Dato = dato ?? throw new ArgumentNullException(nameof(dato));
    }
}

/// <summary>
/// Árbol Binario de Búsqueda indexado por el nombre normalizado del producto.
/// Invariante: para todo nodo x, claves(x.Izquierdo) &lt; x.Clave &lt; claves(x.Derecho).
/// Inserción, búsqueda y eliminación son iterativas: O(h) tiempo y O(1) espacio extra.
/// </summary>
public sealed class ArbolDespensa
{
    private NodoProducto? raiz;

    public int Cantidad { get; private set; }
    public bool EstaVacio => raiz is null;

    // ═══════════════════════ INSERCIÓN ═══════════════════════

    /// <summary>
    /// Inserta en un solo descenso desde la raíz. Devuelve false si la clave ya existe
    /// (control de duplicados) y en ese caso no reserva memoria.
    /// </summary>
    public bool Insertar(Producto producto)
    {
        ArgumentNullException.ThrowIfNull(producto);

        if (raiz is null)
        {
            raiz = new NodoProducto(producto);
            Cantidad++;
            return true;
        }

        NodoProducto actual = raiz;
        while (true)
        {
            int cmp = Texto.Comparar(producto.Clave, actual.Dato.Clave);
            if (cmp == 0)
                return false;                       // duplicado

            if (cmp < 0)
            {
                if (actual.Izquierdo is null)
                {
                    actual.Izquierdo = new NodoProducto(producto);
                    break;
                }
                actual = actual.Izquierdo;
            }
            else
            {
                if (actual.Derecho is null)
                {
                    actual.Derecho = new NodoProducto(producto);
                    break;
                }
                actual = actual.Derecho;
            }
        }

        Cantidad++;
        return true;
    }

    // ═══════════════════════ BÚSQUEDA ═══════════════════════

    /// <summary>Busca por nombre (se normaliza antes). Devuelve null si no existe.</summary>
    public Producto? Buscar(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return null;

        string clave = Texto.Normalizar(nombre);
        NodoProducto? actual = raiz;
        while (actual is not null)
        {
            int cmp = Texto.Comparar(clave, actual.Dato.Clave);
            if (cmp == 0)
                return actual.Dato;
            actual = cmp < 0 ? actual.Izquierdo : actual.Derecho;
        }
        return null;
    }

    // ═══════════════════════ ELIMINACIÓN ═══════════════════════

    /// <summary>
    /// Elimina por nombre. Casos: (1) hoja, (2) un hijo, (3) dos hijos → el sucesor
    /// inorden (mínimo del subárbol derecho) se desengancha y se re-enlaza en el lugar
    /// del nodo eliminado (no se copian datos: se mueven punteros).
    /// </summary>
    public bool Eliminar(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            return false;

        string clave = Texto.Normalizar(nombre);
        NodoProducto? padre = null;
        NodoProducto? actual = raiz;

        while (actual is not null)
        {
            int cmp = Texto.Comparar(clave, actual.Dato.Clave);
            if (cmp == 0)
                break;
            padre = actual;
            actual = cmp < 0 ? actual.Izquierdo : actual.Derecho;
        }

        if (actual is null)
            return false;                           // no existe

        NodoProducto? reemplazo;
        if (actual.Izquierdo is not null && actual.Derecho is not null)
        {
            // Caso 3: buscar sucesor inorden y su padre.
            NodoProducto padreSucesor = actual;
            NodoProducto sucesor = actual.Derecho;
            while (sucesor.Izquierdo is not null)
            {
                padreSucesor = sucesor;
                sucesor = sucesor.Izquierdo;
            }

            if (padreSucesor != actual)
            {
                // El sucesor no tiene hijo izquierdo; su hijo derecho sube a su lugar.
                padreSucesor.Izquierdo = sucesor.Derecho;
                sucesor.Derecho = actual.Derecho;
            }
            sucesor.Izquierdo = actual.Izquierdo;
            reemplazo = sucesor;
        }
        else
        {
            // Casos 1 y 2: hoja (reemplazo = null) o un solo hijo.
            reemplazo = actual.Izquierdo ?? actual.Derecho;
        }

        if (padre is null)
            raiz = reemplazo;
        else if (padre.Izquierdo == actual)
            padre.Izquierdo = reemplazo;
        else
            padre.Derecho = reemplazo;

        // Se cortan los enlaces del nodo retirado para que quede inalcanzable
        // y el recolector de basura libere su memoria.
        actual.Izquierdo = null;
        actual.Derecho = null;
        Cantidad--;
        return true;
    }

    // ═══════════════════════ RECORRIDOS (DFS) ═══════════════════════

    public void Preorden(Action<Producto> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        Preorden(raiz, visitar);
    }

    public void Inorden(Action<Producto> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        Inorden(raiz, visitar);
    }

    public void Postorden(Action<Producto> visitar)
    {
        ArgumentNullException.ThrowIfNull(visitar);
        Postorden(raiz, visitar);
    }

    private static void Preorden(NodoProducto? nodo, Action<Producto> visitar)
    {
        if (nodo is null) return;
        visitar(nodo.Dato);                 // R
        Preorden(nodo.Izquierdo, visitar);  // I
        Preorden(nodo.Derecho, visitar);    // D
    }

    private static void Inorden(NodoProducto? nodo, Action<Producto> visitar)
    {
        if (nodo is null) return;
        Inorden(nodo.Izquierdo, visitar);   // I
        visitar(nodo.Dato);                 // R
        Inorden(nodo.Derecho, visitar);     // D
    }

    private static void Postorden(NodoProducto? nodo, Action<Producto> visitar)
    {
        if (nodo is null) return;
        Postorden(nodo.Izquierdo, visitar); // I
        Postorden(nodo.Derecho, visitar);   // D
        visitar(nodo.Dato);                 // R
    }

    // ═══════════════════════ CONSULTAS DEL DOMINIO ═══════════════════════

    /// <summary>
    /// Productos cuyo nombre empieza con el prefijo, en orden alfabético.
    /// Inorden con poda: solo se visitan los subárboles que pueden contener coincidencias,
    /// costo O(h + k) con k = número de resultados.
    /// </summary>
    public List<Producto> BuscarPorPrefijo(string? prefijo)
    {
        var resultado = new List<Producto>();
        if (string.IsNullOrWhiteSpace(prefijo))
            return resultado;

        PrefijoRec(raiz, Texto.Normalizar(prefijo), resultado);
        return resultado;
    }

    private static void PrefijoRec(NodoProducto? nodo, string prefijo, List<Producto> salida)
    {
        if (nodo is null) return;

        string clave = nodo.Dato.Clave;
        if (clave.StartsWith(prefijo, StringComparison.Ordinal))
        {
            PrefijoRec(nodo.Izquierdo, prefijo, salida);
            salida.Add(nodo.Dato);
            PrefijoRec(nodo.Derecho, prefijo, salida);
        }
        else if (Texto.Comparar(clave, prefijo) < 0)
        {
            PrefijoRec(nodo.Derecho, prefijo, salida);   // todo lo de la izquierda es aún menor
        }
        else
        {
            PrefijoRec(nodo.Izquierdo, prefijo, salida); // todo lo de la derecha es aún mayor
        }
    }

    /// <summary>Productos que caducan dentro de 'dias' días (o ya caducaron). O(n).</summary>
    public List<Producto> PorCaducar(DateOnly hoy, int dias)
    {
        if (dias < 0)
            throw new ArgumentOutOfRangeException(nameof(dias));

        var resultado = new List<Producto>();
        Inorden(p =>
        {
            if (p.DiasParaCaducar(hoy) <= dias)
                resultado.Add(p);
        });
        return resultado;
    }

    /// <summary>
    /// Coordenadas para dibujar el árbol: columna = posición en el inorden,
    /// nivel = profundidad. Un solo recorrido inorden, O(n).
    /// </summary>
    public Diagrama ObtenerDiagrama()
    {
        var diagrama = new Diagrama();
        int columna = 0;
        if (raiz is not null)
            DiagramaRec(raiz, 0, ref columna, diagrama);
        return diagrama;
    }

    private static int DiagramaRec(NodoProducto nodo, int nivel, ref int columna, Diagrama d)
    {
        int colIzq = nodo.Izquierdo is null ? -1 : DiagramaRec(nodo.Izquierdo, nivel + 1, ref columna, d);
        int propia = columna++;
        d.Nodos.Add(new NodoDibujo(nodo.Dato.Nombre, nodo.Dato.Clave, propia, nivel));
        int colDer = nodo.Derecho is null ? -1 : DiagramaRec(nodo.Derecho, nivel + 1, ref columna, d);

        if (colIzq >= 0) d.Aristas.Add(new AristaDibujo(propia, nivel, colIzq, nivel + 1));
        if (colDer >= 0) d.Aristas.Add(new AristaDibujo(propia, nivel, colDer, nivel + 1));
        return propia;
    }

    /// <summary>Altura en niveles: árbol vacío = 0, solo raíz = 1. O(n).</summary>
    public int Altura() => Altura(raiz);

    private static int Altura(NodoProducto? nodo) =>
        nodo is null ? 0 : 1 + Math.Max(Altura(nodo.Izquierdo), Altura(nodo.Derecho));

    /// <summary>
    /// Vacía el árbol cortando enlaces en postorden (hijos antes que el padre),
    /// el orden natural para liberar memoria de una estructura enlazada.
    /// </summary>
    public void Vaciar()
    {
        Liberar(raiz);
        raiz = null;
        Cantidad = 0;
    }

    private static void Liberar(NodoProducto? nodo)
    {
        if (nodo is null) return;
        Liberar(nodo.Izquierdo);
        Liberar(nodo.Derecho);
        nodo.Izquierdo = null;
        nodo.Derecho = null;
    }

    /// <summary>
    /// Verificación de la invariante BST: el inorden debe ser estrictamente creciente
    /// y el número de nodos debe coincidir con Cantidad. Se usa en las pruebas.
    /// </summary>
    public bool VerificarInvariante()
    {
        string? anterior = null;
        int contados = 0;
        bool valido = true;
        Inorden(p =>
        {
            if (anterior is not null && Texto.Comparar(anterior, p.Clave) >= 0)
                valido = false;
            anterior = p.Clave;
            contados++;
        });
        return valido && contados == Cantidad;
    }
}

namespace GestorDespensaWF;

/// <summary>
/// Programa 1 — Gestor de Inventario de Despensa (Windows Forms).
/// El formulario solo valida entradas y muestra resultados; toda la lógica
/// de la estructura vive en <see cref="ArbolDespensa"/>.
/// </summary>
public partial class FormDespensa : Form
{
    private readonly ArbolDespensa despensa = new();
    private readonly ErrorProvider errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    public FormDespensa()
    {
        ConstruirInterfaz();
        RefrescarVistas(null);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        division.SplitterDistance = Math.Max(120, division.Height * 45 / 100);
    }

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);
    private Unidad UnidadSeleccionada => (Unidad)(cmbUnidad.SelectedItem ?? Unidad.Pieza);
    private DateOnly CaducidadSeleccionada => DateOnly.FromDateTime(dtpCaducidad.Value);

    // ═══════════════════════ Validación ═══════════════════════

    /// <summary>Nombre obligatorio, con al menos una letra. Marca el campo con ErrorProvider.</summary>
    private bool TryLeerNombre(TextBox caja, out string nombre)
    {
        nombre = caja.Text.Trim();
        if (nombre.Length == 0 || !nombre.Any(char.IsLetter))
        {
            errores.SetError(caja, "Escriba un nombre con al menos una letra.");
            caja.Focus();
            return false;
        }
        errores.SetError(caja, string.Empty);
        return true;
    }

    // ═══════════════════════ Operaciones del BST ═══════════════════════

    private void BtnRegistrar_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtNombre, out string nombre)) return;

        if (despensa.Buscar(nombre) is not null)
        {
            Aviso("Ese producto ya existe. Use «Reabastecer» para sumar existencias.", "Duplicado");
            return;
        }

        Ejecutar(() =>
        {
            var producto = new Producto(nombre, numCantidad.Value, UnidadSeleccionada, CaducidadSeleccionada);
            despensa.Insertar(producto);                    // O(h)
            Estado($"✔ «{producto.Nombre}» registrado.");
            RefrescarVistas(producto.Clave);
        });
    }

    private void BtnBuscar_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtNombre, out string nombre)) return;

        Producto? p = despensa.Buscar(nombre);              // O(h)
        if (p is null)
        {
            Estado($"«{nombre}» no está en la despensa → agréguelo a la lista de compras.");
            RefrescarVistas(null);
            return;
        }

        CargarEnCampos(p);
        int dias = p.DiasParaCaducar(Hoy);
        Estado(dias < 0
            ? $"⚠ «{p.Nombre}»: {p.Cantidad:0.##} {p.Unidad}, caducó hace {-dias} día(s)."
            : $"✔ «{p.Nombre}»: {p.Cantidad:0.##} {p.Unidad}, caduca en {dias} día(s).");
        RefrescarVistas(p.Clave);
    }

    private void BtnConsumir_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtNombre, out string nombre)) return;
        Producto? p = despensa.Buscar(nombre);
        if (p is null)
        {
            Aviso("Producto no encontrado.", "Consumir");
            return;
        }

        decimal cantidad = numCantidad.Value;
        Ejecutar(() =>
        {
            if (!p.Consumir(cantidad))
            {
                Aviso($"Solo hay {p.Cantidad:0.##} {p.Unidad} de «{p.Nombre}».", "Existencia insuficiente");
                return;
            }

            if (p.Cantidad == 0)
            {
                despensa.Eliminar(p.Nombre);                // O(h)
                Estado($"✔ Se agotó «{p.Nombre}» y se retiró del inventario.");
                RefrescarVistas(null);
            }
            else
            {
                Estado($"✔ Quedan {p.Cantidad:0.##} {p.Unidad} de «{p.Nombre}».");
                RefrescarVistas(p.Clave);
            }
        });
    }

    private void BtnReabastecer_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtNombre, out string nombre)) return;
        Producto? p = despensa.Buscar(nombre);
        if (p is null)
        {
            Aviso("Producto no encontrado. Regístrelo primero.", "Reabastecer");
            return;
        }

        decimal cantidad = numCantidad.Value;
        if (p.Cantidad + cantidad > Producto.CantidadMaxima)
        {
            Aviso($"La existencia no puede superar {Producto.CantidadMaxima:N0}.", "Reabastecer");
            return;
        }

        Ejecutar(() =>
        {
            p.Reabastecer(cantidad, CaducidadSeleccionada);
            Estado($"✔ «{p.Nombre}»: ahora hay {p.Cantidad:0.##} {p.Unidad} (caduca {p.Caducidad:yyyy-MM-dd}).");
            RefrescarVistas(p.Clave);
        });
    }

    private void BtnEliminar_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtNombre, out string nombre)) return;
        Producto? p = despensa.Buscar(nombre);
        if (p is null)
        {
            Aviso("Producto no encontrado.", "Eliminar");
            return;
        }

        if (!Confirmar($"¿Eliminar «{p.Nombre}» de la despensa?")) return;

        despensa.Eliminar(p.Nombre);                        // O(h)
        Estado($"✔ «{p.Nombre}» eliminado.");
        LimpiarCampos();
        RefrescarVistas(null);
    }

    // ═══════════════════════ Consultas ═══════════════════════

    private void BtnPrefijo_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(txtPrefijo, out string prefijo)) return;

        List<Producto> lista = despensa.BuscarPorPrefijo(prefijo);   // O(h + k)
        MostrarResultados(lista);
        Estado($"{lista.Count} producto(s) empiezan con «{prefijo}».");
    }

    private void BtnPorCaducar_Click(object? sender, EventArgs e)
    {
        int dias = (int)numDias.Value;
        List<Producto> lista = despensa.PorCaducar(Hoy, dias);       // O(n)
        MostrarResultados(lista);
        Estado(lista.Count == 0
            ? $"Nada caduca en los próximos {dias} día(s). 👍"
            : $"{lista.Count} producto(s) caducan en ≤ {dias} día(s) o ya caducaron.");
    }

    private void BtnCargarEjemplo_Click(object? sender, EventArgs e)
    {
        int agregados = 0;
        // Se reinsertan en preorden para conservar la forma balanceada del ejemplo.
        Pruebas.ConstruirArbolEjemplo(Hoy).Preorden(p =>
        {
            if (despensa.Insertar(p)) agregados++;
        });
        Estado($"✔ {agregados} producto(s) de ejemplo agregados (los repetidos se omitieron).");
        RefrescarVistas(null);
    }

    private void BtnVaciar_Click(object? sender, EventArgs e)
    {
        if (despensa.EstaVacio || !Confirmar("¿Vaciar toda la despensa?")) return;
        despensa.Vaciar();                                  // postorden, O(n)
        LimpiarCampos();
        Estado("✔ Despensa vacía.");
        RefrescarVistas(null);
    }

    private void BtnPruebas_Click(object? sender, EventArgs e)
    {
        (bool exito, string reporte) = Pruebas.Ejecutar();
        txtPruebas.Text = reporte;
        lblResultadoPruebas.Text = exito ? "✔ Todas las pruebas pasaron" : "✘ Hay pruebas fallidas";
        lblResultadoPruebas.ForeColor = exito ? Color.ForestGreen : Color.Firebrick;
    }

    private void LvInventario_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (sender is ListView lv && lv.SelectedItems.Count == 1 && lv.SelectedItems[0].Tag is Producto p)
        {
            CargarEnCampos(p);
            panelArbol.Mostrar(despensa.ObtenerDiagrama(), p.Clave);
        }
    }

    // ═══════════════════════ Presentación ═══════════════════════

    /// <summary>Redibuja árbol, inventario (inorden), recorridos y métricas.</summary>
    private void RefrescarVistas(string? claveResaltada)
    {
        panelArbol.Mostrar(despensa.ObtenerDiagrama(), claveResaltada);

        lvInventario.BeginUpdate();
        lvInventario.Items.Clear();
        despensa.Inorden(p => lvInventario.Items.Add(CrearFila(p)));
        lvInventario.EndUpdate();

        txtPreorden.Text = Secuencia(despensa.Preorden);
        txtInorden.Text = Secuencia(despensa.Inorden);
        txtPostorden.Text = Secuencia(despensa.Postorden);

        int n = despensa.Cantidad;
        int h = despensa.Altura();
        int hMin = n == 0 ? 0 : (int)Math.Ceiling(Math.Log2(n + 1));
        lblMetricas.Text = $"n = {n}   |   altura h = {h}   |   altura mínima ⌈log₂(n+1)⌉ = {hMin}";
    }

    private void MostrarResultados(List<Producto> lista)
    {
        lvResultados.BeginUpdate();
        lvResultados.Items.Clear();
        foreach (Producto p in lista)
            lvResultados.Items.Add(CrearFila(p));
        lvResultados.EndUpdate();
        pestanas.SelectedIndex = 1;
    }

    private static ListViewItem CrearFila(Producto p)
    {
        int dias = p.DiasParaCaducar(Hoy);
        var fila = new ListViewItem(new[]
        {
            p.Nombre,
            p.Cantidad.ToString("0.##"),
            p.Unidad.ToString(),
            p.Caducidad.ToString("yyyy-MM-dd"),
            dias < 0 ? $"caducó ({dias})" : dias.ToString()
        })
        { Tag = p };

        if (dias < 0) fila.ForeColor = Color.Firebrick;
        else if (dias <= 3) fila.ForeColor = Color.DarkOrange;
        return fila;
    }

    private static string Secuencia(Action<Action<Producto>> recorrido)
    {
        var nombres = new List<string>();
        recorrido(p => nombres.Add(p.Nombre));
        return nombres.Count == 0 ? "(árbol vacío)" : string.Join("  →  ", nombres);
    }

    private void CargarEnCampos(Producto p)
    {
        txtNombre.Text = p.Nombre;
        cmbUnidad.SelectedItem = p.Unidad;
        dtpCaducidad.Value = p.Caducidad.ToDateTime(TimeOnly.MinValue);
        errores.SetError(txtNombre, string.Empty);
    }

    private void LimpiarCampos()
    {
        txtNombre.Clear();
        numCantidad.Value = 1;
        cmbUnidad.SelectedIndex = 0;
        dtpCaducidad.Value = DateTime.Today.AddDays(7);
        errores.Clear();
        txtNombre.Focus();
    }

    /// <summary>Ejecuta una acción y convierte errores de validación del dominio en mensajes.</summary>
    private void Ejecutar(Action accion)
    {
        try
        {
            accion();
        }
        catch (ArgumentException ex)
        {
            Aviso(ex.Message, "Dato inválido");
        }
    }

    private void Estado(string mensaje) => lblEstado.Text = mensaje;

    private static void Aviso(string mensaje, string titulo) =>
        MessageBox.Show(mensaje, titulo, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private static bool Confirmar(string mensaje) =>
        MessageBox.Show(mensaje, "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}

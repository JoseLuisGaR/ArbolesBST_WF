namespace GestorDespensaWF;

/// <summary>
/// Construcción de la interfaz por código (sin archivo .Designer), para que el
/// diseño sea legible, portable y no dependa del diseñador de Visual Studio.
/// </summary>
public partial class FormDespensa
{
    // ── Captura ──
    private TextBox txtNombre = null!;
    private NumericUpDown numCantidad = null!;
    private ComboBox cmbUnidad = null!;
    private DateTimePicker dtpCaducidad = null!;

    // ── Consultas ──
    private TextBox txtPrefijo = null!;
    private NumericUpDown numDias = null!;

    // ── Vistas ──
    private SplitContainer division = null!;
    private PanelArbol panelArbol = null!;
    private TabControl pestanas = null!;
    private ListView lvInventario = null!;
    private ListView lvResultados = null!;
    private TextBox txtPreorden = null!;
    private TextBox txtInorden = null!;
    private TextBox txtPostorden = null!;
    private TextBox txtPruebas = null!;
    private Label lblResultadoPruebas = null!;
    private ToolStripStatusLabel lblEstado = null!;
    private ToolStripStatusLabel lblMetricas = null!;

    private void ConstruirInterfaz()
    {
        SuspendLayout();
        Text = "Gestor de Despensa — Árbol Binario de Búsqueda";
        Font = new Font("Segoe UI", 9.5f);
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(960, 640);
        StartPosition = FormStartPosition.CenterScreen;

        var raiz = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8) };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310));
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.Controls.Add(ConstruirPanelIzquierdo(), 0, 0);
        raiz.Controls.Add(ConstruirPanelDerecho(), 1, 0);

        var barra = new StatusStrip();
        lblEstado = new ToolStripStatusLabel("Listo.") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        lblMetricas = new ToolStripStatusLabel();
        barra.Items.AddRange(new ToolStripItem[] { lblEstado, lblMetricas });

        Controls.Add(raiz);
        Controls.Add(barra);
        ResumeLayout(true);
    }

    private Control ConstruirPanelIzquierdo()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        // ── Grupo: producto ──
        var grupoProducto = Grupo("Producto");
        var capa = Rejilla(grupoProducto);

        txtNombre = new TextBox { MaxLength = 40, Dock = DockStyle.Fill, PlaceholderText = "Ej. Leche, Café, Arroz…" };
        numCantidad = new NumericUpDown
        {
            DecimalPlaces = 2, Minimum = 0.01m, Maximum = Producto.CantidadMaxima,
            Value = 1, Increment = 1, Dock = DockStyle.Fill, ThousandsSeparator = true
        };
        cmbUnidad = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        foreach (Unidad u in Enum.GetValues<Unidad>())
            cmbUnidad.Items.Add(u);
        cmbUnidad.SelectedIndex = 0;
        dtpCaducidad = new DateTimePicker { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        dtpCaducidad.Value = DateTime.Today.AddDays(7);

        Fila(capa, "Nombre:", txtNombre);
        Fila(capa, "Cantidad:", numCantidad);
        Fila(capa, "Unidad:", cmbUnidad);
        Fila(capa, "Caducidad:", dtpCaducidad);
        FilaBotones(capa,
            Boton("Registrar", BtnRegistrar_Click),
            Boton("Buscar", BtnBuscar_Click));
        FilaBotones(capa,
            Boton("Consumir cantidad", BtnConsumir_Click),
            Boton("Reabastecer", BtnReabastecer_Click));
        FilaBotones(capa,
            Boton("Eliminar", BtnEliminar_Click),
            Boton("Limpiar campos", (_, _) => LimpiarCampos()));
        panel.Controls.Add(grupoProducto);

        // ── Grupo: consultas ──
        var grupoConsultas = Grupo("Consultas");
        var capa2 = Rejilla(grupoConsultas);
        txtPrefijo = new TextBox { MaxLength = 40, Dock = DockStyle.Fill, PlaceholderText = "Primeras letras" };
        numDias = new NumericUpDown { Minimum = 0, Maximum = 3650, Value = 7, Dock = DockStyle.Fill };
        Fila(capa2, "Prefijo:", txtPrefijo);
        FilaBotones(capa2, Boton("Autocompletar", BtnPrefijo_Click));
        Fila(capa2, "Días:", numDias);
        FilaBotones(capa2, Boton("Por caducar", BtnPorCaducar_Click));
        panel.Controls.Add(grupoConsultas);

        // ── Grupo: árbol ──
        var grupoArbol = Grupo("Árbol");
        var capa3 = Rejilla(grupoArbol);
        FilaBotones(capa3,
            Boton("Cargar ejemplo", BtnCargarEjemplo_Click),
            Boton("Vaciar", BtnVaciar_Click));
        panel.Controls.Add(grupoArbol);

        return panel;
    }

    private Control ConstruirPanelDerecho()
    {
        // SplitterDistance se fija en OnLoad: asignarlo antes de que el control tenga
        // tamaño real lanza InvalidOperationException.
        division = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal
        };

        panelArbol = new PanelArbol { Dock = DockStyle.Fill };
        division.Panel1.Controls.Add(panelArbol);

        pestanas = new TabControl { Dock = DockStyle.Fill };

        lvInventario = CrearLista();
        lvInventario.SelectedIndexChanged += LvInventario_SelectedIndexChanged;
        pestanas.TabPages.Add(Pestana("Inventario A→Z (Inorden)", lvInventario));

        lvResultados = CrearLista();
        lvResultados.SelectedIndexChanged += LvInventario_SelectedIndexChanged;
        pestanas.TabPages.Add(Pestana("Resultados de consulta", lvResultados));

        var recorridos = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(6) };
        recorridos.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        recorridos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 3; i++) recorridos.RowStyles.Add(new RowStyle(SizeType.Percent, 33.3f));
        txtPreorden = TextoSoloLectura();
        txtInorden = TextoSoloLectura();
        txtPostorden = TextoSoloLectura();
        recorridos.Controls.Add(Etiqueta("Preorden"), 0, 0); recorridos.Controls.Add(txtPreorden, 1, 0);
        recorridos.Controls.Add(Etiqueta("Inorden"), 0, 1); recorridos.Controls.Add(txtInorden, 1, 1);
        recorridos.Controls.Add(Etiqueta("Postorden"), 0, 2); recorridos.Controls.Add(txtPostorden, 1, 2);
        pestanas.TabPages.Add(Pestana("Recorridos", recorridos));

        var pruebas = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(6) };
        pruebas.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        pruebas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        pruebas.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        pruebas.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var btnPruebas = Boton("Ejecutar pruebas", BtnPruebas_Click);
        lblResultadoPruebas = new Label { AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font(Font, FontStyle.Bold) };
        txtPruebas = TextoSoloLectura();
        txtPruebas.Font = new Font("Consolas", 9.5f);
        pruebas.Controls.Add(btnPruebas, 0, 0);
        pruebas.Controls.Add(lblResultadoPruebas, 1, 0);
        pruebas.Controls.Add(txtPruebas, 0, 1);
        pruebas.SetColumnSpan(txtPruebas, 2);
        pestanas.TabPages.Add(Pestana("Pruebas", pruebas));

        division.Panel2.Controls.Add(pestanas);
        return division;
    }

    // ───────────── Fábricas de controles ─────────────

    private static GroupBox Grupo(string titulo) =>
        new() { Text = titulo, Width = 288, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(8) };

    private static TableLayoutPanel Rejilla(GroupBox grupo)
    {
        // Sin Dock: el GroupBox (AutoSize) se ajusta al tamaño preferido de la rejilla.
        var t = new TableLayoutPanel
        {
            Location = new Point(8, 22), ColumnCount = 2, AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 186));
        grupo.Controls.Add(t);
        return t;
    }

    private static void Fila(TableLayoutPanel t, string etiqueta, Control control)
    {
        int fila = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        t.Controls.Add(Etiqueta(etiqueta), 0, fila);
        t.Controls.Add(control, 1, fila);
    }

    private static void FilaBotones(TableLayoutPanel t, params Button[] botones)
    {
        int fila = t.RowCount++;
        t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var flujo = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        foreach (Button b in botones)
        {
            b.Width = botones.Length == 1 ? 262 : 128;
            flujo.Controls.Add(b);
        }
        t.Controls.Add(flujo, 0, fila);
        t.SetColumnSpan(flujo, 2);
    }

    private static Label Etiqueta(string texto) =>
        new() { Text = texto, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 3, 3) };

    private static Button Boton(string texto, EventHandler alPulsar)
    {
        var b = new Button { Text = texto, Height = 30, UseVisualStyleBackColor = true };
        b.Click += alPulsar;
        return b;
    }

    private static TextBox TextoSoloLectura() =>
        new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = true, BackColor = SystemColors.Window };

    private static TabPage Pestana(string titulo, Control contenido)
    {
        var p = new TabPage(titulo);
        p.Controls.Add(contenido);
        return p;
    }

    private static ListView CrearLista()
    {
        var lv = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
            GridLines = true, MultiSelect = false, HideSelection = false
        };
        lv.Columns.Add("Producto", 220);
        lv.Columns.Add("Cantidad", 90, HorizontalAlignment.Right);
        lv.Columns.Add("Unidad", 100);
        lv.Columns.Add("Caducidad", 110);
        lv.Columns.Add("Días restantes", 120, HorizontalAlignment.Right);
        return lv;
    }
}

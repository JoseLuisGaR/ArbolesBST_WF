using System.Text;

namespace RegistroCalificacionesWF;

/// <summary>
/// Programa 3 — Registro de Calificaciones de un grupo (Windows Forms).
/// El formulario valida y presenta; la estructura vive en <see cref="ArbolAlumnos"/>.
/// </summary>
public partial class FormCalificaciones : Form
{
    private readonly ArbolAlumnos grupo = new();
    private readonly ErrorProvider errores = new() { BlinkStyle = ErrorBlinkStyle.NeverBlink };

    public FormCalificaciones()
    {
        ConstruirInterfaz();
        RefrescarVistas(null);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        division.SplitterDistance = Math.Max(120, division.Height * 45 / 100);
    }

    // NumericUpDown ya restringe el rango [MatriculaMinima, MatriculaMaxima] y los decimales.
    private int Matricula => (int)numMatricula.Value;

    private bool TryLeerNombre(out string nombre)
    {
        nombre = txtNombre.Text.Trim();
        bool ok = Alumno.EsNombreValido(nombre);
        errores.SetError(txtNombre, ok ? string.Empty : "Solo letras, espacios, ' - . (sin dígitos).");
        if (!ok) txtNombre.Focus();
        return ok;
    }

    /// <summary>Busca la matrícula del campo; si no existe, avisa y devuelve null.</summary>
    private Alumno? BuscarOAvisar(string titulo)
    {
        Alumno? a = grupo.Buscar(Matricula);                          // O(h)
        if (a is null)
            Aviso($"La matrícula {Matricula} no está registrada.", titulo);
        return a;
    }

    // ═══════════════════════ Operaciones del BST ═══════════════════════

    private void BtnInscribir_Click(object? sender, EventArgs e)
    {
        if (!TryLeerNombre(out string nombre)) return;

        if (grupo.Buscar(Matricula) is not null)
        {
            Aviso($"La matrícula {Matricula} ya está registrada.", "Duplicado");
            return;
        }

        Ejecutar(() =>
        {
            var alumno = new Alumno(Matricula, nombre);
            grupo.Insertar(alumno);                                   // O(h)
            Estado($"✔ {alumno.Nombre} inscrito con matrícula {alumno.Matricula}.");
            RefrescarVistas(alumno.Matricula);
        });
    }

    private void BtnConsultar_Click(object? sender, EventArgs e)
    {
        Alumno? a = BuscarOAvisar("Consultar");
        if (a is null) return;

        txtNombre.Text = a.Nombre;
        string califs = a.Calificaciones.Count == 0
            ? "sin calificaciones"
            : string.Join(", ", a.Calificaciones.Select(c => c.ToString("0.##")));
        Estado($"{a.Matricula} · {a.Nombre} · {califs} · promedio {a.Promedio?.ToString("0.00") ?? "—"} · {a.Estatus}");
        RefrescarVistas(a.Matricula);
    }

    private void BtnCapturar_Click(object? sender, EventArgs e)
    {
        Alumno? a = BuscarOAvisar("Capturar calificación");
        if (a is null) return;

        decimal calificacion = numCalificacion.Value;
        Ejecutar(() =>
        {
            if (!a.AgregarCalificacion(calificacion))
            {
                Aviso($"Se alcanzó el máximo de {Alumno.MaximoCalificaciones} calificaciones.", "Capturar");
                return;
            }
            Estado($"✔ {a.Nombre}: {calificacion:0.##} registrada. Promedio {a.Promedio:0.00} → {a.Estatus}");
            RefrescarVistas(a.Matricula);
        });
    }

    private void BtnBaja_Click(object? sender, EventArgs e)
    {
        Alumno? a = BuscarOAvisar("Dar de baja");
        if (a is null || !Confirmar($"¿Dar de baja a {a.Nombre} ({a.Matricula})?")) return;

        grupo.Eliminar(a.Matricula);                                  // O(h)
        Estado($"✔ Baja de {a.Nombre} realizada.");
        LimpiarCampos();
        RefrescarVistas(null);
    }

    // ═══════════════════════ Consultas ═══════════════════════

    private void BtnRango_Click(object? sender, EventArgs e)
    {
        int desde = (int)numDesde.Value;
        int hasta = (int)numHasta.Value;
        List<Alumno> lista = grupo.Rango(desde, hasta);              // O(h + k)

        lvResultados.BeginUpdate();
        lvResultados.Items.Clear();
        foreach (Alumno a in lista)
            lvResultados.Items.Add(CrearFila(a));
        lvResultados.EndUpdate();
        pestanas.SelectedIndex = PestanaResultados;
        Estado($"{lista.Count} alumno(s) con matrícula entre {Math.Min(desde, hasta)} y {Math.Max(desde, hasta)}.");
    }

    private void BtnReporte_Click(object? sender, EventArgs e)
    {
        ResumenGrupo r = grupo.Resumen();                             // postorden, O(n)
        var sb = new StringBuilder();
        sb.AppendLine("REPORTE DEL GRUPO  (calculado con un recorrido POSTORDEN:");
        sb.AppendLine("cada subárbol entrega su resumen y la raíz solo los combina)");
        sb.AppendLine(new string('─', 60));
        sb.AppendLine($"Alumnos inscritos        : {r.Alumnos}");
        sb.AppendLine($"Con calificaciones       : {r.ConCalificaciones}");
        sb.AppendLine($"Aprobados (≥ {Alumno.CalificacionAprobatoria:0.0})       : {r.Aprobados}");
        sb.AppendLine($"Reprobados               : {r.Reprobados}");
        sb.AppendLine($"Promedio grupal          : {r.PromedioGrupal?.ToString("0.00") ?? "—"}");
        sb.AppendLine($"Mejor promedio           : {(r.MejorPromedio is null ? "—" : $"{r.MejorPromedio.Nombre} ({r.MejorPromedio.Matricula}) — {r.MejorPromedio.Promedio:0.00}")}");
        txtReporte.Text = sb.ToString();
        pestanas.SelectedIndex = PestanaReporte;
        Estado("Reporte generado.");
    }

    private void BtnRespaldo_Click(object? sender, EventArgs e)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RESPALDO EN PREORDEN  (reinsertar las líneas en este orden");
        sb.AppendLine("reconstruye EXACTAMENTE el mismo árbol)");
        sb.AppendLine(new string('─', 60));
        sb.AppendLine("Matrícula;Nombre;Calificaciones");
        grupo.Preorden(a => sb.AppendLine(
            $"{a.Matricula};{a.Nombre};{string.Join("|", a.Calificaciones.Select(c => c.ToString("0.##")))}"));
        txtReporte.Text = sb.ToString();
        pestanas.SelectedIndex = PestanaReporte;
        Estado($"Respaldo de {grupo.Cantidad} alumno(s) generado. Puede copiarlo desde la pestaña.");
    }

    // ═══════════════════════ Estructura ═══════════════════════

    private void BtnCargarEjemplo_Click(object? sender, EventArgs e)
    {
        int agregados = 0;
        Pruebas.ConstruirGrupoEjemplo().Preorden(a =>
        {
            if (grupo.Insertar(a)) agregados++;
        });
        Estado($"✔ {agregados} alumno(s) de ejemplo agregados.");
        RefrescarVistas(null);
    }

    /// <summary>
    /// Muestra visualmente el peor caso: matrículas asignadas en orden creciente
    /// producen una "lista enlazada" de altura n.
    /// </summary>
    private void BtnDemoDegenerado_Click(object? sender, EventArgs e)
    {
        int inicio = 3_000_001;
        int agregados = 0;
        for (int i = 0; i < 15; i++)
        {
            string nombre = "Alumno " + (char)('A' + i);
            if (grupo.Insertar(new Alumno(inicio + i, nombre))) agregados++;
        }
        Estado($"✔ {agregados} matrícula(s) consecutivas agregadas: observe cómo crece la altura. Pruebe «Reequilibrar».");
        RefrescarVistas(null);
    }

    private void BtnReequilibrar_Click(object? sender, EventArgs e)
    {
        int antes = grupo.Altura();
        grupo.Reequilibrar();                                         // O(n)
        int despues = grupo.Altura();
        Estado($"✔ Reequilibrado: altura {antes} → {despues}. Invariante BST {(grupo.VerificarInvariante() ? "válida" : "ROTA")}.");
        RefrescarVistas(null);
    }

    private void BtnVaciar_Click(object? sender, EventArgs e)
    {
        if (grupo.EstaVacio || !Confirmar("¿Eliminar a TODOS los alumnos?")) return;
        grupo.Vaciar();                                               // postorden, O(n)
        LimpiarCampos();
        lvResultados.Items.Clear();
        txtReporte.Clear();
        Estado("✔ Registro vacío.");
        RefrescarVistas(null);
    }

    private void BtnPruebas_Click(object? sender, EventArgs e)
    {
        (bool exito, string reporte) = Pruebas.Ejecutar();
        txtPruebas.Text = reporte;
        lblResultadoPruebas.Text = exito ? "✔ Todas las pruebas pasaron" : "✘ Hay pruebas fallidas";
        lblResultadoPruebas.ForeColor = exito ? Color.ForestGreen : Color.Firebrick;
    }

    private void Lista_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (sender is ListView lv && lv.SelectedItems.Count == 1 && lv.SelectedItems[0].Tag is Alumno a)
        {
            numMatricula.Value = a.Matricula;
            txtNombre.Text = a.Nombre;
            errores.Clear();
            panelArbol.Mostrar(grupo.ObtenerDiagrama(), a.Matricula.ToString());
        }
    }

    // ═══════════════════════ Presentación ═══════════════════════

    private void RefrescarVistas(int? matriculaResaltada)
    {
        panelArbol.Mostrar(grupo.ObtenerDiagrama(), matriculaResaltada?.ToString());

        lvGrupo.BeginUpdate();
        lvGrupo.Items.Clear();
        grupo.Inorden(a => lvGrupo.Items.Add(CrearFila(a)));
        lvGrupo.EndUpdate();

        txtPreorden.Text = Secuencia(grupo.Preorden);
        txtInorden.Text = Secuencia(grupo.Inorden);
        txtPostorden.Text = Secuencia(grupo.Postorden);

        int n = grupo.Cantidad;
        int h = grupo.Altura();
        int hMin = n == 0 ? 0 : (int)Math.Ceiling(Math.Log2(n + 1));
        lblMetricas.Text = $"n = {n}   |   altura h = {h}   |   altura mínima ⌈log₂(n+1)⌉ = {hMin}";
        lblMetricas.ForeColor = h > hMin + 2 ? Color.Firebrick : SystemColors.ControlText;
    }

    private static ListViewItem CrearFila(Alumno a)
    {
        var fila = new ListViewItem(new[]
        {
            a.Matricula.ToString(),
            a.Nombre,
            a.Calificaciones.Count == 0 ? "—" : string.Join("  ", a.Calificaciones.Select(c => c.ToString("0.##"))),
            a.Promedio?.ToString("0.00") ?? "—",
            a.Estatus
        })
        { Tag = a };

        if (a.Promedio is decimal p && p < Alumno.CalificacionAprobatoria)
            fila.ForeColor = Color.Firebrick;
        return fila;
    }

    private static string Secuencia(Action<Action<Alumno>> recorrido)
    {
        var ids = new List<string>();
        recorrido(a => ids.Add(a.Matricula.ToString()));
        return ids.Count == 0 ? "(árbol vacío)" : string.Join("  →  ", ids);
    }

    private void LimpiarCampos()
    {
        txtNombre.Clear();
        numCalificacion.Value = 8;
        errores.Clear();
        txtNombre.Focus();
    }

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

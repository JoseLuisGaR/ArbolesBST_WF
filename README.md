# Árboles Binarios de Búsqueda — 3 aplicaciones Windows Forms (.NET 10)

Versión WinForms de los tres programas, con la misma configuración que
`Leslie0804/AppArbolesGrafosWF` (`net10.0-windows`, `UseWindowsForms`, `Nullable`).
Los tres proyectos son **independientes** (no comparten código); la solución
`ArbolesBST_WF.slnx` solo los agrupa para abrirlos juntos en Visual Studio 2022/2026.

| Proyecto | Caso de uso | Clave del BST | Implementación del árbol |
|---|---|---|---|
| `GestorDespensaWF` | Inventario de despensa | Nombre normalizado | Operaciones iterativas, recorridos recursivos |
| `AgendaContactosWF` | Directorio telefónico | `APELLIDOS, NOMBRE` | Todo iterativo con pila enlazada propia |
| `RegistroCalificacionesWF` | Calificaciones escolares | Matrícula | Todo recursivo + reequilibrio O(n) |

## Ejecutar

- Visual Studio: abrir `ArbolesBST_WF.slnx`, clic derecho en un proyecto → *Establecer como proyecto de inicio* → F5.
- Consola (Windows): `dotnet run --project GestorDespensaWF`

Para .NET 8 cambie `net10.0-windows` por `net8.0-windows` en el `.csproj`.

## Qué tiene cada formulario

- **Panel izquierdo**: captura validada (ErrorProvider, NumericUpDown, DateTimePicker) y botones de
  Insertar / Buscar / Eliminar más las operaciones del dominio.
- **Dibujo del árbol** (`PanelArbol`, GDI+): X = posición inorden, Y = profundidad; el nodo buscado
  o seleccionado se resalta en dorado.
- **Pestañas**: listado inorden, resultados de consultas, recorridos Pre/In/Postorden y pruebas automáticas.
- **Barra de estado**: n, altura h y altura mínima ⌈log₂(n+1)⌉.

## Archivos por proyecto

- `Program.cs` — `Main` con `[STAThread]`.
- `Form*.cs` — eventos y validación; `Form*.Controles.cs` — interfaz construida por código
  (no hay `.Designer.cs`; si VS abre el diseñador, use *Ver código*).
- `Arbol*.cs` — nodo dinámico + BST (inserción, búsqueda, eliminación, recorridos, diagrama).
- `Producto.cs` / `Contacto.cs` / `Alumno.cs` — entidad con validaciones.
- `PanelArbol.cs` — control que dibuja el árbol.
- `Pruebas.cs` — batería `[OK]`/`[FALLO]` que se ejecuta desde la pestaña *Pruebas*.

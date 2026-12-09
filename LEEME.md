# Control de impresiones: versión con interfaz gráfica

**No fue compilada ni probada todavía.** Si falla al compilar, copia el error completo y lo corregimos.

## Qué incluye

- Pestaña **Cotización**: muestra las páginas con su % de color y tipo, la casilla "Imprimir solo en blanco y negro" (recalcula el total al instante) y los botones Cancelar / Aceptar e imprimir.
- Pestaña **Configuración**: precios, mínimo, redondeo, sensibilidad del color, moneda y carpetas. Se guarda con un botón.
- Pestaña **Pendientes de cobro**: lista de trabajos aceptados, total pendiente, total cobrado hoy y botón "Marcar como pagado".
- Botón **Abrir PDF…** para probar con cualquier PDF sin necesitar la impresora virtual.

Todavía NO envía el documento a la Epson real: "Aceptar e imprimir" lo registra como pendiente de cobro y lo archiva. El envío a la impresora es la siguiente etapa.

## Actualizar tu repositorio de GitHub

Arrastra a la página "Add file > Upload files" estos archivos (los que ya existen se reemplazan):

- `ControlImpresiones.Prototipo.csproj`
- `Program.cs` (queda vacío a propósito)
- `Config.cs`
- `Analisis.cs`
- `App.xaml`, `App.xaml.cs`
- `MainWindow.xaml`, `MainWindow.xaml.cs`
- `Registro.cs`

El archivo `.github/workflows/build-exe.yml` y `crear-impresora-virtual.ps1` no cambian: no hace falta volver a subirlos.

Pulsa **Commit changes**; la compilación arranca sola en la pestaña Actions. Descarga el artefacto **prototipo-exe** y ejecuta `ControlImpresiones.exe` (se abre una ventana, ya no es de consola).

## Cómo probarlo

1. Abre el .exe y pulsa **Abrir PDF…**; elige un PDF con páginas a color y en B/N.
2. Marca y desmarca "solo blanco y negro": el total debe cambiar.
3. Pulsa **Aceptar e imprimir** y ve a **Pendientes de cobro**: debe aparecer el trabajo. Selecciónalo y pulsa **Marcar como pagado**.
4. En **Configuración** cambia un precio, guarda, y abre otro PDF para ver el nuevo total.

Los datos se guardan junto al .exe en `config.json` (configuración) y `trabajos.json` (registro de cobros).

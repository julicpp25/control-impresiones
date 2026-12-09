using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ControlImpresiones;

public partial class MainWindow : Window
{
    Config _cfg;
    readonly List<Trabajo> _trabajos;
    FileSystemWatcher? _vigilante;

    readonly Queue<(string Ruta, bool Mover)> _cola = new();
    readonly HashSet<string> _vistos = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, TextBox> _cajas = new();

    string? _actual;
    bool _actualMover;
    List<PaginaInfo> _paginas = new();
    bool _cargando;

    static readonly (string Etiqueta, string Prop, string Ayuda)[] Campos =
    {
        ("Símbolo de moneda", nameof(Config.Moneda), "Ejemplo: S/"),
        ("Precio por página en blanco y negro", nameof(Config.PrecioBN), ""),
        ("Precio por página a color ligero", nameof(Config.PrecioColorLigero), "Páginas con poco color (texto o logos de color)"),
        ("Precio por página a color completo", nameof(Config.PrecioColorCompleto), "Páginas con fotos o mucho color"),
        ("Precio mínimo por trabajo", nameof(Config.PrecioMinimo), "0 = sin mínimo"),
        ("Redondeo del total (hacia arriba)", nameof(Config.Redondeo), "Ejemplo: 0.10. Con 0 no se redondea"),
        ("% mínimo de color para dejar de ser B/N", nameof(Config.PorcentajeMinimoColor), "Más bajo = más sensible al color"),
        ("% a partir del cual es color completo", nameof(Config.PorcentajeColorCompleto), "Por debajo de este valor (y sobre el mínimo) es color ligero"),
        ("Sensibilidad de color por píxel (0-255)", nameof(Config.UmbralCromaPixel), "Más bajo = detecta colores más tenues"),
        ("Resolución de análisis (DPI)", nameof(Config.DpiAnalisis), "72 es suficiente; más alto es más lento (entre 30 y 300)"),
        ("Carpeta de entrada", nameof(Config.CarpetaEntrada), "Donde cae lo que imprime la impresora virtual"),
        ("Carpeta de procesados", nameof(Config.CarpetaProcesados), "Donde se guardan los documentos ya atendidos"),
    };

    public MainWindow()
    {
        _cfg = Config.Cargar();
        _trabajos = Registro.Cargar();

        InitializeComponent();

        ConstruirConfig();
        IniciarVigilancia();
        RefrescarPendientes();
    }

    protected override void OnClosed(EventArgs e)
    {
        _vigilante?.Dispose();
        base.OnClosed(e);
    }

    // ------------------------------------------------------------------
    // Vigilancia de la carpeta de entrada
    // ------------------------------------------------------------------

    string TextoVigilando => $"Vigilando: {_cfg.CarpetaEntrada}   (prototipo: aún no envía a la Epson real)";

    void IniciarVigilancia()
    {
        _vigilante?.Dispose();
        _vigilante = null;

        try
        {
            Directory.CreateDirectory(_cfg.CarpetaEntrada);
            Directory.CreateDirectory(_cfg.CarpetaProcesados);

            _vigilante = new FileSystemWatcher(_cfg.CarpetaEntrada, "*.pdf")
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                EnableRaisingEvents = true
            };
            _vigilante.Created += (_, e) => EncolarDesdeCarpeta(e.FullPath);
            _vigilante.Changed += (_, e) => EncolarDesdeCarpeta(e.FullPath);
            _vigilante.Renamed += (_, e) => EncolarDesdeCarpeta(e.FullPath);

            foreach (var existente in Directory.GetFiles(_cfg.CarpetaEntrada, "*.pdf"))
                EncolarDesdeCarpeta(existente);

            if (_actual == null) TxtEstado.Text = TextoVigilando;
        }
        catch (Exception ex)
        {
            TxtEstado.Text = "No se pudo vigilar la carpeta de entrada: " + ex.Message;
        }
    }

    void EncolarDesdeCarpeta(string ruta)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_vistos.Add(ruta)) return;
            _cola.Enqueue((ruta, true));
            Pestanas.SelectedIndex = 0;
            _ = ProcesarSiguienteAsync();
        }));
    }

    static bool EsperarArchivo(string ruta)
    {
        // Espera a que el archivo termine de escribirse (tamaño estable y sin bloqueo)
        long ultimo = -1;
        for (int i = 0; i < 40; i++)
        {
            if (!File.Exists(ruta)) return false;
            try
            {
                using var fs = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (fs.Length > 0 && fs.Length == ultimo) return true;
                ultimo = fs.Length;
            }
            catch (IOException) { }
            Thread.Sleep(500);
        }
        return false;
    }

    // ------------------------------------------------------------------
    // Cotización
    // ------------------------------------------------------------------

    async Task ProcesarSiguienteAsync()
    {
        if (_actual != null || _cola.Count == 0) return;

        var (ruta, mover) = _cola.Dequeue();
        _actual = ruta;
        _actualMover = mover;
        TxtEstado.Text = $"Analizando {Path.GetFileName(ruta)}…";

        try
        {
            var listo = await Task.Run(() => EsperarArchivo(ruta));
            if (!listo) throw new IOException("No se pudo leer el archivo (¿sigue en uso o no existe?).");

            var cfg = _cfg;
            _paginas = await Task.Run(() => Analizador.Analizar(ruta, cfg));

            _cargando = true;
            ChkSoloBN.IsChecked = false;
            _cargando = false;

            GridPaginas.ItemsSource = _paginas;
            ChkSoloBN.IsEnabled = true;
            BtnImprimir.IsEnabled = true;
            BtnCancelar.IsEnabled = true;
            ActualizarTotales();

            TxtEstado.Text = $"Documento: {Path.GetFileName(ruta)}   (en espera: {_cola.Count})";
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"No se pudo analizar \"{Path.GetFileName(ruta)}\":\n\n{ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            FinalizarActual("error_");
        }
    }

    void ActualizarTotales()
    {
        if (_actual == null)
        {
            TxtResumen.Text = "";
            TxtTotal.Text = "—";
            return;
        }

        bool soloBN = ChkSoloBN.IsChecked == true;
        var c = Calculadora.Cotizar(_paginas, _cfg, soloBN);
        TxtResumen.Text = $"{c.Total} páginas — B/N: {c.BN}, color ligero: {c.ColorLigero}, color completo: {c.ColorCompleto}";
        TxtTotal.Text = $"{_cfg.Moneda} {c.Monto:0.00}";
    }

    void FinalizarActual(string prefijo)
    {
        var ruta = _actual;

        if (ruta != null && _actualMover && File.Exists(ruta))
        {
            try
            {
                var destino = Path.Combine(_cfg.CarpetaProcesados,
                    $"{prefijo}{DateTime.Now:yyyyMMdd_HHmmss}_{Path.GetFileName(ruta)}");
                File.Move(ruta, destino);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo mover el archivo a procesados:\n" + ex.Message);
            }
        }
        if (ruta != null) _vistos.Remove(ruta);

        _actual = null;
        _paginas = new List<PaginaInfo>();
        GridPaginas.ItemsSource = null;
        ChkSoloBN.IsEnabled = false;
        BtnImprimir.IsEnabled = false;
        BtnCancelar.IsEnabled = false;
        ActualizarTotales();
        TxtEstado.Text = TextoVigilando;

        _ = ProcesarSiguienteAsync();
    }

    void ChkSoloBN_Changed(object sender, RoutedEventArgs e)
    {
        if (_cargando) return;
        ActualizarTotales();
    }

    void BtnAbrir_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Documentos PDF (*.pdf)|*.pdf", Title = "Elegir un PDF" };
        if (dlg.ShowDialog() == true)
        {
            _cola.Enqueue((dlg.FileName, false));
            _ = ProcesarSiguienteAsync();
        }
    }

    void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        if (_actual == null) return;
        FinalizarActual("cancelado_");
    }

    void BtnImprimir_Click(object sender, RoutedEventArgs e)
    {
        if (_actual == null) return;

        bool soloBN = ChkSoloBN.IsChecked == true;
        var c = Calculadora.Cotizar(_paginas, _cfg, soloBN);

        _trabajos.Add(new Trabajo
        {
            Id = Guid.NewGuid().ToString("N"),
            Fecha = DateTime.Now,
            Archivo = Path.GetFileName(_actual),
            Paginas = c.Total,
            BN = c.BN,
            ColorLigero = c.ColorLigero,
            ColorCompleto = c.ColorCompleto,
            Monto = c.Monto,
            SoloBN = soloBN,
            Pagado = false
        });
        Registro.Guardar(_trabajos);

        // PENDIENTE (siguiente etapa): enviar el documento a la Epson real
        // (en escala de grises si soloBN es true).

        FinalizarActual("");
        RefrescarPendientes();
    }

    // ------------------------------------------------------------------
    // Configuración
    // ------------------------------------------------------------------

    void ConstruirConfig()
    {
        PanelConfig.Children.Clear();
        _cajas.Clear();

        foreach (var (etiqueta, prop, ayuda) in Campos)
        {
            PanelConfig.Children.Add(new TextBlock
            {
                Text = etiqueta,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 2)
            });

            var valor = typeof(Config).GetProperty(prop)!.GetValue(_cfg);
            var caja = new TextBox
            {
                Text = Convert.ToString(valor, CultureInfo.InvariantCulture),
                Padding = new Thickness(4)
            };
            _cajas[prop] = caja;
            PanelConfig.Children.Add(caja);

            if (ayuda != "")
                PanelConfig.Children.Add(new TextBlock { Text = ayuda, Foreground = Brushes.Gray, FontSize = 11 });
        }
    }

    static object Convertir(Type tipo, string texto)
    {
        texto = texto.Trim();
        if (tipo == typeof(string)) return texto;

        texto = texto.Replace(',', '.');
        if (tipo == typeof(decimal)) return decimal.Parse(texto, CultureInfo.InvariantCulture);
        if (tipo == typeof(double)) return double.Parse(texto, CultureInfo.InvariantCulture);
        if (tipo == typeof(int)) return int.Parse(texto, CultureInfo.InvariantCulture);
        throw new NotSupportedException();
    }

    void BtnGuardarConfig_Click(object sender, RoutedEventArgs e)
    {
        var nueva = _cfg.Copiar();

        foreach (var (etiqueta, prop, _) in Campos)
        {
            var pi = typeof(Config).GetProperty(prop)!;
            object valor;
            try
            {
                valor = Convertir(pi.PropertyType, _cajas[prop].Text);
            }
            catch
            {
                MessageBox.Show($"El valor de \"{etiqueta}\" no es válido.", "Configuración",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            bool negativo = valor switch
            {
                decimal d => d < 0,
                double d => d < 0,
                int i => i < 0,
                _ => false
            };
            if (negativo)
            {
                MessageBox.Show($"\"{etiqueta}\" no puede ser negativo.", "Configuración",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            pi.SetValue(nueva, valor);
        }

        if (nueva.DpiAnalisis < 30 || nueva.DpiAnalisis > 300)
        {
            MessageBox.Show("La resolución de análisis debe estar entre 30 y 300 DPI.", "Configuración",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (nueva.UmbralCromaPixel > 255)
        {
            MessageBox.Show("La sensibilidad por píxel debe estar entre 0 y 255.", "Configuración",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            nueva.Guardar();
        }
        catch (Exception ex)
        {
            MessageBox.Show("No se pudo guardar la configuración:\n" + ex.Message);
            return;
        }

        bool cambioCarpeta = nueva.CarpetaEntrada != _cfg.CarpetaEntrada
                          || nueva.CarpetaProcesados != _cfg.CarpetaProcesados;
        _cfg = nueva;
        if (cambioCarpeta) IniciarVigilancia();
        ActualizarTotales();
        RefrescarPendientes();

        MessageBox.Show("Configuración guardada.", "Configuración",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // ------------------------------------------------------------------
    // Pendientes de cobro
    // ------------------------------------------------------------------

    void RefrescarPendientes()
    {
        var pendientes = _trabajos.Where(t => !t.Pagado).OrderBy(t => t.Fecha).ToList();
        GridPendientes.ItemsSource = pendientes;
        TxtPendiente.Text = $"Pendiente de cobro: {_cfg.Moneda} {pendientes.Sum(t => t.Monto):0.00}  ({pendientes.Count} trabajos)";

        var hoy = _trabajos.Where(t => t.Pagado && t.FechaPago?.Date == DateTime.Today).Sum(t => t.Monto);
        TxtCobradoHoy.Text = $"Cobrado hoy: {_cfg.Moneda} {hoy:0.00}";
    }

    void BtnPagado_Click(object sender, RoutedEventArgs e)
    {
        var seleccion = GridPendientes.SelectedItems.Cast<Trabajo>().ToList();
        if (seleccion.Count == 0)
        {
            MessageBox.Show("Selecciona uno o más trabajos de la lista.", "Pendientes de cobro",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        foreach (var t in seleccion)
        {
            t.Pagado = true;
            t.FechaPago = DateTime.Now;
        }
        Registro.Guardar(_trabajos);
        RefrescarPendientes();
    }
}

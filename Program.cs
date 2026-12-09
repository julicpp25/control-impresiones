using System.Collections.Concurrent;
using System.Globalization;
using ControlImpresiones;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var cfg = Config.Cargar(Path.Combine(AppContext.BaseDirectory, "config.json"));

// MODO 1: analizar PDFs concretos.  Uso: ControlImpresiones.exe "C:\ruta\archivo.pdf"
if (args.Length > 0)
{
    foreach (var ruta in args) Procesar(ruta, cfg, mover: false);
    return;
}

// MODO 2: vigilar la carpeta de entrada (donde cae lo que imprime la impresora virtual)
Directory.CreateDirectory(cfg.CarpetaEntrada);
Directory.CreateDirectory(cfg.CarpetaProcesados);

var cola = new BlockingCollection<string>();
var pendientes = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

void Encolar(string ruta)
{
    if (pendientes.TryAdd(ruta, 0)) cola.Add(ruta);
}

using var vigilante = new FileSystemWatcher(cfg.CarpetaEntrada, "*.pdf")
{
    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
    EnableRaisingEvents = true
};
vigilante.Created += (_, e) => Encolar(e.FullPath);
vigilante.Changed += (_, e) => Encolar(e.FullPath);
vigilante.Renamed += (_, e) => Encolar(e.FullPath);

foreach (var existente in Directory.GetFiles(cfg.CarpetaEntrada, "*.pdf")) Encolar(existente);

Console.WriteLine($"Vigilando: {cfg.CarpetaEntrada}");
Console.WriteLine("Imprime un documento hacia la impresora virtual (o copia un PDF a esa carpeta). Ctrl+C para salir.");

foreach (var ruta in cola.GetConsumingEnumerable())
{
    try
    {
        if (EsperarArchivo(ruta)) Procesar(ruta, cfg, mover: true);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"[Error] {Path.GetFileName(ruta)}: {ex.Message}");
    }
    finally
    {
        pendientes.TryRemove(ruta, out _);
    }
}

// ---------------------------------------------------------------------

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

static void Procesar(string ruta, Config cfg, bool mover)
{
    Console.WriteLine();
    Console.WriteLine($"=== {Path.GetFileName(ruta)} ===");

    var paginas = Analizador.Analizar(ruta, cfg);
    foreach (var p in paginas)
        Console.WriteLine($"  Pág {p.Numero,3}: {p.PorcentajeColor,6:0.00}% con color -> {p.Tipo}");

    var tal = Calculadora.Cotizar(paginas, cfg, forzarBN: false);
    var soloBN = Calculadora.Cotizar(paginas, cfg, forzarBN: true);

    Console.WriteLine();
    Console.WriteLine($"  Páginas: {tal.Total}  (B/N: {tal.BN}, color ligero: {tal.ColorLigero}, color completo: {tal.ColorCompleto})");
    Console.WriteLine($"  Imprimir como está:   S/ {tal.Monto:0.00}");
    Console.WriteLine($"  Imprimir solo B/N:    S/ {soloBN.Monto:0.00}");

    if (mover)
    {
        var destino = Path.Combine(cfg.CarpetaProcesados,
            $"{DateTime.Now:yyyyMMdd_HHmmss}_{Path.GetFileName(ruta)}");
        File.Move(ruta, destino);
        Console.WriteLine($"  (archivo movido a procesados)");
    }
}

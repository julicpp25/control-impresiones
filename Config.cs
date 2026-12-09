using System.Text.Json;

namespace ControlImpresiones;

/// <summary>Configuración editable desde la pestaña "Configuración". Se guarda en config.json junto al .exe.</summary>
public class Config
{
    public string Moneda { get; set; } = "S/";

    // Carpetas
    public string CarpetaEntrada { get; set; } = @"C:\CapturaImpresion\entrada";
    public string CarpetaProcesados { get; set; } = @"C:\CapturaImpresion\procesados";

    // Precios por página (valores de ejemplo)
    public decimal PrecioBN { get; set; } = 0.20m;
    public decimal PrecioColorLigero { get; set; } = 0.50m;
    public decimal PrecioColorCompleto { get; set; } = 1.00m;

    // Reglas del total
    public decimal PrecioMinimo { get; set; } = 0m;   // 0 = sin mínimo
    public decimal Redondeo { get; set; } = 0.10m;    // redondea hacia arriba; 0 = sin redondeo

    // Detección de color
    public int UmbralCromaPixel { get; set; } = 24;
    public double PorcentajeMinimoColor { get; set; } = 0.05;
    public double PorcentajeColorCompleto { get; set; } = 15.0;
    public int DpiAnalisis { get; set; } = 72;

    static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    public static string RutaConfig => Path.Combine(AppContext.BaseDirectory, "config.json");

    public static Config Cargar()
    {
        try
        {
            if (File.Exists(RutaConfig))
                return JsonSerializer.Deserialize<Config>(File.ReadAllText(RutaConfig), Opciones) ?? new Config();
        }
        catch
        {
            // Si el archivo está dañado, se usan los valores por defecto
        }
        var nueva = new Config();
        nueva.Guardar();
        return nueva;
    }

    public void Guardar() => File.WriteAllText(RutaConfig, JsonSerializer.Serialize(this, Opciones));

    public Config Copiar() =>
        JsonSerializer.Deserialize<Config>(JsonSerializer.Serialize(this, Opciones), Opciones)!;
}

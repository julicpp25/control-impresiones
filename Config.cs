using System.Text.Json;

namespace ControlImpresiones;

/// <summary>Configuración editable (config.json junto al .exe). Los precios son de ejemplo.</summary>
public class Config
{
    // Carpetas
    public string CarpetaEntrada { get; set; } = @"C:\CapturaImpresion\entrada";
    public string CarpetaProcesados { get; set; } = @"C:\CapturaImpresion\procesados";

    // Precios por página
    public decimal PrecioBN { get; set; } = 0.20m;
    public decimal PrecioColorLigero { get; set; } = 0.50m;
    public decimal PrecioColorCompleto { get; set; } = 1.00m;

    // Reglas del total
    public decimal PrecioMinimo { get; set; } = 0m;   // 0 = sin mínimo
    public decimal Redondeo { get; set; } = 0.10m;    // redondea hacia arriba; 0 = sin redondeo

    // Detección de color
    public int UmbralCromaPixel { get; set; } = 24;              // 0-255: diferencia entre canal mayor y menor para contar un píxel como "color"
    public double PorcentajeMinimoColor { get; set; } = 0.05;    // % de píxeles con color para que la página deje de ser B/N
    public double PorcentajeColorCompleto { get; set; } = 15.0;  // % a partir del cual es "color completo"
    public int DpiAnalisis { get; set; } = 72;                   // resolución a la que se analiza (más bajo = más rápido)

    static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };

    public static Config Cargar(string ruta)
    {
        if (File.Exists(ruta))
            return JsonSerializer.Deserialize<Config>(File.ReadAllText(ruta), Opciones) ?? new Config();

        var nueva = new Config();
        File.WriteAllText(ruta, JsonSerializer.Serialize(nueva, Opciones));
        return nueva;
    }
}

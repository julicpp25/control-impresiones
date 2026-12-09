using System.Text.Json;
using System.Text.Json.Serialization;

namespace ControlImpresiones;

public class Trabajo
{
    public string Id { get; set; } = "";
    public DateTime Fecha { get; set; }
    public string Archivo { get; set; } = "";
    public int Paginas { get; set; }
    public int BN { get; set; }
    public int ColorLigero { get; set; }
    public int ColorCompleto { get; set; }
    public decimal Monto { get; set; }
    public bool SoloBN { get; set; }
    public bool Pagado { get; set; }
    public DateTime? FechaPago { get; set; }

    [JsonIgnore] public string FechaTexto => Fecha.ToString("dd/MM HH:mm");

    [JsonIgnore]
    public string Detalle =>
        $"B/N {BN}, ligero {ColorLigero}, completo {ColorCompleto}" + (SoloBN ? " (solo B/N)" : "");
}

public static class Registro
{
    static readonly JsonSerializerOptions Opciones = new() { WriteIndented = true };
    static string Ruta => Path.Combine(AppContext.BaseDirectory, "trabajos.json");

    public static List<Trabajo> Cargar()
    {
        try
        {
            if (File.Exists(Ruta))
                return JsonSerializer.Deserialize<List<Trabajo>>(File.ReadAllText(Ruta), Opciones) ?? new();
        }
        catch
        {
            // Archivo dañado: se empieza vacío (el original queda en disco)
        }
        return new List<Trabajo>();
    }

    public static void Guardar(List<Trabajo> trabajos) =>
        File.WriteAllText(Ruta, JsonSerializer.Serialize(trabajos, Opciones));
}

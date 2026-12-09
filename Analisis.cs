using PDFtoImage;

namespace ControlImpresiones;

public enum TipoPagina { BN, ColorLigero, ColorCompleto }

public record PaginaInfo(int Numero, double PorcentajeColor, TipoPagina Tipo);

public record Cotizacion(int Total, int BN, int ColorLigero, int ColorCompleto, decimal Monto);

public static class Analizador
{
    /// <summary>Renderiza cada página del PDF y mide qué porcentaje de píxeles tiene color.</summary>
    public static List<PaginaInfo> Analizar(string rutaPdf, Config cfg)
    {
        var bytes = File.ReadAllBytes(rutaPdf);
        int paginas;
        using (var ms = new MemoryStream(bytes))
            paginas = Conversion.GetPageCount(ms);

        var opciones = new RenderOptions(Dpi: cfg.DpiAnalisis);
        var resultado = new List<PaginaInfo>();

        for (int i = 0; i < paginas; i++)
        {
            using var ms = new MemoryStream(bytes);
            using var bmp = Conversion.ToImage(ms, i, options: opciones);

            var pixeles = bmp.Pixels;
            long conColor = 0;
            foreach (var p in pixeles)
            {
                int max = Math.Max(p.Red, Math.Max(p.Green, p.Blue));
                int min = Math.Min(p.Red, Math.Min(p.Green, p.Blue));
                if (max - min > cfg.UmbralCromaPixel) conColor++;
            }

            double pct = pixeles.Length == 0 ? 0 : 100.0 * conColor / pixeles.Length;
            var tipo = pct < cfg.PorcentajeMinimoColor ? TipoPagina.BN
                     : pct < cfg.PorcentajeColorCompleto ? TipoPagina.ColorLigero
                     : TipoPagina.ColorCompleto;

            resultado.Add(new PaginaInfo(i + 1, pct, tipo));
        }
        return resultado;
    }
}

public static class Calculadora
{
    /// <param name="forzarBN">Si el usuario elige "solo blanco y negro": todas las páginas se cobran como B/N.</param>
    public static Cotizacion Cotizar(IReadOnlyList<PaginaInfo> paginas, Config cfg, bool forzarBN)
    {
        int bn = 0, ligero = 0, completo = 0;
        foreach (var p in paginas)
        {
            var tipo = forzarBN ? TipoPagina.BN : p.Tipo;
            if (tipo == TipoPagina.BN) bn++;
            else if (tipo == TipoPagina.ColorLigero) ligero++;
            else completo++;
        }

        decimal monto = bn * cfg.PrecioBN + ligero * cfg.PrecioColorLigero + completo * cfg.PrecioColorCompleto;
        if (paginas.Count > 0 && monto < cfg.PrecioMinimo) monto = cfg.PrecioMinimo;
        if (cfg.Redondeo > 0) monto = Math.Ceiling(monto / cfg.Redondeo) * cfg.Redondeo;

        return new Cotizacion(paginas.Count, bn, ligero, completo, monto);
    }
}

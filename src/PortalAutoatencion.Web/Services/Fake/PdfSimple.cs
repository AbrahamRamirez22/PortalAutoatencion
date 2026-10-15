// ============================================================
// PdfSimple
// Arma un PDF de una página con líneas de texto, sin librerías.
// SOLO PARA PRUEBAS: simula el PDF que devolverá Nubefact.
// ============================================================

using System.Text;

namespace PortalAutoatencion.Web.Services.Fake;

public class PdfSimple
{
    private readonly List<string> _comandos = [];

    // Agrega un texto. x, y en puntos desde la esquina inferior izquierda (A4 = 595 x 842).
    public PdfSimple Texto(double x, double y, string texto, double tamano = 10, bool negrita = false)
    {
        var fuente = negrita ? "F2" : "F1";
        _comandos.Add(FormattableString.Invariant($"BT /{fuente} {tamano} Tf {x} {y} Td ({Escapar(texto)}) Tj ET")); // números con punto decimal
        return this;
    }

    // Agrega una línea horizontal.
    public PdfSimple Linea(double x1, double x2, double y)
    {
        _comandos.Add(FormattableString.Invariant($"0.8 w {x1} {y} m {x2} {y} l S"));
        return this;
    }

    public byte[] Generar()
    {
        var latin1 = Encoding.Latin1; // tildes y ñ (WinAnsiEncoding)
        var contenido = string.Join("\n", _comandos);

        var objetos = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
            $"<< /Length {latin1.GetByteCount(contenido)} >>\nstream\n{contenido}\nendstream",
        };

        // Cada objeto se escribe anotando su posición (tabla xref)
        using var salida = new MemoryStream();
        void Escribir(string texto) { var b = latin1.GetBytes(texto); salida.Write(b, 0, b.Length); }

        Escribir("%PDF-1.4\n");
        var posiciones = new List<long>();
        for (var i = 0; i < objetos.Count; i++)
        {
            posiciones.Add(salida.Position);
            Escribir($"{i + 1} 0 obj\n{objetos[i]}\nendobj\n");
        }

        var inicioXref = salida.Position;
        Escribir($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n");
        foreach (var p in posiciones) Escribir($"{p:0000000000} 00000 n \n");
        Escribir($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{inicioXref}\n%%EOF");

        return salida.ToArray();
    }

    private static string Escapar(string texto) =>
        texto.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
}

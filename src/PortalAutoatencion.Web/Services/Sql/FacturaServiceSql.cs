//using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models.Facturas;
//using System.ComponentModel;
using System.Net;
using System.Text;
using System.Xml;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class FacturaServiceSql : IFacturaService
    {
        private readonly PortalDbContext _db;
        private readonly IBitacoraService _bitacoraService;
        private readonly NubefactOptions _nubefact;
        public FacturaServiceSql(PortalDbContext db, IBitacoraService bitacoraService, IOptions<NubefactOptions> nubefact)
        {
            _db = db;
            _bitacoraService = bitacoraService;
            _nubefact = nubefact.Value;
        }

        public async Task<List<FacturaItem>> ObtenerFacturasAsync(int idCliente, FacturasFiltro? filtro = null)
        {
            var facturas = _db.Facturados.Where(x => x.IdCliente == idCliente && !x.IsAnulado)
                .OrderByDescending(f => f.FechaEmision)
                .Select(f => new FacturaItem
                {
                    IdFacturado = f.IdFacturado,
                    SerieDoc = f.Serie,
                    NumDoc = f.Numdoc,
                    FechaEmision = f.FechaEmision.ToDateTime(TimeOnly.MinValue),
                    FechaVencimiento = f.FechaVencimiento.ToDateTime(TimeOnly.MinValue),
                    Moneda = f.IdMonedaNavigation.CodigoMoneda,
                    Gravado = f.Gravado,
                    MontoIgv = f.MontoIgv,
                    Total = f.Total,
                    Cobrado = f.Cobrado,
                    Saldo = f.Saldo,
                });

            // Se traen las facturas del cliente y se filtran en memoria:
            // Estado es calculado y StringComparison no se puede traducir a SQL.
            IEnumerable<FacturaItem> lista = await facturas.ToListAsync();

            if (filtro != null)
            {
                // Búsqueda por serie y número
                if (!string.IsNullOrWhiteSpace(filtro.Buscar))
                {
                    var texto = filtro.Buscar.Trim();
                    lista = lista.Where(f => f.NumeroComprobante.Contains(texto, StringComparison.OrdinalIgnoreCase));
                }

                // Fechas de emisión, estado y moneda
                if (filtro.Desde is not null) lista = lista.Where(f => f.FechaEmision.Date >= filtro.Desde.Value.Date);
                if (filtro.Hasta is not null) lista = lista.Where(f => f.FechaEmision.Date <= filtro.Hasta.Value.Date);
                if (!string.IsNullOrEmpty(filtro.Estado)) lista = lista.Where(f => f.Estado == filtro.Estado);
                if (!string.IsNullOrEmpty(filtro.Moneda)) lista = lista.Where(f => f.Moneda == filtro.Moneda);
            }

            //consulta de facturas exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync("Consultar Facturas", "Facturas", "Facturas", "", "Exitoso", "Consulta de facturas" + (filtro != null ? $" con filtro" : ""));
            //
            //

            return lista.OrderByDescending(x=>x.NumDoc).ToList();
        }

        public async Task<string?> ObtenerPdfAsync(int idCliente, int idFacturado)
        {
            string url = _nubefact.Url;
            string token = _nubefact.Token;

            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(token))
            {
                await RegistrarBitacora("Fallido", "Configuración de acceso a Nubefact incompleta.", "");
                return null;
            }

            // ------------------------------------------------------------
            // 1. Buscar la factura y validar que pertenezca al cliente
            // ------------------------------------------------------------
            var factura = await _db.Facturados
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.IdCliente == idCliente &&
                    x.IdFacturado == idFacturado);

            if (factura is null)
            {
                await RegistrarBitacora("Fallido", $"Factura con ID {idFacturado} no encontrada o no pertenece al cliente con ID {idCliente}.", "");
                return null;
            }

            // ------------------------------------------------------------
            // 2. Preparar la consulta para Nubefact
            // ------------------------------------------------------------
            if (!int.TryParse(factura.Numdoc, out int numeroComprobante))
            {
                await RegistrarBitacora("Fallido", $"Número de comprobante inválido para Nubefact: doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                return null;
            }

            var consultaNubefact = new NubefactFactConsultaViewModel
            {
                operacion = "consultar_comprobante",
                tipo_de_comprobante = 1,
                serie = factura.Serie,
                numero = numeroComprobante
            };

            // Newtonsoft.Json 13.0.4
            string json = JsonConvert.SerializeObject(consultaNubefact, Newtonsoft.Json.Formatting.None);

            // ------------------------------------------------------------
            // 3. Consultar API de Nubefact
            // ------------------------------------------------------------
            using var client = new HttpClient();

            client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Token token={token}");

            using var contenido = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                using var response = await client.PostAsync(url, contenido);

                string jsonRespuesta = await response.Content.ReadAsStringAsync();

                // --------------------------------------------------------
                // 4. Verificar respuesta HTTP
                // --------------------------------------------------------
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Error Nubefact ({(int)response.StatusCode}): " + jsonRespuesta);
                    await RegistrarBitacora("Fallido", $"Error Nubefact ({(int)response.StatusCode}): doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                    return null;
                }

                // --------------------------------------------------------
                // 5. Deserializar respuesta con Newtonsoft.Json
                // --------------------------------------------------------
                var respuestaNubefact = JsonConvert.DeserializeObject<NubefactRespuestaViewModel>(jsonRespuesta);

                if (respuestaNubefact is null)
                {
                    await RegistrarBitacora("Fallido", $"Respuesta vacía de Nubefact: doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                    return null;
                }

                // --------------------------------------------------------
                // 6. Retornar enlace del PDF
                // --------------------------------------------------------
                if (string.IsNullOrWhiteSpace(respuestaNubefact.enlace_del_pdf))
                {
                    //obtención de enlace del PDF fallida, registro en bitácora
                    await RegistrarBitacora("Fallido", $"Obtención de enlace del PDF fallida: doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                    //
                    //
                    return null;
                }
                //obtención enlace del PDF exitosa, registro en bitácora
                await RegistrarBitacora("Exitoso", $"Obtención de enlace del PDF exitosa: doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                //
                //
                return respuestaNubefact.enlace_del_pdf;
            } catch (HttpRequestException ex)
            {
                Console.WriteLine($"Error de comunicación con Nubefact: {ex.Message}");
                //Error de comunicación con Nubefact, registro en bitácora
                await RegistrarBitacora("Fallido", $"Error de comunicación con servidor de facturación externa. doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                //
                //
                return null;
            } catch (JsonException ex)
            {
                Console.WriteLine($"Error al interpretar respuesta de Nubefact: {ex.Message}");
                //Error de interpretación de respuesta de Nubefact, registro en bitácora
                await RegistrarBitacora("Fallido", $"Error al interpretar respuesta de Nubefact. doc {factura.Serie}-{factura.Numdoc}", factura.IdFacturado.ToString());
                //
                return null;
            }
        }
        private async Task RegistrarBitacora(string resultado, string detalle, string idAfectado)
        {
            //obtención de permanencias exitosa, registro en bitácora
            await _bitacoraService.CrearBitacoraAsync("Consultar Facturas", "Facturas", "Facturas", idAfectado, resultado, detalle);
        }

        //crreae PDF del estado de cuenta

        // ================== Paleta ==================
        private const string ColorPrimario = "#0F2A47";
        private const string ColorTexto = "#1F2937";
        private const string ColorSuave = "#6B7280";
        private const string ColorBorde = "#E5E7EB";
        private const string ColorFondo = "#F3F4F6";

        public byte[] GenerarEstadoCuentaPdf(EstadoCuentaViewModel m)
        {
            var periodo = m.Desde is null && m.Hasta is null
                ? "Todos los comprobantes"
                : $"Emitidos del {m.Desde?.ToString("dd/MM/yyyy") ?? "inicio"} al {m.Hasta?.ToString("dd/MM/yyyy") ?? "hoy"}";

            return Document.Create(doc =>
            {
                doc.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(x => x.FontSize(9).FontColor(ColorTexto).FontFamily("Lato"));

                    page.Header().Element(c => Cabecera(c, m, periodo));
                    page.Content().PaddingVertical(12).Element(c => Contenido(c, m));
                    page.Footer().Element(Pie);
                });
            }).GeneratePdf();
        }

        // ================== Cabecera ==================
        private static void Cabecera(IContainer c, EstadoCuentaViewModel m, string periodo)
        {
            c.Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(izq =>
                    {
                        izq.Item().Text("Portal de Autoatención").FontSize(10).SemiBold().FontColor(ColorSuave);
                        izq.Item().Text("Estado de cuenta").FontSize(20).Bold().FontColor(ColorPrimario);
                    });

                    row.ConstantItem(190).AlignRight().Column(der =>
                    {
                        der.Item().Text(m.NombreCliente).Bold().FontSize(10);
                        der.Item().Text($"Al {m.FechaCorte:dd/MM/yyyy}").FontColor(ColorSuave);
                        der.Item().Text(periodo).FontColor(ColorSuave);
                        der.Item().Text($"Moneda: {(m.Moneda == "USD" ? "Dólares (US$)" : "Soles (S/)")}").FontColor(ColorSuave);
                    });
                });

                col.Item().PaddingTop(8).LineHorizontal(2).LineColor(ColorPrimario);
            });
        }

        // ================== Contenido ==================
        private static void Contenido(IContainer c, EstadoCuentaViewModel m)
        {
            if (m.Comprobantes.Count == 0)
            {
                c.AlignCenter().PaddingTop(60).Text(
                    $"No tienes comprobantes en {(m.Moneda == "USD" ? "dólares" : "soles")} en ese periodo.")
                    .FontColor(ColorSuave).FontSize(11);
                return;
            }

            c.Column(col =>
            {
                col.Spacing(16);
                col.Item().Element(x => Resumen(x, m));

                if (m.SaldoPendiente > 0)
                    col.Item().Element(x => Antiguedad(x, m));

                col.Item().Element(x => Detalle(x, m));
            });
        }

        // ----- Tarjetas de resumen -----
        private static void Resumen(IContainer c, EstadoCuentaViewModel m)
        {
            c.Row(row =>
            {
                row.Spacing(8);
                Tarjeta(row.RelativeItem(), "Facturado", m.ConMoneda(m.TotalFacturado), $"{m.Comprobantes.Count} comprobantes", ColorPrimario);
                Tarjeta(row.RelativeItem(), "Pagado", m.ConMoneda(m.TotalCobrado), "Cobrado por el operador", "#15803D");
                Tarjeta(row.RelativeItem(), "Saldo pendiente", m.ConMoneda(m.SaldoPendiente), "Por pagar",
                        m.SaldoPendiente > 0 ? "#B45309" : ColorPrimario);
                Tarjeta(row.RelativeItem(), "Vencido", m.ConMoneda(m.SaldoVencido), "Ya pasó su fecha de pago",
                        m.SaldoVencido > 0 ? "#B91C1C" : ColorPrimario);
            });
        }

        private static void Tarjeta(IContainer c, string titulo, string valor, string nota, string colorValor)
        {
            c.Border(1).BorderColor(ColorBorde).Background(Colors.White).Padding(8).Column(col =>
            {
                col.Item().Text(titulo).FontSize(8).FontColor(ColorSuave);
                col.Item().PaddingVertical(2).Text(valor).FontSize(13).Bold().FontColor(colorValor);
                col.Item().Text(nota).FontSize(7.5f).FontColor(ColorSuave);
            });
        }

        // ----- Antigüedad del saldo -----
        private static void Antiguedad(IContainer c, EstadoCuentaViewModel m)
        {
            var tramos = new (string Texto, decimal Monto, string Color)[]
            {
                ("Por vencer",             m.PorVencer,     "#15803D"),
                ("Vencido 1 a 30 días",    m.Vencido1a30,   "#EAB308"),
                ("Vencido 31 a 60 días",   m.Vencido31a60,  "#DC2626"),
                ("Vencido más de 60 días", m.VencidoMas60,  "#111827"),
            };

            c.Border(1).BorderColor(ColorBorde).Padding(10).Column(col =>
            {
                col.Spacing(6);
                col.Item().Text("Antigüedad del saldo").Bold().FontSize(10).FontColor(ColorPrimario);

                foreach (var t in tramos)
                {
                    var pct = (float)(t.Monto / m.SaldoPendiente * 100m);

                    col.Item().Row(row =>
                    {
                        row.ConstantItem(115).AlignMiddle().Text(t.Texto);

                        row.RelativeItem().AlignMiddle().Height(7).Row(barra =>
                        {
                            if (pct > 0) barra.RelativeItem(pct).Background(t.Color);
                            if (pct < 100) barra.RelativeItem(100 - pct).Background(ColorBorde);
                        });

                        row.ConstantItem(85).AlignRight().AlignMiddle().Text(m.ConMoneda(t.Monto)).SemiBold();
                    });
                }
            });
        }

        // ----- Detalle de comprobantes -----
        private static void Detalle(IContainer c, EstadoCuentaViewModel m)
        {
            c.Column(col =>
            {
                col.Item().PaddingBottom(4).Column(t =>
                {
                    t.Item().Text("Detalle de comprobantes").Bold().FontSize(10).FontColor(ColorPrimario);
                    t.Item().Text("Ordenados por fecha de emisión · Importes con IGV").FontSize(8).FontColor(ColorSuave);
                });

                col.Item().Table(tabla =>
                {
                    tabla.ColumnsDefinition(cd =>
                    {
                        cd.RelativeColumn(2.4f); // Comprobante
                        cd.RelativeColumn(1.4f); // Emisión
                        cd.RelativeColumn(1.4f); // Vencimiento
                        cd.RelativeColumn(1.6f); // Total
                        cd.RelativeColumn(1.6f); // Pagado
                        cd.RelativeColumn(1.6f); // Saldo
                        cd.RelativeColumn(1.6f); // Estado
                    });

                    // Encabezado (se repite en cada página)
                    tabla.Header(h =>
                    {
                        h.Cell().Element(Th).Text("Comprobante");
                        h.Cell().Element(Th).Text("Emisión");
                        h.Cell().Element(Th).Text("Vencimiento");
                        h.Cell().Element(Th).AlignRight().Text("Total");
                        h.Cell().Element(Th).AlignRight().Text("Pagado");
                        h.Cell().Element(Th).AlignRight().Text("Saldo");
                        h.Cell().Element(Th).Text("Estado");
                    });

                    var par = false;
                    foreach (var f in m.Comprobantes)
                    {
                        var fondo = par ? "#FAFAFA" : "#FFFFFF";
                        par = !par;
                        var atraso = EstadoCuentaViewModel.DiasVencida(f);

                        tabla.Cell().Element(x => Td(x, fondo)).Text(f.NumeroComprobante).SemiBold();
                        tabla.Cell().Element(x => Td(x, fondo)).Text(f.FechaEmision.ToString("dd/MM/yyyy"));
                        tabla.Cell().Element(x => Td(x, fondo)).Text(f.FechaVencimiento.ToString("dd/MM/yyyy"));
                        tabla.Cell().Element(x => Td(x, fondo)).AlignRight().Text(m.ConMoneda(f.Total));
                        tabla.Cell().Element(x => Td(x, fondo)).AlignRight().Text(m.ConMoneda(f.Cobrado));
                        tabla.Cell().Element(x => Td(x, fondo)).AlignRight().Text(m.ConMoneda(f.Saldo)).SemiBold();
                        tabla.Cell().Element(x => Td(x, fondo)).Column(e =>
                        {
                            e.Item().Text(f.Estado).SemiBold().FontColor(ColorEstado(f.Estado));
                            if (atraso > 0)
                                e.Item().Text($"{atraso} días de atraso").FontSize(7).FontColor(ColorSuave);
                        });
                    }

                    // Totales
                    tabla.Cell().ColumnSpan(3).Element(Tt).Text("Totales");
                    tabla.Cell().Element(Tt).AlignRight().Text(m.ConMoneda(m.TotalFacturado));
                    tabla.Cell().Element(Tt).AlignRight().Text(m.ConMoneda(m.TotalCobrado));
                    tabla.Cell().Element(Tt).AlignRight().Text(m.ConMoneda(m.SaldoPendiente));
                    tabla.Cell().Element(Tt).Text("");
                });
            });
        }

        private static IContainer Th(IContainer c) =>
            c.Background(ColorPrimario).PaddingVertical(5).PaddingHorizontal(4)
             .DefaultTextStyle(x => x.FontSize(8).SemiBold().FontColor(Colors.White));

        private static IContainer Td(IContainer c, string fondo) =>
            c.Background(fondo).BorderBottom(1).BorderColor(ColorBorde)
             .PaddingVertical(4).PaddingHorizontal(4).DefaultTextStyle(x => x.FontSize(8.5f));

        private static IContainer Tt(IContainer c) =>
            c.Background(ColorFondo).BorderTop(1.5f).BorderColor(ColorPrimario)
             .PaddingVertical(5).PaddingHorizontal(4).DefaultTextStyle(x => x.FontSize(9).Bold());

        private static string ColorEstado(string estado) => estado switch
        {
            "Vencida" => "#B91C1C",
            "Pendiente" => "#B45309",
            "Pagada" => "#15803D",
            _ => ColorSuave
        };

        // ================== Pie ==================
        private static void Pie(IContainer c)
        {
            c.BorderTop(1).BorderColor(ColorBorde).PaddingTop(5).Row(row =>
            {
                row.RelativeItem().Text($"Generado el {DateTime.Now:dd/MM/yyyy HH:mm} · Portal de Autoatención")
                    .FontSize(7.5f).FontColor(ColorSuave);

                row.RelativeItem().AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(x => x.FontSize(7.5f).FontColor(ColorSuave));
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            });
        }

    }
}

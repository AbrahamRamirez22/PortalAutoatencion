using Microsoft.EntityFrameworkCore;
using PortalAutoatencion.Web.Data;
using PortalAutoatencion.Web.Models.Facturas;
using System.Net;
using System.Text;
using System.Xml;
using Newtonsoft.Json;

namespace PortalAutoatencion.Web.Services.Sql
{
    public class FacturaServiceSql : IFacturaService
    {
        private readonly PortalDbContext _db;
        public FacturaServiceSql(PortalDbContext db)
        {
            _db = db;
        }

        public async Task<List<FacturaItem>> ObtenerFacturasAsync(int idCliente, FacturasFiltro? filtro = null)
        {
            var facturas = _db.Facturados.Where(x => x.IdCliente == idCliente)
                .OrderByDescending(f => f.FechaEmision)
                .Select(f => new FacturaItem
                {
                    IdFacturado = f.IdFacturado,
                    SerieDoc = f.SerieDoc,
                    NumDoc = f.NumDoc,
                    FechaEmision = f.FechaEmision.ToDateTime(TimeOnly.MinValue),
                    FechaVencimiento = f.FechaVencimiento.ToDateTime(TimeOnly.MinValue),
                    Moneda = f.Moneda,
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

            return lista.ToList();
        }

        public async Task<string?> ObtenerPdfAsync(int idCliente, int idFacturado)
        {
            // Temporal:
            // URL y token posteriormente deben moverse a configuración segura.
            const string url =
                "https://api.nubefact.com/api/v1/1fdf8306-7cf0-49f5-8277-b10a867befb9";

            const string token =
                "f6168dc757d24e838f3b7f6e5a4b998a5ebf8666e27344298400ee0053e60588";

            // ------------------------------------------------------------
            // 1. Buscar la factura y validar que pertenezca al cliente
            // ------------------------------------------------------------
            var factura = await _db.Facturados
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.IdCliente == idCliente &&
                    x.IdFacturado == idFacturado);

            if (factura is null)
                return null;

            // ------------------------------------------------------------
            // 2. Preparar la consulta para Nubefact
            // ------------------------------------------------------------
            var consultaNubefact = new NubefactFactConsultaViewModel
            {
                operacion = "consultar_comprobante",
                tipo_de_comprobante = 1,
                serie = factura.SerieDoc,
                numero = Convert.ToInt32(factura.NumDoc)
            };

            // Newtonsoft.Json 13.0.4
            string json = JsonConvert.SerializeObject(
                consultaNubefact,
                Newtonsoft.Json.Formatting.None);

            // ------------------------------------------------------------
            // 3. Consultar API de Nubefact
            // ------------------------------------------------------------
            using var client = new HttpClient();

            client.DefaultRequestHeaders.TryAddWithoutValidation(
                "Authorization",
                $"Token token={token}");

            using var contenido = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            try
            {
                using var response = await client.PostAsync(
                    url,
                    contenido);

                string jsonRespuesta =
                    await response.Content.ReadAsStringAsync();

                // --------------------------------------------------------
                // 4. Verificar respuesta HTTP
                // --------------------------------------------------------
                if (!response.IsSuccessStatusCode)
                {
                    // Aquí posteriormente puedes registrar el error
                    // mediante ILogger.
                    Console.WriteLine(
                        $"Error Nubefact ({(int)response.StatusCode}): " +
                        jsonRespuesta);

                    return null;
                }

                // --------------------------------------------------------
                // 5. Deserializar respuesta con Newtonsoft.Json
                // --------------------------------------------------------
                var respuestaNubefact =
                    JsonConvert.DeserializeObject<NubefactRespuestaViewModel>(
                        jsonRespuesta);

                if (respuestaNubefact is null)
                    return null;

                // --------------------------------------------------------
                // 6. Retornar enlace del PDF
                // --------------------------------------------------------
                if (string.IsNullOrWhiteSpace(
                    respuestaNubefact.enlace_del_pdf))
                {
                    return null;
                }

                return respuestaNubefact.enlace_del_pdf;
            } catch (HttpRequestException ex)
            {
                Console.WriteLine(
                    $"Error de comunicación con Nubefact: {ex.Message}");

                return null;
            } catch (JsonException ex)
            {
                Console.WriteLine(
                    $"Error al interpretar respuesta de Nubefact: {ex.Message}");

                return null;
            }
        }
        /*public async Task<string?> ObtenerPdfAsync(int idCliente, int idFacturado)
        {
            //token y URL para consulta de factura, solamente de prueba, luego serán colocados en configuraciones
            string URL = "https://api.nubefact.com/api/v1/1fdf8306-7cf0-49f5-8277-b10a867befb9";
            string token = "f6168dc757d24e838f3b7f6e5a4b998a5ebf8666e27344298400ee0053e60588";
            NubefactRespuestaViewModel respuestaNubefact = new NubefactRespuestaViewModel();
            var factura = await _db.Facturados.Where(x => x.IdCliente == idCliente && x.IdFacturado == idFacturado).FirstOrDefaultAsync();
            if (factura == null) return null;

            //consultando con el servicio de facturacion
            //objeto para consultar
            var consultaNubefact = new NubefactFactConsultaViewModel
            {
                operacion = "consultar_comprobante",
                tipo_de_comprobante = 1,
                serie = factura.SerieDoc,
                numero = Convert.ToInt32(factura.NumDoc),
            };

            string json = JsonConvert.SerializeObject(consultaNubefact, Newtonsoft.Json.Formatting.Indented);
            Console.WriteLine(json);
            byte[] bytes = Encoding.Default.GetBytes(json);

            string json_en_utf_8 = Encoding.UTF8.GetString(bytes);

            string json_de_respuesta = SendJson(URL, json_en_utf_8, token);
            dynamic r = JsonConvert.DeserializeObject<NubefactRespuestaViewModel>(json_de_respuesta);
            string r2 = JsonConvert.SerializeObject(r, Newtonsoft.Json.Formatting.Indented);
            dynamic json_r_in = JsonConvert.DeserializeObject<NubefactRespuestaViewModel>(r2);

            dynamic leer_respuesta = JsonConvert.DeserializeObject<NubefactRespuestaViewModel>(json_de_respuesta);
            respuestaNubefact = leer_respuesta;

            string SendJson(string ruta1, string json1, string token1)
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                    using (var client = new WebClient())
                    {
                        client.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                        client.Headers[HttpRequestHeader.Authorization] = "Token token=" + token1;
                        string respuesta = client.UploadString(ruta1, "POST", json1);
                        return respuesta;
                    }
                } catch (WebException ex)
                {
                    var respuesta = new StreamReader(ex.Response.GetResponseStream()).ReadToEnd();
                    return respuesta;
                }
            }

            return respuestaNubefact.enlace_del_pdf;
        }
        */
    }
}

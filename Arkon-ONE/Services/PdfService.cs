using Entidades;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QIC = QuestPDF.Infrastructure.IContainer;
using QC  = QuestPDF.Helpers.Colors;
using QuestPDF.Infrastructure;

namespace Arkon_ONE.Services
{
    public class PdfService
    {
        static PdfService()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // ─── Factura de Venta ─────────────────────────────────────────────────
        public async Task<string> GenerarFacturaAsync(OrdenTrabajo orden, ConfiguracionEmpresa empresa)
        {
            var dir  = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"factura_{orden.Numero}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeEncabezado(empresa, "FACTURA DE VENTA", orden.Numero ?? ""));
                    page.Content().Element(c => ComposeFacturaContent(c, orden, empresa));
                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span(empresa.PieFactura ?? "Gracias por su compra.").FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" · Pág. ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.CurrentPageNumber().FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" / ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.TotalPages().FontSize(8).FontColor(QC.Grey.Medium);
                    });
                });
            });

            await Task.Run(() => doc.GeneratePdf(ruta));
            return ruta;
        }

        // ─── Cotización ───────────────────────────────────────────────────────
        public async Task<string> GenerarCotizacionPdfAsync(OrdenTrabajo cotizacion, ConfiguracionEmpresa empresa)
        {
            var dir  = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"cotizacion_{cotizacion.Numero}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeEncabezado(empresa, "COTIZACIÓN", cotizacion.Numero ?? ""));
                    page.Content().Element(c => ComposeFacturaContent(c, cotizacion, empresa));
                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span(empresa.PieFactura ?? "Cotización — precios sujetos a confirmación.").FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" · Pág. ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.CurrentPageNumber().FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" / ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.TotalPages().FontSize(8).FontColor(QC.Grey.Medium);
                    });
                });
            });

            await Task.Run(() => doc.GeneratePdf(ruta));
            return ruta;
        }

        // ─── Orden de Compra ──────────────────────────────────────────────────
        public async Task<string> GenerarOrdenCompraAsync(OrdenCompra orden, ConfiguracionEmpresa empresa)
        {
            var dir  = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"oc_{orden.Numero}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Arial"));

                    page.Header().Element(ComposeEncabezado(empresa, "ORDEN DE COMPRA", orden.Numero ?? ""));
                    page.Content().Element(c => ComposeOcContent(c, orden));
                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span("Documento generado por Arkon ONE · ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.CurrentPageNumber().FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" / ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.TotalPages().FontSize(8).FontColor(QC.Grey.Medium);
                    });
                });
            });

            await Task.Run(() => doc.GeneratePdf(ruta));
            return ruta;
        }

        // ─── Reporte Inventario ───────────────────────────────────────────────
        public async Task<string> GenerarReporteInventarioAsync(
            List<Producto> productos,
            Dictionary<int, List<ExistenciaInventario>> existencias,
            ConfiguracionEmpresa empresa)
        {
            var dir  = Path.Combine(FileSystem.AppDataDirectory, "exports");
            Directory.CreateDirectory(dir);
            var ruta = Path.Combine(dir, $"inventario_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(32);
                    page.DefaultTextStyle(t => t.FontSize(9).FontFamily("Arial"));

                    page.Header().Element(ComposeEncabezado(empresa, "REPORTE DE INVENTARIO", DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
                    page.Content().Element(c => ComposeInventarioContent(c, productos, existencias));
                    page.Footer().AlignCenter().Text(t =>
                    {
                        t.Span($"Generado {DateTime.Now:dd/MM/yyyy HH:mm} · Pág. ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.CurrentPageNumber().FontSize(8).FontColor(QC.Grey.Medium);
                        t.Span(" / ").FontSize(8).FontColor(QC.Grey.Medium);
                        t.TotalPages().FontSize(8).FontColor(QC.Grey.Medium);
                    });
                });
            });

            await Task.Run(() => doc.GeneratePdf(ruta));
            return ruta;
        }

        // ─── Helpers de layout ────────────────────────────────────────────────
        private static Action<QIC> ComposeEncabezado(ConfiguracionEmpresa empresa, string titulo, string referencia)
            => c => c.BorderBottom(1).BorderColor(QC.Grey.Lighten2).PaddingBottom(12).Row(row =>
            {
                row.RelativeItem().Column(col =>
                {
                    col.Item().Text(empresa.Nombre).FontSize(16).Bold().FontColor("#1a237e");
                    if (!string.IsNullOrEmpty(empresa.Nit))
                        col.Item().Text($"NIT: {empresa.Nit}").FontSize(8).FontColor(QC.Grey.Medium);
                    if (!string.IsNullOrEmpty(empresa.Direccion))
                        col.Item().Text(empresa.Direccion).FontSize(8).FontColor(QC.Grey.Medium);
                    if (!string.IsNullOrEmpty(empresa.Ciudad))
                        col.Item().Text(empresa.Ciudad).FontSize(8).FontColor(QC.Grey.Medium);
                });
                row.ConstantItem(200).Column(col =>
                {
                    col.Item().AlignRight().Text(titulo).FontSize(14).Bold().FontColor("#1a237e");
                    col.Item().AlignRight().Text(referencia).FontSize(11).SemiBold();
                    col.Item().AlignRight().Text(DateTime.Now.ToString("dd/MM/yyyy")).FontSize(8).FontColor(QC.Grey.Medium);
                });
            });

        private static void ComposeFacturaContent(QIC c, OrdenTrabajo orden, ConfiguracionEmpresa empresa)
        {
            c.Column(col =>
            {
                // Datos cliente + orden
                col.Item().PaddingTop(16).Row(row =>
                {
                    row.RelativeItem().Column(info =>
                    {
                        info.Item().Text("CLIENTE").FontSize(8).Bold().FontColor(QC.Grey.Medium);
                        var nombre = $"{orden.Cliente?.PrimerNombre} {orden.Cliente?.PrimerApellido}".Trim();
                        info.Item().Text(string.IsNullOrEmpty(nombre) ? "—" : nombre).SemiBold();
                        if (!string.IsNullOrEmpty(orden.Cliente?.Correo))
                            info.Item().Text(orden.Cliente.Correo).FontSize(9).FontColor(QC.Grey.Medium);
                        if (!string.IsNullOrEmpty(orden.Cliente?.Telefono))
                            info.Item().Text(orden.Cliente.Telefono).FontSize(9).FontColor(QC.Grey.Medium);
                    });
                    row.ConstantItem(220).Column(info =>
                    {
                        info.Item().Text("DETALLE").FontSize(8).Bold().FontColor(QC.Grey.Medium);
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Estado:").FontSize(9);
                            r.RelativeItem().AlignRight().Text(orden.Estado ?? "—").FontSize(9).SemiBold();
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Tipo:").FontSize(9);
                            r.RelativeItem().AlignRight().Text(orden.TipoOrden ?? "—").FontSize(9);
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Fecha:").FontSize(9);
                            r.RelativeItem().AlignRight().Text(orden.FechaCreacion.ToString("dd/MM/yyyy")).FontSize(9);
                        });
                        if (orden.FechaEntrega.HasValue)
                            info.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Entrega:").FontSize(9);
                                r.RelativeItem().AlignRight().Text(orden.FechaEntrega.Value.ToString("dd/MM/yyyy")).FontSize(9);
                            });
                    });
                });

                // Tabla items
                col.Item().PaddingTop(20).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(4);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                    });

                    // Header
                    static QIC HeaderCell(QIC c) =>
                        c.Background("#1a237e").Padding(6).DefaultTextStyle(s => s.FontSize(9).Bold().FontColor(QC.White));

                    table.Header(h =>
                    {
                        h.Cell().Element(HeaderCell).Text("Descripción");
                        h.Cell().Element(HeaderCell).AlignCenter().Text("Cant.");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Precio Unit.");
                        h.Cell().Element(HeaderCell).AlignRight().Text("Subtotal");
                    });

                    static QIC RowCell(QIC c, int row) =>
                        c.Background(row % 2 == 0 ? QC.White : "#f5f5f5").Padding(5);

                    var items = orden.ItemsOrdenTrabajo?.ToList() ?? new();
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var idx  = i;
                        var desc = item.Descripcion ?? "—";
                        var extras = new[] { item.Talla, item.Color }.Where(s => !string.IsNullOrEmpty(s));
                        if (extras.Any()) desc += $" ({string.Join(" · ", extras)})";

                        table.Cell().Element(c => RowCell(c, idx)).Text(desc);
                        table.Cell().Element(c => RowCell(c, idx)).AlignCenter().Text(item.Cantidad.ToString());
                        table.Cell().Element(c => RowCell(c, idx)).AlignRight().Text($"$ {item.PrecioUnitario:N0}");
                        table.Cell().Element(c => RowCell(c, idx)).AlignRight().Text($"$ {item.SubtotalMonto ?? (item.PrecioUnitario * item.Cantidad):N0}");
                    }
                });

                // Totales
                col.Item().PaddingTop(12).AlignRight().Column(tot =>
                {
                    var iva     = empresa.IvaPorcentaje;
                    var subtotal = orden.TotalMonto ?? 0;
                    tot.Item().Row(r =>
                    {
                        r.ConstantItem(140).AlignRight().Text("Subtotal:").FontSize(9);
                        r.ConstantItem(90).AlignRight().Text($"$ {subtotal:N0}").FontSize(9);
                    });
                    if (iva > 0)
                    {
                        var ivaVal = subtotal * iva / 100m;
                        tot.Item().Row(r =>
                        {
                            r.ConstantItem(140).AlignRight().Text($"IVA ({iva}%):").FontSize(9).FontColor(QC.Grey.Medium);
                            r.ConstantItem(90).AlignRight().Text($"$ {ivaVal:N0}").FontSize(9).FontColor(QC.Grey.Medium);
                        });
                    }
                    if ((orden.AnticipoPagado ?? 0) > 0)
                        tot.Item().Row(r =>
                        {
                            r.ConstantItem(140).AlignRight().Text("Anticipo pagado:").FontSize(9).FontColor(QC.Grey.Medium);
                            r.ConstantItem(90).AlignRight().Text($"- $ {orden.AnticipoPagado:N0}").FontSize(9).FontColor(QC.Grey.Medium);
                        });
                    tot.Item().BorderTop(1).BorderColor(QC.Grey.Lighten2).PaddingTop(4).Row(r =>
                    {
                        r.ConstantItem(140).AlignRight().Text("TOTAL:").Bold().FontSize(11);
                        r.ConstantItem(90).AlignRight().Text($"$ {subtotal:N0}").Bold().FontSize(11).FontColor("#1a237e");
                    });
                });

                if (!string.IsNullOrEmpty(orden.Descripcion))
                    col.Item().PaddingTop(16).Background("#f5f5f5").Padding(8).Column(obs =>
                    {
                        obs.Item().Text("Observaciones:").FontSize(8).Bold().FontColor(QC.Grey.Medium);
                        obs.Item().Text(orden.Descripcion).FontSize(9);
                    });
            });
        }

        private static void ComposeOcContent(QIC c, OrdenCompra orden)
        {
            c.Column(col =>
            {
                // Proveedor + info OC
                col.Item().PaddingTop(16).Row(row =>
                {
                    row.RelativeItem().Column(info =>
                    {
                        info.Item().Text("PROVEEDOR").FontSize(8).Bold().FontColor(QC.Grey.Medium);
                        var nombre = $"{orden.Proveedor?.PrimerNombre} {orden.Proveedor?.PrimerApellido}".Trim();
                        info.Item().Text(string.IsNullOrEmpty(nombre) ? "—" : nombre).SemiBold();
                        if (!string.IsNullOrEmpty(orden.Proveedor?.Correo))
                            info.Item().Text(orden.Proveedor.Correo).FontSize(9).FontColor(QC.Grey.Medium);
                        if (!string.IsNullOrEmpty(orden.Proveedor?.Telefono))
                            info.Item().Text(orden.Proveedor.Telefono).FontSize(9).FontColor(QC.Grey.Medium);
                    });
                    row.ConstantItem(220).Column(info =>
                    {
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Estado:").FontSize(9);
                            r.RelativeItem().AlignRight().Text(orden.Estado ?? "—").FontSize(9).SemiBold();
                        });
                        info.Item().Row(r =>
                        {
                            r.RelativeItem().Text("Creada:").FontSize(9);
                            r.RelativeItem().AlignRight().Text(orden.FechaCreacion.ToString("dd/MM/yyyy")).FontSize(9);
                        });
                        if (orden.FechaEstimadaRecepcion.HasValue)
                            info.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Entrega est.:").FontSize(9);
                                r.RelativeItem().AlignRight().Text(orden.FechaEstimadaRecepcion.Value.ToString("dd/MM/yyyy")).FontSize(9);
                            });
                        if (!string.IsNullOrEmpty(orden.CondicionesPago))
                            info.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Condiciones:").FontSize(9);
                                r.RelativeItem().AlignRight().Text(orden.CondicionesPago).FontSize(9);
                            });
                    });
                });

                col.Item().PaddingTop(20).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(4);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                    });

                    static QIC HC(QIC c) => c.Background("#1a237e").Padding(6).DefaultTextStyle(s => s.FontSize(9).Bold().FontColor(QC.White));

                    table.Header(h =>
                    {
                        h.Cell().Element(HC).Text("Producto / Variante");
                        h.Cell().Element(HC).AlignCenter().Text("Ordenado");
                        h.Cell().Element(HC).AlignCenter().Text("Recibido");
                        h.Cell().Element(HC).AlignRight().Text("Costo Unit.");
                        h.Cell().Element(HC).AlignRight().Text("Subtotal");
                    });

                    static QIC RC(QIC c, int row) =>
                        c.Background(row % 2 == 0 ? QC.White : "#f5f5f5").Padding(5);

                    var items = orden.ItemsOrdenCompra?.ToList() ?? new();
                    for (int i = 0; i < items.Count; i++)
                    {
                        var item = items[i];
                        var idx  = i;
                        var prod = item.Variante?.Producto?.Nombre ?? $"Variante #{item.VarianteId}";
                        var variante = "";
                        if (item.Variante?.Talla != null) variante += item.Variante.Talla + " ";
                        if (item.Variante?.Color != null) variante += item.Variante.Color;
                        if (!string.IsNullOrWhiteSpace(variante)) prod += $" · {variante.Trim()}";

                        table.Cell().Element(c => RC(c, idx)).Text(prod);
                        table.Cell().Element(c => RC(c, idx)).AlignCenter().Text(item.CantidadOrdenada.ToString());
                        table.Cell().Element(c => RC(c, idx)).AlignCenter().Text(item.CantidadRecibida.ToString());
                        table.Cell().Element(c => RC(c, idx)).AlignRight().Text($"$ {item.CostoUnitario:N0}");
                        table.Cell().Element(c => RC(c, idx)).AlignRight().Text($"$ {item.SubtotalMonto ?? (item.CostoUnitario * item.CantidadOrdenada):N0}");
                    }
                });

                col.Item().PaddingTop(12).AlignRight().Column(tot =>
                {
                    tot.Item().BorderTop(1).BorderColor(QC.Grey.Lighten2).PaddingTop(4).Row(r =>
                    {
                        r.ConstantItem(140).AlignRight().Text("TOTAL:").Bold().FontSize(11);
                        r.ConstantItem(90).AlignRight().Text($"$ {orden.TotalMonto ?? 0:N0}").Bold().FontSize(11).FontColor("#1a237e");
                    });
                });

                col.Item().PaddingTop(24).Row(row =>
                {
                    row.RelativeItem().Column(f =>
                    {
                        f.Item().BorderTop(1).BorderColor(QC.Grey.Lighten2).PaddingTop(4).AlignCenter().Text("Firma Autorizada").FontSize(8).FontColor(QC.Grey.Medium);
                    });
                    row.ConstantItem(40);
                    row.RelativeItem().Column(f =>
                    {
                        f.Item().BorderTop(1).BorderColor(QC.Grey.Lighten2).PaddingTop(4).AlignCenter().Text("Firma Proveedor").FontSize(8).FontColor(QC.Grey.Medium);
                    });
                });
            });
        }

        private static void ComposeInventarioContent(
            QIC c,
            List<Producto> productos,
            Dictionary<int, List<ExistenciaInventario>> existencias)
        {
            c.Column(col =>
            {
                col.Item().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(cols =>
                    {
                        cols.RelativeColumn(3);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(2);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(1);
                        cols.RelativeColumn(2);
                    });

                    static QIC HC(QIC c) => c.Background("#1a237e").Padding(5).DefaultTextStyle(s => s.FontSize(8).Bold().FontColor(QC.White));

                    table.Header(h =>
                    {
                        h.Cell().Element(HC).Text("Producto");
                        h.Cell().Element(HC).Text("SKU");
                        h.Cell().Element(HC).Text("Categoría");
                        h.Cell().Element(HC).AlignCenter().Text("Talla");
                        h.Cell().Element(HC).AlignCenter().Text("Color");
                        h.Cell().Element(HC).AlignCenter().Text("Stock");
                        h.Cell().Element(HC).AlignRight().Text("Precio Base");
                    });

                    int rowIdx = 0;
                    foreach (var p in productos)
                    {
                        var exList = existencias.TryGetValue(p.Id, out var ex) ? ex : new();
                        if (!exList.Any())
                        {
                            var ri = rowIdx++;
                            static QIC RC0(QIC c, int r) =>
                                c.Background(r % 2 == 0 ? QC.White : "#f5f5f5").Padding(4);
                            table.Cell().Element(c => RC0(c, ri)).Text(p.Nombre).FontSize(8);
                            table.Cell().Element(c => RC0(c, ri)).Text(p.CodigoSku ?? "").FontSize(8).FontColor(QC.Grey.Medium);
                            table.Cell().Element(c => RC0(c, ri)).Text(p.Categoria?.Nombre ?? "").FontSize(8);
                            table.Cell().Element(c => RC0(c, ri)).AlignCenter().Text("—").FontSize(8);
                            table.Cell().Element(c => RC0(c, ri)).AlignCenter().Text("—").FontSize(8);
                            table.Cell().Element(c => RC0(c, ri)).AlignCenter().Text("0").FontSize(8).FontColor(QC.Red.Medium);
                            table.Cell().Element(c => RC0(c, ri)).AlignRight().Text($"$ {p.PrecioBase:N0}").FontSize(8);
                            continue;
                        }
                        foreach (var e in exList)
                        {
                            var ri = rowIdx++;
                            var stockColor = e.CantidadDisponible <= (e.StockMinimo ?? 0) ? QC.Red.Medium : QC.Black;
                            static QIC RCe(QIC c, int r) =>
                                c.Background(r % 2 == 0 ? QC.White : "#f5f5f5").Padding(4);
                            table.Cell().Element(c => RCe(c, ri)).Text(p.Nombre).FontSize(8);
                            table.Cell().Element(c => RCe(c, ri)).Text(e.Variante?.CodigoVariante ?? p.CodigoSku ?? "").FontSize(8).FontColor(QC.Grey.Medium);
                            table.Cell().Element(c => RCe(c, ri)).Text(p.Categoria?.Nombre ?? "").FontSize(8);
                            table.Cell().Element(c => RCe(c, ri)).AlignCenter().Text(e.Variante?.Talla ?? "—").FontSize(8);
                            table.Cell().Element(c => RCe(c, ri)).AlignCenter().Text(e.Variante?.Color ?? "—").FontSize(8);
                            table.Cell().Element(c => RCe(c, ri)).AlignCenter().Text(e.CantidadDisponible.ToString()).FontSize(8).FontColor(stockColor);
                            table.Cell().Element(c => RCe(c, ri)).AlignRight().Text($"$ {p.PrecioBase:N0}").FontSize(8);
                        }
                    }
                });
            });
        }
    }
}

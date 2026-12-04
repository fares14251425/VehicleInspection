using System.IO.Compression;
using System.Text;

namespace VehicleInspection;

/// <summary>كاتب ملفات xlsx صغير من غير مكتبات خارجية: خلايا نص/أرقام بستايلات جاهزة.</summary>
public static class Xlsx
{
    public const int StyleHeader = 1;
    public const int StyleVehicle = 2;
    public const int StyleGreen = 3;
    public const int StyleRed = 4;
    public const int StylePink = 5;
    public const int StyleYellow = 6;

    public record Cell(int Row, int Col, string? Text, double? Number, int Style);

    /// <summary>ستايلات الأعمدة بالتبادل زي ملف العدادات الأصلي.</summary>
    public static int DataStyle(int columnIndex) => (columnIndex % 4) switch
    {
        0 => StyleGreen,
        1 => StyleRed,
        2 => StylePink,
        _ => StyleYellow
    };

    public static byte[] Build(string sheetName, IEnumerable<Cell> cells, int columnCount)
    {
        const string ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        var rows = new StringBuilder();
        foreach (var group in cells.GroupBy(c => c.Row).OrderBy(g => g.Key))
        {
            rows.Append(group.Key == 1
                ? "<row r=\"1\" ht=\"30\" customHeight=\"1\">"
                : $"<row r=\"{group.Key}\">");
            foreach (var cell in group.OrderBy(c => c.Col))
            {
                var reference = CellRef(cell.Row, cell.Col);
                if (cell.Number is double number)
                    rows.Append($"<c r=\"{reference}\" s=\"{cell.Style}\"><v>{number.ToString(System.Globalization.CultureInfo.InvariantCulture)}</v></c>");
                else
                    rows.Append($"<c r=\"{reference}\" s=\"{cell.Style}\" t=\"inlineStr\"><is><t xml:space=\"preserve\">{Escape(cell.Text ?? "")}</t></is></c>");
            }
            rows.Append("</row>");
        }

        var maxRow = Math.Max(1, cells.Any() ? cells.Max(c => c.Row) : 1);
        var sheet = $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <worksheet xmlns="{ns}">
              <sheetPr><pageSetUpPr fitToPage="1"/></sheetPr>
              <dimension ref="A1:{CellRef(maxRow, Math.Max(1, columnCount))}"/>
              <sheetViews>
                <sheetView workbookViewId="0">
                  <pane xSplit="1" ySplit="1" topLeftCell="B2" activePane="bottomRight" state="frozen"/>
                </sheetView>
              </sheetViews>
              <sheetFormatPr defaultRowHeight="20"/>
              <cols>
                <col min="1" max="1" width="32" customWidth="1"/>
                <col min="2" max="{Math.Max(2, columnCount)}" width="16" customWidth="1"/>
              </cols>
              <sheetData>{rows}</sheetData>
              <pageMargins left="0.3" right="0.3" top="0.4" bottom="0.4" header="0.2" footer="0.2"/>
              <pageSetup orientation="landscape" paperSize="9" fitToWidth="1" fitToHeight="0"/>
            </worksheet>
            """;

        var workbook = $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <workbook xmlns="{ns}" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
              <sheets><sheet name="{Escape(sheetName)}" sheetId="1" r:id="rId1"/></sheets>
              <definedNames>
                <definedName name="_xlnm.Print_Titles" localSheetId="0">'{Escape(sheetName)}'!$1:$1</definedName>
              </definedNames>
            </workbook>
            """;

        const string contentTypes = """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
              <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
              <Default Extension="xml" ContentType="application/xml"/>
              <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
              <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
              <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
            </Types>
            """;

        const string rootRels = """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
            </Relationships>
            """;

        const string workbookRels = """
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
              <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
              <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
            </Relationships>
            """;

        var styles = $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <styleSheet xmlns="{ns}">
              <fonts count="3">
                <font><sz val="11"/><name val="Calibri"/><family val="2"/></font>
                <font><b/><sz val="13"/><color rgb="FFFFFFFF"/><name val="Arial"/><family val="2"/></font>
                <font><b/><sz val="13"/><color rgb="FF1F2937"/><name val="Arial"/><family val="2"/></font>
              </fonts>
              <fills count="8">
                <fill><patternFill patternType="none"/></fill>
                <fill><patternFill patternType="gray125"/></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FF0B1220"/><bgColor indexed="64"/></patternFill></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FFEEF2F6"/><bgColor indexed="64"/></patternFill></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FFB6D7A8"/><bgColor indexed="64"/></patternFill></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FFDD7E6B"/><bgColor indexed="64"/></patternFill></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FFEAD1DC"/><bgColor indexed="64"/></patternFill></fill>
                <fill><patternFill patternType="solid"><fgColor rgb="FFFFF2CC"/><bgColor indexed="64"/></patternFill></fill>
              </fills>
              <borders count="2">
                <border><left/><right/><top/><bottom/><diagonal/></border>
                <border>
                  <left style="thin"><color rgb="FF9AA5B1"/></left>
                  <right style="thin"><color rgb="FF9AA5B1"/></right>
                  <top style="thin"><color rgb="FF9AA5B1"/></top>
                  <bottom style="thin"><color rgb="FF9AA5B1"/></bottom>
                  <diagonal/>
                </border>
              </borders>
              <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
              <cellXfs count="7">
                <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                <xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                <xf numFmtId="0" fontId="2" fillId="3" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                <xf numFmtId="3" fontId="2" fillId="4" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                <xf numFmtId="3" fontId="2" fillId="5" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                <xf numFmtId="3" fontId="2" fillId="6" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
                <xf numFmtId="3" fontId="2" fillId="7" borderId="1" xfId="0" applyNumberFormat="1" applyFont="1" applyFill="1" applyBorder="1" applyAlignment="1"><alignment horizontal="center" vertical="center"/></xf>
              </cellXfs>
              <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
            </styleSheet>
            """;

        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, true))
        {
            Add(zip, "[Content_Types].xml", contentTypes);
            Add(zip, "_rels/.rels", rootRels);
            Add(zip, "xl/workbook.xml", workbook);
            Add(zip, "xl/_rels/workbook.xml.rels", workbookRels);
            Add(zip, "xl/styles.xml", styles);
            Add(zip, "xl/worksheets/sheet1.xml", sheet);
        }

        return memory.ToArray();
    }

    private static void Add(ZipArchive zip, string path, string content)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        var bytes = new UTF8Encoding(false).GetBytes(content);
        stream.Write(bytes, 0, bytes.Length);
    }

    public static string CellRef(int row, int column)
    {
        var letters = new StringBuilder();
        var value = column;
        while (value > 0)
        {
            var rest = (value - 1) % 26;
            letters.Insert(0, (char)('A' + rest));
            value = (value - 1) / 26;
        }
        return letters + row.ToString();
    }

    private static string Escape(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}

using System.Data;
using Microsoft.Data.SqlClient;
using OfficeOpenXml;
using GHGEmissions.Application.Constants;

namespace GHGEmissions.Application.Services;

/// <summary>
/// Service for exporting detailed ERP emission calculation data to Excel
/// </summary>
public class ERPDetailExportService
{
    private readonly string _erpConnectionString;

    public ERPDetailExportService(string erpConnectionString)
    {
        _erpConnectionString = erpConnectionString;
    }

    /// <summary>
    /// Export LPG detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportLPGDetailAsync(int year, int month, int locationId)
    {
        // Get location code for filename
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        
        // Build SQL query - individual transactions
        string sql = BuildLPGQuery(year, month, locationId);
        
        // Fetch data from ERP
        var erpData = await FetchERPDataAsync(sql);
        
        // Generate Excel
        return GenerateLPGExcel(erpData, year, month, locationCode);
    }

    private string BuildLPGQuery(int year, int month, int locationId)
    {
        // Format date range correctly
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string startDate = $"{year:D4}{month:D2}01";
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";
        
        // Get TB012 condition based on location
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        return $@"
SELECT 
    INVTB.TB004 as MaNVL,
    INVTB.TB008 as DonVi,
    INVTB.TB012 as Kho,
    INVTB.TB002,
    INVTA.TA014 as Ngay,
    CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN INVTB.TB022
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN INVTB.TB007
        ELSE NULL
    END AS SLThucLanh
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTA.TA014 >= '{startDate}' 
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
    AND INVTB.TB004 = '{EmissionConstants.ProductCodes.LPG}'
    AND INVTA.TA006 = 'Y'
    {tb012Condition}
    AND INVTB.TB001 <> '1108'
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private async Task<DataTable> FetchERPDataAsync(string sql)
    {
        var dataTable = new DataTable();
        
        using (var connection = new SqlConnection(_erpConnectionString))
        {
            await connection.OpenAsync();
            using (var command = new SqlCommand(sql, connection))
            {
                command.CommandTimeout = 60;
                using (var adapter = new SqlDataAdapter(command))
                {
                    adapter.Fill(dataTable);
                }
            }
        }
        
        return dataTable;
    }

    private byte[] GenerateLPGExcel(DataTable erpData, int year, int month, string locationCode)
    {
        // EPPlus v8 requires license to be set before usage
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết phát thải LPG");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = $"Chi tiết phát thải LPG - Tháng {month}/{year} - {locationCode}";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 13;
            ws.Cells["A1:O1"].Merge = true;

            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại KNK: CO₂, CH₄, N₂O";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.Font.Italic = true;
            ws.Cells["A2:O2"].Merge = true;

            // ========== ROW 3: Main headers ==========
            // -- ERP detail columns --
            ws.Cells[3, 1].Value = "Mã NVL";
            ws.Cells[3, 2].Value = "ĐV";
            ws.Cells[3, 3].Value = "Kho";
            ws.Cells[3, 4].Value = "TB002";
            ws.Cells[3, 5].Value = "Ngày";
            ws.Cells[3, 6].Value = "SL thực lãnh";

            // -- Calculation columns --
            ws.Cells[3, 7].Value = "Nhiệt lượng\nriêng\n(TJ/Gg)";
            ws.Cells[3, 8].Value = "Nhiệt lượng\nquy đổi (TJ)";

            // Hệ số phát thải group
            ws.Cells[3, 9].Value = "CO2\n(Kg/TJ)";
            ws.Cells[3, 10].Value = "CH4\n(Kg/TJ)";
            ws.Cells[3, 11].Value = "N2O\n(Kg/TJ)";

            // Kết quả tính toán
            ws.Cells[3, 12].Value = "Phát thải\nCO2 (tấn)";
            ws.Cells[3, 13].Value = "Phát thải\nCH4 (tấn)";
            ws.Cells[3, 14].Value = "Phát thải\nN2O (tấn)";
            ws.Cells[3, 15].Value = "Tổng lượng\nphát thải CO2\ntương đương\n(tấn)";

            // ========== ROW 4: Formula references ==========
            ws.Cells[4, 1].Value = "";
            ws.Cells[4, 2].Value = "";
            ws.Cells[4, 3].Value = "";
            ws.Cells[4, 4].Value = "";
            ws.Cells[4, 5].Value = "";
            ws.Cells[4, 6].Value = "(3)";
            ws.Cells[4, 7].Value = "(4)";
            ws.Cells[4, 8].Value = "(5)=(3)*(4)/10⁶";
            ws.Cells[4, 9].Value = "(6)";
            ws.Cells[4, 10].Value = "(7)";
            ws.Cells[4, 11].Value = "(8)";
            ws.Cells[4, 12].Value = "(9)=(5)*(6)/10³";
            ws.Cells[4, 13].Value = "(10)=(5)*(7)/10³";
            ws.Cells[4, 14].Value = "(11)=(5)*(8)/10³";
            ws.Cells[4, 15].Value = "(12)=(9)+(10)*27.9\n+((11)*273)";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[3, 1, 4, 15];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));

            // Borders for headers
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Formula row lighter style
            var formulaRange = ws.Cells[4, 1, 4, 15];
            formulaRange.Style.Font.Size = 9;
            formulaRange.Style.Font.Italic = true;
            formulaRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(242, 242, 242));

            // Row heights
            ws.Row(3).Height = 50;
            ws.Row(4).Height = 30;

            // ========== EMISSION FACTORS ==========
            decimal ncv = EmissionConstants.EmissionFactors.LPG.NCV;        // 47.3 TJ/Gg
            decimal efCO2 = EmissionConstants.EmissionFactors.LPG.EF_CO2;    // 63100 kg/TJ
            decimal efCH4 = EmissionConstants.EmissionFactors.LPG.EF_CH4;    // 1 kg/TJ
            decimal efN2O = EmissionConstants.EmissionFactors.LPG.EF_N2O;    // 0.1 kg/TJ
            decimal gwpCH4 = EmissionConstants.EmissionFactors.GWP.CH4;      // 27.9
            decimal gwpN2O = EmissionConstants.EmissionFactors.GWP.N2O;      // 273

            // ========== DATA ROWS ==========
            int dataStartRow = 5;
            int row = dataStartRow;
            decimal grandTotalQuantity = 0;
            decimal grandTotalCO2 = 0;
            decimal grandTotalCH4 = 0;
            decimal grandTotalN2O = 0;
            decimal grandTotalCO2e = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                // -- ERP detail columns --
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["TB002"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["Ngay"]?.ToString()?.Trim();

                // (3) SL thực lãnh
                decimal quantity = Convert.ToDecimal(dataRow["SLThucLanh"] ?? 0);
                ws.Cells[row, 6].Value = (double)quantity;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";

                // (4) Nhiệt lượng riêng (TJ/Gg) = NCV
                ws.Cells[row, 7].Value = (double)ncv;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.0";

                // (5) Nhiệt lượng quy đổi (TJ) = (3) * (4) / 10^6
                decimal heatEnergy = quantity * ncv / 1_000_000m;
                ws.Cells[row, 8].Value = (double)heatEnergy;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.0000";

                // (6) CO2 emission factor
                ws.Cells[row, 9].Value = (double)efCO2;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0";

                // (7) CH4 emission factor
                ws.Cells[row, 10].Value = (double)efCH4;
                ws.Cells[row, 10].Style.Numberformat.Format = "#,##0";

                // (8) N2O emission factor
                ws.Cells[row, 11].Value = (double)efN2O;
                ws.Cells[row, 11].Style.Numberformat.Format = "0.0";

                // (9) Phát thải CO2 (tấn) = (5) * (6) / 10^3
                decimal co2Emission = heatEnergy * efCO2 / 1000m;
                ws.Cells[row, 12].Value = (double)co2Emission;
                ws.Cells[row, 12].Style.Numberformat.Format = "#,##0.000";

                // (10) Phát thải CH4 (tấn) = (5) * (7) / 10^3
                decimal ch4Emission = heatEnergy * efCH4 / 1000m;
                ws.Cells[row, 13].Value = (double)ch4Emission;
                ws.Cells[row, 13].Style.Numberformat.Format = "#,##0.000";

                // (11) Phát thải N2O (tấn) = (5) * (8) / 10^3
                decimal n2oEmission = heatEnergy * efN2O / 1000m;
                ws.Cells[row, 14].Value = (double)n2oEmission;
                ws.Cells[row, 14].Style.Numberformat.Format = "#,##0.000";

                // (12) Tổng CO2e = (9) + (10)*27.9 + (11)*273
                decimal totalCO2e = co2Emission + (ch4Emission * gwpCH4) + (n2oEmission * gwpN2O);
                ws.Cells[row, 15].Value = (double)totalCO2e;
                ws.Cells[row, 15].Style.Numberformat.Format = "#,##0.00";

                // Accumulate grand totals
                grandTotalQuantity += quantity;
                grandTotalCO2 += co2Emission;
                grandTotalCH4 += ch4Emission;
                grandTotalN2O += n2oEmission;
                grandTotalCO2e += totalCO2e;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 15];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1].Style.Font.Bold = true;

            ws.Cells[totalRow, 6].Value = (double)grandTotalQuantity;
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";

            ws.Cells[totalRow, 12].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 12].Style.Font.Bold = true;
            ws.Cells[totalRow, 12].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 13].Value = (double)grandTotalCH4;
            ws.Cells[totalRow, 13].Style.Font.Bold = true;
            ws.Cells[totalRow, 13].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 14].Value = (double)grandTotalN2O;
            ws.Cells[totalRow, 14].Style.Font.Bold = true;
            ws.Cells[totalRow, 14].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 15].Value = (double)grandTotalCO2e;
            ws.Cells[totalRow, 15].Style.Font.Bold = true;
            ws.Cells[totalRow, 15].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 15].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 15].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 15];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 15;    // Mã NVL
            ws.Column(2).Width = 6;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 16;    // TB002
            ws.Column(5).Width = 12;    // Ngày
            ws.Column(6).Width = 14;    // SL thực lãnh
            ws.Column(7).Width = 12;    // Nhiệt lượng riêng
            ws.Column(8).Width = 16;    // Nhiệt lượng quy đổi
            ws.Column(9).Width = 10;    // CO2
            ws.Column(10).Width = 8;    // CH4
            ws.Column(11).Width = 8;    // N2O
            ws.Column(12).Width = 14;   // Phát thải CO2
            ws.Column(13).Width = 14;   // Phát thải CH4
            ws.Column(14).Width = 14;   // Phát thải N2O
            ws.Column(15).Width = 18;   // Tổng CO2e

            return package.GetAsByteArray();
        }
    }

    /// <summary>
    /// Export C2H2 detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportC2H2DetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildC2H2Query(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateC2H2Excel(erpData, year, month, locationCode);
    }

    private string BuildC2H2Query(int year, int month, int locationId)
    {
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string startDate = $"{year:D4}{month:D2}01";
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";
        
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        return $@"
SELECT 
    INVTB.TB004 as MaNVL,
    INVTB.TB008 as DonVi,
    INVTB.TB012 as Kho,
    INVTB.TB002 as SoCT,
    INVTA.TA014 as Ngay,
    CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN INVTB.TB022
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN INVTB.TB007
        ELSE NULL
    END AS SLThucLanh
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTA.TA014 >= '{startDate}' 
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%')
    AND INVTB.TB004 = '{EmissionConstants.ProductCodes.C2H2}'
    AND INVTA.TA006 = 'Y'
    {tb012Condition}
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateC2H2Excel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết phát thải C2H2");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = $"Chi tiết phát thải C2H2 - Tháng {month}/{year} - {locationCode}";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 13;
            ws.Cells["A1:H1"].Merge = true;

            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nhiên liệu đốt cố định: C2H2 - Loại KNK: CO₂";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.Font.Italic = true;
            ws.Cells["A2:H2"].Merge = true;

            // ========== ROW 3: Main headers ==========
            ws.Cells[3, 1].Value = "Mã NVL";
            ws.Cells[3, 2].Value = "ĐV";
            ws.Cells[3, 3].Value = "Kho";
            ws.Cells[3, 4].Value = "Ngày CT";
            ws.Cells[3, 5].Value = "Số CT";
            ws.Cells[3, 6].Value = "Lượng sử dụng\n(Kg)";
            ws.Cells[3, 7].Value = "Hệ số phát thải\n(Kg CO2/Kg C2H2)";
            ws.Cells[3, 8].Value = "Phát thải CO2\n(tấn)";

            // ========== ROW 4: Formula references ==========
            ws.Cells[4, 1].Value = "";
            ws.Cells[4, 2].Value = "";
            ws.Cells[4, 3].Value = "";
            ws.Cells[4, 4].Value = "";
            ws.Cells[4, 5].Value = "";
            ws.Cells[4, 6].Value = "(1)";
            ws.Cells[4, 7].Value = "(2)";
            ws.Cells[4, 8].Value = "(3)=(1)*(2)/10³";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[3, 1, 4, 8];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));

            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Formula row lighter style
            var formulaRange = ws.Cells[4, 1, 4, 8];
            formulaRange.Style.Font.Size = 9;
            formulaRange.Style.Font.Italic = true;
            formulaRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(242, 242, 242));

            ws.Row(3).Height = 40;
            ws.Row(4).Height = 25;

            // ========== EMISSION FACTORS ==========
            decimal efC2H2 = EmissionConstants.EmissionFactors.C2H2.EF_C2H2;

            // ========== DATA ROWS ==========
            int dataStartRow = 5;
            int row = dataStartRow;
            decimal grandTotalQuantity = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["SoCT"]?.ToString()?.Trim();

                // (1) Lượng sử dụng
                decimal quantity = Convert.ToDecimal(dataRow["SLThucLanh"] ?? 0);
                ws.Cells[row, 6].Value = (double)quantity;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";

                // (2) Hệ số phát thải
                ws.Cells[row, 7].Value = (double)efC2H2;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.0000";

                // (3) Phát thải CO2 (tấn)
                decimal co2Emission = quantity * efC2H2 / 1000m;
                ws.Cells[row, 8].Value = (double)co2Emission;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.000";

                grandTotalQuantity += quantity;
                grandTotalCO2 += co2Emission;

                var dataRowRange = ws.Cells[row, 1, row, 8];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1].Style.Font.Bold = true;

            ws.Cells[totalRow, 6].Value = (double)grandTotalQuantity;
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";

            ws.Cells[totalRow, 8].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.000";
            ws.Cells[totalRow, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            var totalRange = ws.Cells[totalRow, 1, totalRow, 8];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 15;
            ws.Column(2).Width = 6;
            ws.Column(3).Width = 12;
            ws.Column(4).Width = 12;
            ws.Column(5).Width = 16;
            ws.Column(6).Width = 16;
            ws.Column(7).Width = 18;
            ws.Column(8).Width = 16;

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // DIESEL XE TẢI (GHG-1-06)
    // ==========================================================================

    /// <summary>
    /// Export Diesel Xe Tải (GHG-1-06) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportDieselTaiDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildDieselTaiQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateDieselTaiExcel(erpData, year, month, locationCode);
    }

    private string BuildDieselTaiQuery(int year, int month, int locationId)
    {
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string startDate = $"{year:D4}{month:D2}01";
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        var truckPlatesInClause = EmissionConstants.VehicleLicensePlates.GetTruckPlatesInClause();

        return $@"
SELECT 
    INVTB.TB004 as MaNVL,
    INVTB.TB008 as DonVi,
    INVTB.TB012 as Kho,
    INVTA.TA014 as Ngay,
    INVTA.TA005 as GhiChu,
    INVTB.TB007 AS SLThucLanh
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTA.TA014 >= '{startDate}' 
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    AND INVTB.TB004 = '{EmissionConstants.ProductCodes.Diesel}'
    AND INVTA.TA006 = 'Y'
    {tb012Condition}
    AND CMSMQ.MQ008 = '3'
    AND REPLACE(REPLACE(INVTA.TA005, ' ', ''), '-', '') IN ({truckPlatesInClause})
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateDieselTaiExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Diesel Xe Tải");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = $"Chi tiết phát thải Diesel Xe Tải (GHG-1-06) - Tháng {month}/{year} - {locationCode}";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 13;
            ws.Cells["A1:P1"].Merge = true;

            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nhiên liệu đốt di động: Dầu Diesel cho xe tải công ty vận chuyển hàng";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.Font.Italic = true;
            ws.Cells["A2:P2"].Merge = true;

            ws.Cells[3, 1].Value = "Loại KNK: CO₂, CH₄, N₂O";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:P3"].Merge = true;

            // ========== ROW 4: Main headers ==========
            // -- ERP detail columns --
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 5].Value = "Ghi chú\n(Biển số xe)";

            // -- Calculation columns --
            ws.Cells[4, 6].Value = "Lượng sử\ndụng (lít)";
            ws.Cells[4, 7].Value = "Tỷ trọng\ncủa dầu DO";
            ws.Cells[4, 8].Value = "Lượng sử\ndụng (Kg)";
            ws.Cells[4, 9].Value = "Nhiệt lượng\nriêng\n(TJ/Gg)";
            ws.Cells[4, 10].Value = "Nhiệt lượng\nquy đổi (TJ)";

            // Hệ số phát thải
            ws.Cells[4, 11].Value = "CO2\n(Kg/TJ)";
            ws.Cells[4, 12].Value = "CH4\n(Kg/TJ)";
            ws.Cells[4, 13].Value = "N2O\n(Kg/TJ)";

            // Kết quả
            ws.Cells[4, 14].Value = "Phát thải\nCO2 (tấn)";
            ws.Cells[4, 15].Value = "Phát thải\nCH4 (tấn)";
            ws.Cells[4, 16].Value = "Phát thải\nN2O (tấn)";
            ws.Cells[4, 17].Value = "Tổng lượng\nphát thải CO2\ntương đương\n(tấn)";

            // ========== ROW 5: Formula references ==========
            ws.Cells[5, 6].Value = "(1)";
            ws.Cells[5, 7].Value = "(2)";
            ws.Cells[5, 8].Value = "(3)=(1)*(2)";
            ws.Cells[5, 9].Value = "(4)";
            ws.Cells[5, 10].Value = "(5)=(3)*(4)/10⁶";
            ws.Cells[5, 11].Value = "(6)";
            ws.Cells[5, 12].Value = "(7)";
            ws.Cells[5, 13].Value = "(8)";
            ws.Cells[5, 14].Value = "(9)=(5)*(6)/10³";
            ws.Cells[5, 15].Value = "(10)=(5)*(7)/10³";
            ws.Cells[5, 16].Value = "(11)=(5)*(8)/10³";
            ws.Cells[5, 17].Value = "(12)=(9)+(10)\n*27.9+((11)*273)";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 17];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            var formulaRange = ws.Cells[5, 1, 5, 17];
            formulaRange.Style.Font.Size = 9;
            formulaRange.Style.Font.Italic = true;
            formulaRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(242, 242, 242));

            ws.Row(4).Height = 55;
            ws.Row(5).Height = 30;

            // ========== EMISSION FACTORS (GHG-1-06: Diesel Xe Tải) ==========
            decimal density = EmissionConstants.EmissionFactors.DieselTruck.DensityFactor;  // 0.84
            decimal ncv = EmissionConstants.EmissionFactors.DieselTruck.NCV;                // 43 TJ/Gg
            decimal efCO2 = EmissionConstants.EmissionFactors.DieselTruck.EF_CO2;           // 74100 kg/TJ
            decimal efCH4 = EmissionConstants.EmissionFactors.DieselTruck.EF_CH4;           // 3.9 kg/TJ
            decimal efN2O = EmissionConstants.EmissionFactors.DieselTruck.EF_N2O;           // 3.9 kg/TJ
            decimal gwpCH4 = EmissionConstants.EmissionFactors.GWP.CH4;                // 27.9
            decimal gwpN2O = EmissionConstants.EmissionFactors.GWP.N2O;                // 273

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalLit = 0;
            decimal grandTotalKg = 0;
            decimal grandTotalCO2 = 0;
            decimal grandTotalCH4 = 0;
            decimal grandTotalN2O = 0;
            decimal grandTotalCO2e = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                // -- ERP detail columns --
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["GhiChu"]?.ToString()?.Trim();

                // (1) Lượng sử dụng (lít) = TB007
                decimal quantityLit = Convert.ToDecimal(dataRow["SLThucLanh"] ?? 0);
                ws.Cells[row, 6].Value = (double)quantityLit;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";

                // (2) Tỷ trọng
                ws.Cells[row, 7].Value = (double)density;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";

                // (3) Lượng sử dụng (Kg) = (1) * (2)
                decimal quantityKg = quantityLit * density;
                ws.Cells[row, 8].Value = (double)quantityKg;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";

                // (4) Nhiệt lượng riêng (TJ/Gg) = NCV
                ws.Cells[row, 9].Value = (double)ncv;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0";

                // (5) Nhiệt lượng quy đổi (TJ) = (3) * (4) / 10^6
                decimal heatEnergy = quantityKg * ncv / 1_000_000m;
                ws.Cells[row, 10].Value = (double)heatEnergy;
                ws.Cells[row, 10].Style.Numberformat.Format = "#,##0.0000";

                // (6) CO2 emission factor
                ws.Cells[row, 11].Value = (double)efCO2;
                ws.Cells[row, 11].Style.Numberformat.Format = "#,##0";

                // (7) CH4 emission factor
                ws.Cells[row, 12].Value = (double)efCH4;
                ws.Cells[row, 12].Style.Numberformat.Format = "0.00";

                // (8) N2O emission factor
                ws.Cells[row, 13].Value = (double)efN2O;
                ws.Cells[row, 13].Style.Numberformat.Format = "0.0";

                // (9) Phát thải CO2 (tấn) = (5) * (6) / 10^3
                decimal co2Emission = heatEnergy * efCO2 / 1000m;
                ws.Cells[row, 14].Value = (double)co2Emission;
                ws.Cells[row, 14].Style.Numberformat.Format = "#,##0.000";

                // (10) Phát thải CH4 (tấn) = (5) * (7) / 10^3
                decimal ch4Emission = heatEnergy * efCH4 / 1000m;
                ws.Cells[row, 15].Value = (double)ch4Emission;
                ws.Cells[row, 15].Style.Numberformat.Format = "#,##0.000";

                // (11) Phát thải N2O (tấn) = (5) * (8) / 10^3
                decimal n2oEmission = heatEnergy * efN2O / 1000m;
                ws.Cells[row, 16].Value = (double)n2oEmission;
                ws.Cells[row, 16].Style.Numberformat.Format = "#,##0.000";

                // (12) Tổng CO2e = (9) + (10)*27.9 + (11)*273
                decimal totalCO2e = co2Emission + (ch4Emission * gwpCH4) + (n2oEmission * gwpN2O);
                ws.Cells[row, 17].Value = (double)totalCO2e;
                ws.Cells[row, 17].Style.Numberformat.Format = "#,##0.00";

                // Accumulate
                grandTotalLit += quantityLit;
                grandTotalKg += quantityKg;
                grandTotalCO2 += co2Emission;
                grandTotalCH4 += ch4Emission;
                grandTotalN2O += n2oEmission;
                grandTotalCO2e += totalCO2e;

                // Borders
                var dataRowRange = ws.Cells[row, 1, row, 17];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1].Style.Font.Bold = true;

            ws.Cells[totalRow, 6].Value = (double)grandTotalLit;
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";

            ws.Cells[totalRow, 8].Value = (double)grandTotalKg;
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.00";

            ws.Cells[totalRow, 14].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 14].Style.Font.Bold = true;
            ws.Cells[totalRow, 14].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 15].Value = (double)grandTotalCH4;
            ws.Cells[totalRow, 15].Style.Font.Bold = true;
            ws.Cells[totalRow, 15].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 16].Value = (double)grandTotalN2O;
            ws.Cells[totalRow, 16].Style.Font.Bold = true;
            ws.Cells[totalRow, 16].Style.Numberformat.Format = "#,##0.000";

            ws.Cells[totalRow, 17].Value = (double)grandTotalCO2e;
            ws.Cells[totalRow, 17].Style.Font.Bold = true;
            ws.Cells[totalRow, 17].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 17].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 17].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            var totalRange = ws.Cells[totalRow, 1, totalRow, 17];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 15;    // Mã NVL
            ws.Column(2).Width = 6;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 18;    // Ghi chú (Biển số xe)
            ws.Column(6).Width = 14;    // Lượng sử dụng (lít)
            ws.Column(7).Width = 10;    // Tỷ trọng
            ws.Column(8).Width = 14;    // Lượng sử dụng (Kg)
            ws.Column(9).Width = 12;    // Nhiệt lượng riêng
            ws.Column(10).Width = 16;   // Nhiệt lượng quy đổi
            ws.Column(11).Width = 10;   // CO2
            ws.Column(12).Width = 8;    // CH4
            ws.Column(13).Width = 8;    // N2O
            ws.Column(14).Width = 14;   // Phát thải CO2
            ws.Column(15).Width = 14;   // Phát thải CH4
            ws.Column(16).Width = 14;   // Phát thải N2O
            ws.Column(17).Width = 18;   // Tổng CO2e

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // DIESEL XE NÂNG (GHG-1-07)
    // ==========================================================================

    /// <summary>
    /// Export Diesel Xe Nâng (GHG-1-07) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportDieselNangDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildDieselNangQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateDieselNangExcel(erpData, year, month, locationCode);
    }

    private string BuildDieselNangQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        // Custom TB012 exclusion for Diesel Xe Nang - CHỈ áp dụng cho Khai Quang
        string khoExclusion = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND INVTB.TB012 NOT IN ('NL06','BTNL06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')"
            : ""; // Bá Thiện: đã lọc bằng tb012Condition

        return $@"
SELECT 
    INVTB.TB004 as MaNVL,
    INVTB.TB008 as DonVi,
    INVTB.TB012 as Kho,
    INVTA.TA014 as Ngay,
    INVTA.TA005 as GhiChu,
    INVTB.TB007 AS SLThucLanh
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTA.TA014 >= '{startDate}' 
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    AND INVTB.TB004 = '{EmissionConstants.ProductCodes.Diesel}'
    AND INVTA.TA006 = 'Y'
    {tb012Condition}
    {khoExclusion}
    AND CMSMQ.MQ008 = '3'
    AND (LOWER(REPLACE(REPLACE(INVTA.TA005, ' ', ''), '-', '')) COLLATE Latin1_General_CI_AI LIKE '%xn%' 
      OR LOWER(REPLACE(REPLACE(INVTA.TA005, ' ', ''), '-', '')) COLLATE Latin1_General_CI_AI LIKE '%xenang%')
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateDieselNangExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Diesel Xe Nâng");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 1: Phát thải và loại bỏ KNK trực tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:P1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nhiên liệu đốt di động: Dầu Diesel cho xe nâng";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[2, 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells["A2:P2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO₂, CH₄, N₂O";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:P3"].Merge = true;

            // ========== ROW 4: Main headers ==========
            // -- ERP detail columns --
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 5].Value = "Ghi chú";

            // -- Calculation columns --
            ws.Cells[4, 6].Value = "SL thực lãnh\n(lít)";
            ws.Cells[4, 7].Value = "Tỷ trọng\ncủa dầu DO";
            ws.Cells[4, 8].Value = "Lượng sử\ndụng (Kg)";
            ws.Cells[4, 9].Value = "Nhiệt lượng\nròng (TJ/Gg)";
            ws.Cells[4, 10].Value = "Nhiệt lượng\nquy đổi (TJ)";
            
            ws.Cells[4, 11].Value = "CO2\n(Kg/TJ)";
            ws.Cells[4, 12].Value = "CH4\n(Kg/TJ)";
            ws.Cells[4, 13].Value = "N2O\n(Kg/TJ)";

            ws.Cells[4, 14].Value = "Phát thải\nCO2 (tấn)";
            ws.Cells[4, 15].Value = "Phát thải\nCH4 (tấn)";
            ws.Cells[4, 16].Value = "Phát thải\nN2O (tấn)";
            ws.Cells[4, 17].Value = "Tổng lượng\nphát thải CO2\ntương đương\n(tấn)";

            for (int col = 1; col <= 17; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== ROW 6: Formula references ==========
            ws.Cells[6, 1].Value = "";
            ws.Cells[6, 2].Value = "";
            ws.Cells[6, 3].Value = "";
            ws.Cells[6, 4].Value = "";
            ws.Cells[6, 5].Value = "";
            ws.Cells[6, 6].Value = "(1)";
            ws.Cells[6, 7].Value = "(2)";
            ws.Cells[6, 8].Value = "(3)=(1)*(2)";
            ws.Cells[6, 9].Value = "(4)";
            ws.Cells[6, 10].Value = "(5)=(3)*(4)/10⁶";
            ws.Cells[6, 11].Value = "(6)";
            ws.Cells[6, 12].Value = "(7)";
            ws.Cells[6, 13].Value = "(8)";
            ws.Cells[6, 14].Value = "(9)=(5)*(6)/10³";
            ws.Cells[6, 15].Value = "(10)=(5)*(7)/10³";
            ws.Cells[6, 16].Value = "(11)=(5)*(8)/10³";
            ws.Cells[6, 17].Value = "(12)=(9)+(10)*27.9\n+((11)*273)";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 6, 17];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            
            var erpHeaderRange = ws.Cells[4, 1, 5, 17];
            erpHeaderRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            erpHeaderRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));

            var formulaRange = ws.Cells[6, 1, 6, 17];
            formulaRange.Style.Font.Size = 9;
            formulaRange.Style.Font.Italic = true;
            formulaRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            formulaRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(242, 242, 242));

            ws.Row(4).Height = 35;
            //ws.Row(5).Height = 50;
            ws.Row(6).Height = 35;

            // ========== EMISSION FACTORS (GHG-1-07: Diesel Xe Nâng) ==========
            decimal density = EmissionConstants.EmissionFactors.DieselForklift.DensityFactor;  // 0.84
            decimal ncv = EmissionConstants.EmissionFactors.DieselForklift.NCV;                // 43 TJ/Gg
            decimal efCO2 = EmissionConstants.EmissionFactors.DieselForklift.EF_CO2;           // 74100 kg/TJ
            decimal efCH4 = EmissionConstants.EmissionFactors.DieselForklift.EF_CH4;           // 4.15 kg/TJ
            decimal efN2O = EmissionConstants.EmissionFactors.DieselForklift.EF_N2O;           // 28.6 kg/TJ
            decimal gwpCH4 = EmissionConstants.EmissionFactors.GWP.CH4;                // 27.9
            decimal gwpN2O = EmissionConstants.EmissionFactors.GWP.N2O;                // 273

            // ========== DATA ROWS ==========
            int dataStartRow = 7;
            int row = dataStartRow;
            decimal grandTotalLit = 0;
            decimal grandTotalKg = 0;
            decimal grandTotalCO2 = 0;
            decimal grandTotalCH4 = 0;
            decimal grandTotalN2O = 0;
            decimal grandTotalCO2e = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["GhiChu"]?.ToString()?.Trim();
                
                decimal quantityLit = Convert.ToDecimal(dataRow["SLThucLanh"] ?? 0);
                ws.Cells[row, 6].Value = (double)quantityLit;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                
                ws.Cells[row, 7].Value = (double)density;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";
                
                decimal quantityKg = quantityLit * density;
                ws.Cells[row, 8].Value = (double)quantityKg;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";
                
                ws.Cells[row, 9].Value = (double)ncv;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0";
                
                decimal heatEnergy = quantityKg * ncv / 1_000_000m;
                ws.Cells[row, 10].Value = (double)heatEnergy;
                ws.Cells[row, 10].Style.Numberformat.Format = "#,##0.0000";
                
                ws.Cells[row, 11].Value = (double)efCO2;
                ws.Cells[row, 11].Style.Numberformat.Format = "#,##0";
                
                ws.Cells[row, 12].Value = (double)efCH4;
                ws.Cells[row, 12].Style.Numberformat.Format = "0.00";
                
                ws.Cells[row, 13].Value = (double)efN2O;
                ws.Cells[row, 13].Style.Numberformat.Format = "0.0";
                
                decimal co2Emission = heatEnergy * efCO2 / 1000m;
                ws.Cells[row, 14].Value = (double)co2Emission;
                ws.Cells[row, 14].Style.Numberformat.Format = "#,##0.000";
                
                decimal ch4Emission = heatEnergy * efCH4 / 1000m;
                ws.Cells[row, 15].Value = (double)ch4Emission;
                ws.Cells[row, 15].Style.Numberformat.Format = "#,##0.000";
                
                decimal n2oEmission = heatEnergy * efN2O / 1000m;
                ws.Cells[row, 16].Value = (double)n2oEmission;
                ws.Cells[row, 16].Style.Numberformat.Format = "#,##0.000";
                
                decimal totalCO2e = co2Emission + (ch4Emission * gwpCH4) + (n2oEmission * gwpN2O);
                ws.Cells[row, 17].Value = (double)totalCO2e;
                ws.Cells[row, 17].Style.Numberformat.Format = "#,##0.00";
                
                grandTotalLit += quantityLit;
                grandTotalKg += quantityKg;
                grandTotalCO2 += co2Emission;
                grandTotalCH4 += ch4Emission;
                grandTotalN2O += n2oEmission;
                grandTotalCO2e += totalCO2e;

                var dataRowRange = ws.Cells[row, 1, row, 17];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                
                row++;
            }
            
            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 5].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            
            ws.Cells[totalRow, 6].Value = (double)grandTotalLit;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 8].Value = (double)grandTotalKg;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 14].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 14].Style.Numberformat.Format = "#,##0.000";
            ws.Cells[totalRow, 14].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 15].Value = (double)grandTotalCH4;
            ws.Cells[totalRow, 15].Style.Numberformat.Format = "#,##0.000";
            ws.Cells[totalRow, 15].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 16].Value = (double)grandTotalN2O;
            ws.Cells[totalRow, 16].Style.Numberformat.Format = "#,##0.000";
            ws.Cells[totalRow, 16].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 17].Value = (double)grandTotalCO2e;
            ws.Cells[totalRow, 17].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 17].Style.Font.Bold = true;
            ws.Cells[totalRow, 17].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 17].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            var totalRange = ws.Cells[totalRow, 1, totalRow, 17];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            
            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 8;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 18;    // Ghi chú
            ws.Column(6).Width = 14;    // SL lít
            ws.Column(7).Width = 10;    // Tỷ trọng
            ws.Column(8).Width = 14;    // SL Kg
            ws.Column(9).Width = 12;    // Nhiệt lượng ròng
            ws.Column(10).Width = 16;   // Nhiệt lượng quy đổi
            ws.Column(11).Width = 10;   // CO2
            ws.Column(12).Width = 8;    // CH4
            ws.Column(13).Width = 8;    // N2O
            ws.Column(14).Width = 14;   // Phát thải CO2
            ws.Column(15).Width = 14;   // Phát thải CH4
            ws.Column(16).Width = 14;   // Phát thải N2O
            ws.Column(17).Width = 18;   // Tổng CO2e
            
            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // SƠN BỘT (GHG-1-20B)
    // ==========================================================================

    /// <summary>
    /// Export Sơn bột (GHG-1-20B) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportSonBotDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildSonBotQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateSonBotExcel(erpData, year, month, locationCode);
    }

    private string BuildSonBotQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string te008Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND CMSMC.MC001 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND CMSMC.MC001 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        // Custom TE008 exclusion for Sơn bột - CHỈ áp dụng cho Khai Quang
        // Bá Thiện đã được lọc bằng te008Condition (IN list), không cần thêm exclusion
        string khoExclusion = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND MOCTE.TE008 NOT IN ('NVLSX MX6','NVLPT06','NLSON6','NLS06','NLKH06','NLHAN6','NLDAP6','NG06','NL06','NGBT06','KSON06','KHO BTNL06','KHAN06','KDAP06','KBTSON06','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6','BTGCN06')"
            : ""; // Bá Thiện: không cần exclusion

        return $@"
SELECT 
    MOCTE.TE004 AS MaNVL,
    MOCTE.TE006 AS DonVi,
    MOCTE.TE008 AS Kho,
    MOCTC.TC014 AS Ngay,
    (CASE 
        WHEN MOCTC.TC001 LIKE '54%' OR MOCTC.TC001 LIKE '55%' 
            THEN 
                CASE 
                    WHEN UPPER(MOCTE.TE006) NOT LIKE '%KG%' THEN ISNULL(MOCTE.TE021, 0)
                    WHEN UPPER(MOCTE.TE006) LIKE '%KG%' THEN ISNULL(MOCTE.TE005, 0)
                END
        ELSE 0
    END) -
    (CASE 
        WHEN MOCTC.TC001 LIKE '56%' OR MOCTC.TC001 LIKE '57%' 
            THEN 
                CASE 
                    WHEN UPPER(MOCTE.TE006) NOT LIKE '%KG%' THEN ISNULL(MOCTE.TE021, 0)
                    WHEN UPPER(MOCTE.TE006) LIKE '%KG%' THEN ISNULL(MOCTE.TE005, 0)
                END
        ELSE 0
    END) AS SoLuong
FROM VPIC1_NEW.dbo.MOCTE
LEFT JOIN VPIC1_NEW.dbo.MOCTC ON (MOCTC.TC001 = MOCTE.TE001 AND MOCTC.TC002 = MOCTE.TE002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (MOCTE.TE004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (MOCTE.TE008 = CMSMC.MC001)
WHERE MOCTE.TE004 LIKE '{EmissionConstants.ProductCodes.SonBotPattern}'
    AND MOCTC.TC009 = 'Y'
    AND MOCTC.TC014 >= '{startDate}'
    AND MOCTC.TC014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    {te008Condition}
    {khoExclusion}
ORDER BY MOCTC.TC014, MOCTE.TE002";
    }

    private byte[] GenerateSonBotExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Sơn bột");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:G1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Sơn bột";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells[2, 1].Style.Font.Italic = true;
            ws.Cells["A2:G2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK:CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:G3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 5].Value = "Số lượng\n(KG)";
            ws.Cells[4, 6].Value = "Hệ số phát thải\n(Kg CO2/tấn NL)";
            ws.Cells[4, 7].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 7; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 7];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));

            ws.Row(4).Height = 35;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.SonBot.EF_CO2; // 4.11 kg CO2/tấn NL

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["SoLuong"] ?? 0);

                // (5) Số lượng (KG)
                ws.Cells[row, 5].Value = (double)quantityKG;
                ws.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";

                // (6) Hệ số phát thải
                ws.Cells[row, 6].Value = (double)efCO2;
                ws.Cells[row, 6].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 6].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (7) Lượng phát thải (tấn CO2) = Số lượng (KG) * EF / 1000
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 7].Value = (double)co2Emission;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 7];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 4].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 5].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 5].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 5].Style.Font.Bold = true;

            ws.Cells[totalRow, 7].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 7].Style.Font.Bold = true;
            ws.Cells[totalRow, 7].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 7].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 7];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 16;    // Mã NVL
            ws.Column(2).Width = 8;     // ĐV
            ws.Column(3).Width = 14;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 16;    // Số lượng (KG)
            ws.Column(6).Width = 20;    // Hệ số phát thải
            ws.Column(7).Width = 20;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // KHÍ CO2 (GHG-1-08A)
    // ==========================================================================

    /// <summary>
    /// Export Khí CO2 (GHG-1-08A) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportKhiCO2DetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildKhiCO2Query(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateKhiCO2Excel(erpData, year, month, locationCode);
    }

    private string BuildKhiCO2Query(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        return $@"
SELECT 
    INVTB.TB004 AS MaNVL,
    INVTB.TB008 AS DonVi,
    INVTB.TB012 AS Kho,
    INVTA.TA014 AS Ngay,
    (CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN ISNULL(INVTB.TB022, 0)
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN ISNULL(INVTB.TB007, 0)
        ELSE 0 
    END) AS SoLuong
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTB.TB004 IN ({EmissionConstants.ProductCodes.CO2Codes})
    AND INVTA.TA006 = 'Y'
    AND INVTA.TA014 >= '{startDate}'
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    {tb012Condition}
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateKhiCO2Excel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Khí CO2");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm: Phát thải và loại bỏ KNK trực tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:G1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nhiên liệu : Khí CO2";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:G2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:G3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 5].Value = "Số kg CO2\nđã sử dụng";
            ws.Cells[4, 6].Value = "Độ tinh\nkhiết của\nCO2";
            ws.Cells[4, 7].Value = "Lượng CO2 phát\nthải (tấn)";

            for (int col = 1; col <= 7; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 7];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247)); // Mặc định xanh nhạt cho header ERP
            
            // Cột (6) Độ tinh khiết có màu nền Vàng nhạt như ảnh
            ws.Cells[4, 6, 5, 6].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 35;

            // ========== EMISSION FACTOR ==========
            decimal purityFactor = EmissionConstants.EmissionFactors.CO2.PurityFactor; // 0.99

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["SoLuong"] ?? 0);

                // (5) Số lượng (KG)
                ws.Cells[row, 5].Value = (double)quantityKG;
                ws.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";

                // (6) Độ tinh khiết
                ws.Cells[row, 6].Value = (double)purityFactor;
                ws.Cells[row, 6].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 6].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 6].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                ws.Cells[row, 6].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

                // (7) Lượng phát thải (tấn) = Số lượng (KG) * 0.99 / 1000
                decimal co2Emission = quantityKG * purityFactor / 1000m;
                ws.Cells[row, 7].Value = (double)co2Emission;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 7];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 4].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 5].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 5].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 5].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 6].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 6].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            ws.Cells[totalRow, 7].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 7].Style.Font.Bold = true;

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 7];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 8;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 16;    // Số lượng (KG)
            ws.Column(6).Width = 14;    // Độ tinh khiết
            ws.Column(7).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // AXIT H2SO4 (GHG-1-21)
    // ==========================================================================

    /// <summary>
    /// Export Axit H2SO4 (GHG-1-21) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportAxitH2SO4DetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildAxitH2SO4Query(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateAxitH2SO4Excel(erpData, year, month, locationCode);
    }

    private string BuildAxitH2SO4Query(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        // Custom TB012 exclusion exactly as requested for H2SO4 - CHỈ áp dụng cho Khai Quang
        string khoExclusion = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND INVTB.TB012 NOT IN ('NL06','BTNL06','BTTP06','TH08','TH05','TH08-D','NG06','NGBT06','NLS06','BTNLS06','GCNX6','BTGCNX6','NVLSX MX6','NVLPT06','LKKH06','NLKH06')"
            : ""; // Bá Thiện: đã lọc bằng tb012Condition

        return $@"
SELECT 
    INVTB.TB004 AS MaNVL,
    INVTB.TB008 AS DonVi,
    INVTB.TB012 AS Kho,
    INVTA.TA014 AS Ngay,
    (CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN ISNULL(INVTB.TB022, 0)
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN ISNULL(INVTB.TB007, 0)
        ELSE 0 
    END) AS SoLuong
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTB.TB004 IN ({EmissionConstants.ProductCodes.AxitH2SO4Codes})
    AND INVTA.TA006 = 'Y'
    AND INVTA.TA014 >= '{startDate}'
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    {tb012Condition}
    {khoExclusion}
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateAxitH2SO4Excel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Axit H2SO4");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:G1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Axit H2SO4";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:G2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK:CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:G3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 5].Value = "Lượng sử\ndụng (KG)";
            ws.Cells[4, 6].Value = "Hệ số phát thải\n(Kg CO2/tấn NL)";
            ws.Cells[4, 7].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 7; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 7];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            headerRange.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(221, 235, 247));

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 35;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.AxitH2SO4.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["SoLuong"] ?? 0);

                // (5) Số lượng (KG)
                ws.Cells[row, 5].Value = (double)quantityKG;
                ws.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";

                // (6) Hệ số phát thải
                ws.Cells[row, 6].Value = (double)efCO2;
                ws.Cells[row, 6].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 6].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (7) Lượng phát thải (tấn) = Số lượng (KG) * 88.92 / 1000000
                decimal co2Emission = quantityKG * efCO2 / 1000000m;
                ws.Cells[row, 7].Value = (double)co2Emission;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 7];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 4].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 5].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 5].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 5].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 7].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 7].Style.Font.Bold = true;
            ws.Cells[totalRow, 7].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 7].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 7];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 8;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 16;    // Số lượng (KG)
            ws.Column(6).Width = 18;    // Hệ số phát thải
            ws.Column(7).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // PHÂN BÓN (GHG-1-19)
    // ==========================================================================

    /// <summary>
    /// Export Phân bón (GHG-1-19) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportPhanBonDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildPhanBonQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GeneratePhanBonExcel(erpData, year, month, locationCode);
    }

    private string BuildPhanBonQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        // Note: Used exact condition mapping. If user passed a custom 'in' list for Khai Quang, we will rely on our standard tb012Condition
        return $@"
SELECT 
    INVTB.TB004 AS MaNVL,
    INVTB.TB008 AS DonVi,
    INVTB.TB012 AS Kho,
    INVTA.TA014 AS Ngay,
    (CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN ISNULL(INVTB.TB022, 0)
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN ISNULL(INVTB.TB007, 0)
        ELSE 0 
    END) AS SoLuong
FROM VPIC1_NEW.dbo.INVTB 
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE INVTB.TB004 IN ({EmissionConstants.ProductCodes.PhanBonCodes})
    AND INVTA.TA006 = 'Y'
    AND INVTA.TA014 >= '{startDate}'
    AND INVTA.TA014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    {tb012Condition}
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GeneratePhanBonExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Phân bón");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3 : Phát thải và loại bỏ KNK gián tiếp từ các sản phẩm/dịch vụ";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:K1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại sản phẩm : Phân bón";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:K2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: N2O";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:K3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 1, 5, 1].Merge = true;

            ws.Cells[4, 2].Value = "ĐV";
            ws.Cells[4, 2, 5, 2].Merge = true;

            ws.Cells[4, 3].Value = "Kho";
            ws.Cells[4, 3, 5, 3].Merge = true;

            ws.Cells[4, 4].Value = "Ngày CT";
            ws.Cells[4, 4, 5, 4].Merge = true;

            // Custom columns as per user's Phân Bón export layout
            ws.Cells[4, 5].Value = "NPK";
            ws.Cells[5, 5].Value = "Kg";

            ws.Cells[4, 6].Value = "Ni tơ";
            ws.Cells[5, 6].Value = "%";

            ws.Cells[4, 7].Value = "EF4";
            ws.Cells[4, 7, 5, 7].Merge = true;

            ws.Cells[4, 8].Value = "Factor";
            ws.Cells[5, 8].Value = "44/28";

            ws.Cells[4, 9].Value = "N2O";
            ws.Cells[5, 9].Value = "Kg";

            ws.Cells[4, 10].Value = "GWP";
            ws.Cells[4, 10, 5, 10].Merge = true;

            ws.Cells[4, 11].Value = "CO2e";
            ws.Cells[5, 11].Value = "Ton";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 11];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color specific headers as in image (Row 5 has yellow background for Kg, %, 44/28, Kg, Ton)
            ws.Cells[5, 5].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[5, 5].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells[5, 5].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Cells[5, 6].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[5, 6].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            
            ws.Cells[5, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[5, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells[5, 8].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Cells[5, 9].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[5, 9].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells[5, 9].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Cells[5, 11].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[5, 11].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells[5, 11].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Row(4).Height = 25;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTORS ==========
            decimal niToRatio = EmissionConstants.EmissionFactors.PhanBon.NiToRatio; // 0.05
            decimal ef4 = EmissionConstants.EmissionFactors.PhanBon.EF4; // 0.01
            decimal factor = EmissionConstants.EmissionFactors.PhanBon.N2OToCO2eFactor; // 44/28
            decimal gwp = EmissionConstants.EmissionFactors.GWP.N2O; // 273

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalNPK = 0;
            decimal grandTotalN2O = 0;
            decimal grandTotalCO2e = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["MaNVL"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["DonVi"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Ngay"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["SoLuong"] ?? 0);

                // (5) NPK (Kg)
                ws.Cells[row, 5].Value = (double)quantityKG;
                ws.Cells[row, 5].Style.Numberformat.Format = "#,##0.00";

                // (6) Ni tơ (%) -> typically display as 5 instead of 0.05
                ws.Cells[row, 6].Value = (double)(niToRatio * 100);
                ws.Cells[row, 6].Style.Numberformat.Format = "0";
                ws.Cells[row, 6].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (7) EF4
                ws.Cells[row, 7].Value = (double)ef4;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (8) Factor (1.571)
                ws.Cells[row, 8].Value = (double)factor;
                ws.Cells[row, 8].Style.Numberformat.Format = "0.000";
                ws.Cells[row, 8].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (9) N2O (Kg) = NPK * Nitơ * EF4 * Factor
                decimal n2oKg = quantityKG * niToRatio * ef4 * factor;
                ws.Cells[row, 9].Value = (double)n2oKg;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";

                // (10) GWP
                ws.Cells[row, 10].Value = gwp;
                ws.Cells[row, 10].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (11) CO2e (Ton) = N2O (Kg) * GWP / 1000
                decimal co2e = (n2oKg * gwp) / 1000m;
                ws.Cells[row, 11].Value = (double)co2e;
                ws.Cells[row, 11].Style.Numberformat.Format = "#,##0.00";

                grandTotalNPK += quantityKG;
                grandTotalN2O += n2oKg;
                grandTotalCO2e += co2e;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 11];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "Tổng";
            ws.Cells[totalRow, 1, totalRow, 4].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            ws.Cells[totalRow, 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);
            ws.Cells[totalRow, 1].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            // Coloring Yellow block
            ws.Cells[totalRow, 5, totalRow, 11].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 5, totalRow, 11].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            // Values
            ws.Cells[totalRow, 5].Value = (double)grandTotalNPK;
            ws.Cells[totalRow, 5].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 5].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Cells[totalRow, 9].Value = (double)grandTotalN2O;
            ws.Cells[totalRow, 9].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 9].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Cells[totalRow, 11].Value = (double)grandTotalCO2e;
            ws.Cells[totalRow, 11].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 11].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 11];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 8;     // ĐV
            ws.Column(3).Width = 12;    // Kho
            ws.Column(4).Width = 12;    // Ngày CT
            ws.Column(5).Width = 12;    // NPK
            ws.Column(6).Width = 8;     // Nito
            ws.Column(7).Width = 8;     // EF4
            ws.Column(8).Width = 10;    // Factor
            ws.Column(9).Width = 12;    // N2O
            ws.Column(10).Width = 10;   // GWP
            ws.Column(11).Width = 14;   // CO2e

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // SƠN NƯỚC (GHG-1-20A)
    // ==========================================================================

    /// <summary>
    /// Export Sơn nước (GHG-1-20A) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportSonNuocDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildSonNuocQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateSonNuocExcel(erpData, year, month, locationCode);
    }

    private string BuildSonNuocQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string te008Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TE.TE008 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND TE.TE008 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TB.TB012 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND TB.TB012 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        return $@"
SELECT 
    Ma_Vat_Tu,
    Ten_Vat_Tu,
    Ma_Kho,
    SUM(So_Luong) AS Tong_So_Luong
FROM (
    -- MOC: Lãnh/Trả
    SELECT 
        MB.MB001 AS Ma_Vat_Tu,
        MB.MB002 AS Ten_Vat_Tu,
        TE.TE008 AS Ma_Kho,
        CASE 
            WHEN UPPER(TE.TE006) NOT LIKE '%KG%' THEN TE.TE021
            WHEN UPPER(TE.TE006) LIKE '%KG%' THEN TE.TE005
            ELSE 0
        END *
        CASE 
            WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1
            ELSE 1
        END AS So_Luong
    FROM VPIC1_NEW.dbo.MOCTE TE
    LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
    LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
    LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
    WHERE TE.TE004 LIKE '%MT11L%'
        AND TC.TC009 = 'Y'
        AND TC.TC014 >= '{startDate}' 
        AND TC.TC014 <= '{endDate}'
        AND MB.MB025 = 'P'
        AND MC.MC007 NOT LIKE '%NCC%'
        AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
        {te008Condition}

    UNION ALL

    -- INV: Xuất/Nhập
    SELECT 
        MB.MB001 AS Ma_Vat_Tu,
        MB.MB002 AS Ten_Vat_Tu,
        TB.TB012 AS Ma_Kho,
        CASE 
            WHEN UPPER(MB.MB004) NOT LIKE '%KG%' THEN TB.TB022
            WHEN UPPER(MB.MB004) LIKE '%KG%' THEN TB.TB007
            ELSE 0
        END *
        CASE 
            WHEN MQ.MQ010 = '-1' THEN 1
            WHEN MQ.MQ010 = '1' THEN -1
            ELSE 0
        END AS So_Luong
    FROM VPIC1_NEW.dbo.INVTB TB
    LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
    LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
    LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
    LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
    WHERE TB.TB004 LIKE '%MT11L%'
        AND TA.TA006 = 'Y'
        AND TA.TA014 >= '{startDate}' 
        AND TA.TA014 <= '{endDate}'
        AND MB.MB025 = 'P'
        AND MC.MC007 NOT LIKE '%NCC%'
        AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
        {tb012Condition}
        AND MQ.MQ008 = '3'
) AS T
GROUP BY Ma_Vat_Tu, Ten_Vat_Tu, Ma_Kho
HAVING SUM(So_Luong) <> 0
ORDER BY Ma_Vat_Tu, Ma_Kho";
    }

    private byte[] GenerateSonNuocExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Sơn nước");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:H1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Sơn nước - Nguyên liệu sản xuất [GHG-1-20A]";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:H2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:H3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã vật tư";
            ws.Cells[4, 2].Value = "Tên vật tư";
            ws.Cells[4, 3].Value = "Mã kho";
            ws.Cells[4, 4].Value = "Lượng sử dụng\n(kg)";
            ws.Cells[4, 5].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 6].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 6; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 6];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            
            // Red text for emission factor column header
            ws.Cells[4, 5].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.SonNuoc.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["Ma_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["Ten_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Ma_Kho"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["Tong_So_Luong"] ?? 0);

                // (4) Lượng sử dụng (KG)
                ws.Cells[row, 4].Value = (double)quantityKG;
                ws.Cells[row, 4].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 4].Style.Font.Bold = true;

                // (5) Hệ số phát thải
                ws.Cells[row, 5].Value = (double)efCO2;
                ws.Cells[row, 5].Style.Numberformat.Format = "0.000";
                ws.Cells[row, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 5].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                // (6) Lượng phát thải (tấn CO2) = Lượng sử dụng (kg) / 1000 * EF_CO2
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 6].Value = (double)co2Emission;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 6];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 3].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 4].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 4].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 4].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 6].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 6].Style.Font.Bold = true;

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 6];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã vật tư
            ws.Column(2).Width = 30;    // Tên vật tư
            ws.Column(3).Width = 12;    // Mã kho
            ws.Column(4).Width = 16;    // Lượng sử dụng (KG)
            ws.Column(5).Width = 18;    // Hệ số phát thải
            ws.Column(6).Width = 16;    // Lượng phát thải (tấn CO2)

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // NHỰA PE (GHG-1-18A3)
    // ==========================================================================

    /// <summary>
    /// Export Nhựa PE (GHG-1-18A3) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportNhuaPEDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildNhuaPEQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateNhuaPEExcel(erpData, year, month, locationCode);
    }

    private string BuildNhuaPEQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering matches the standard TB012Condition
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        return $@"
SELECT 
    INVTB.TB004 AS [Ma_Vat_Tu],
    INVMB.MB002 AS [Ten_Vat_Tu],
    INVTA.TA014 AS [Ngay_Chung_Tu],
    INVTB.TB008 AS [Don_Vi_Tinh],
    INVTB.TB012 AS [Kho_Xuat],
    (CASE 
        WHEN UPPER(INVTB.TB008) NOT LIKE '%KG%' THEN ISNULL(INVTB.TB022, 0)
        WHEN UPPER(INVTB.TB008) LIKE '%KG%' THEN ISNULL(INVTB.TB007, 0)
        ELSE 0
    END) AS [So_Luong]
FROM VPIC1_NEW.dbo.INVTB
LEFT JOIN VPIC1_NEW.dbo.INVTA ON (INVTB.TB001 = INVTA.TA001 AND INVTB.TB002 = INVTA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (INVTB.TB004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (INVTB.TB012 = CMSMC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ ON (INVTA.TA001 = CMSMQ.MQ001)
WHERE 
    INVTB.TB004 LIKE '{EmissionConstants.ProductCodes.NhuaPEPattern}'                     
    AND INVTA.TA006 = 'Y'                           
    AND INVTA.TA014 >= '{startDate}'                   
    AND INVTA.TA014 <= '{endDate}'                   
    AND INVMB.MB025 = 'P'                           
    AND CMSMC.MC007 NOT LIKE '%NCC%'                
    AND (CMSMC.MC001 NOT LIKE '%LK%' AND CMSMC.MC001 NOT LIKE '%TP%') 
    {tb012Condition}
    AND CMSMQ.MQ008 = '3'
ORDER BY INVTA.TA014, INVTB.TB002";
    }

    private byte[] GenerateNhuaPEExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Nhựa PE");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:H1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Nhựa (PE)-nilon bao gói linh kiện sử dụng như hàng hóa trung gian tại nhà máy";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:H2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK:CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:H3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã vật tư";
            ws.Cells[4, 2].Value = "Tên vật tư";
            ws.Cells[4, 3].Value = "Ngày CT";
            ws.Cells[4, 4].Value = "ĐVT";
            ws.Cells[4, 5].Value = "Kho xuất";
            ws.Cells[4, 6].Value = "Lượng sử dụng\n(kg)";
            ws.Cells[4, 7].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 8].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 8; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 8];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color specific headers
            ws.Cells[4, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.NhuaPE.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["Ma_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["Ten_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Ngay_Chung_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Don_Vi_Tinh"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["Kho_Xuat"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["So_Luong"] ?? 0);

                // (6) Lượng sử dụng (KG)
                ws.Cells[row, 6].Value = (double)quantityKG;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 6].Style.Font.Bold = true;

                // (7) Hệ số phát thải
                ws.Cells[row, 7].Value = (double)efCO2;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                // (8) Lượng phát thải (tấn CO2) = Lượng sử dụng (kg) / 1000 * 1.26
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 8].Value = (double)co2Emission;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 8];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 5].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 6].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 8].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            ws.Cells[totalRow, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 8];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã
            ws.Column(2).Width = 35;    // Tên
            ws.Column(3).Width = 12;    // Ngày CT
            ws.Column(4).Width = 8;     // ĐVT
            ws.Column(5).Width = 10;    // Kho
            ws.Column(6).Width = 16;    // Lượng sử dụng
            ws.Column(7).Width = 18;    // Hệ số
            ws.Column(8).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // ==========================================================================
    // NHỰA PVC (GHG-1-18A1)
    // ==========================================================================

    /// <summary>
    /// Export Nhựa PVC (GHG-1-18A1) detailed emission calculation to Excel
    /// </summary>
    public async Task<byte[]> ExportNhuaPVCDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildNhuaPVCQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateNhuaPVCExcel(erpData, year, month, locationCode);
    }

    private string BuildNhuaPVCQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering matches the standard TB012Condition
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? EmissionConstants.TB012Conditions.KhaiQuangCondition
            : EmissionConstants.TB012Conditions.BaThienCondition;

        return $@"
SELECT 
    MOCTE.TE004 AS [Ma_Vat_Tu],
    INVMB.MB002 AS [Ten_Vat_Tu],
    MOCTC.TC014 AS [Ngay_Chung_Tu],
    MOCTE.TE006 AS [Don_Vi_Tinh],
    MOCTE.TE008 AS [Kho_Thuc_Hien],
    (CASE 
        WHEN UPPER(MOCTE.TE006) NOT LIKE '%KG%' THEN ISNULL(MOCTE.TE021, 0)
        WHEN UPPER(MOCTE.TE006) LIKE '%KG%' THEN ISNULL(MOCTE.TE005, 0)
        ELSE 0 
    END) AS [So_Luong]
FROM VPIC1_NEW.dbo.MOCTE 
LEFT JOIN VPIC1_NEW.dbo.MOCTC ON (TC001 = TE001 AND TC002 = TE002)
LEFT JOIN VPIC1_NEW.dbo.INVMB ON (MOCTE.TE004 = INVMB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC ON (MOCTE.TE008 = CMSMC.MC001)
WHERE 
    MOCTE.TE004 LIKE '{EmissionConstants.ProductCodes.NhuaPVCPattern}' 
    AND MOCTC.TC009 = 'Y' 
    AND MOCTC.TC014 >= '{startDate}' 
    AND MOCTC.TC014 <= '{endDate}'
    AND INVMB.MB025 = 'P'
    AND CMSMC.MC007 NOT LIKE '%NCC%'
    AND (CMSMC.MC001 NOT LIKE '%LK%' OR CMSMC.MC001 NOT LIKE '%TP%')
    {tb012Condition}
ORDER BY MOCTC.TC014, MOCTE.TE002";
    }

    private byte[] GenerateNhuaPVCExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Nhựa PVC");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:H1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Nhựa (PVC) - Nguyên liệu sản xuất";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:H2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK:CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:H3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã vật tư";
            ws.Cells[4, 2].Value = "Tên vật tư";
            ws.Cells[4, 3].Value = "Ngày CT";
            ws.Cells[4, 4].Value = "ĐVT";
            ws.Cells[4, 5].Value = "Kho thực hiện";
            ws.Cells[4, 6].Value = "Lượng sử dụng\n(kg)";
            ws.Cells[4, 7].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 8].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 8; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 8];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color specific headers
            ws.Cells[4, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.NhuaPVC.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["Ma_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["Ten_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Ngay_Chung_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Don_Vi_Tinh"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["Kho_Thuc_Hien"]?.ToString()?.Trim();

                decimal quantityKG = Convert.ToDecimal(dataRow["So_Luong"] ?? 0);

                // (6) Lượng sử dụng (KG)
                ws.Cells[row, 6].Value = (double)quantityKG;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 6].Style.Font.Bold = true;

                // (7) Hệ số phát thải
                ws.Cells[row, 7].Value = (double)efCO2;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                // (8) Lượng phát thải (tấn CO2) = Lượng sử dụng (kg) / 1000 * 1.66
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 8].Value = (double)co2Emission;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 8];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 5].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 6].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 8].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            ws.Cells[totalRow, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 8];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã
            ws.Column(2).Width = 35;    // Tên
            ws.Column(3).Width = 12;    // Ngày CT
            ws.Column(4).Width = 8;     // ĐVT
            ws.Column(5).Width = 10;    // Kho
            ws.Column(6).Width = 16;    // Lượng sử dụng
            ws.Column(7).Width = 18;    // Hệ số
            ws.Column(8).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // =========================================================================
    // NHÔM (GHG-1-17) - Aluminum Export
    // =========================================================================
    
    public async Task<byte[]> ExportNhomDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildNhomQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateNhomExcel(erpData, year, month, locationCode);
    }

    private string BuildNhomQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string te008Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TE.TE008 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND TE.TE008 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TB.TB012 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND TB.TB012 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        return $@"
-- MOC: Lãnh/Trả
SELECT 
    MB.MB001 AS Ma_Vat_Tu,
    MB.MB002 AS Ten_Vat_Tu,
    TC.TC014 AS Ngay_Chung_Tu,
    TE.TE006 AS Don_Vi_Tinh,
    MC.MC002 AS Kho_Thuc_Hien,
    'MOC' AS Nguon,
    CASE 
        WHEN UPPER(TE.TE006) NOT LIKE '%KG%' THEN TE.TE021
        WHEN UPPER(TE.TE006) LIKE '%KG%' THEN TE.TE005
        ELSE 0
    END *
    CASE 
        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1
        ELSE 1
    END AS So_Luong
FROM VPIC1_NEW.dbo.MOCTE TE
LEFT JOIN VPIC1_NEW.dbo.MOCTC TC ON (TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002)
LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TE.TE004 = MB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TE.TE008 = MC.MC001)
WHERE TE.TE004 LIKE '%MT0[1-8]A%'
    AND TC.TC009 = 'Y'
    AND TC.TC014 >= '{startDate}' 
    AND TC.TC014 <= '{endDate}'
    AND MB.MB025 = 'P'
    AND MC.MC007 NOT LIKE '%NCC%'
    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
    {te008Condition}

UNION ALL

-- INV: Xuất/Nhập
SELECT 
    MB.MB001 AS Ma_Vat_Tu,
    MB.MB002 AS Ten_Vat_Tu,
    TA.TA014 AS Ngay_Chung_Tu,
    TB.TB008 AS Don_Vi_Tinh,
    MC.MC002 AS Kho_Thuc_Hien,
    'INV' AS Nguon,
    CASE 
        WHEN UPPER(TB.TB008) NOT LIKE '%KG%' THEN TB.TB022
        WHEN UPPER(TB.TB008) LIKE '%KG%' THEN TB.TB007
        ELSE 0
    END *
    CASE 
        WHEN MQ.MQ010 = '-1' THEN 1
        WHEN MQ.MQ010 = '1' THEN -1
        ELSE 0
    END AS So_Luong
FROM VPIC1_NEW.dbo.INVTB TB
LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
WHERE TB.TB004 LIKE '%MT0[1-8]A%'
    AND TA.TA006 = 'Y'
    AND TA.TA014 >= '{startDate}' 
    AND TA.TA014 <= '{endDate}'
    AND MB.MB025 = 'P'
    AND MC.MC007 NOT LIKE '%NCC%'
    AND MC.MC001 NOT LIKE '%LK%' AND MC.MC001 NOT LIKE '%TP%'
    {tb012Condition}
    AND MQ.MQ008 = '3'

ORDER BY Ngay_Chung_Tu, Ma_Vat_Tu, Kho_Thuc_Hien";
    }

    private byte[] GenerateNhomExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Nhôm");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:I1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Nhôm - Nguyên liệu sản xuất [GHG-1-17]";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:I2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:I3"].Merge = true;

            // ========== ROW 4-5: Headers ==========
            ws.Cells[4, 1].Value = "Mã vật tư";
            ws.Cells[4, 2].Value = "Tên vật tư";
            ws.Cells[4, 3].Value = "Ngày CT";
            ws.Cells[4, 4].Value = "ĐVT";
            ws.Cells[4, 5].Value = "Kho thực hiện";
            ws.Cells[4, 6].Value = "Nguồn";
            ws.Cells[4, 7].Value = "Lượng sử dụng\n(kg)";
            ws.Cells[4, 8].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 9].Value = "Lượng phát thải\n(tấn CO2)";

            for (int col = 1; col <= 9; col++)
            {
                ws.Cells[4, col, 5, col].Merge = true;
            }

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 5, 9];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color specific headers
            ws.Cells[4, 8].Style.Font.Color.SetColor(System.Drawing.Color.Red);

            ws.Row(4).Height = 30;
            ws.Row(5).Height = 25;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.Nhom.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 6;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                ws.Cells[row, 1].Value = dataRow["Ma_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 2].Value = dataRow["Ten_Vat_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 3].Value = dataRow["Ngay_Chung_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 4].Value = dataRow["Don_Vi_Tinh"]?.ToString()?.Trim();
                ws.Cells[row, 5].Value = dataRow["Kho_Thuc_Hien"]?.ToString()?.Trim();
                ws.Cells[row, 6].Value = dataRow["Nguon"]?.ToString()?.Trim(); // MOC or INV

                decimal quantityKG = Convert.ToDecimal(dataRow["So_Luong"] ?? 0);

                // (7) Lượng sử dụng (KG)
                ws.Cells[row, 7].Value = (double)quantityKG;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 7].Style.Font.Bold = true;

                // (8) Hệ số phát thải
                ws.Cells[row, 8].Value = (double)efCO2;
                ws.Cells[row, 8].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 8].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 8].Style.Font.Color.SetColor(System.Drawing.Color.Red);

                // (9) Lượng phát thải (tấn CO2) = Lượng sử dụng (kg) / 1000 * EF_CO2
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 9].Value = (double)co2Emission;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 9];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 6].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 7].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 7].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 9].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 9].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 9].Style.Font.Bold = true;
            ws.Cells[totalRow, 9].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 9].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 9];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã
            ws.Column(2).Width = 35;    // Tên
            ws.Column(3).Width = 12;    // Ngày CT
            ws.Column(4).Width = 8;     // ĐVT
            ws.Column(5).Width = 10;    // Kho
            ws.Column(6).Width = 10;    // Nguồn
            ws.Column(7).Width = 16;    // Lượng sử dụng
            ws.Column(8).Width = 18;    // Hệ số
            ws.Column(9).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // =========================================================================
    // THÉP KHÁC (GHG-1-16B) - EXPORT DETAIL
    // =========================================================================
    
    public async Task<byte[]> ExportThepKhacDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildThepKhacQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateThepKhacExcel(erpData, year, month, locationCode);
    }

    private string BuildThepKhacQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TB012 NOT IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')"
            : "AND TB012 IN ('TH08-D','TH08','NVLSX MX6','NVLPT06','NLSON6','NLS06','NLLAP2','NLKH06','NLHAN6','NLDAP6','NL06','NGBT06','NG06','KSON06','KM06','KLAP2','KHAN06','KDAP06','KBTSON06','KBTLAP2','KBTHAN06','KBTDAP06','GCNX6','BTNLS06','BTNL06','BTLAP X6','BTGCNX6')";

        return $@"
SELECT 
    TB.TB004 AS Ma_NVL,
    MB.MB002 AS Ten_NVL,
    TA.TA014 AS Ngay_Chung_Tu,
    TB.TB008 AS Don_Vi_Tinh,
    TB.TB012 AS Ma_Kho,
    CASE 
        WHEN UPPER(TB008) NOT LIKE '%KG%' THEN ISNULL(TB022, 0)
        WHEN UPPER(TB008) LIKE '%KG%' THEN ISNULL(TB007, 0)
        ELSE 0
    END AS So_Luong
FROM VPIC1_NEW.dbo.INVTB TB
LEFT JOIN VPIC1_NEW.dbo.INVTA TA ON (TB.TB001 = TA.TA001 AND TB.TB002 = TA.TA002)
LEFT JOIN VPIC1_NEW.dbo.INVMB MB ON (TB.TB004 = MB.MB001)
LEFT JOIN VPIC1_NEW.dbo.CMSMC MC ON (TB.TB012 = MC.MC001)
LEFT JOIN VPIC1_NEW.dbo.CMSMQ MQ ON (TA.TA001 = MQ.MQ001)
WHERE TB004 LIKE '%MA01IR%'
    AND TA006 = 'Y'
    AND TA014 >= '{startDate}' 
    AND TA014 <= '{endDate}'
    AND MB025 = 'P'
    AND MC007 NOT LIKE '%NCC%'
    AND (MC001 NOT LIKE '%LK%' AND MC001 NOT LIKE '%TP%')
    {tb012Condition}
    AND MQ008 = '3'
ORDER BY Ngay_Chung_Tu, Ma_NVL";
    }

    private byte[] GenerateThepKhacExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Thép khác");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:H1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Thép dùng làm tư liệu sản xuất (không dùng cho sản kiện/sản phẩm)";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:H2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:H3"].Merge = true;

            // ========== ROW 4: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "Tên NVL";
            ws.Cells[4, 3].Value = "ĐV";
            ws.Cells[4, 4].Value = "Kho";
            ws.Cells[4, 5].Value = "Ngày CT";
            ws.Cells[4, 6].Value = "SL thực lãnh\n(kg)";
            ws.Cells[4, 7].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 8].Value = "Lượng phát thải\n(tấn CO2)";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 4, 8];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color emission factor header
            ws.Cells[4, 7].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[4, 7].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            ws.Row(4).Height = 30;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.ThepKhac.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 5;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                // (1) Mã NVL
                ws.Cells[row, 1].Value = dataRow["Ma_NVL"]?.ToString()?.Trim();
                
                // (2) Tên NVL
                ws.Cells[row, 2].Value = dataRow["Ten_NVL"]?.ToString()?.Trim();
                
                // (3) ĐV (Đơn vị tính)
                ws.Cells[row, 3].Value = dataRow["Don_Vi_Tinh"]?.ToString()?.Trim();
                ws.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                
                // (4) Kho
                ws.Cells[row, 4].Value = dataRow["Ma_Kho"]?.ToString()?.Trim();
                ws.Cells[row, 4].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                
                // (5) Ngày CT
                ws.Cells[row, 5].Value = dataRow["Ngay_Chung_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 5].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (6) SL thực lãnh (KG)
                decimal quantityKG = Convert.ToDecimal(dataRow["So_Luong"] ?? 0);
                ws.Cells[row, 6].Value = (double)quantityKG;
                ws.Cells[row, 6].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 6].Style.Font.Bold = true;

                // (7) Hệ số phát thải
                ws.Cells[row, 7].Value = (double)efCO2;
                ws.Cells[row, 7].Style.Numberformat.Format = "0.00";
                ws.Cells[row, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 7].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                ws.Cells[row, 7].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

                // (8) Lượng phát thải (tấn CO2) = SL thực lãnh (kg) / 1000 * EF_CO2
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 8].Value = (double)co2Emission;
                ws.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 8];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 5].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 6].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 6].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 6].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 8].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 8].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 8].Style.Font.Bold = true;
            ws.Cells[totalRow, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 8];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 35;    // Tên NVL
            ws.Column(3).Width = 8;     // ĐV
            ws.Column(4).Width = 10;    // Kho
            ws.Column(5).Width = 12;    // Ngày CT
            ws.Column(6).Width = 16;    // SL thực lãnh
            ws.Column(7).Width = 18;    // Hệ số
            ws.Column(8).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }

    // =========================================================================
    // THÉP NVL (GHG-1-16A) - EXPORT DETAIL
    // =========================================================================
    
    public async Task<byte[]> ExportThepNVLDetailAsync(int year, int month, int locationId)
    {
        string locationCode = locationId == EmissionConstants.LocationIds.KhaiQuang ? "KQ" : "BT";
        string sql = BuildThepNVLQuery(year, month, locationId);
        var erpData = await FetchERPDataAsync(sql);
        return GenerateThepNVLExcel(erpData, year, month, locationCode);
    }

    private string BuildThepNVLQuery(int year, int month, int locationId)
    {
        string startDate = $"{year:D4}{month:D2}01";
        int daysInMonth = DateTime.DaysInMonth(year, month);
        string endDate = $"{year:D4}{month:D2}{daysInMonth:D2}";

        // Location-based warehouse filtering
        string te008Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TE.TE008 NOT IN (SELECT Kho FROM WarehouseList)"
            : "AND TE.TE008 IN (SELECT Kho FROM WarehouseList)";

        string tb012Condition = locationId == EmissionConstants.LocationIds.KhaiQuang
            ? "AND TB.TB012 NOT IN (SELECT Kho FROM WarehouseList)"
            : "AND TB.TB012 IN (SELECT Kho FROM WarehouseList)";

        return $@"
WITH WarehouseList AS (
    SELECT Kho
    FROM (VALUES
        ('TH08-D'),('TH08'),('NVLSX MX6'),('NVLPT06'),('NLSON6'),('NLS06'),
        ('NLLAP2'),('NLKH06'),('NLHAN6'),('NLDAP6'),('NL06'),('NGBT06'),
        ('NG06'),('KSON06'),('KM06'),('KLAP2'),('KHAN06'),('KDAP06'),
        ('KBTSON06'),('KBTLAP2'),('KBTHAN06'),('KBTDAP06'),('GCNX6'),
        ('BTNLS06'),('BTNL06'),('BTLAP X6'),('BTGCNX6')
    ) v(Kho)
)
-- 🔹 MOC (lãnh & trả NVL sản xuất)
SELECT 
    MB.MB001 AS Ma_NVL,
    MB.MB002 AS Ten_NVL,
    TC.TC014 AS Ngay_Chung_Tu,
    TE.TE006 AS Don_Vi_Tinh,
    MC.MC002 AS Ten_Kho,
    'MOC' AS Nguon,
    CASE
        WHEN UPPER(TE.TE006) LIKE '%KG%' THEN ISNULL(TE.TE005, 0)
        ELSE ISNULL(TE.TE021, 0)
    END *
    CASE 
        WHEN TC.TC001 LIKE '54%' OR TC.TC001 LIKE '55%' THEN 1
        WHEN TC.TC001 LIKE '56%' OR TC.TC001 LIKE '57%' THEN -1
        ELSE 0
    END AS So_Luong
FROM VPIC1_NEW.dbo.MOCTE TE
JOIN VPIC1_NEW.dbo.MOCTC TC ON TC.TC001 = TE.TE001 AND TC.TC002 = TE.TE002
JOIN VPIC1_NEW.dbo.INVMB MB ON MB.MB001 = TE.TE004
JOIN VPIC1_NEW.dbo.CMSMC MC ON MC.MC001 = TE.TE008
WHERE TC.TC009 = 'Y'
    AND TC.TC014 >= '{startDate}'
    AND TC.TC014 <= '{endDate}'
    AND MB.MB025 = 'P'
    AND MC.MC007 NOT LIKE '%NCC%'
    AND TE.TE004 LIKE '%MT0[1-7]S%'
    {te008Condition}

UNION ALL

-- 🔹 INV (xuất / nhập kho)
SELECT 
    MB.MB001 AS Ma_NVL,
    MB.MB002 AS Ten_NVL,
    TA.TA014 AS Ngay_Chung_Tu,
    TB.TB008 AS Don_Vi_Tinh,
    MC.MC002 AS Ten_Kho,
    'INV' AS Nguon,
    CASE
        WHEN UPPER(TB.TB008) LIKE '%KG%' THEN ISNULL(TB.TB007, 0)
        ELSE ISNULL(TB.TB022, 0)
    END *
    CASE 
        WHEN MQ.MQ010 = '-1' THEN 1   -- xuất
        WHEN MQ.MQ010 = '1' THEN -1   -- nhập (trả)
        ELSE 0
    END AS So_Luong
FROM VPIC1_NEW.dbo.INVTB TB
JOIN VPIC1_NEW.dbo.INVTA TA ON TA.TA001 = TB.TB001 AND TA.TA002 = TB.TB002
JOIN VPIC1_NEW.dbo.INVMB MB ON MB.MB001 = TB.TB004
JOIN VPIC1_NEW.dbo.CMSMC MC ON MC.MC001 = TB.TB012
JOIN VPIC1_NEW.dbo.CMSMQ MQ ON MQ.MQ001 = TA.TA001
WHERE TA.TA006 = 'Y'
    AND TA.TA014 >= '{startDate}'
    AND TA.TA014 <= '{endDate}'
    AND MQ.MQ008 = '3'
    AND MQ.MQ010 IN ('-1', '1')
    AND MB.MB025 = 'P'
    AND MC.MC007 NOT LIKE '%NCC%'
    AND TB.TB004 LIKE '%MT0[1-7]S%'
    {tb012Condition}

ORDER BY Ngay_Chung_Tu, Ma_NVL";
    }

    private byte[] GenerateThepNVLExcel(DataTable erpData, int year, int month, string locationCode)
    {
        ExcelPackage.License.SetNonCommercialPersonal("GHGEmissions");

        using (var package = new ExcelPackage())
        {
            var ws = package.Workbook.Worksheets.Add("Chi tiết Thép NVL");

            // ========== ROW 1: Title ==========
            ws.Cells[1, 1].Value = "Nhóm 3: Phát thải và loại bỏ KNK gián tiếp";
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells["A1:I1"].Merge = true;
            
            // ========== ROW 2: Category label ==========
            ws.Cells[2, 1].Value = "Loại nguyên liệu: Thép nguyên liệu dùng cho sản xuất linh kiện/sản phẩm";
            ws.Cells[2, 1].Style.Font.Bold = true;
            ws.Cells["A2:I2"].Merge = true;

            // ========== ROW 3: Sub-label ==========
            ws.Cells[3, 1].Value = "Loại KNK: CO2";
            ws.Cells[3, 1].Style.Font.Bold = true;
            ws.Cells["A3:I3"].Merge = true;

            // ========== ROW 4: Headers ==========
            ws.Cells[4, 1].Value = "Mã NVL";
            ws.Cells[4, 2].Value = "Tên NVL";
            ws.Cells[4, 3].Value = "Ngày CT";
            ws.Cells[4, 4].Value = "ĐV";
            ws.Cells[4, 5].Value = "Kho";
            ws.Cells[4, 6].Value = "Nguồn";
            ws.Cells[4, 7].Value = "Lượng sử dụng\n(kg)";
            ws.Cells[4, 8].Value = "Hệ số phát thải\n(tấn CO2/tấn NL)";
            ws.Cells[4, 9].Value = "Lượng phát thải\n(tấn CO2)";

            // ========== STYLE HEADERS ==========
            var headerRange = ws.Cells[4, 1, 4, 9];
            headerRange.Style.Font.Bold = true;
            headerRange.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
            headerRange.Style.VerticalAlignment = OfficeOpenXml.Style.ExcelVerticalAlignment.Center;
            headerRange.Style.WrapText = true;
            headerRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            headerRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // Color emission factor header
            ws.Cells[4, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[4, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

            ws.Row(4).Height = 30;

            // ========== EMISSION FACTOR ==========
            decimal efCO2 = EmissionConstants.EmissionFactors.ThepNVL.EF_CO2;

            // ========== DATA ROWS ==========
            int dataStartRow = 5;
            int row = dataStartRow;
            decimal grandTotalKG = 0;
            decimal grandTotalCO2 = 0;

            foreach (DataRow dataRow in erpData.Rows)
            {
                // (1) Mã NVL
                ws.Cells[row, 1].Value = dataRow["Ma_NVL"]?.ToString()?.Trim();
                
                // (2) Tên NVL
                ws.Cells[row, 2].Value = dataRow["Ten_NVL"]?.ToString()?.Trim();
                
                // (3) Ngày CT
                ws.Cells[row, 3].Value = dataRow["Ngay_Chung_Tu"]?.ToString()?.Trim();
                ws.Cells[row, 3].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                
                // (4) ĐV (Đơn vị tính)
                ws.Cells[row, 4].Value = dataRow["Don_Vi_Tinh"]?.ToString()?.Trim();
                ws.Cells[row, 4].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                
                // (5) Kho
                ws.Cells[row, 5].Value = dataRow["Ten_Kho"]?.ToString()?.Trim();
                
                // (6) Nguồn (MOC/INV)
                ws.Cells[row, 6].Value = dataRow["Nguon"]?.ToString()?.Trim();
                ws.Cells[row, 6].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // (7) Lượng sử dụng (KG)
                decimal quantityKG = Convert.ToDecimal(dataRow["So_Luong"] ?? 0);
                ws.Cells[row, 7].Value = (double)quantityKG;
                ws.Cells[row, 7].Style.Numberformat.Format = "#,##0.00";
                ws.Cells[row, 7].Style.Font.Bold = true;

                // (8) Hệ số phát thải
                ws.Cells[row, 8].Value = (double)efCO2;
                ws.Cells[row, 8].Style.Numberformat.Format = "0.000";
                ws.Cells[row, 8].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                ws.Cells[row, 8].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                ws.Cells[row, 8].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.Yellow);

                // (9) Lượng phát thải (tấn CO2) = Lượng sử dụng (kg) / 1000 * EF_CO2
                decimal co2Emission = quantityKG * efCO2 / 1000m;
                ws.Cells[row, 9].Value = (double)co2Emission;
                ws.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";

                grandTotalKG += quantityKG;
                grandTotalCO2 += co2Emission;

                // Data row borders
                var dataRowRange = ws.Cells[row, 1, row, 9];
                dataRowRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                dataRowRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

                row++;
            }

            // ========== TOTAL ROW ==========
            int totalRow = row;
            ws.Cells[totalRow, 1].Value = "TỔNG CỘNG";
            ws.Cells[totalRow, 1, totalRow, 6].Merge = true;
            ws.Cells[totalRow, 1].Style.Font.Bold = true;
            ws.Cells[totalRow, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

            ws.Cells[totalRow, 7].Value = (double)grandTotalKG;
            ws.Cells[totalRow, 7].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 7].Style.Font.Bold = true;
            
            ws.Cells[totalRow, 9].Value = (double)grandTotalCO2;
            ws.Cells[totalRow, 9].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[totalRow, 9].Style.Font.Bold = true;
            ws.Cells[totalRow, 9].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
            ws.Cells[totalRow, 9].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);

            // Total row borders
            var totalRange = ws.Cells[totalRow, 1, totalRow, 9];
            totalRange.Style.Border.Top.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Medium;
            totalRange.Style.Border.Left.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
            totalRange.Style.Border.Right.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;

            // ========== COLUMN WIDTHS ==========
            ws.Column(1).Width = 14;    // Mã NVL
            ws.Column(2).Width = 35;    // Tên NVL
            ws.Column(3).Width = 12;    // Ngày CT
            ws.Column(4).Width = 8;     // ĐV
            ws.Column(5).Width = 20;    // Kho
            ws.Column(6).Width = 10;    // Nguồn
            ws.Column(7).Width = 16;    // Lượng sử dụng
            ws.Column(8).Width = 18;    // Hệ số
            ws.Column(9).Width = 18;    // Lượng phát thải

            return package.GetAsByteArray();
        }
    }
}



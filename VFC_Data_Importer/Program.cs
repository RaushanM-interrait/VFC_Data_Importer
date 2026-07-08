using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
using VFC_Data_Importer.Helpers;
using VFC_Data_Importer.Helpers.VFC_Data_Importer.Helpers;
using VFC_Data_Importer.Mapping;
using VFC_Data_Importer.Services;
using VFCDataImporter.Helpers;
using VFC_Data_Importer.Models;
using VFCDataImporter.Services;

namespace VFC_Data_Importer
{
    class Program
    {
        private const int BatchSize = 50000;

        static void Main(string[] args)
        {
            try
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                string logsPath = ConfigHelper.GetLogsPath();
                Directory.CreateDirectory(logsPath);

                var logService = new LogService(logsPath);
                var excelService = new ExcelReaderService(logService);
                var mappingService = new MappingService();

                string inputFolder = ConfigurationManager.AppSettings["InputFolderPath"];
                string mappingPath = ConfigHelper.GetMappingFilePath();

                if (!Directory.Exists(inputFolder))
                {
                    throw new DirectoryNotFoundException($"Input folder not found: {inputFolder}");
                }

                var inputFiles = Directory.EnumerateFiles(inputFolder)
                    .Where(IsSupportedImportFile)
                    .OrderBy(file => file)
                    .ToList();

                if (inputFiles.Count == 0)
                {
                    throw new FileNotFoundException($"No supported input files found in folder: {inputFolder}");
                }

                var db = new DbHelper(ConfigHelper.GetOracleConnectionString());
                var insertService = new OracleInsertService(db, logService);

                using (var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(
                    ConfigHelper.GetOracleConnectionString()))
                {
                    conn.Open();
                    Console.WriteLine("Oracle Connected Successfully");
                }

                for (int fileIndex = 0; fileIndex < inputFiles.Count; fileIndex++)
                {
                    string file = inputFiles[fileIndex];
                    Console.WriteLine($"Processing file {fileIndex + 1}/{inputFiles.Count}: {Path.GetFileName(file)}");
                    ProcessFile(file, excelService, mappingService, insertService, mappingPath);
                }
                stopwatch.Stop();
                TimeSpan elapsed = stopwatch.Elapsed;
                Console.WriteLine($"Process Completed in: {elapsed.Hours:D2}h:{elapsed.Minutes:D2}m:{elapsed.Seconds:D2}s");
                Console.WriteLine("DONE");
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERROR : " + ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            Console.ReadLine();
        }

        private static bool IsSupportedImportFile(string filePath)
        {
            string extension = Path.GetExtension(filePath);
            return extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)
                || extension.Equals(".csv", StringComparison.OrdinalIgnoreCase);
        }

        private static void ProcessFile(
            string filePath,
            ExcelReaderService excelService,
            MappingService mappingService,
            OracleInsertService insertService,
            string mappingPath)
        {
            var mappings = mappingService.LoadMapping(mappingPath);
            var sheet = excelService.GetWorksheet(filePath);

            int rows = sheet.Dimension.End.Row;
            Console.WriteLine($"Total Excel Rows : {rows - 1:N0}");

            var columnIndexMap = new Dictionary<string, int>();

            foreach (var map in mappings)
            {
                if (!string.IsNullOrWhiteSpace(map.excelColumnName)
                    && !columnIndexMap.ContainsKey(map.excelColumnName))
                {
                    columnIndexMap[map.excelColumnName] =
                        excelService.GetColumnIndex(sheet, map.excelColumnName);
                }
            }

            var propertyMap = new Dictionary<string, PropertyInfo>();

            foreach (var map in mappings)
            {
                if (!propertyMap.ContainsKey(map.modelPropertyName))
                {
                    PropertyInfo prop = typeof(ExtSapSlsOrd).GetProperty(map.modelPropertyName);

                    if (prop != null)
                    {
                        propertyMap[map.modelPropertyName] = prop;
                    }
                }
            }

            var batch = new List<ExtSapSlsOrd>(BatchSize);

            for (int row = 2; row <= rows; row++)
            {
                var model = new ExtSapSlsOrd();

                for (int mapIndex = 0; mapIndex < mappings.Count; mapIndex++)
                {
                    var map = mappings[mapIndex];
                    string excelValue = string.Empty;

                    if (!string.IsNullOrWhiteSpace(map.excelColumnName))
                    {
                        int col = columnIndexMap[map.excelColumnName];

                        if (map.dataType?.ToLower() == "date")
                        {
                            excelValue = sheet.Cells[row, col].Text;
                        }
                        else
                        {
                            excelValue = sheet.Cells[row, col].Value?.ToString() ?? string.Empty;
                        }
                    }

                    object value = mappingService.GetValue(map, excelValue, row, mapIndex);

                    if (propertyMap.TryGetValue(map.modelPropertyName, out PropertyInfo prop))
                    {
                        prop.SetValue(model, value, null);
                    }

                    if (map.modelPropertyName == "VKORG" && value != null)
                    {
                        string brandValue = value.ToString() == "1505" ? "KPUSWD" : value.ToString() == "1510" ? "KPCAWD" : null;
                        if (brandValue != null)
                        {
                            PropertyInfo brandProp = typeof(ExtSapSlsOrd).GetProperty("BRAND");
                            if (brandProp != null)
                            {
                                brandProp.SetValue(model, brandValue, null);
                            }
                        }
                    }
                }

                batch.Add(model);

                if (batch.Count >= BatchSize)
                {
                    insertService.InsertRecordsBatch(batch);
                    Console.WriteLine($"Processed Rows : {row - 1:N0}");
                    batch.Clear();
                }
            }

            if (batch.Count > 0)
            {
                insertService.InsertRecordsBatch(batch);
            }

            Console.WriteLine($"Total Rows Processed : {rows - 1:N0}");
        }
    }
}
using OfficeOpenXml;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VFC_Data_Importer.Models;
using VFCDataImporter.Services;

namespace VFC_Data_Importer.Services
{
    public class ExcelReaderService
    {
        private readonly LogService _logService;

        public ExcelReaderService(LogService logService)
        {
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
        }

        public ExcelWorksheet GetWorksheet(string filePath)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException(filePath);

            var package = new ExcelPackage(new FileInfo(filePath));
            return package.Workbook.Worksheets[0];
        }

        public int GetColumnIndex(ExcelWorksheet sheet, string columnName)
        {
            for (int col = 1; col <= sheet.Dimension.End.Column; col++)
            {
                if (sheet.Cells[1, col].Text.Trim() == columnName)
                    return col;
            }

            throw new Exception("Column not found: " + columnName);
        }

        public string GetCellValue(ExcelWorksheet sheet, int row, int col)
        {
            return sheet.Cells[row, col].Text?.Trim();
        }

        public string GetInputFile(string folder)
        {
            if (!Directory.Exists(folder))
                throw new Exception("Input folder not found: " + folder);

            return Directory.GetFiles(folder)
                .FirstOrDefault(f =>
                    f.EndsWith(".xlsx") ||
                    f.EndsWith(".xls") ||
                    f.EndsWith(".csv"));
        }
        //public string GetInputFile(string folder)
        //{
        //    if (!Directory.Exists(folder))
        //        throw new DirectoryNotFoundException($"Input folder not found: {folder}");

        //    foreach (var file in Directory.EnumerateFiles(folder))
        //    {
        //        string extension = Path.GetExtension(file);

        //        if (extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
        //            extension.Equals(".xls", StringComparison.OrdinalIgnoreCase) ||
        //            extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
        //        {
        //            return file;
        //        }
        //    }

        //    return null;
        //}
    }
}

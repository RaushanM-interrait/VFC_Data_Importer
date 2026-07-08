using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using VFC_Data_Importer.Models;

namespace VFC_Data_Importer.Mapping
{
    public class MappingService
    {
        private long _nextAutoIncrementValue = 1000001L;
        public List<MappingModel> LoadMapping(string path)
        {
            var json = File.ReadAllText(path);
            var root = JsonConvert.DeserializeObject<MappingRoot>(json);
            return root.mappings;
        }
        public object GetValue(MappingModel mapping, string excelValue, int rowNumber, int mappingIndex)
        {
            // Auto-increment for the first mapping when excelColumnName is empty
            // Format: 1000001, 1000002, etc. (1000000 + rowNumber - 1)
            if (mappingIndex == 0 && string.IsNullOrWhiteSpace(mapping.excelColumnName))
            {
                long generatedValue = _nextAutoIncrementValue;
                _nextAutoIncrementValue++;
                return generatedValue.ToString();
            }

            // For other mappings, if excelColumnName is empty, use hardcodedValue
            if (string.IsNullOrWhiteSpace(mapping.excelColumnName))
            {
                excelValue = mapping.hardcodedValue ?? string.Empty;
            }
            if (string.IsNullOrWhiteSpace(mapping.excelColumnName))
            {
                excelValue = mapping.hardcodedValue ?? string.Empty;
            }

            // Apply data type conversion and formatting rules
            return ConvertValue(excelValue, mapping.dataType, mapping);
        }

        private object ConvertValue(string value, string dataType, MappingModel mapping = null)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            // Apply substring extraction based on Startpos and EndPos
            if (mapping != null && dataType.ToLower() == "char")
            {
                // Priority 1: Use Startpos and EndPos if provided
                if (!string.IsNullOrWhiteSpace(mapping.Startpos) && !string.IsNullOrWhiteSpace(mapping.EndPos))
                {
                    if (int.TryParse(mapping.Startpos, out int startPos) && int.TryParse(mapping.EndPos, out int endPos))
                    {
                        // Startpos and EndPos are 1-based, so adjust for 0-based substring
                        int length = endPos - startPos + 1;
                        if (startPos > 0 && length > 0 && startPos - 1 < value.Length)
                        {
                            int actualLength = Math.Min(length, value.Length - (startPos - 1));
                            value = value.Substring(startPos - 1, actualLength);
                        }
                    }
                }

            }
            value = mapping?.modelPropertyName == "J_3ASIZE" ? value.TrimStart('0') : value;

            try
            {
                switch (dataType.ToLower())
                {
                    case "number":
                    case "decimal":
                        decimal d;
                        return decimal.TryParse(value, out d) ? (object)d : null;

                    case "int":
                        int i;
                        return int.TryParse(value, out i) ? (object)i : null;

                    case "date":
                        if (string.IsNullOrWhiteSpace(value))
                            return null;

                        DateTime dt;

                        if (DateTime.TryParse(value, out dt))
                            return dt;

                        double oaDate;
                        if (double.TryParse(value, out oaDate))
                            return DateTime.FromOADate(oaDate);

                        return null;


                    case "char":
                    case "string":
                        return value;

                    default:
                        return value;
                }
            }
            catch
            {
                return null;
            }
        }
    }

    public class MappingRoot
    {
        public List<MappingModel> mappings { get; set; }
    }


}

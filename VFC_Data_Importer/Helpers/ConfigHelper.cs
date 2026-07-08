using System;
using System.Configuration;

namespace VFC_Data_Importer.Helpers
{
    /// <summary>
    /// Helper class to read configuration values from App.config.
    /// Provides centralized access to application settings and connection strings.
    /// </summary>
    using System;
    using System.Configuration;
    using System.IO;

    namespace VFC_Data_Importer.Helpers
    {
        public static class ConfigHelper
        {
            /// <summary>
            /// Oracle Connection String
            /// </summary>
            public static string GetOracleConnectionString()
            {
                var connectionString =
                    ConfigurationManager.ConnectionStrings["OracleConnection"]?.ConnectionString
                    ?? ConfigurationManager.AppSettings["OracleConnectionString"];

                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new ConfigurationErrorsException(
                        "Oracle connection string is not configured in App.config");

                return connectionString;
            }

            /// <summary>
            /// Input folder path
            /// </summary>
            public static string GetInputFilesPath()
            {
                return GetFullPath(GetAppSettingOrDefault("InputFilesPath", "InputFiles"));
            }

            /// <summary>
            /// Archive folder path
            /// </summary>
            public static string GetArchivePath()
            {
                return GetFullPath(GetAppSettingOrDefault("ArchivePath", "Archive"));
            }

            /// <summary>
            /// Logs folder path
            /// </summary>
            public static string GetLogsPath()
            {
                return GetFullPath(GetAppSettingOrDefault("LogsPath", "Logs"));
            }

            /// <summary>
            /// Mapping JSON file path
            /// </summary>
            public static string GetMappingFilePath()
            {
                return GetFullPath(
                    GetAppSettingOrDefault("MappingFilePath", @"Mapping\ColumnMapping.json"));
            }

            /// <summary>
            /// Excel file extension
            /// </summary>
            public static string GetExcelFileExtension()
            {
                return GetAppSettingOrDefault("ExcelFileExtension", ".xlsx");
            }

            /// <summary>
            /// Batch size for DB insert
            /// </summary>
            public static int GetBatchSize()
            {
                string batchSizeStr = GetAppSettingOrDefault("BatchSize", "100");

                if (int.TryParse(batchSizeStr, out int batchSize))
                    return batchSize;

                return 100;
            }

            /// <summary>
            /// Enable/Disable logging
            /// </summary>
            public static bool IsLoggingEnabled()
            {
                string loggingStr = GetAppSettingOrDefault("EnableLogging", "true");
                return loggingStr.Equals("true", StringComparison.OrdinalIgnoreCase);
            }

            /// <summary>
            /// Get AppSettings value or default
            /// </summary>
            public static string GetAppSettingOrDefault(string key, string defaultValue)
            {
                var value = ConfigurationManager.AppSettings[key];
                return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
            }

            /// <summary>
            /// Required config value
            /// </summary>
            public static string GetAppSettingRequired(string key)
            {
                var value = ConfigurationManager.AppSettings[key];

                if (string.IsNullOrWhiteSpace(value))
                    throw new ConfigurationErrorsException(
                        $"Required configuration key '{key}' is missing in App.config");

                return value;
            }

            /// <summary>
            /// Convert relative path to absolute path
            /// VERY IMPORTANT for your "file not found" issue
            /// </summary>
            private static string GetFullPath(string path)
            {
                if (string.IsNullOrWhiteSpace(path))
                    return path;

                // already absolute path
                if (Path.IsPathRooted(path))
                    return path;

                // convert relative → bin\Debug\...
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, path);
            }
        }
    }
}

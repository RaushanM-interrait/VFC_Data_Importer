using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace VFCDataImporter.Services
{
    /// <summary>
    /// Service for logging application activities, errors, and processing results.
    /// Writes logs to files in the Logs directory with timestamp-based file naming.
    /// </summary>
    public class LogService
    {
        private readonly string _logsPath;
        private readonly object _lockObject = new object();

        /// <summary>
        /// Log level enumeration.
        /// </summary>
        public enum LogLevel
        {
            Info,
            Warning,
            Error,
            Success
        }

        /// <summary>
        /// Initializes a new instance of LogService.
        /// </summary>
        /// <param name="logsPath">Path to the directory where logs will be stored.</param>
        /// <exception cref="ArgumentNullException">Thrown when logsPath is null or empty.</exception>
        public LogService(string logsPath)
        {
            if (string.IsNullOrWhiteSpace(logsPath))
                throw new ArgumentNullException(nameof(logsPath), "Logs path cannot be null or empty");

            _logsPath = logsPath;
            EnsureLogsDirectoryExists();
        }

        /// <summary>
        /// Logs an informational message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        public void LogInfo(string message)
        {
            Log(LogLevel.Info, message);
        }

        /// <summary>
        /// Logs a warning message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        public void LogWarning(string message)
        {
            Log(LogLevel.Warning, message);
        }

        /// <summary>
        /// Logs an error message with optional exception details.
        /// </summary>
        /// <param name="message">The message to log.</param>
        /// <param name="exception">Optional exception object for detailed error information.</param>
        public void LogError(string message, Exception exception = null)
        {
            var fullMessage = message;
            if (exception != null)
            {
                fullMessage += Environment.NewLine + $"Exception: {exception.GetType().Name}" +
                               Environment.NewLine + $"Message: {exception.Message}" +
                               Environment.NewLine + $"StackTrace: {exception.StackTrace}";
            }
            Log(LogLevel.Error, fullMessage);
        }

        /// <summary>
        /// Logs a success message.
        /// </summary>
        /// <param name="message">The message to log.</param>
        public void LogSuccess(string message)
        {
            Log(LogLevel.Success, message);
        }

        /// <summary>
        /// Logs file processing information.
        /// </summary>
        /// <param name="fileName">Name of the file being processed.</param>
        /// <param name="totalRecords">Total records in the file.</param>
        /// <param name="successfulRecords">Number of successfully processed records.</param>
        /// <param name="failedRecords">Number of failed records.</param>
        public void LogFileProcessingResult(string fileName, int totalRecords, int successfulRecords, int failedRecords)
        {
            var message = $"File: {fileName} | Total Records: {totalRecords} | Successful: {successfulRecords} | Failed: {failedRecords}";
            LogSuccess(message);
        }

        /// <summary>
        /// Logs database insertion result.
        /// </summary>
        /// <param name="recordsInserted">Number of records inserted.</param>
        /// <param name="insertDurationMs">Duration of insertion in milliseconds.</param>
        public void LogDatabaseInsertResult(int recordsInserted, long insertDurationMs)
        {
            var message = $"Database Insert Completed | Records Inserted: {recordsInserted} | Duration: {insertDurationMs}ms";
            LogSuccess(message);
        }

        /// <summary>
        /// Logs file archival information.
        /// </summary>
        /// <param name="originalPath">Original file path.</param>
        /// <param name="archivePath">Archive file path.</param>
        public void LogFileArchived(string originalPath, string archivePath)
        {
            var message = $"File Archived | From: {originalPath} | To: {archivePath}";
            LogSuccess(message);
        }

        /// <summary>
        /// Logs validation errors for a record.
        /// </summary>
        /// <param name="rowNumber">Excel row number of the record.</param>
        /// <param name="validationErrors">Validation error message.</param>
        public void LogValidationError(int rowNumber, string validationErrors)
        {
            var message = $"Validation Error at Row {rowNumber}: {validationErrors}";
            LogWarning(message);
        }

        /// <summary>
        /// Logs processing summary at the end of the operation.
        /// </summary>
        /// <param name="totalFilesProcessed">Total number of files processed.</param>
        /// <param name="totalRecordsProcessed">Total number of records processed.</param>
        /// <param name="totalRecordsInserted">Total number of records inserted into database.</param>
        /// <param name="totalErrors">Total number of errors encountered.</param>
        /// <param name="totalDurationSeconds">Total processing duration in seconds.</param>
        public void LogProcessingSummary(int totalFilesProcessed, int totalRecordsProcessed, int totalRecordsInserted, int totalErrors, double totalDurationSeconds)
        {
            var separator = new string('=', 80);
            var summary = $"{separator}{Environment.NewLine}" +
                         $"PROCESSING SUMMARY{Environment.NewLine}" +
                         $"{separator}{Environment.NewLine}" +
                         $"Total Files Processed: {totalFilesProcessed}{Environment.NewLine}" +
                         $"Total Records Processed: {totalRecordsProcessed}{Environment.NewLine}" +
                         $"Total Records Inserted: {totalRecordsInserted}{Environment.NewLine}" +
                         $"Total Errors: {totalErrors}{Environment.NewLine}" +
                         $"Total Duration: {totalDurationSeconds:F2} seconds{Environment.NewLine}" +
                         $"{separator}";
            LogSuccess(summary);
        }

        /// <summary>
        /// Logs a generic message with specified log level.
        /// </summary>
        /// <param name="level">The log level.</param>
        /// <param name="message">The message to log.</param>
        private void Log(LogLevel level, string message)
        {
            lock (_lockObject)
            {
                try
                {
                    var logFileName = Path.Combine(_logsPath, $"VFCDataImporter_{DateTime.Now:yyyy-MM-dd}.log");
                    var logEntry = FormatLogEntry(level, message);

                    using (var writer = new StreamWriter(logFileName, true, Encoding.UTF8))
                    {
                        writer.WriteLine(logEntry);
                        writer.Flush();
                    }

                    // Also write to console
                    Console.WriteLine(logEntry);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error writing to log file: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Formats a log entry with timestamp and level information.
        /// </summary>
        /// <param name="level">The log level.</param>
        /// <param name="message">The message to format.</param>
        /// <returns>Formatted log entry string.</returns>
        private string FormatLogEntry(LogLevel level, string message)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            return $"[{timestamp}] [{level.ToString().ToUpper()}] {message}";
        }

        /// <summary>
        /// Ensures the logs directory exists, creating it if necessary.
        /// </summary>
        private void EnsureLogsDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_logsPath))
                {
                    Directory.CreateDirectory(_logsPath);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to create or access logs directory '{_logsPath}'", ex);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using VFC_Data_Importer.Models;
using VFCDataImporter.Helpers;
using VFCDataImporter.Services;
using System.Reflection;

namespace VFC_Data_Importer.Services
{
    /// <summary>
    /// Service for inserting ExtSapSlsOrd records into Oracle database.
    /// Handles batch inserts, parameterized queries, and transaction management.
    /// </summary>
    public class OracleInsertService
    {
        private readonly DbHelper _dbHelper;
        private readonly LogService _logService;
        private readonly int _batchSize;
        private readonly string _insertSql;
        private readonly Type _parameterType;
        private readonly ConstructorInfo _parameterCtor;


        /// <summary>
        /// Initializes a new instance of OracleInsertService.
        /// </summary>
        /// <param name="dbHelper">DbHelper instance for database operations.</param>
        /// <param name="logService">LogService instance for logging operations.</param>
        /// <param name="batchSize">Number of records to insert per batch operation.</param>
        /// <exception cref="ArgumentNullException">Thrown when dbHelper or logService is null.</exception>
        public OracleInsertService(DbHelper dbHelper, LogService logService, int batchSize = 100)
        {
            _dbHelper = dbHelper ?? throw new ArgumentNullException(nameof(dbHelper));
            _logService = logService ?? throw new ArgumentNullException(nameof(logService));
            _batchSize = batchSize > 0 ? batchSize : 100;
            _insertSql = BuildInsertSQL();
            var asm = Assembly.Load("Oracle.ManagedDataAccess");
            _parameterType =
                asm.GetType("Oracle.ManagedDataAccess.Client.OracleParameter");
            _parameterCtor =
                _parameterType.GetConstructor(
                    new[] { typeof(string), typeof(object) });
        }

        /// <summary>
        /// Inserts a single ExtSapSlsOrd record into the database.
        /// </summary>
        /// <param name="record">The record to insert.</param>
        /// <returns>Number of rows inserted (1 if successful).</returns>
        /// <exception cref="ArgumentNullException">Thrown when record is null.</exception>
        public int InsertRecord(ExtSapSlsOrd record)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));

            try
            {
                var sql = BuildInsertSQL();
                var parameters = BuildParameters(record);

                return _dbHelper.ExecuteNonQuery(sql, parameters);
            }
            //catch (Exception ex)
            //{
            //    _logService.LogError(
            //        $"Error inserting record VBELN '{record.VBELN}': {ex.Message}",
            //        ex);

            //    throw;
            //}
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"VBELN={record.VBELN} | " +
                    $"ERDAT={record.ERDAT} | " +
                    $"EDATU={record.EDATU} | " +
                    $"GUEEN={record.GUEEN} | " +
                    $"J_3ARQDA={record.J_3ARQDA}");

                throw;
            }
        }


        public int InsertRecordsBatch(List<ExtSapSlsOrd> records)
        {
            if (records == null)
                throw new ArgumentNullException("records");

            if (records.Count == 0)
                return 0;

            int totalInserted = 0;

            using (IDbConnection connection = _dbHelper.CreateConnection())
            {
                connection.Open();

                IDbTransaction transaction = connection.BeginTransaction();

                try
                {
                    foreach (ExtSapSlsOrd record in records)
                    {
                        var parameters = BuildParameters(record);

                        using (IDbCommand command = connection.CreateCommand())
                        {
                            command.Transaction = transaction;
                            command.CommandText = _insertSql;

                            foreach (IDataParameter parameter in parameters)
                            {
                                command.Parameters.Add(parameter);
                            }

                            totalInserted += command.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            return totalInserted;
        }

        /// <summary>
        /// Verifies database connection and permissions.
        /// </summary>
        /// <returns>True if connection is successful; otherwise false.</returns>
        public bool VerifyConnection()
        {
            try
            {
                _logService.LogInfo("Verifying database connection...");

                bool isConnected = _dbHelper.TestConnection();

                if (isConnected)
                {
                    _logService.LogSuccess("Database connection verified successfully");
                }
                else
                {
                    _logService.LogError("Database connection verification failed");
                }

                return isConnected;
            }
            catch (Exception ex)
            {
                _logService.LogError($"Error during connection verification: {ex.Message}", ex);
                return false;
            }
        }

        /// <summary>
        /// Builds the SQL INSERT statement with parameterized query.
        /// </summary>
        /// <returns>SQL INSERT statement.</returns>
        private string BuildInsertSQL()
        {
            return @"
    INSERT INTO EXT_SAP_SLSORD
     ( 
        BRAND,
        VBELN,
        ERDAT,
        ERZET,
        KUNNR,
        POSNR,
        MATNR,
        VBTYP,
        AUART,
        AUGRU,
        VKORG,
        VTWEG,
        GUEEN,
        PSTYV,
        SPART,
        GSBER,
        WERKS,
        ETENR,
        ETTYP,
        EDATU,
        BMENG,
        J_3ASIZE,
        J_3AABGRU,
        J_3ANETP,
        J_3ANETW,
        ZZ_J_3ACADA,
        J_3ARQDA,
        ABGRU,
        SUBMI,
        PO_TYPE
    )
    VALUES
    (
        :BRAND,
        :VBELN,
        :ERDAT,
        :ERZET,
        :KUNNR,
        :POSNR,
        :MATNR,
        :VBTYP,
        :AUART,
        :AUGRU,
        :VKORG,
        :VTWEG,
        :GUEEN,
        :PSTYV,
        :SPART,
        :GSBER,
        :WERKS,
        :ETENR,
        :ETTYP,
        :EDATU,
        :BMENG,
        :J_3ASIZE,
        :J_3AABGRU,
        :J_3ANETP,
        :J_3ANETW,
        :ZZ_J_3ACADA,
        :J_3ARQDA,
        :ABGRU,
        :SUBMI,
        :PO_TYPE
    )";
        }

        /// <summary>
        /// Builds parameterized query parameters from ExtSapSlsOrd record.
        /// </summary>
        /// <param name="record">The record to build parameters from.</param>
        /// <returns>Array of IDataParameter objects.</returns>
        private IDataParameter[] BuildParameters(ExtSapSlsOrd record)
        {
            var parameters = new List<IDataParameter>();

            try
            {
                //var oracleAssembly = System.Reflection.Assembly.Load("Oracle.ManagedDataAccess");
                //var parameterType = oracleAssembly.GetType("Oracle.ManagedDataAccess.Client.OracleParameter");

                //if (parameterType == null)
                //    throw new InvalidOperationException("OracleParameter type not found");

                //var constructor = parameterType.GetConstructor(new[] { typeof(string), typeof(object) });

                //if (constructor == null)
                //    throw new InvalidOperationException("OracleParameter constructor not found");
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "BRAND", (object)record.BRAND ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "VBELN", (object)record.VBELN ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ERDAT", (object)record.ERDAT ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ERZET", (object)record.ERZET ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "KUNNR", (object)record.KUNNR ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "POSNR", (object)record.POSNR ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "MATNR", (object)record.MATNR ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "VBTYP", (object)record.VBTYP ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "AUART", (object)record.AUART ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "AUGRU", (object)record.AUGRU ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "VKORG", (object)record.VKORG ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "VTWEG", (object)record.VTWEG ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "GUEEN", (object)record.GUEEN ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "PSTYV", (object)record.PSTYV ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "SPART", (object)record.SPART ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "GSBER", (object)record.GSBER ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "WERKS", (object)record.WERKS ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ETENR", (object)record.ETENR ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ETTYP", (object)record.ETTYP ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "EDATU", (object)record.EDATU ?? DBNull.Value }));

                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "BMENG", (object)record.BMENG ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "J_3ASIZE", (object)record.J_3ASIZE ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "J_3AABGRU", (object)record.J_3AABGRU ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "J_3ANETP", (object)record.J_3ANETP ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "J_3ANETW", (object)record.J_3ANETW ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ZZ_J_3ACADA", (object)record.ZZ_J_3ACADA ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "J_3ARQDA", (object)record.J_3ARQDA ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "ABGRU", (object)record.ABGRU ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "SUBMI", (object)record.SUBMI ?? DBNull.Value }));
                parameters.Add((IDataParameter)_parameterCtor.Invoke(new object[] { "PO_TYPE", (object)record.PO_TYPE ?? DBNull.Value }));

                return parameters.ToArray();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to build Oracle parameters.", ex);
            }
        }
    }
}

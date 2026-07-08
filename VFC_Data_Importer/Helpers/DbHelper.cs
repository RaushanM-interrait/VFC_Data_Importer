using System;
using System.Data;
using System.Threading.Tasks;

namespace VFCDataImporter.Helpers
{
    /// <summary>
    /// Helper class for Oracle database operations.
    /// Provides connection management and command execution with proper resource cleanup.
    /// </summary>
    public class DbHelper
    {
        private readonly string _connectionString;

        /// <summary>
        /// Initializes a new instance of DbHelper.
        /// </summary>
        /// <param name="connectionString">Oracle database connection string.</param>
        /// <exception cref="ArgumentNullException">Thrown when connection string is null or empty.</exception>
        public DbHelper(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentNullException(nameof(connectionString), "Connection string cannot be null or empty");

            _connectionString = connectionString;
        }

        /// <summary>
        /// Tests the database connection.
        /// </summary>
        /// <returns>True if connection is successful; otherwise false.</returns>
        public bool TestConnection()
        {
            try
            {
                using (var connection = CreateConnection())
                {
                    connection.Open();
                    return connection.State == ConnectionState.Open;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Tests the database connection asynchronously.
        /// </summary>
        /// <returns>Task representing async operation that returns True if connection is successful.</returns>


        /// <summary>
        /// Executes a non-query command (INSERT, UPDATE, DELETE).
        /// </summary>
        /// <param name="commandText">SQL command text.</param>
        /// <param name="parameters">Command parameters.</param>
        /// <returns>Number of rows affected.</returns>
        public int ExecuteNonQuery(string commandText, params IDataParameter[] parameters)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = commandText;
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 300; // 5 minutes timeout

                    if (parameters != null && parameters.Length > 0)
                    {
                        foreach (IDataParameter parameter in parameters)
                        {
                            command.Parameters.Add(parameter);
                        }
                    }

                    return command.ExecuteNonQuery();
                }
            }
        }


        /// <summary>
        /// Executes a query command and returns a DataTable.
        /// </summary>
        /// <param name="commandText">SQL command text.</param>
        /// <param name="parameters">Command parameters.</param>
        /// <returns>DataTable containing query results.</returns>
        public DataTable ExecuteQuery(string commandText, params IDataParameter[] parameters)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = commandText;
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 300;

                    if (parameters != null && parameters.Length > 0)
                    {
                        foreach (var parameter in parameters)
                        {
                            command.Parameters.Add(parameter);
                        }
                    }

                    var adapter = CreateDataAdapter(command);

                    var ds = new DataSet();

                    adapter.Fill(ds);

                    if (ds.Tables.Count > 0)
                        return ds.Tables[0];

                    return new DataTable();

                }
            }
        }

        /// <summary>
        /// Executes a scalar query command.
        /// </summary>
        /// <param name="commandText">SQL command text.</param>
        /// <param name="parameters">Command parameters.</param>
        /// <returns>First column of first row result.</returns>
        public object ExecuteScalar(string commandText, params IDataParameter[] parameters)
        {
            using (var connection = CreateConnection())
            {
                connection.Open();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = commandText;
                    command.CommandType = CommandType.Text;
                    command.CommandTimeout = 300;

                    if (parameters != null && parameters.Length > 0)
                    {
                        foreach (IDataParameter parameter in parameters)
                        {
                            command.Parameters.Add(parameter);
                        }
                    }

                    return command.ExecuteScalar();
                }
            }
        }

        /// <summary>
        /// Creates a new Oracle database connection.
        /// Uses dynamic loading to avoid direct Oracle.ManagedDataAccess reference issues.
        /// </summary>
        /// <returns>IDbConnection instance for Oracle database.</returns>
        public IDbConnection CreateConnection()
        {
            try
            {
                // Load Oracle.ManagedDataAccess dynamically
                var oracleAssembly = System.Reflection.Assembly.Load("Oracle.ManagedDataAccess");
                var connectionType = oracleAssembly.GetType("Oracle.ManagedDataAccess.Client.OracleConnection");
                var connection = (IDbConnection)Activator.CreateInstance(connectionType);
                connection.ConnectionString = _connectionString;
                return connection;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to create Oracle database connection. Ensure Oracle.ManagedDataAccess is installed.", ex);
            }
        }

        /// <summary>
        /// Creates a data adapter for Oracle database.
        /// Uses dynamic loading to avoid direct Oracle.ManagedDataAccess reference issues.
        /// </summary>
        /// <param name="command">Database command to adapt.</param>
        /// <returns>IDataAdapter instance for Oracle database.</returns>
        private IDataAdapter CreateDataAdapter(IDbCommand command)
        {
            try
            {
                var oracleAssembly = System.Reflection.Assembly.Load("Oracle.ManagedDataAccess");
                var adapterType = oracleAssembly.GetType("Oracle.ManagedDataAccess.Client.OracleDataAdapter");
                var adapter = (IDataAdapter)Activator.CreateInstance(adapterType, command);
                return adapter;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to create Oracle data adapter. Ensure Oracle.ManagedDataAccess is installed.", ex);
            }
        }
    }
}

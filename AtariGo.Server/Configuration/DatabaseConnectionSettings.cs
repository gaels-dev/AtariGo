using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging.Abstractions;

using AtariGo.Contracts;
using AtariGo.Server.Data;

namespace AtariGo.Server.Configuration
{
    public static class DatabaseConnectionSettings
    {
        public const string ConnectionName = "AtariGoConnection";
        public const string PermissionDeniedFailure = "database-permission-denied";
        private const string TableContextKey = "AtariGo.DatabaseTable";
        private const int LoginRejectedError = 18456;
        private const int DatabaseOpenError = 4060;
        private const int SqlTimeoutError = -2;
        private const int ProbeTimeoutSeconds = 10;
        private const int PermissionDeniedError = 229;
        private const int ColumnPermissionDeniedError = 230;
        private const int MissingTableError = 208;
        private const int MissingColumnError = 207;

        public static async Task<string?> CheckDatabaseAsync(
            AtariGoDbContext context, CancellationToken cancellationToken, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(context);
            logger ??= NullLogger.Instance;
            using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(ProbeTimeoutSeconds));
            var settings = new SqlConnectionStringBuilder(context.Database.GetConnectionString())
            {
                ConnectTimeout = ProbeTimeoutSeconds,
                ConnectRetryCount = 0
            };
            await using var connection = new SqlConnection(settings.ConnectionString);
            string stage = "opening the database connection";
            try
            {
                await connection.OpenAsync(timeout.Token);
                stage = "checking required tables and columns";
                await CheckTablesAsync(connection, context, timeout.Token);
                return null;
            }
            catch (SqlException exception)
            {
                return ReportStartupFailure(exception, logger, stage);
            }
            catch (OperationCanceledException exception)
                when (!cancellationToken.IsCancellationRequested)
            {
                return ReportStartupFailure(exception, logger, stage);
            }
        }

        public static string ReportStartupFailure(Exception exception, ILogger logger, string stage)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentException.ThrowIfNullOrWhiteSpace(stage);
            SqlException? sql = exception as SqlException
                ?? exception.InnerException as SqlException;
            string cause = GetFailureDescription(sql?.Number, exception);
            string details = sql?.Message
                ?? "Use the technical error fields and stack trace below.";
            logger.LogError("Database startup blocked while {Stage}: {Cause} Table: {Table}. "
                + "SQL error: {SqlNumber}; state: {SqlState}; severity: {SqlSeverity}; "
                + "procedure: {SqlProcedure}; line: {SqlLine}; server: {SqlServer}. "
                + "Details: {Details} Error type: {ErrorType}; inner type: {InnerType}. "
                + "Stack trace: {StackTrace}", stage, cause,
                exception.Data[TableContextKey] ?? "not identified", sql?.Number, sql?.State,
                sql?.Class, sql?.Procedure, sql?.LineNumber, sql?.Server, details,
                exception.GetType().Name, exception.InnerException?.GetType().Name,
                exception.StackTrace);
            return sql?.Number switch
            {
                PermissionDeniedError or ColumnPermissionDeniedError => PermissionDeniedFailure,
                MissingTableError or MissingColumnError => GrpcFailureCodes.DatabaseSchemaMissing,
                _ => GrpcFailureCodes.DatabaseUnavailable
            };
        }

        public static bool Validate(IConfiguration configuration, ILogger logger)
        {
            ArgumentNullException.ThrowIfNull(logger);
            bool isValid = true;
            try
            {
                GetConnectionString(configuration);
            }
            catch (InvalidOperationException exception)
            {
                logger.LogError("Database startup blocked: invalid database configuration. "
                    + "{ConfigurationError} Review the private settings and restart the server.",
                    exception.Message);
                isValid = false;
            }

            return isValid;
        }

        public static string GetConnectionString(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            string? connectionString = configuration.GetConnectionString(ConnectionName);
            if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Trim() == "...")
            {
                throw new InvalidOperationException(
                    "Configure ConnectionStrings:AtariGoConnection in user secrets "
                        + "or the server environment before starting the server.");
            }

            SqlConnectionStringBuilder settings = ParseConnectionString(connectionString);
            if (string.IsNullOrWhiteSpace(settings.DataSource)
                || string.IsNullOrWhiteSpace(settings.InitialCatalog))
            {
                throw new InvalidOperationException(
                    "The SQL Server connection must specify both Server and Database.");
            }

            return connectionString;
        }

        private static string GetFailureDescription(int? number, Exception exception)
        {
            return number switch
            {
                PermissionDeniedError or ColumnPermissionDeniedError =>
                    "The application account lacks a required database permission. "
                        + "Correct its permissions and restart the server.",
                MissingTableError or MissingColumnError =>
                    "A required table or column is missing. "
                        + "Apply the project database schema and restart the server.",
                LoginRejectedError => "SQL Server rejected the login. "
                    + "Review the private login settings and restart the server.",
                DatabaseOpenError => "The configured database could not be opened. "
                    + "Check its name and login access, then restart the server.",
                SqlTimeoutError => "SQL Server did not respond before the startup deadline. "
                    + "Check its availability and load, then restart the server.",
                _ when exception is OperationCanceledException =>
                    "The database startup deadline expired. "
                        + "Check SQL Server availability and load, then restart the server.",
                _ => "A database operation failed. Review the operation and technical error below, "
                    + "correct the problem and restart the server."
            };
        }

        private static async Task CheckTablesAsync(SqlConnection connection,
            AtariGoDbContext context, CancellationToken cancellationToken)
        {
            using var identifiers = new SqlCommandBuilder();
            foreach (ITable table in context.Model.GetRelationalModel().Tables)
            {
                string columns = string.Join(", ", table.Columns.Select(
                    column => identifiers.QuoteIdentifier(column.Name)));
                string name = identifiers.QuoteIdentifier(table.Schema ?? "dbo") + "."
                    + identifiers.QuoteIdentifier(table.Name);
                await using var command = new SqlCommand(
                    $"SELECT TOP (0) {columns} FROM {name}", connection)
                {
                    CommandTimeout = ProbeTimeoutSeconds
                };
                try
                {
                    await using SqlDataReader reader = await command.ExecuteReaderAsync(
                        cancellationToken);
                }
                catch (SqlException exception)
                {
                    exception.Data[TableContextKey] = name;
                    throw;
                }
            }
        }

        private static SqlConnectionStringBuilder ParseConnectionString(string connectionString)
        {
            try
            {
                return new SqlConnectionStringBuilder(connectionString);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException(
                    "The SQL Server connection string is invalid. "
                        + "Review the private configuration; its value has not been logged.",
                    exception);
            }
        }
    }
}

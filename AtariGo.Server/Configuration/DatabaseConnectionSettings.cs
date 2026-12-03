using System.Data.Common;
using System.Reflection;
using System.Text.RegularExpressions;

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
        public const string OperationFailureMessage =
            "The server cannot complete this operation. Try again later.";
        private const string TableContextKey = "AtariGo.DatabaseTable";
        private const string UnidentifiedObjectName = "not identified";
        private const int ProbeRowLimit = 0;
        private const int ObjectNameMatchTimeoutMilliseconds = 100;
        private const int LoginRejectedError = 18456;
        private const int DatabaseOpenError = 4060;
        private const int SqlTimeoutError = -2;
        private const int ProbeTimeoutSeconds = 10;
        private const int PermissionDeniedError = 229;
        private const int ColumnPermissionDeniedError = 230;
        private const int MissingTableError = 208;
        private const int MissingColumnError = 207;
        private const int ConnectionUnavailableError = 0;
        private const int ConnectionClosedError = 20;
        private const int ServerNotFoundError = 53;
        private const int ConnectionLostError = 64;
        private const int ConnectionUninitializedError = 233;
        private const int ConnectionResetError = 10054;
        private const int ConnectionTimeoutError = 10060;
        private const int HostNotFoundError = 11001;
        private const int DeadlockError = 1205;
        private const int ConstraintViolationError = 547;
        private const int DuplicateKeyError = 2601;
        private const int UniqueConstraintError = 2627;
        private const int OutputWithTriggerError = 334;

        private static readonly PropertyInfo[] tableSets = typeof(AtariGoDbContext).GetProperties()
            .Where(property => property.PropertyType.IsGenericType
                && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
            .ToArray();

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
                exception.Data[TableContextKey] ?? UnidentifiedObjectName, sql?.Number, sql?.State,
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

        public static bool IsOperationFailure(Exception exception)
        {
            return exception is not DbUpdateConcurrencyException
                && (exception is DbUpdateException || FindDatabaseException(exception) is not null);
        }

        public static void ReportOperationFailure(Exception exception, ILogger logger,
            string operation)
        {
            ArgumentNullException.ThrowIfNull(exception);
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentException.ThrowIfNullOrWhiteSpace(operation);
            DbException? database = FindDatabaseException(exception);
            SqlException? sql = database as SqlException;
            logger.LogError("Database operation failed. Operation: {Operation}. Cause: {Cause} "
                + "Object or column: {ObjectName}. "
                + "SQL error: {SqlNumber}; state: {SqlState}; severity: {SqlSeverity}; "
                + "procedure: {SqlProcedure}; line: {SqlLine}; database error: {DatabaseError}. "
                + "Error type: {ErrorType}; inner type: {InnerType}. Stack trace: {StackTrace}",
                operation, GetOperationFailureDescription(sql?.Number), GetFailedObject(sql),
                sql?.Number, sql?.State,
                sql?.Class, sql?.Procedure, sql?.LineNumber, database?.ErrorCode,
                exception.GetType().Name, exception.InnerException?.GetType().Name,
                exception.StackTrace);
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

        private static string GetFailedObject(SqlException? exception)
        {
            if (exception?.Number is not (MissingTableError or MissingColumnError
                or PermissionDeniedError or ColumnPermissionDeniedError))
            {
                return UnidentifiedObjectName;
            }
            try
            {
                Match name = Regex.Match(exception.Message, @"'([A-Za-z_][A-Za-z0-9_.]{0,255})'",
                    RegexOptions.None,
                    TimeSpan.FromMilliseconds(ObjectNameMatchTimeoutMilliseconds));
                return name.Success ? name.Groups[1].Value : UnidentifiedObjectName;
            }
            catch (RegexMatchTimeoutException)
            {
                return UnidentifiedObjectName;
            }
        }

        private static DbException? FindDatabaseException(Exception exception)
        {
            Exception? current = exception;
            while (current is not null)
            {
                if (current is DbException database)
                {
                    return database;
                }
                current = current.InnerException;
            }
            return null;
        }

        private static string GetOperationFailureDescription(int? number)
        {
            return number switch
            {
                PermissionDeniedError or ColumnPermissionDeniedError =>
                    "The application account lacks a required database permission. "
                        + "Review the application account permissions.",
                MissingTableError or MissingColumnError =>
                    "A required table or column is missing. Review the project database schema.",
                LoginRejectedError => "SQL Server rejected the login. "
                    + "Review the private login settings.",
                DatabaseOpenError => "The configured database could not be opened. "
                    + "Check its name, availability and login access.",
                SqlTimeoutError => "The SQL operation exceeded its time limit. "
                    + "Check SQL Server availability, load and blocking.",
                ConnectionUnavailableError or ConnectionClosedError or ServerNotFoundError
                    or ConnectionLostError or ConnectionUninitializedError or ConnectionResetError
                    or ConnectionTimeoutError or HostNotFoundError =>
                    "The SQL Server connection failed. Check server and network availability.",
                DeadlockError => "SQL Server cancelled the transaction after a deadlock. "
                    + "Review concurrent database operations.",
                OutputWithTriggerError => "SQL Server rejected OUTPUT on a table with triggers. "
                    + "Review the table triggers and EF Core mapping.",
                ConstraintViolationError or DuplicateKeyError or UniqueConstraintError =>
                    "A database constraint rejected the write. "
                    + "Review the operation and schema constraints; submitted values are omitted.",
                _ => "A database read or write failed. Review the operation and technical fields; "
                    + "the result must not be reported as successful."
            };
        }

        private static async Task CheckTablesAsync(SqlConnection connection,
            AtariGoDbContext context, CancellationToken cancellationToken)
        {
            DbContextOptions<AtariGoDbContext> options =
                new DbContextOptionsBuilder<AtariGoDbContext>()
                    .UseModel(context.Model)
                    .UseSqlServer(connection, sql => sql.CommandTimeout(ProbeTimeoutSeconds))
                    .Options;
            await using var probeContext = new AtariGoDbContext(options);
            foreach (PropertyInfo tableSet in tableSets)
            {
                var query = (IQueryable<object>)tableSet.GetValue(probeContext)!;
                try
                {
                    await query.AsNoTracking().Take(ProbeRowLimit).LoadAsync(cancellationToken);
                }
                catch (SqlException exception)
                {
                    IEntityType? entity = probeContext.Model.FindEntityType(query.ElementType);
                    string schema = entity?.GetSchema() ?? "dbo";
                    string table = entity?.GetTableName() ?? tableSet.Name;
                    exception.Data[TableContextKey] = $"{schema}.{table}";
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

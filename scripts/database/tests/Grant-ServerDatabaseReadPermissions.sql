SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the AtariGo application database before running this script.', 1;
IF @ServerUser = N'REPLACE_WITH_SERVER_DATABASE_USER'
    OR DATABASE_PRINCIPAL_ID(@ServerUser) IS NULL
    THROW 51000, 'Set @ServerUser to the existing database user used by the server.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.database_principals
    WHERE name = @ServerUser AND type IN ('S', 'U', 'G'))
    OR @ServerUser IN (N'dbo', N'guest', N'sys', N'INFORMATION_SCHEMA')
    THROW 51000, 'Use a dedicated application database user.', 1;

DECLARE @Tables TABLE (TableName SYSNAME PRIMARY KEY);
INSERT INTO @Tables VALUES
    (N'AuthenticationCodes'), (N'Credentials'), (N'FriendRequests'), (N'Friendships'),
    (N'GameConfigurations'), (N'GameEvents'), (N'GamePlayers'), (N'Games'), (N'Moves'),
    (N'Profiles'), (N'Reports'), (N'Rooms'), (N'Sanctions'), (N'Sessions'), (N'Users');
IF EXISTS (SELECT 1 FROM @Tables
    WHERE OBJECT_ID(N'dbo.' + QUOTENAME(TableName), N'U') IS NULL)
    THROW 51000, 'Required tables are missing or not visible to this maintenance account.', 1;

DECLARE @Impersonating BIT = 0;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Sql NVARCHAR(MAX);
    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'GRANT SELECT ON OBJECT::dbo.'
        + QUOTENAME(TableName) + N' TO ' + QUOTENAME(@ServerUser) + N';'), NCHAR(10))
    FROM @Tables;
    EXEC sys.sp_executesql @Sql;
    EXECUTE AS USER = @ServerUser;
    SET @Impersonating = 1;
    IF EXISTS (SELECT 1 FROM @Tables
        WHERE COALESCE(HAS_PERMS_BY_NAME(N'dbo.' + QUOTENAME(TableName),
            N'OBJECT', N'SELECT'), 0) <> 1)
        OR EXISTS (SELECT 1 FROM @Tables AS expected
            JOIN sys.columns AS columnInfo
                ON columnInfo.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(expected.TableName))
            WHERE COALESCE(HAS_PERMS_BY_NAME(N'dbo.' + QUOTENAME(expected.TableName),
                N'OBJECT', N'SELECT', columnInfo.name, N'COLUMN'), 0) <> 1)
        THROW 51000, 'An object or column DENY prevents reading the application tables.', 1;
    REVERT;
    SET @Impersonating = 0;
    COMMIT TRANSACTION;
    PRINT N'Read permissions granted on the 15 current application tables.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    IF @Impersonating = 1 REVERT;
    THROW;
END CATCH;

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ServerUser SYSNAME = N'AtariGoApp';
DECLARE @ServerLogin SYSNAME = N'AtariGoApp';
DECLARE @LoginPassword NVARCHAR(128) = NULL;

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the AtariGo application database before running this script.', 1;
IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'), 0) <> 1
    THROW 51000, 'Run this script with a database administrator account, not the application user.', 1;
IF NULLIF(LTRIM(RTRIM(@ServerUser)), N'') IS NULL
    OR NULLIF(LTRIM(RTRIM(@ServerLogin)), N'') IS NULL
    THROW 51000, 'Set the application database user and server login names.', 1;
IF SUSER_ID(@ServerLogin) IS NULL AND NULLIF(@LoginPassword, N'') IS NULL
    THROW 51000, 'Set @LoginPassword locally to create the missing login. Never commit passwords.', 1;
IF @ServerUser IN (N'dbo', N'guest', N'sys', N'INFORMATION_SCHEMA')
    THROW 51000, 'Use a dedicated application database user.', 1;
IF DATABASE_PRINCIPAL_ID(@ServerUser) IS NOT NULL
    AND NOT EXISTS (SELECT 1 FROM sys.database_principals
        WHERE name = @ServerUser AND sid = SUSER_SID(@ServerLogin) AND type IN ('S', 'U', 'G'))
    THROW 51000, 'The database user is not mapped to the specified login. Review both names.', 1;
IF EXISTS (SELECT 1 FROM sys.database_principals
    WHERE name = N'AtariGoRuntime' AND type <> 'R')
    THROW 51000, 'AtariGoRuntime exists but is not a database role.', 1;

DECLARE @Permissions TABLE
(
    TableName SYSNAME PRIMARY KEY,
    PermissionList NVARCHAR(40) NOT NULL
);
INSERT INTO @Permissions (TableName, PermissionList)
VALUES
    (N'AuthenticationCodes', N'SELECT, INSERT, UPDATE'),
    (N'Credentials', N'SELECT, INSERT, UPDATE'),
    (N'FriendRequests', N'SELECT, INSERT, DELETE'),
    (N'Friendships', N'SELECT, INSERT, DELETE'),
    (N'GameConfigurations', N'SELECT, INSERT'),
    (N'GameEvents', N'SELECT, INSERT'),
    (N'GamePlayers', N'SELECT, INSERT, UPDATE'),
    (N'Games', N'SELECT, INSERT, UPDATE'),
    (N'Moves', N'SELECT, INSERT'),
    (N'Profiles', N'SELECT, INSERT, UPDATE'),
    (N'Reports', N'SELECT, INSERT'),
    (N'Rooms', N'SELECT, INSERT'),
    (N'Sanctions', N'SELECT, INSERT'),
    (N'Sessions', N'SELECT, INSERT, UPDATE'),
    (N'Users', N'SELECT, INSERT, UPDATE');

IF EXISTS (SELECT 1 FROM @Permissions
    WHERE OBJECT_ID(N'dbo.' + QUOTENAME(TableName), N'U') IS NULL)
    THROW 51000, 'Required tables are missing or are not visible to this maintenance account.', 1;

DECLARE @Impersonating BIT = 0;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Sql NVARCHAR(MAX);
    IF SUSER_ID(@ServerLogin) IS NULL
    BEGIN
        SET @Sql = N'CREATE LOGIN ' + QUOTENAME(@ServerLogin) + N' WITH PASSWORD = N'
            + QUOTENAME(@LoginPassword, NCHAR(39)) + N', CHECK_POLICY = ON;';
        EXEC sys.sp_executesql @Sql;
        SET @LoginPassword = NULL;
    END;
    IF DATABASE_PRINCIPAL_ID(@ServerUser) IS NULL
    BEGIN
        SET @Sql = N'CREATE USER ' + QUOTENAME(@ServerUser) + N' FOR LOGIN '
            + QUOTENAME(@ServerLogin) + N' WITH DEFAULT_SCHEMA = dbo;';
        EXEC sys.sp_executesql @Sql;
    END;
    IF NOT EXISTS (SELECT 1 FROM sys.database_principals
        WHERE name = N'AtariGoRuntime' AND type = 'R')
        EXEC sys.sp_executesql N'CREATE ROLE AtariGoRuntime AUTHORIZATION dbo;';
    IF NOT EXISTS (SELECT 1 FROM sys.database_role_members
        WHERE role_principal_id = DATABASE_PRINCIPAL_ID(N'AtariGoRuntime')
            AND member_principal_id = DATABASE_PRINCIPAL_ID(@ServerUser))
    BEGIN
        SET @Sql = N'ALTER ROLE AtariGoRuntime ADD MEMBER ' + QUOTENAME(@ServerUser) + N';';
        EXEC sys.sp_executesql @Sql;
    END;

    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'GRANT ' + PermissionList
        + N' ON OBJECT::dbo.' + QUOTENAME(TableName) + N' TO '
        + N'[AtariGoRuntime]'
        + N';'), NCHAR(10)) FROM @Permissions;
    SET @Sql = @Sql + NCHAR(10) + N'GRANT CONNECT TO ' + QUOTENAME(@ServerUser) + N';';
    EXEC sys.sp_executesql @Sql;

    EXECUTE AS USER = @ServerUser;
    SET @Impersonating = 1;
    IF HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONNECT') <> 1
        OR EXISTS (SELECT 1 FROM @Permissions expected
            CROSS APPLY STRING_SPLIT(expected.PermissionList, N',') permission
            WHERE COALESCE(HAS_PERMS_BY_NAME(N'dbo.' + QUOTENAME(expected.TableName),
                N'OBJECT', LTRIM(permission.value)), 0) <> 1)
        OR EXISTS (SELECT 1 FROM @Permissions expected
            JOIN sys.columns columnInfo
                ON columnInfo.object_id = OBJECT_ID(N'dbo.' + QUOTENAME(expected.TableName))
            CROSS APPLY STRING_SPLIT(expected.PermissionList, N',') permission
            WHERE LTRIM(permission.value) IN (N'SELECT', N'UPDATE')
                AND COALESCE(HAS_PERMS_BY_NAME(N'dbo.' + QUOTENAME(expected.TableName),
                    N'OBJECT', LTRIM(permission.value), columnInfo.name, N'COLUMN'), 0) <> 1)
        THROW 51000, 'An object or column DENY prevents the required access. Review the user and its roles.', 1;
    REVERT;
    SET @Impersonating = 0;
    COMMIT TRANSACTION;
    SELECT DB_NAME() AS DatabaseName, @ServerUser AS DatabaseUser,
        @ServerLogin AS ServerLogin, N'AtariGoRuntime' AS ApplicationRole;
    PRINT N'Application user and current runtime permissions are ready.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    IF @Impersonating = 1 REVERT;
    THROW;
END CATCH;

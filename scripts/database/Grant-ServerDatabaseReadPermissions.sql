SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @ServerUser SYSNAME = N'REPLACE_WITH_SERVER_DATABASE_USER';

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the AtariGo application database before running this script.', 1;
IF @ServerUser = N'REPLACE_WITH_SERVER_DATABASE_USER'
    THROW 51000, 'Set @ServerUser to the existing database user used by the server.', 1;
IF DATABASE_PRINCIPAL_ID(@ServerUser) IS NULL
    THROW 51000, 'The specified database user does not exist in the selected database.', 1;
IF OBJECT_ID(N'dbo.Invitations', N'U') IS NULL
    OR OBJECT_ID(N'dbo.UserPreferences', N'U') IS NULL
    THROW 51000, 'Required tables are missing or are not visible to this maintenance account.', 1;

BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Sql NVARCHAR(MAX) = N'GRANT SELECT ON OBJECT::dbo.Invitations TO '
        + QUOTENAME(@ServerUser) + N'; GRANT SELECT ON OBJECT::dbo.UserPreferences TO '
        + QUOTENAME(@ServerUser) + N';';
    EXEC sys.sp_executesql @Sql;
    EXECUTE AS USER = @ServerUser;
    DECLARE @CanRead BIT = CASE WHEN
        HAS_PERMS_BY_NAME(N'dbo.Invitations', N'OBJECT', N'SELECT') = 1
        AND HAS_PERMS_BY_NAME(N'dbo.UserPreferences', N'OBJECT', N'SELECT') = 1
        THEN 1 ELSE 0 END;
    REVERT;
    IF @CanRead = 0
        THROW 51000, 'An existing DENY prevents reading these tables. Review the user and its roles.', 1;
    COMMIT TRANSACTION;
    PRINT N'Read permissions granted on Invitations and UserPreferences only.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

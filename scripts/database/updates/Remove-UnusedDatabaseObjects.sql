SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 10000;

IF @@TRANCOUNT <> 0 OR (@@OPTIONS & 2) <> 0
    THROW 51000, 'Run the complete script in autocommit mode without an outer transaction.', 1;
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the existing AtariGo application database before running this script.', 1;
IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'), 0) <> 1
    THROW 51000, 'Run this script with CONTROL permission on the selected database.', 1;
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL OR OBJECT_ID(N'dbo.Profiles', N'U') IS NULL
    OR OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
    THROW 51000, 'The selected database does not contain the required AtariGo tables.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @ObsoleteTables TABLE (ObjectId INT PRIMARY KEY);
    INSERT INTO @ObsoleteTables
    SELECT object_id FROM sys.tables
    WHERE schema_id = SCHEMA_ID(N'dbo') AND name IN (N'Invitations', N'UserPreferences');
    DECLARE @ProfilesId INT = OBJECT_ID(N'dbo.Profiles', N'U');
    DECLARE @DescriptionId INT = COLUMNPROPERTY(@ProfilesId, N'Description', 'ColumnId');

    IF EXISTS (SELECT 1 FROM sys.foreign_keys AS foreignKey
        JOIN @ObsoleteTables AS obsolete ON obsolete.ObjectId = foreignKey.referenced_object_id
        WHERE foreignKey.parent_object_id NOT IN (SELECT ObjectId FROM @ObsoleteTables))
        THROW 51000, 'Another table references an obsolete table. Review that dependency first.', 1;
    IF EXISTS (SELECT 1 FROM sys.sql_expression_dependencies AS dependency
        JOIN sys.objects AS dependent ON dependent.object_id = dependency.referencing_id
        WHERE (dependency.referenced_id IN (SELECT ObjectId FROM @ObsoleteTables)
            AND dependent.object_id NOT IN (SELECT ObjectId FROM @ObsoleteTables)
            AND dependent.parent_object_id NOT IN (SELECT ObjectId FROM @ObsoleteTables))
            OR (dependency.referenced_id = @ProfilesId AND @DescriptionId IS NOT NULL
                AND (dependency.referenced_minor_id = @DescriptionId
                    OR dependency.referenced_minor_id = 0
                        AND dependent.type NOT IN (N'C', N'D', N'F'))))
        THROW 51000, 'A database object depends on the removed data. Review it first.', 1;
    IF EXISTS (SELECT 1 FROM sys.triggers
        WHERE parent_id IN (SELECT ObjectId FROM @ObsoleteTables))
        THROW 51000, 'An obsolete table has a trigger. Review it before removing the table.', 1;
    IF @DescriptionId IS NOT NULL AND (
        EXISTS (SELECT 1 FROM sys.index_columns
            WHERE object_id = @ProfilesId AND column_id = @DescriptionId)
        OR EXISTS (SELECT 1 FROM sys.default_constraints
            WHERE parent_object_id = @ProfilesId AND parent_column_id = @DescriptionId)
        OR EXISTS (SELECT 1 FROM sys.foreign_key_columns
            WHERE parent_object_id = @ProfilesId AND parent_column_id = @DescriptionId
                OR referenced_object_id = @ProfilesId AND referenced_column_id = @DescriptionId))
        THROW 51000, 'Profiles.Description has an additional constraint or index. Review it first.', 1;

    DROP TABLE IF EXISTS dbo.Invitations;
    DROP TABLE IF EXISTS dbo.UserPreferences;
    IF @DescriptionId IS NOT NULL
        EXEC sys.sp_executesql N'ALTER TABLE dbo.Profiles DROP COLUMN Description;';

    COMMIT TRANSACTION;
    PRINT N'Invitations, UserPreferences and Profiles.Description were removed. Other application data was preserved.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 10000;

IF @@TRANCOUNT <> 0 OR (@@OPTIONS & 2) <> 0
    THROW 51000, 'Run the complete script in autocommit mode without an outer transaction.', 1;
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the existing AtariGo application database before running this script.', 1;
IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'), 0) <> 1
    THROW 51000, 'Run this script with a database administrator account.', 1;
IF OBJECT_ID(N'dbo.FriendRequests', N'U') IS NULL
    OR OBJECT_ID(N'dbo.GamePlayers', N'U') IS NULL
    OR OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
    OR OBJECT_ID(N'dbo.GameEvents', N'U') IS NULL
    THROW 51000, 'Required AtariGo tables are missing. No changes were made.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Columns TABLE
    (
        ObjectId INT NOT NULL,
        ColumnId INT NOT NULL,
        TableName SYSNAME NOT NULL,
        ColumnName SYSNAME NOT NULL,
        PRIMARY KEY (ObjectId, ColumnId)
    );
    INSERT INTO @Columns
    SELECT columnInfo.object_id, columnInfo.column_id, obsolete.TableName, obsolete.ColumnName
    FROM (VALUES
        (N'FriendRequests', N'RespondedAt'),
        (N'GamePlayers', N'LeftAt'),
        (N'Rooms', N'ExpiresAt'),
        (N'GameEvents', N'GamePlayerId')) AS obsolete(TableName, ColumnName)
    JOIN sys.columns AS columnInfo
        ON columnInfo.object_id = OBJECT_ID(N'dbo.' + obsolete.TableName, N'U')
            AND columnInfo.name = obsolete.ColumnName;

    DECLARE @Constraints TABLE
    (
        ObjectId INT PRIMARY KEY,
        ParentId INT NOT NULL,
        ConstraintName SYSNAME NOT NULL
    );
    INSERT INTO @Constraints
    SELECT dependency.object_id, dependency.parent_object_id, dependency.name
    FROM (VALUES
        (N'FriendRequests', N'CK_FriendRequests_Response', N'C'),
        (N'GamePlayers', N'CK_GamePlayers_LeftAt', N'C'),
        (N'Rooms', N'CK_Rooms_Expiry', N'C'),
        (N'GameEvents', N'FK_GameEvents_GamePlayer', N'F'))
        AS obsolete(TableName, ConstraintName, ConstraintType)
    JOIN sys.objects AS dependency
        ON dependency.parent_object_id = OBJECT_ID(N'dbo.' + obsolete.TableName, N'U')
            AND dependency.name = obsolete.ConstraintName AND dependency.type = obsolete.ConstraintType
    WHERE EXISTS (SELECT 1 FROM @Columns WHERE ObjectId = dependency.parent_object_id);

    IF EXISTS (SELECT 1 FROM sys.sql_expression_dependencies AS dependency
        JOIN @Columns AS obsolete ON dependency.referenced_id = obsolete.ObjectId
        JOIN sys.objects AS dependent ON dependent.object_id = dependency.referencing_id
        WHERE dependent.object_id NOT IN (SELECT ObjectId FROM @Constraints)
            AND (dependency.referenced_minor_id = obsolete.ColumnId
                OR dependency.referenced_minor_id = 0 AND dependent.type NOT IN (N'C', N'D', N'F')))
        THROW 51000, 'Another database object depends on the removed columns. Review it first.', 1;
    IF EXISTS (SELECT 1 FROM sys.index_columns AS indexed
        JOIN @Columns AS obsolete ON indexed.object_id = obsolete.ObjectId
            AND indexed.column_id = obsolete.ColumnId)
        THROW 51000, 'An index uses a removed column. Review it before running this update.', 1;
    IF EXISTS (SELECT 1 FROM sys.foreign_key_columns AS link
        JOIN @Columns AS obsolete
            ON (link.parent_object_id = obsolete.ObjectId AND link.parent_column_id = obsolete.ColumnId)
                OR (link.referenced_object_id = obsolete.ObjectId
                    AND link.referenced_column_id = obsolete.ColumnId)
        WHERE link.constraint_object_id NOT IN (SELECT ObjectId FROM @Constraints))
        THROW 51000, 'An additional foreign key uses a removed column. Review it first.', 1;
    IF EXISTS (SELECT 1 FROM sys.default_constraints AS defaultInfo
        JOIN @Columns AS obsolete ON defaultInfo.parent_object_id = obsolete.ObjectId
            AND defaultInfo.parent_column_id = obsolete.ColumnId)
        THROW 51000, 'A removed column has an additional default constraint. Review it first.', 1;
    IF EXISTS (SELECT 1 FROM sys.triggers
        WHERE parent_id IN (SELECT ObjectId FROM @Columns))
        THROW 51000, 'An affected table has a trigger. Review it before removing columns.', 1;

    DECLARE @Sql NVARCHAR(MAX);
    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
        + QUOTENAME(OBJECT_NAME(ParentId)) + N' DROP CONSTRAINT '
        + QUOTENAME(ConstraintName) + N';'), NCHAR(10)) FROM @Constraints;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
        + QUOTENAME(TableName) + N' DROP COLUMN ' + QUOTENAME(ColumnName) + N';'), NCHAR(10))
    FROM @Columns;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    COMMIT TRANSACTION;
    PRINT N'Unused columns removed. Tables, remaining data and table-level permissions were preserved.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

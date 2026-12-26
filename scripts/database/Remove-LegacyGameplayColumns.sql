SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the AtariGo application database before running this script.', 1;
IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'VIEW DEFINITION'), 0) <> 1
    THROW 51000, 'Run this script with database metadata visibility and ALTER permissions.', 1;
IF OBJECT_ID(N'dbo.Games', N'U') IS NULL OR OBJECT_ID(N'dbo.GameEvents', N'U') IS NULL
    THROW 51000, 'The selected database does not contain the required AtariGo tables.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Columns TABLE (ObjectId INT, ColumnId INT, TableName SYSNAME, ColumnName SYSNAME);
    INSERT INTO @Columns
    SELECT columnInfo.object_id, columnInfo.column_id, legacy.TableName, legacy.ColumnName
    FROM (VALUES
        (N'Games', N'CurrentTurnGamePlayerId'),
        (N'Games', N'BoardStateJson'),
        (N'Games', N'TurnDeadlineUtc'),
        (N'GameEvents', N'ActionId'),
        (N'GameEvents', N'ActionRequestJson'),
        (N'GameEvents', N'ActionResultJson')) AS legacy(TableName, ColumnName)
    JOIN sys.columns AS columnInfo
        ON columnInfo.object_id = OBJECT_ID(N'dbo.' + legacy.TableName)
        AND columnInfo.name = legacy.ColumnName;

    IF EXISTS (SELECT 1 FROM sys.sql_expression_dependencies AS dependency
        JOIN @Columns AS obsolete ON dependency.referenced_id = obsolete.ObjectId
            AND dependency.referenced_minor_id IN (0, obsolete.ColumnId)
        JOIN sys.objects AS dependent ON dependent.object_id = dependency.referencing_id
        WHERE dependency.referencing_class = 1 AND dependent.type NOT IN (N'C', N'D', N'F'))
        THROW 51000, 'A view, routine or computed column depends on these tables. Review it before cleanup.', 1;

    DECLARE @Sql NVARCHAR(MAX);
    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), command.Sql), NCHAR(10))
    FROM (
        SELECT DISTINCT N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(foreignKey.parent_object_id))
            + N'.' + QUOTENAME(OBJECT_NAME(foreignKey.parent_object_id))
            + N' DROP CONSTRAINT ' + QUOTENAME(foreignKey.name) + N';' AS Sql
        FROM sys.foreign_keys AS foreignKey
        JOIN sys.foreign_key_columns AS link ON link.constraint_object_id = foreignKey.object_id
        JOIN @Columns AS obsolete
            ON (link.parent_object_id = obsolete.ObjectId
                AND link.parent_column_id = obsolete.ColumnId)
            OR (link.referenced_object_id = obsolete.ObjectId
                AND link.referenced_column_id = obsolete.ColumnId)
    ) AS command;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), command.Sql), NCHAR(10))
    FROM (
        SELECT DISTINCT N'ALTER TABLE [dbo].' + QUOTENAME(obsolete.TableName)
            + N' DROP CONSTRAINT ' + QUOTENAME(constraintInfo.name) + N';' AS Sql
        FROM @Columns AS obsolete
        JOIN sys.objects AS constraintInfo ON constraintInfo.parent_object_id = obsolete.ObjectId
        LEFT JOIN sys.sql_expression_dependencies AS dependency
            ON dependency.referencing_id = constraintInfo.object_id
            AND dependency.referenced_id = obsolete.ObjectId
        LEFT JOIN sys.default_constraints AS defaultInfo
            ON defaultInfo.object_id = constraintInfo.object_id
        WHERE (constraintInfo.type = N'C' AND dependency.referenced_minor_id = obsolete.ColumnId)
            OR (constraintInfo.type = N'D' AND defaultInfo.parent_column_id = obsolete.ColumnId)
    ) AS command;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), command.Sql), NCHAR(10))
    FROM (
        SELECT DISTINCT N'DROP INDEX ' + QUOTENAME(indexInfo.name)
            + N' ON [dbo].' + QUOTENAME(obsolete.TableName) + N';' AS Sql
        FROM @Columns AS obsolete
        JOIN sys.indexes AS indexInfo ON indexInfo.object_id = obsolete.ObjectId
        WHERE indexInfo.is_primary_key = 0 AND indexInfo.is_unique_constraint = 0
            AND indexInfo.index_id > 0
            AND (EXISTS (SELECT 1 FROM sys.index_columns AS indexed
                WHERE indexed.object_id = indexInfo.object_id
                    AND indexed.index_id = indexInfo.index_id
                    AND indexed.column_id = obsolete.ColumnId)
                OR EXISTS (SELECT 1 FROM sys.sql_expression_dependencies AS dependency
                    WHERE dependency.referencing_class = 7
                        AND dependency.referencing_id = indexInfo.object_id
                        AND dependency.referencing_minor_id = indexInfo.index_id
                        AND dependency.referenced_id = obsolete.ObjectId
                        AND dependency.referenced_minor_id = obsolete.ColumnId))
    ) AS command;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE [dbo].'
        + QUOTENAME(TableName) + N' DROP COLUMN ' + QUOTENAME(ColumnName) + N';'), NCHAR(10))
    FROM @Columns;
    IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

    COMMIT TRANSACTION;
    PRINT N'Legacy gameplay columns removed. Current rows and text capacities were preserved.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

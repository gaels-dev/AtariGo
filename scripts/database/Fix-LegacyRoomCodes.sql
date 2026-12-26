SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 10000;

IF @@TRANCOUNT <> 0 OR (@@OPTIONS & 2) <> 0
    THROW 51000, 'Run the complete script in autocommit mode, without an outer transaction.', 1;
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the existing AtariGo application database before running this script.', 1;
IF OBJECT_ID(N'dbo.Rooms', N'U') IS NULL
    OR COL_LENGTH(N'dbo.Rooms', N'InvitationCode') IS NULL
    THROW 51000, 'The selected database does not contain the required Rooms table.', 1;

DECLARE @Changes TABLE (RoomId INT, PreviousBytes INT, NewInvitationCode VARCHAR(6));
DECLARE @RoomId INT;
DECLARE @Code VARCHAR(6);
DECLARE @Attempt INT;
DECLARE @MaximumAttempts INT = 100;

BEGIN TRY
    BEGIN TRANSACTION;
    WHILE 1 = 1
    BEGIN
        SELECT @RoomId = MIN(RoomId) FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
            WHERE DATALENGTH(InvitationCode) > 10;
        IF @RoomId IS NULL BREAK;

        SET @Attempt = 0;
        WHILE 1 = 1
        BEGIN
            SET @Attempt = @Attempt + 1;
            IF @Attempt > @MaximumAttempts
                THROW 51000, 'A unique replacement code could not be generated. No changes were committed.', 1;
            SET @Code = CONVERT(VARCHAR(6), CRYPT_GEN_RANDOM(3), 2);
            IF NOT EXISTS (SELECT 1 FROM dbo.Rooms WITH (UPDLOCK, HOLDLOCK)
                WHERE InvitationCode COLLATE Latin1_General_100_CI_AI_SC = @Code)
                BREAK;
        END;

        UPDATE dbo.Rooms SET InvitationCode = @Code
            OUTPUT inserted.RoomId, DATALENGTH(deleted.InvitationCode), inserted.InvitationCode
                INTO @Changes
            WHERE RoomId = @RoomId;
        IF @@ROWCOUNT <> 1
            THROW 51000, 'The selected room could not be updated. No changes were committed.', 1;
    END;
    COMMIT TRANSACTION;
    SELECT RoomId, PreviousBytes, NewInvitationCode FROM @Changes ORDER BY RoomId;
    PRINT N'Overlong room codes replaced. Rooms, IDs, states and related rows were preserved.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET LOCK_TIMEOUT 10000;

IF @@TRANCOUNT <> 0 OR (@@OPTIONS & 2) <> 0
    THROW 51000, 'Run the complete script in autocommit mode, without an outer transaction.', 1;
IF DB_NAME() IN (N'master', N'model', N'msdb', N'tempdb')
    THROW 51000, 'Select the existing AtariGo application database before running this script.', 1;
IF ISNULL(HAS_PERMS_BY_NAME(DB_NAME(), N'DATABASE', N'CONTROL'), 0) <> 1
    THROW 51000, 'Run this maintenance script with CONTROL permission on the selected database.', 1;

DECLARE @Tables TABLE (TableName SYSNAME, ColumnNames NVARCHAR(MAX));
INSERT INTO @Tables VALUES
    (N'Users', N'UserId,UserName,Email,State,RegistrationDate,LastUpdate'),
    (N'Credentials', N'UserId,PasswordHash,PasswordChangedAt,FailedAttempts,LockedUntil'),
    (N'Profiles', N'UserId,AvatarId,Description,LastUpdate'),
    (N'Sessions', N'SessionId,UserId,SessionTokenHash,StartedAt,LastActivityAt,ExpiresAt,State'),
    (N'AuthenticationCodes', N'AuthenticationCodeId,UserId,CodeType,CodeHash,CreatedAt,ExpiresAt,UsedAt,AttemptCount'),
    (N'UserPreferences', N'UserId,SoundEnabled,MusicEnabled'),
    (N'FriendRequests', N'FriendRequestId,RequesterId,RecipientId,State,RequestedAt,RespondedAt'),
    (N'Friendships', N'UserId,FriendUserId,CreatedAt'),
    (N'Rooms', N'RoomId,InvitationCode,CreatorId,State,CreatedAt,ExpiresAt'),
    (N'Invitations', N'InvitationId,RoomId,SenderId,RecipientId,RecipientEmail,InvitationType,State,CreatedAt,RespondedAt'),
    (N'GameConfigurations', N'GameConfigurationId,CaptureGoal,GameTimeSeconds,TurnTimeSeconds'),
    (N'Games', N'GameId,RoomId,GameConfigurationId,GameType,State,StartedAt,FinishedAt,EndReason,StateVersion'),
    (N'GamePlayers', N'GamePlayerId,GameId,UserId,GuestName,GuestIdentityId,StoneColor,TurnOrder,CapturedStones,Result,JoinedAt,LeftAt'),
    (N'Moves', N'MoveId,GamePlayerId,TurnNumber,Row,Column,PlayedAt,CapturedStones'),
    (N'GameEvents', N'GameEventId,GameId,GamePlayerId,EventType,Description,CreatedAt'),
    (N'Reports', N'ReportId,ReporterId,ReportedUserId,GameId,Category,Description,CreatedAt'),
    (N'Sanctions', N'SanctionId,UserId,TriggeringReportId,SanctionType,Threshold,StartedAt,EndsAt,RevokedAt');

IF (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) <> 17
    OR EXISTS (SELECT 1 FROM @Tables AS expected
        WHERE OBJECT_ID(N'dbo.' + expected.TableName, N'U') IS NULL)
    THROW 51000, 'The database must contain the 17 audited AtariGo tables. No changes were made.', 1;
IF EXISTS (SELECT 1 FROM @Tables AS expected
    CROSS APPLY STRING_SPLIT(expected.ColumnNames, N',') AS required
    WHERE COL_LENGTH(N'dbo.' + expected.TableName, required.value) IS NULL)
    THROW 51000, 'A required column is missing. No changes were made.', 1;
IF EXISTS (SELECT 1 FROM sys.columns AS c
    JOIN sys.tables AS t ON t.object_id = c.object_id
    JOIN @Tables AS expected ON t.name COLLATE Latin1_General_100_BIN2 = expected.TableName
    WHERE NOT EXISTS (SELECT 1 FROM STRING_SPLIT(expected.ColumnNames, N',') AS required
        WHERE required.value COLLATE Latin1_General_100_BIN2 = c.name)
        AND NOT (t.name = N'Games'
            AND c.name IN (N'CurrentTurnGamePlayerId', N'BoardStateJson', N'TurnDeadlineUtc'))
        AND NOT (t.name = N'GameEvents'
            AND c.name IN (N'ActionId', N'ActionRequestJson', N'ActionResultJson')))
    THROW 51000, 'Unexpected columns exist. Review them before applying this audited update.', 1;
IF EXISTS (SELECT 1 FROM sys.sql_modules)
    OR EXISTS (SELECT 1 FROM sys.columns WHERE is_computed = 1 AND object_id IN
        (SELECT OBJECT_ID(N'dbo.' + TableName) FROM @Tables))
    THROW 51000, 'Review dependent views, routines, triggers or computed columns first.', 1;

DECLARE @TextColumns TABLE (TableName SYSNAME, ColumnName SYSNAME, MaximumBytes INT);
INSERT INTO @TextColumns VALUES
    (N'Users', N'UserName', 30),
    (N'Users', N'Email', 508),
    (N'Users', N'State', 20),
    (N'Credentials', N'PasswordHash', 255),
    (N'Profiles', N'Description', 400),
    (N'Sessions', N'SessionTokenHash', 64),
    (N'Sessions', N'State', 20),
    (N'AuthenticationCodes', N'CodeType', 30),
    (N'AuthenticationCodes', N'CodeHash', 64),
    (N'FriendRequests', N'State', 20),
    (N'Rooms', N'InvitationCode', 10),
    (N'Rooms', N'State', 20),
    (N'Invitations', N'RecipientEmail', 508),
    (N'Invitations', N'InvitationType', 20),
    (N'Invitations', N'State', 20),
    (N'Games', N'GameType', 20),
    (N'Games', N'State', 20),
    (N'Games', N'EndReason', 30),
    (N'GamePlayers', N'GuestName', 42),
    (N'GamePlayers', N'StoneColor', 10),
    (N'GamePlayers', N'Result', 20),
    (N'GameEvents', N'EventType', 30),
    (N'GameEvents', N'Description', 400),
    (N'Reports', N'Category', 20),
    (N'Reports', N'Description', 400),
    (N'Sanctions', N'SanctionType', 30);

DECLARE @Sql NVARCHAR(MAX);
SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'SELECT N''' + TableName
    + N''' AS TableName, N''' + ColumnName + N''' AS ColumnName, COUNT_BIG(*) AS AffectedRows'
    + N' FROM dbo.' + QUOTENAME(TableName) + N' WHERE DATALENGTH(' + QUOTENAME(ColumnName)
    + N') > ' + CONVERT(NVARCHAR(10), MaximumBytes) + N' HAVING COUNT_BIG(*) > 0'),
    N' UNION ALL ') FROM @TextColumns;
DECLARE @TooLong TABLE (TableName SYSNAME, ColumnName SYSNAME, AffectedRows BIGINT);
INSERT INTO @TooLong EXEC sys.sp_executesql @Sql;
IF EXISTS (SELECT 1 FROM @TooLong)
BEGIN
    SELECT TableName, ColumnName, AffectedRows FROM @TooLong;
    SELECT RoomId, State, DATALENGTH(InvitationCode) AS CodeBytes
        FROM dbo.Rooms WHERE DATALENGTH(InvitationCode) > 10;
    THROW 51000, 'Existing values exceed the reference sizes. Resolve the listed rows; no changes were made.', 1;
END;
IF EXISTS (SELECT 1 FROM dbo.Users
    GROUP BY UserName COLLATE Latin1_General_100_CI_AI_SC HAVING COUNT_BIG(*) > 1)
    OR EXISTS (SELECT 1 FROM dbo.Users
        GROUP BY Email COLLATE Latin1_General_100_CI_AI_SC HAVING COUNT_BIG(*) > 1)
    OR EXISTS (SELECT 1 FROM dbo.Rooms
        GROUP BY InvitationCode COLLATE Latin1_General_100_CI_AI_SC HAVING COUNT_BIG(*) > 1)
    OR EXISTS (SELECT 1 FROM dbo.Sessions
        GROUP BY SessionTokenHash COLLATE Latin1_General_100_CI_AI_SC HAVING COUNT_BIG(*) > 1)
    THROW 51000, 'Unique text values collide under the reference collation. No changes were made.', 1;

DECLARE @Checks TABLE (TableName SYSNAME, ConstraintName SYSNAME, Definition NVARCHAR(MAX));
INSERT INTO @Checks VALUES
    (N'Users', N'CK_Users_State', N'CHECK (State IN (''Active'', ''Inactive''))'),
    (N'Users', N'CK_Users_LastUpdate', N'CHECK (LastUpdate IS NULL OR LastUpdate >= RegistrationDate)'),
    (N'Credentials', N'CK_Credentials_FailedAttempts', N'CHECK (FailedAttempts >= 0)'),
    (N'Profiles', N'CK_Profiles_AvatarId', N'CHECK (AvatarId BETWEEN 1 AND 20)'),
    (N'Sessions', N'CK_Sessions_State', N'CHECK (State IN (''Active'', ''Expired'', ''Revoked''))'),
    (N'Sessions', N'CK_Sessions_Timestamps', N'CHECK (LastActivityAt >= StartedAt AND ExpiresAt > StartedAt)'),
    (N'AuthenticationCodes', N'CK_AuthenticationCodes_Type', N'CHECK (CodeType IN (''TwoFactor'', ''PasswordReset''))'),
    (N'AuthenticationCodes', N'CK_AuthenticationCodes_Expiry', N'CHECK (ExpiresAt > CreatedAt)'),
    (N'AuthenticationCodes', N'CK_AuthenticationCodes_UsedAt', N'CHECK (UsedAt IS NULL OR UsedAt >= CreatedAt)'),
    (N'AuthenticationCodes', N'CK_AuthenticationCodes_AttemptCount', N'CHECK (AttemptCount >= 0)'),
    (N'FriendRequests', N'CK_FriendRequests_DifferentUsers', N'CHECK (RequesterId <> RecipientId)'),
    (N'FriendRequests', N'CK_FriendRequests_State', N'CHECK (State IN (''Pending'', ''Accepted'', ''Rejected'', ''Cancelled'', ''Expired''))'),
    (N'FriendRequests', N'CK_FriendRequests_Response', N'CHECK ((State = ''Pending'' AND RespondedAt IS NULL) OR (State <> ''Pending'' AND RespondedAt IS NOT NULL))'),
    (N'Friendships', N'CK_Friendships_CanonicalPair', N'CHECK (UserId < FriendUserId)'),
    (N'Rooms', N'CK_Rooms_State', N'CHECK (State IN (''Waiting'', ''Active'', ''Closed'', ''Expired''))'),
    (N'Rooms', N'CK_Rooms_Expiry', N'CHECK (ExpiresAt IS NULL OR ExpiresAt > CreatedAt)'),
    (N'Invitations', N'CK_Invitations_Type', N'CHECK (InvitationType IN (''User'', ''Email''))'),
    (N'Invitations', N'CK_Invitations_Recipient', N'CHECK ((InvitationType = ''User'' AND RecipientId IS NOT NULL AND RecipientEmail IS NULL) OR (InvitationType = ''Email'' AND RecipientId IS NULL AND RecipientEmail IS NOT NULL))'),
    (N'Invitations', N'CK_Invitations_NotSelf', N'CHECK (RecipientId IS NULL OR SenderId <> RecipientId)'),
    (N'Invitations', N'CK_Invitations_State', N'CHECK (State IN (''Pending'', ''Accepted'', ''Rejected'', ''Cancelled'', ''Expired''))'),
    (N'Invitations', N'CK_Invitations_Response', N'CHECK ((State = ''Pending'' AND RespondedAt IS NULL) OR (State <> ''Pending'' AND RespondedAt IS NOT NULL))'),
    (N'GameConfigurations', N'CK_GameConfigurations_CaptureGoal', N'CHECK (CaptureGoal IN (1, 3, 5))'),
    (N'GameConfigurations', N'CK_GameConfigurations_GameTime', N'CHECK (GameTimeSeconds >= 0)'),
    (N'GameConfigurations', N'CK_GameConfigurations_TurnTime', N'CHECK (TurnTimeSeconds > 0)'),
    (N'Games', N'CK_Games_StateVersion', N'CHECK (StateVersion >= 0)'),
    (N'Games', N'CK_Games_Type', N'CHECK (GameType IN (''Public'', ''Private''))'),
    (N'Games', N'CK_Games_RoomByType', N'CHECK ((GameType = ''Private'' AND RoomId IS NOT NULL) OR (GameType = ''Public'' AND RoomId IS NULL))'),
    (N'Games', N'CK_Games_State', N'CHECK (State IN (''Waiting'', ''InProgress'', ''Completed'', ''Abandoned'', ''Cancelled''))'),
    (N'Games', N'CK_Games_FinishedAt', N'CHECK (FinishedAt IS NULL OR (StartedAt IS NOT NULL AND FinishedAt >= StartedAt))'),
    (N'Games', N'CK_Games_EndReason', N'CHECK ((State IN (''Completed'', ''Abandoned'', ''Cancelled'') AND EndReason IS NOT NULL) OR (State IN (''Waiting'', ''InProgress'') AND EndReason IS NULL))'),
    (N'GamePlayers', N'CK_GamePlayers_Identity', N'CHECK ((UserId IS NOT NULL AND GuestName IS NULL AND GuestIdentityId IS NULL) OR (UserId IS NULL AND GuestName IS NOT NULL AND LEN(LTRIM(RTRIM(GuestName))) > 0 AND GuestIdentityId IS NOT NULL))'),
    (N'GamePlayers', N'CK_GamePlayers_Color', N'CHECK (StoneColor IN (''Black'', ''White''))'),
    (N'GamePlayers', N'CK_GamePlayers_TurnOrder', N'CHECK (TurnOrder IN (1, 2))'),
    (N'GamePlayers', N'CK_GamePlayers_CapturedStones', N'CHECK (CapturedStones >= 0)'),
    (N'GamePlayers', N'CK_GamePlayers_Result', N'CHECK (Result IN (''Pending'', ''Won'', ''Lost'', ''Surrendered'', ''Abandoned''))'),
    (N'GamePlayers', N'CK_GamePlayers_LeftAt', N'CHECK (LeftAt IS NULL OR LeftAt >= JoinedAt)'),
    (N'Moves', N'CK_Moves_TurnNumber', N'CHECK (TurnNumber > 0)'),
    (N'Moves', N'CK_Moves_Row', N'CHECK ([Row] BETWEEN 0 AND 8)'),
    (N'Moves', N'CK_Moves_Column', N'CHECK ([Column] BETWEEN 0 AND 8)'),
    (N'Moves', N'CK_Moves_CapturedStones', N'CHECK (CapturedStones >= 0)'),
    (N'GameEvents', N'CK_GameEvents_Type', N'CHECK (EventType IN (''GameStarted'', ''GameFinished'', ''Capture'', ''Disconnect'', ''Reconnect'', ''Abandon'', ''Surrender'', ''Timeout'', ''Move'', ''ActionRejected''))'),
    (N'Reports', N'CK_Reports_DifferentUsers', N'CHECK (ReporterId <> ReportedUserId)'),
    (N'Reports', N'CK_Reports_Category', N'CHECK (Category IN (''Chat'', ''Inactivity'', ''Manipulation''))'),
    (N'Sanctions', N'CK_Sanctions_Type', N'CHECK (SanctionType IN (''ChatMute'', ''TemporarySuspension''))'),
    (N'Sanctions', N'CK_Sanctions_Threshold', N'CHECK (Threshold >= 3 AND Threshold % 3 = 0)'),
    (N'Sanctions', N'CK_Sanctions_EndsAt', N'CHECK (EndsAt > StartedAt)'),
    (N'Sanctions', N'CK_Sanctions_RevokedAt', N'CHECK (RevokedAt IS NULL OR RevokedAt >= StartedAt)'),
    (N'Users', N'CK_Users_UserName_NotGuest', N'CHECK (LOWER(LTRIM(RTRIM(UserName))) <> N''guest'' AND LEFT(LOWER(LTRIM(RTRIM(UserName))), 6) <> N''guest-'')');
DECLARE @CreateChecks NVARCHAR(MAX);
SELECT @CreateChecks = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
    + QUOTENAME(TableName) + N' WITH CHECK ADD CONSTRAINT ' + QUOTENAME(ConstraintName)
    + N' ' + Definition + N';'), NCHAR(10)) FROM @Checks;

DECLARE @CreateFilteredIndexes NVARCHAR(MAX) = N'CREATE UNIQUE INDEX UX_FriendRequests_PendingPair
    ON dbo.FriendRequests (RequesterId, RecipientId)
    WHERE State = ''Pending'';
CREATE INDEX IX_Invitations_Recipient_State
    ON dbo.Invitations (RecipientId, State)
    WHERE RecipientId IS NOT NULL;
CREATE UNIQUE INDEX UX_Games_RoomId
    ON dbo.Games (RoomId)
    WHERE RoomId IS NOT NULL;
CREATE UNIQUE INDEX UX_GamePlayers_Game_User
    ON dbo.GamePlayers (GameId, UserId)
    WHERE UserId IS NOT NULL;
CREATE UNIQUE INDEX UX_GamePlayers_Game_GuestIdentity
    ON dbo.GamePlayers(GameId, GuestIdentityId) WHERE GuestIdentityId IS NOT NULL;';

DECLARE @Pass INT = 0;
DECLARE @SchemaCommitted BIT = 0;
DECLARE @ChecksRestored BIT = 0;
BEGIN TRY
    WHILE @Pass < 2
    BEGIN
        BEGIN TRANSACTION;
        SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
            + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' DROP CONSTRAINT '
            + QUOTENAME(name) + N';'), NCHAR(10)) FROM sys.foreign_keys;
        IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

        SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'DROP INDEX ' + QUOTENAME(name)
            + N' ON dbo.' + QUOTENAME(OBJECT_NAME(object_id)) + N';'), NCHAR(10))
        FROM sys.indexes WHERE object_id IN
            (SELECT OBJECT_ID(N'dbo.' + TableName) FROM @Tables)
            AND index_id > 0 AND is_primary_key = 0 AND is_unique_constraint = 0;
        IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

        SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
            + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' DROP CONSTRAINT '
            + QUOTENAME(name) + N';'), NCHAR(10)) FROM sys.objects
        WHERE type IN (N'C', N'D', N'UQ') AND parent_object_id IN
            (SELECT OBJECT_ID(N'dbo.' + TableName) FROM @Tables);
        IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

        ALTER TABLE dbo.Users ALTER COLUMN [UserName] NVARCHAR(15) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Users ALTER COLUMN [Email] NVARCHAR(254) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Users ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Credentials ALTER COLUMN [PasswordHash] VARCHAR(255) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Profiles ALTER COLUMN [Description] NVARCHAR(200) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.Sessions ALTER COLUMN [SessionTokenHash] CHAR(64) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Sessions ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.AuthenticationCodes ALTER COLUMN [CodeType] VARCHAR(30) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.AuthenticationCodes ALTER COLUMN [CodeHash] CHAR(64) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.FriendRequests ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Rooms ALTER COLUMN [InvitationCode] VARCHAR(10) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Rooms ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Invitations ALTER COLUMN [RecipientEmail] NVARCHAR(254) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.Invitations ALTER COLUMN [InvitationType] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Invitations ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Games ALTER COLUMN [GameType] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Games ALTER COLUMN [State] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Games ALTER COLUMN [EndReason] VARCHAR(30) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.GamePlayers ALTER COLUMN [GuestName] NVARCHAR(21) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.GamePlayers ALTER COLUMN [StoneColor] VARCHAR(10) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.GamePlayers ALTER COLUMN [Result] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.GameEvents ALTER COLUMN [EventType] VARCHAR(30) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.GameEvents ALTER COLUMN [Description] NVARCHAR(200) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.Reports ALTER COLUMN [Category] VARCHAR(20) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;
        ALTER TABLE dbo.Reports ALTER COLUMN [Description] NVARCHAR(200) COLLATE Latin1_General_100_CI_AI_SC NULL;
        ALTER TABLE dbo.Sanctions ALTER COLUMN [SanctionType] VARCHAR(30) COLLATE Latin1_General_100_CI_AI_SC NOT NULL;

        SELECT @Sql = STRING_AGG(CONVERT(NVARCHAR(MAX), N'ALTER TABLE dbo.'
            + QUOTENAME(legacy.TableName) + N' DROP COLUMN ' + QUOTENAME(legacy.ColumnName)
            + N';'), NCHAR(10)) FROM (VALUES
            (N'Games', N'CurrentTurnGamePlayerId'),
            (N'Games', N'BoardStateJson'),
            (N'Games', N'TurnDeadlineUtc'),
            (N'GameEvents', N'ActionId'),
            (N'GameEvents', N'ActionRequestJson'),
            (N'GameEvents', N'ActionResultJson') ) AS legacy(TableName, ColumnName)
        WHERE COL_LENGTH(N'dbo.' + legacy.TableName, legacy.ColumnName) IS NOT NULL;
        IF @Sql IS NOT NULL EXEC sys.sp_executesql @Sql;

        ALTER TABLE dbo.Users ADD CONSTRAINT DF_Users_State DEFAULT ('Active') FOR [State];

        ALTER TABLE dbo.Users ADD CONSTRAINT DF_Users_RegistrationDate DEFAULT (SYSUTCDATETIME()) FOR [RegistrationDate];

        ALTER TABLE dbo.Credentials ADD CONSTRAINT DF_Credentials_FailedAttempts DEFAULT (0) FOR [FailedAttempts];

        ALTER TABLE dbo.Profiles ADD CONSTRAINT DF_Profiles_AvatarId DEFAULT (1) FOR [AvatarId];

        ALTER TABLE dbo.Sessions ADD CONSTRAINT DF_Sessions_StartedAt DEFAULT (SYSUTCDATETIME()) FOR [StartedAt];

        ALTER TABLE dbo.Sessions ADD CONSTRAINT DF_Sessions_LastActivityAt DEFAULT (SYSUTCDATETIME()) FOR [LastActivityAt];

        ALTER TABLE dbo.Sessions ADD CONSTRAINT DF_Sessions_State DEFAULT ('Active') FOR [State];

        ALTER TABLE dbo.AuthenticationCodes ADD CONSTRAINT DF_AuthenticationCodes_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.AuthenticationCodes ADD CONSTRAINT DF_AuthenticationCodes_AttemptCount DEFAULT (0) FOR [AttemptCount];

        ALTER TABLE dbo.UserPreferences ADD CONSTRAINT DF_UserPreferences_SoundEnabled DEFAULT (1) FOR [SoundEnabled];

        ALTER TABLE dbo.UserPreferences ADD CONSTRAINT DF_UserPreferences_MusicEnabled DEFAULT (1) FOR [MusicEnabled];

        ALTER TABLE dbo.FriendRequests ADD CONSTRAINT DF_FriendRequests_State DEFAULT ('Pending') FOR [State];

        ALTER TABLE dbo.FriendRequests ADD CONSTRAINT DF_FriendRequests_RequestedAt DEFAULT (SYSUTCDATETIME()) FOR [RequestedAt];

        ALTER TABLE dbo.Friendships ADD CONSTRAINT DF_Friendships_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.Rooms ADD CONSTRAINT DF_Rooms_State DEFAULT ('Waiting') FOR [State];

        ALTER TABLE dbo.Rooms ADD CONSTRAINT DF_Rooms_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.Invitations ADD CONSTRAINT DF_Invitations_State DEFAULT ('Pending') FOR [State];

        ALTER TABLE dbo.Invitations ADD CONSTRAINT DF_Invitations_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.GameConfigurations ADD CONSTRAINT DF_GameConfigurations_CaptureGoal DEFAULT (1) FOR [CaptureGoal];

        ALTER TABLE dbo.Games ADD CONSTRAINT DF_Games_State DEFAULT ('Waiting') FOR [State];

        ALTER TABLE dbo.Games ADD CONSTRAINT DF_Games_StateVersion DEFAULT (0) FOR [StateVersion];

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT DF_GamePlayers_CapturedStones DEFAULT (0) FOR [CapturedStones];

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT DF_GamePlayers_Result DEFAULT ('Pending') FOR [Result];

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT DF_GamePlayers_JoinedAt DEFAULT (SYSUTCDATETIME()) FOR [JoinedAt];

        ALTER TABLE dbo.Moves ADD CONSTRAINT DF_Moves_PlayedAt DEFAULT (SYSUTCDATETIME()) FOR [PlayedAt];

        ALTER TABLE dbo.Moves ADD CONSTRAINT DF_Moves_CapturedStones DEFAULT (0) FOR [CapturedStones];

        ALTER TABLE dbo.GameEvents ADD CONSTRAINT DF_GameEvents_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.Reports ADD CONSTRAINT DF_Reports_CreatedAt DEFAULT (SYSUTCDATETIME()) FOR [CreatedAt];

        ALTER TABLE dbo.Sanctions ADD CONSTRAINT DF_Sanctions_StartedAt DEFAULT (SYSUTCDATETIME()) FOR [StartedAt];

        ALTER TABLE dbo.Users ADD CONSTRAINT UQ_Users_UserName UNIQUE (UserName);

        ALTER TABLE dbo.Users ADD CONSTRAINT UQ_Users_Email UNIQUE (Email);

        ALTER TABLE dbo.Sessions ADD CONSTRAINT UQ_Sessions_TokenHash UNIQUE (SessionTokenHash);

        ALTER TABLE dbo.Rooms ADD CONSTRAINT UQ_Rooms_InvitationCode UNIQUE (InvitationCode);

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT UQ_GamePlayers_Game_Player UNIQUE (GameId, GamePlayerId);

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT UQ_GamePlayers_Game_Color UNIQUE (GameId, StoneColor);

        ALTER TABLE dbo.GamePlayers ADD CONSTRAINT UQ_GamePlayers_Game_TurnOrder UNIQUE (GameId, TurnOrder);

        ALTER TABLE dbo.Moves ADD CONSTRAINT UQ_Moves_Player_Turn UNIQUE (GamePlayerId, TurnNumber);

        ALTER TABLE dbo.Reports ADD CONSTRAINT UQ_Reports_Reporter_Game UNIQUE (ReporterId, GameId);

        ALTER TABLE dbo.Sanctions ADD CONSTRAINT UQ_Sanctions_TriggeringReport UNIQUE (TriggeringReportId);

        ALTER TABLE dbo.Credentials WITH CHECK ADD CONSTRAINT FK_Credentials_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Profiles WITH CHECK ADD CONSTRAINT FK_Profiles_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Sessions WITH CHECK ADD CONSTRAINT FK_Sessions_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.AuthenticationCodes WITH CHECK ADD CONSTRAINT FK_AuthenticationCodes_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.UserPreferences WITH CHECK ADD CONSTRAINT FK_UserPreferences_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.FriendRequests WITH CHECK ADD CONSTRAINT FK_FriendRequests_Requester FOREIGN KEY (RequesterId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.FriendRequests WITH CHECK ADD CONSTRAINT FK_FriendRequests_Recipient FOREIGN KEY (RecipientId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Friendships WITH CHECK ADD CONSTRAINT FK_Friendships_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Friendships WITH CHECK ADD CONSTRAINT FK_Friendships_Friend FOREIGN KEY (FriendUserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Rooms WITH CHECK ADD CONSTRAINT FK_Rooms_Creator FOREIGN KEY (CreatorId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Invitations WITH CHECK ADD CONSTRAINT FK_Invitations_Room FOREIGN KEY (RoomId)
                REFERENCES dbo.Rooms (RoomId);

        ALTER TABLE dbo.Invitations WITH CHECK ADD CONSTRAINT FK_Invitations_Sender FOREIGN KEY (SenderId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Invitations WITH CHECK ADD CONSTRAINT FK_Invitations_Recipient FOREIGN KEY (RecipientId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Games WITH CHECK ADD CONSTRAINT FK_Games_Room FOREIGN KEY (RoomId)
                REFERENCES dbo.Rooms (RoomId);

        ALTER TABLE dbo.Games WITH CHECK ADD CONSTRAINT FK_Games_Configuration FOREIGN KEY (GameConfigurationId)
                REFERENCES dbo.GameConfigurations (GameConfigurationId);

        ALTER TABLE dbo.GamePlayers WITH CHECK ADD CONSTRAINT FK_GamePlayers_Game FOREIGN KEY (GameId)
                REFERENCES dbo.Games (GameId);

        ALTER TABLE dbo.GamePlayers WITH CHECK ADD CONSTRAINT FK_GamePlayers_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Moves WITH CHECK ADD CONSTRAINT FK_Moves_GamePlayer FOREIGN KEY (GamePlayerId)
                REFERENCES dbo.GamePlayers (GamePlayerId);

        ALTER TABLE dbo.GameEvents WITH CHECK ADD CONSTRAINT FK_GameEvents_Game FOREIGN KEY (GameId)
                REFERENCES dbo.Games (GameId);

        ALTER TABLE dbo.GameEvents WITH CHECK ADD CONSTRAINT FK_GameEvents_GamePlayer FOREIGN KEY (GameId, GamePlayerId)
                REFERENCES dbo.GamePlayers (GameId, GamePlayerId);

        ALTER TABLE dbo.Reports WITH CHECK ADD CONSTRAINT FK_Reports_Reporter FOREIGN KEY (ReporterId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Reports WITH CHECK ADD CONSTRAINT FK_Reports_ReportedUser FOREIGN KEY (ReportedUserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Reports WITH CHECK ADD CONSTRAINT FK_Reports_Game FOREIGN KEY (GameId)
                REFERENCES dbo.Games (GameId);

        ALTER TABLE dbo.Sanctions WITH CHECK ADD CONSTRAINT FK_Sanctions_User FOREIGN KEY (UserId)
                REFERENCES dbo.Users (UserId);

        ALTER TABLE dbo.Sanctions WITH CHECK ADD CONSTRAINT FK_Sanctions_TriggeringReport FOREIGN KEY (TriggeringReportId)
                REFERENCES dbo.Reports (ReportId);

        CREATE INDEX IX_Sessions_User_State_Expiry
            ON dbo.Sessions (UserId, State, ExpiresAt);

        CREATE INDEX IX_AuthenticationCodes_User_Type_Expiry
            ON dbo.AuthenticationCodes (UserId, CodeType, ExpiresAt);

        CREATE INDEX IX_FriendRequests_Recipient_State
            ON dbo.FriendRequests (RecipientId, State, RequestedAt DESC);

        CREATE INDEX IX_FriendRequests_Requester
            ON dbo.FriendRequests (RequesterId, RequestedAt DESC);

        CREATE INDEX IX_Friendships_FriendUserId ON dbo.Friendships (FriendUserId, UserId);

        CREATE INDEX IX_Rooms_Creator_State ON dbo.Rooms (CreatorId, State);

        CREATE INDEX IX_Invitations_Room_State ON dbo.Invitations (RoomId, State);

        CREATE INDEX IX_Invitations_Sender_Created
            ON dbo.Invitations (SenderId, CreatedAt DESC);

        CREATE INDEX IX_Games_Configuration ON dbo.Games (GameConfigurationId);

        CREATE INDEX IX_Games_State_Type ON dbo.Games (State, GameType);

        CREATE INDEX IX_GamePlayers_UserId ON dbo.GamePlayers (UserId);

        CREATE INDEX IX_Moves_GamePlayer_PlayedAt
            ON dbo.Moves (GamePlayerId, PlayedAt, MoveId);

        CREATE INDEX IX_GameEvents_Game_Created
            ON dbo.GameEvents (GameId, CreatedAt, GameEventId);

        CREATE INDEX IX_Reports_Target_Category_Created
            ON dbo.Reports (ReportedUserId, Category, CreatedAt DESC, ReporterId);

        CREATE INDEX IX_Sanctions_User_Dates
            ON dbo.Sanctions (UserId, SanctionType, StartedAt DESC, EndsAt);

        IF @Pass = 0
        BEGIN
            EXEC sys.sp_executesql @CreateFilteredIndexes;
            EXEC sys.sp_executesql @CreateChecks;
            ROLLBACK TRANSACTION;
        END
        ELSE
        BEGIN
            COMMIT TRANSACTION;
            SET @SchemaCommitted = 1;
        END;
        SET @Pass = @Pass + 1;
    END;

    IF CONVERT(SYSNAME, DATABASEPROPERTYEX(DB_NAME(), N'Collation'))
        <> N'Latin1_General_100_CI_AI_SC'
    BEGIN
        SET @Sql = N'ALTER DATABASE ' + QUOTENAME(DB_NAME())
            + N' COLLATE Latin1_General_100_CI_AI_SC;';
        EXEC sys.sp_executesql @Sql;
    END;

    BEGIN TRANSACTION;
    EXEC sys.sp_executesql @CreateFilteredIndexes;
    EXEC sys.sp_executesql @CreateChecks;
    COMMIT TRANSACTION;
    SET @ChecksRestored = 1;

    IF (SELECT COUNT(*) FROM sys.columns WHERE object_id IN
        (SELECT OBJECT_ID(N'dbo.' + TableName) FROM @Tables)) <> 109
        OR (SELECT COUNT(*) FROM sys.check_constraints) <> 48
        OR (SELECT COUNT(*) FROM sys.foreign_keys) <> 25
        OR (SELECT COUNT(*) FROM sys.default_constraints) <> 29
        OR (SELECT COUNT(*) FROM sys.indexes WHERE index_id > 0 AND object_id IN
            (SELECT OBJECT_ID(N'dbo.' + TableName) FROM @Tables)) <> 47
        THROW 51000, 'Final schema counts differ from Create-AtariGo.sql. Review the database.', 1;
    PRINT N'Schema aligned with Create-AtariGo.sql. Existing rows and IDs were preserved.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    IF @SchemaCommitted = 1 AND @ChecksRestored = 0
    BEGIN
        BEGIN TRANSACTION;
        EXEC sys.sp_executesql @CreateFilteredIndexes;
        EXEC sys.sp_executesql @CreateChecks;
        COMMIT TRANSACTION;
        PRINT N'Table changes were committed; CHECK constraints and filtered indexes were restored. Database collation may still need updating; close other connections and rerun this script.';
    END;
    THROW;
END CATCH;

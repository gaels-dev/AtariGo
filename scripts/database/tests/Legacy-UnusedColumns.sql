ALTER TABLE dbo.FriendRequests ADD RespondedAt DATETIME2(0) NULL;
ALTER TABLE dbo.GamePlayers ADD LeftAt DATETIME2(0) NULL;
ALTER TABLE dbo.Rooms ADD ExpiresAt DATETIME2(0) NULL;
ALTER TABLE dbo.GameEvents ADD GamePlayerId BIGINT NULL;

EXEC sys.sp_executesql N'ALTER TABLE dbo.FriendRequests WITH CHECK
    ADD CONSTRAINT CK_FriendRequests_Response CHECK
        ((State = ''Pending'' AND RespondedAt IS NULL)
            OR (State <> ''Pending'' AND RespondedAt IS NOT NULL));';
EXEC sys.sp_executesql N'ALTER TABLE dbo.GamePlayers WITH CHECK
    ADD CONSTRAINT CK_GamePlayers_LeftAt CHECK (LeftAt IS NULL OR LeftAt >= JoinedAt);';
EXEC sys.sp_executesql N'ALTER TABLE dbo.Rooms WITH CHECK
    ADD CONSTRAINT CK_Rooms_Expiry CHECK (ExpiresAt IS NULL OR ExpiresAt > CreatedAt);';
EXEC sys.sp_executesql N'ALTER TABLE dbo.GameEvents WITH CHECK
    ADD CONSTRAINT FK_GameEvents_GamePlayer FOREIGN KEY (GameId, GamePlayerId)
        REFERENCES dbo.GamePlayers (GameId, GamePlayerId);';

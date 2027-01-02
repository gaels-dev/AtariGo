ALTER TABLE dbo.Profiles ADD Description NVARCHAR(200) NULL;

CREATE TABLE dbo.UserPreferences
(
    UserId INT NOT NULL,
    SoundEnabled BIT NOT NULL
        CONSTRAINT DF_UserPreferences_SoundEnabled DEFAULT (1),
    MusicEnabled BIT NOT NULL
        CONSTRAINT DF_UserPreferences_MusicEnabled DEFAULT (1),
    CONSTRAINT PK_UserPreferences PRIMARY KEY (UserId),
    CONSTRAINT FK_UserPreferences_User FOREIGN KEY (UserId)
        REFERENCES dbo.Users (UserId)
);

CREATE TABLE dbo.Invitations
(
    InvitationId BIGINT IDENTITY(1, 1) NOT NULL,
    RoomId INT NOT NULL,
    SenderId INT NOT NULL,
    RecipientId INT NULL,
    RecipientEmail NVARCHAR(254) NULL,
    InvitationType VARCHAR(20) NOT NULL,
    State VARCHAR(20) NOT NULL
        CONSTRAINT DF_Invitations_State DEFAULT ('Pending'),
    CreatedAt DATETIME2(0) NOT NULL
        CONSTRAINT DF_Invitations_CreatedAt DEFAULT (SYSUTCDATETIME()),
    RespondedAt DATETIME2(0) NULL,
    CONSTRAINT PK_Invitations PRIMARY KEY (InvitationId),
    CONSTRAINT FK_Invitations_Room FOREIGN KEY (RoomId)
        REFERENCES dbo.Rooms (RoomId),
    CONSTRAINT FK_Invitations_Sender FOREIGN KEY (SenderId)
        REFERENCES dbo.Users (UserId),
    CONSTRAINT FK_Invitations_Recipient FOREIGN KEY (RecipientId)
        REFERENCES dbo.Users (UserId),
    CONSTRAINT CK_Invitations_Type CHECK
        (InvitationType IN ('User', 'Email')),
    CONSTRAINT CK_Invitations_Recipient CHECK
        ((InvitationType = 'User' AND RecipientId IS NOT NULL AND RecipientEmail IS NULL)
        OR (InvitationType = 'Email' AND RecipientId IS NULL AND RecipientEmail IS NOT NULL)),
    CONSTRAINT CK_Invitations_NotSelf CHECK (RecipientId IS NULL OR SenderId <> RecipientId),
    CONSTRAINT CK_Invitations_State
        CHECK (State IN ('Pending', 'Accepted', 'Rejected', 'Cancelled', 'Expired')),
    CONSTRAINT CK_Invitations_Response CHECK
        ((State = 'Pending' AND RespondedAt IS NULL)
        OR (State <> 'Pending' AND RespondedAt IS NOT NULL))
);

INSERT INTO dbo.Users (UserName, Email) VALUES (N'SchemaOwner', N'schema-owner@example.test');
DECLARE @OwnerId INT = CONVERT(INT, SCOPE_IDENTITY());
EXEC sys.sp_executesql
    N'INSERT INTO dbo.Profiles (UserId, AvatarId, Description) VALUES (@OwnerId, 5, N''Legacy profile'');',
    N'@OwnerId INT', @OwnerId;
INSERT INTO dbo.UserPreferences (UserId) VALUES (@OwnerId);
INSERT INTO dbo.Users (UserName, Email) VALUES (N'SchemaFriend', N'schema-friend@example.test');
DECLARE @FriendId INT = CONVERT(INT, SCOPE_IDENTITY());
INSERT INTO dbo.Rooms (InvitationCode, CreatorId) VALUES ('UPD123', @OwnerId);
DECLARE @RoomId INT = CONVERT(INT, SCOPE_IDENTITY());
INSERT INTO dbo.Invitations (RoomId, SenderId, RecipientId, InvitationType)
VALUES (@RoomId, @OwnerId, @FriendId, 'User');

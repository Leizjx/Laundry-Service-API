-- For Identity V3 SHA512/100000/16-byte salt/32-byte subkey hashes
-- stored as nvarchar (61 bytes plus one SQL padding byte).
-- Preserves both the original text and any existing PasswordHashLegacy column.
USE [LaundryDB];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'dbo.Users')
          AND name = N'PasswordHash' AND TYPE_NAME(user_type_id) = N'nvarchar'
    )
        THROW 50001, N'Expected PasswordHash to be nvarchar. No changes made.', 1;

    IF COL_LENGTH(N'dbo.Users', N'PasswordHashTextBackup') IS NOT NULL
       OR COL_LENGTH(N'dbo.Users', N'PasswordHashRepaired') IS NOT NULL
        THROW 50002, N'Repair or backup column already exists. No changes made.', 1;

    -- Lock rows until conversion completes. Reject any unexpected representation.
    IF EXISTS (
        SELECT 1 FROM dbo.Users WITH (TABLOCKX, HOLDLOCK)
        WHERE PasswordHash IS NULL
           OR DATALENGTH(PasswordHash) <> 62
           OR SUBSTRING(CONVERT(varbinary(max), PasswordHash), 1, 13)
                <> 0x0100000002000186A000000010
           OR SUBSTRING(CONVERT(varbinary(max), PasswordHash), 62, 1) <> 0x00
    )
        THROW 50003, N'Unexpected hash format or padding. Transaction rolled back.', 1;

    ALTER TABLE dbo.Users ADD PasswordHashRepaired varbinary(512) NULL;

    EXEC(N'
        UPDATE dbo.Users
        SET PasswordHashRepaired = SUBSTRING(CONVERT(varbinary(max), PasswordHash), 1, 61);

        ALTER TABLE dbo.Users ALTER COLUMN PasswordHashRepaired varbinary(512) NOT NULL;
        ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(512) NULL;
    ');

    EXEC sys.sp_rename N'dbo.Users.PasswordHash', N'PasswordHashTextBackup', N'COLUMN';
    EXEC sys.sp_rename N'dbo.Users.PasswordHashRepaired', N'PasswordHash', N'COLUMN';

    IF NOT EXISTS (
        SELECT 1 FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = N'20261114082611_ConvertPasswordHashToBytes'
    )
        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (N'20261114082611_ConvertPasswordHashToBytes', N'10.0.14');

    COMMIT TRANSACTION;
    PRINT N'Repair completed. Original password hashes preserved in PasswordHashTextBackup.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

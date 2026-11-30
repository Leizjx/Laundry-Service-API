-- Run against LaundryDB. Preserve original values in PasswordHashLegacy.
-- Handles Base64 hashes and Identity bytes previously inserted into nvarchar.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @hashType sysname;
    SELECT @hashType = TYPE_NAME(user_type_id)
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'PasswordHash';

    IF @hashType = N'nvarchar'
    BEGIN
        IF COL_LENGTH(N'dbo.Users', N'PasswordHashLegacy') IS NOT NULL
            OR COL_LENGTH(N'dbo.Users', N'PasswordHashBytes') IS NOT NULL
            THROW 50001, 'A backup or staging column already exists. Inspect it before conversion.', 1;

        ALTER TABLE dbo.Users ADD PasswordHashBytes varbinary(512) NULL;

        -- Defer compilation until the staging column exists.
        EXEC(N'
            UPDATE dbo.Users
            SET PasswordHashBytes = CAST(N'''' AS xml).value(
                ''xs:base64Binary(sql:column("PasswordHash"))'', ''varbinary(max)'')
            WHERE PasswordHash <> N''''
                AND PasswordHash COLLATE Latin1_General_100_BIN2 NOT LIKE N''%[^A-Za-z0-9+/=]%'';

            -- This project uses Identity V3 with a 32-byte subkey (V2 uses 49 bytes).
            -- SQL pads an odd byte count with 0x00 when converting binary to nvarchar.
            ;WITH RawHashes AS (
                SELECT Id, CONVERT(varbinary(max), PasswordHash) AS RawBytes
                FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
                WHERE PasswordHashBytes IS NULL
            ), ExpectedLengths AS (
                SELECT Id, RawBytes,
                    CASE
                        WHEN SUBSTRING(RawBytes, 1, 1) = 0x00 THEN CONVERT(bigint, 49)
                        WHEN SUBSTRING(RawBytes, 1, 1) = 0x01 AND DATALENGTH(RawBytes) >= 13
                            THEN 13 + CONVERT(bigint, CONVERT(int, SUBSTRING(RawBytes, 10, 4))) + 32
                    END AS ExpectedBytes
                FROM RawHashes
            )
            UPDATE u
            SET PasswordHashBytes = SUBSTRING(r.RawBytes, 1, CONVERT(int, r.ExpectedBytes))
            FROM dbo.Users u JOIN ExpectedLengths r ON r.Id = u.Id
            WHERE r.ExpectedBytes BETWEEN 49 AND 512
                AND (DATALENGTH(r.RawBytes) = r.ExpectedBytes
                    OR (DATALENGTH(r.RawBytes) = r.ExpectedBytes + 1
                        AND SUBSTRING(r.RawBytes, CONVERT(int, r.ExpectedBytes + 1), 1) = 0x00));

            IF EXISTS (
                SELECT 1 FROM dbo.Users
                WHERE PasswordHashBytes IS NULL OR NOT (
                    (SUBSTRING(PasswordHashBytes, 1, 1) = 0x00 AND DATALENGTH(PasswordHashBytes) = 49)
                    OR (
                        SUBSTRING(PasswordHashBytes, 1, 1) = 0x01
                        AND DATALENGTH(PasswordHashBytes) >= 45
                        AND CONVERT(int, SUBSTRING(PasswordHashBytes, 2, 4)) BETWEEN 0 AND 2
                        AND CONVERT(int, SUBSTRING(PasswordHashBytes, 6, 4)) > 0
                        AND CONVERT(int, SUBSTRING(PasswordHashBytes, 10, 4)) >= 16
                        AND CONVERT(bigint, CONVERT(int, SUBSTRING(PasswordHashBytes, 10, 4))) + 29
                            <= DATALENGTH(PasswordHashBytes)
                    )
                )
            )
                THROW 50002, ''Unrecognized Identity hash; conversion rolled back without changing original values.'', 1;

            ALTER TABLE dbo.Users ALTER COLUMN PasswordHashBytes varbinary(512) NOT NULL;
            ALTER TABLE dbo.Users ALTER COLUMN PasswordHash nvarchar(max) NULL;
        ');

        EXEC sys.sp_rename N'dbo.Users.PasswordHash', N'PasswordHashLegacy', 'COLUMN';
        EXEC sys.sp_rename N'dbo.Users.PasswordHashBytes', N'PasswordHash', 'COLUMN';
    END
    ELSE IF @hashType IS NULL OR @hashType <> N'varbinary'
        THROW 50003, 'PasswordHash is missing or has an unsupported SQL type.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = N'20261114082611_ConvertPasswordHashToBytes'
    )
        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (N'20261114082611_ConvertPasswordHashToBytes', N'10.0.14');

    COMMIT;
    PRINT 'PasswordHash uses binary storage. Original text values are retained in PasswordHashLegacy when converted.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK;
    THROW;
END CATCH;
GO

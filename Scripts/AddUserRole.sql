BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114025438_AddUserRole'
)
BEGIN
    ALTER TABLE [Users] ADD [Role] nvarchar(20) NOT NULL DEFAULT N'Customer';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114025438_AddUserRole'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261114025438_AddUserRole', N'10.0.14');
END;

COMMIT;
GO


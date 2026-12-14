using MediCare.DataAccess;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCare.DataAccess.Migrations
{
    /// <summary>
    /// Fixes "Cannot insert the value NULL into column 'UserBranchId'".
    ///
    /// The EF model already says UserBranchId is an IDENTITY column (database generates it),
    /// so EF never sends a value for it. In some databases the table was created without
    /// IDENTITY (and without the default values), so SQL Server got NULL and the insert failed.
    ///
    /// SQL Server cannot ALTER an existing column into IDENTITY, so this migration:
    ///   1. copies the existing rows to a temp table,
    ///   2. drops the old UserBranchId column and adds it back as INT IDENTITY(1,1) PRIMARY KEY,
    ///   3. puts the rows back with their ORIGINAL ids (IDENTITY_INSERT),
    ///   4. adds the missing default values for IsPrimary, IsActive and AssignedAt.
    ///
    /// Every step checks the database first, so on a database that is already correct
    /// (for example a new database made by Update-Database) this migration changes nothing.
    /// The model snapshot does not change, because the EF model was already correct.
    /// </summary>
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261214190000_FixUserBranchIdentity")]
    public partial class FixUserBranchIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1-3: make UserBranchId an IDENTITY column, keeping all rows and ids.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.UserBranch', N'U') IS NOT NULL
   AND COLUMNPROPERTY(OBJECT_ID(N'dbo.UserBranch'), N'UserBranchId', 'IsIdentity') = 0
BEGIN
    -- Safety check: if another table points to UserBranch, stop and change nothing.
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE referenced_object_id = OBJECT_ID(N'dbo.UserBranch'))
        THROW 50001, N'FixUserBranchIdentity: another table has a foreign key to UserBranch. Nothing was changed.', 1;

    -- Safety check: UserBranchId must not be used by any index other than the primary key.
    IF EXISTS (SELECT 1
               FROM sys.index_columns ic
               JOIN sys.indexes i ON i.object_id = ic.object_id AND i.index_id = ic.index_id
               JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
               WHERE ic.object_id = OBJECT_ID(N'dbo.UserBranch')
                 AND c.name = N'UserBranchId'
                 AND i.is_primary_key = 0)
        THROW 50002, N'FixUserBranchIdentity: an index other than the primary key uses UserBranchId. Nothing was changed.', 1;

    -- 1. Keep a copy of the current rows.
    SELECT * INTO #UserBranchBackup FROM dbo.UserBranch;
    DELETE FROM dbo.UserBranch;

    -- 2a. Drop the primary key (its name differs between databases).
    DECLARE @pk sysname = (SELECT name FROM sys.key_constraints
                           WHERE parent_object_id = OBJECT_ID(N'dbo.UserBranch') AND type = 'PK');
    DECLARE @sql nvarchar(max);
    IF @pk IS NOT NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.UserBranch DROP CONSTRAINT ' + QUOTENAME(@pk);
        EXEC sp_executesql @sql;
    END

    -- 2b. Drop a default value on the old column, if there is one.
    DECLARE @df sysname = (SELECT dc.name FROM sys.default_constraints dc
                           JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
                           WHERE dc.parent_object_id = OBJECT_ID(N'dbo.UserBranch') AND c.name = N'UserBranchId');
    IF @df IS NOT NULL
    BEGIN
        SET @sql = N'ALTER TABLE dbo.UserBranch DROP CONSTRAINT ' + QUOTENAME(@df);
        EXEC sp_executesql @sql;
    END

    -- 2c. Replace the column with an IDENTITY column.
    EXEC(N'ALTER TABLE dbo.UserBranch DROP COLUMN UserBranchId');
    EXEC(N'ALTER TABLE dbo.UserBranch ADD UserBranchId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserBranch PRIMARY KEY');

    -- 3. Put the rows back with their original ids.
    DECLARE @cols nvarchar(max) = (SELECT STRING_AGG(QUOTENAME(name), N', ')
                                   FROM sys.columns
                                   WHERE object_id = OBJECT_ID(N'dbo.UserBranch') AND is_computed = 0);
    SET @sql = N'SET IDENTITY_INSERT dbo.UserBranch ON;
          INSERT INTO dbo.UserBranch (' + @cols + N') SELECT ' + @cols + N' FROM #UserBranchBackup;
          SET IDENTITY_INSERT dbo.UserBranch OFF;';
    EXEC sp_executesql @sql;

    DROP TABLE #UserBranchBackup;
END
");

            // Step 4: default values the EF model expects. EF does not send IsPrimary when it is false,
            // so without this default the next error would be "Cannot insert NULL into column 'IsPrimary'".
            AddDefaultIfMissing(migrationBuilder, "IsPrimary", "DF_UserBranch_IsPrimary", "0");
            AddDefaultIfMissing(migrationBuilder, "IsActive", "DF_UserBranch_IsActive", "1");
            AddDefaultIfMissing(migrationBuilder, "AssignedAt", "DF_UserBranch_AssignedAt", "SYSDATETIME()");
        }

        private static void AddDefaultIfMissing(MigrationBuilder migrationBuilder, string column, string name, string value)
        {
            migrationBuilder.Sql($@"
IF COL_LENGTH(N'dbo.UserBranch', N'{column}') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.default_constraints dc
                   JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
                   WHERE dc.parent_object_id = OBJECT_ID(N'dbo.UserBranch') AND c.name = N'{column}')
    ALTER TABLE dbo.UserBranch ADD CONSTRAINT {name} DEFAULT ({value}) FOR {column};
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to undo: going back would only bring the NULL error back.
        }
    }
}

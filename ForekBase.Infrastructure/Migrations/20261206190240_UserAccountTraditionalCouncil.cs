using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Records which traditional council a user account belongs to. Phase H.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Nothing in the system recorded this. The tenant on the account is a licensing
    /// boundary — one tenant holds many councils — so it could separate customers but never
    /// answer whose council a signed-in user belonged to. Every screen in the module took the
    /// council from the query string and trusted it, which put another council's members a
    /// URL edit away for anyone inside the same tenant.
    /// </para>
    /// <para>
    /// <b>Nullable, and left null for every existing account.</b> Null means the account is
    /// not confined to one council, which is exactly what the administrators who exist today
    /// are, so this migration changes no behaviour on its own. Confinement begins when
    /// somebody assigns a council to an account, which is the deliberate act that should
    /// cause it. The alternative — guessing each account's council from its tenant — is only
    /// correct for a tenant holding one council, and would have confined administrators by
    /// accident in every tenant holding more.
    /// </para>
    /// <para>
    /// The foreign key and index are written by hand rather than configured on the entity. A
    /// navigation property would have made <c>UserAccount</c>, which is deliberately exempt
    /// from tenant isolation so that sign-in can find a user before a tenant is known, hold a
    /// reference to <c>TraditionalCouncil</c>, which is filtered by both tenant and council —
    /// and EF Core composes query filters across required navigations in ways that are easy
    /// to get wrong and hard to see. The column carries the identifier; the constraint keeps
    /// it honest; neither needs a navigation to do its job.
    /// </para>
    /// </remarks>
    public partial class UserAccountTraditionalCouncil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guards. Each states the condition it refuses to proceed under, so a failure
            // names the reason instead of surfacing as a sea of SQL errors.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'Authentication' AND t.name = 'UserAccount')
    THROW 50120, 'Authentication.UserAccount does not exist. Apply the earlier migrations first.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'MasterData' AND t.name = 'TraditionalCouncil')
    THROW 50121, 'MasterData.TraditionalCouncil does not exist, so the foreign key cannot be created.', 1;

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserAccount')
             AND name = 'TraditionalCouncilId')
    THROW 50122, 'Authentication.UserAccount.TraditionalCouncilId already exists. This migration has already been applied.', 1;
");

            migrationBuilder.Sql(@"
ALTER TABLE [Authentication].[UserAccount]
    ADD [TraditionalCouncilId] uniqueidentifier NULL;
");

            // NO ACTION on purpose, and the same choice the rest of the module makes: a
            // council that still has user accounts pointing at it should fail to delete
            // loudly rather than quietly cut those accounts loose or take them with it.
            migrationBuilder.Sql(@"
ALTER TABLE [Authentication].[UserAccount]
    ADD CONSTRAINT [FK_UserAccount_TraditionalCouncil]
    FOREIGN KEY ([TraditionalCouncilId])
    REFERENCES [MasterData].[TraditionalCouncil] ([Id])
    ON DELETE NO ACTION;
");

            // Filtered to the rows it is about. The query filters read the council from the
            // signed-in user's claim rather than from this table, so this index is not for
            // them: it is for asking the opposite question - which accounts belong to this
            // council - which is what administering a council's users needs.
            migrationBuilder.Sql(@"
CREATE INDEX [IX_UserAccount_TraditionalCouncilId]
    ON [Authentication].[UserAccount] ([TraditionalCouncilId])
    WHERE [TraditionalCouncilId] IS NOT NULL;
");

            // No backfill. Every existing account stays unconfined, deliberately; see the
            // remarks above for why guessing from the tenant would be wrong.

            // Verification. A migration that silently half-applied is worse than one that
            // failed, so each piece is checked to exist before this is called done.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.columns
               WHERE object_id = OBJECT_ID('Authentication.UserAccount')
                 AND name = 'TraditionalCouncilId'
                 AND is_nullable = 1
                 AND system_type_id = TYPE_ID('uniqueidentifier'))
    THROW 50123, 'TraditionalCouncilId was not created as a nullable uniqueidentifier.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = 'FK_UserAccount_TraditionalCouncil'
                 AND parent_object_id = OBJECT_ID('Authentication.UserAccount')
                 AND is_disabled = 0)
    THROW 50124, 'FK_UserAccount_TraditionalCouncil is missing or disabled.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_UserAccount_TraditionalCouncilId'
                 AND object_id = OBJECT_ID('Authentication.UserAccount')
                 AND has_filter = 1)
    THROW 50125, 'IX_UserAccount_TraditionalCouncilId is missing or is not filtered.', 1;

IF EXISTS (SELECT 1 FROM [Authentication].[UserAccount] WHERE [TraditionalCouncilId] IS NOT NULL)
    THROW 50126, 'An account was confined to a council by this migration. It backfills nothing.', 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Dropped in the reverse order they were created, and each only if present, so
            // reverting a partially applied Up does not fail on the piece that never existed.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.indexes
           WHERE name = 'IX_UserAccount_TraditionalCouncilId'
             AND object_id = OBJECT_ID('Authentication.UserAccount'))
    DROP INDEX [IX_UserAccount_TraditionalCouncilId] ON [Authentication].[UserAccount];

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_UserAccount_TraditionalCouncil')
    ALTER TABLE [Authentication].[UserAccount] DROP CONSTRAINT [FK_UserAccount_TraditionalCouncil];

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserAccount')
             AND name = 'TraditionalCouncilId')
    ALTER TABLE [Authentication].[UserAccount] DROP COLUMN [TraditionalCouncilId];
");
        }
    }
}

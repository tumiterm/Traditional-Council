-- <copyright>
--     Copyright © Forek ICT.
-- </copyright>
-- Purpose:         Demo data for the local development database.
--
-- WHY THIS FILE EXISTS
-- --------------------
-- Verifying a feature by driving the screens needs records to drive them with, and those
-- records were being re-typed, or re-invented in a throwaway database, every time. This
-- script is the record of what the local database is seeded with, so that nobody has to
-- recreate it and so that two people checking the same feature are looking at the same data.
--
-- HOW TO RUN IT
-- -------------
--     cd ForekBase.Infrastructure/Data/Seed
--     sqlcmd -S "(localdb)\MSSQLLocalDB" -d tms_local -E -I -l 60 -i local-demo-data.sql
--
-- It is idempotent: every insert is guarded, so running it twice changes nothing and running
-- it after a partial run fills in only what is missing. It never deletes and never updates
-- anything a person may have changed by hand.
--
-- WHAT IT ASSUMES
-- ---------------
-- The application has started once against this database, so the migrations have run and the
-- bootstrap tenant and administrator exist (DatabaseSeederHostedService creates those; this
-- script does not, because the administrator's password belongs in user-secrets and not in a
-- file in the repository). The clerk account below copies the administrator's stored password
-- hash, so the clerk signs in with the same password as the administrator — no password text
-- appears here or anywhere else in the repository.
--
-- WHAT IT CREATES
-- ---------------
--   Municipality   Thabo Mofutsanyana
--   Councils       Bakoena (three villages), Mokoena (one village)
--   Members        one in each council, so that confining an account to one of them is
--                  visible as a difference in what the register shows
--   Account        clerk@forek.co.za, unconfined, to be confined from the Assign Roles screen
--   Providers      Tshiame Hardware (Bakoena), Makeneng Spaza (Mokoena, owned by a resident),
--                  Maluti Undertakers (no village, so shared with every council) and
--                  Tshiame Panelbeaters (deactivated)
--   Residents      Thandi and Lindiwe, and four men of initiation age: Teboho (18),
--                  Katleho (16, in Mokoena), Tumelo (20) and Thabang (19)
--   Chiefs         Kgosi Mopeli and Kgosi Tshabalala, with a headsman under each, so that
--                  an event has somebody to be organised by
--   Ceremonies     one that Mokoena added itself, "Ukubuyisa ha Mokoena", on top of the
--                  twenty-three the migration and the startup seeder share with every
--                  council - so the ceremonies screen has a row belonging to one council
--                  and a Bakoena clerk can be shown not seeing it
--   Events         Memelo 2027 (scheduled), Mkhehlo 2026 (completed), Harvest Celebration
--                  (postponed, no end date), Umhlanga 2027 (Mokoena), a withdrawn clan
--                  meeting, Letsema 2027 (under a ceremony the enum never had) and
--                  Ukubuyisa ha Radebe (under Mokoena's own ceremony)
--   Schools        Tshiame and Makeneng (approved, each holding a permit), Tshepiso
--                  (pending, no permit, so not approvable and not offered for placement)
--                  and Qholaqhoe (withdrawn)
--   Initiates      Teboho and Katleho placed for 2027, Tumelo's 2026 season closed
--                  successfully, and one record of a fatality
--
-- Two councils in one tenant is the arrangement that matters: the tenant is the licensing
-- boundary and holds both, which is why tenant isolation alone never confined a clerk to a
-- council, and why there is a council claim at all.

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TenantId uniqueidentifier = (SELECT TOP 1 Id FROM Authentication.Tenant ORDER BY CreatedOn);

IF @TenantId IS NULL
BEGIN
    THROW 60001, 'No tenant exists. Start the application against this database once so the bootstrap tenant and administrator are created, then run this script again.', 1;
END

DECLARE @MunicipalityId uniqueidentifier = '11111111-1111-1111-1111-111111111111';
DECLARE @BakoenaId      uniqueidentifier = '33333333-3333-3333-3333-333333333333';
DECLARE @MokoenaId      uniqueidentifier;
DECLARE @Now            datetime2 = SYSUTCDATETIME();
DECLARE @By             nvarchar(100) = N'local-demo-data.sql';

-------------------------------------------------------------------------------
-- Municipality
-------------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM Location.Municipality WHERE Id = @MunicipalityId)
BEGIN
    -- Municipality is tenant-exempt: it has no TenantId column, because municipal
    -- boundaries are the same for every tenant.
    INSERT INTO Location.Municipality (Id, Name, Category, Province, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive)
    VALUES (@MunicipalityId, N'Thabo Mofutsanyana', 0, 0, @By, @Now, @By, @Now, 1);
END

-------------------------------------------------------------------------------
-- Councils. Bakoena has a fixed id because the tests and the notes refer to it;
-- Mokoena is matched by name, because it already exists with a generated id.
-------------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM MasterData.TraditionalCouncil WHERE Id = @BakoenaId)
   AND NOT EXISTS (SELECT 1 FROM MasterData.TraditionalCouncil WHERE Name = N'Bakoena Traditional Council' AND TenantId = @TenantId)
BEGIN
    INSERT INTO MasterData.TraditionalCouncil (Id, Name, Province, MunicipalityId, EstablishedDate, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES (@BakoenaId, N'Bakoena Traditional Council', 0, @MunicipalityId, @Now, @By, @Now, @By, @Now, 1, @TenantId);
END

SELECT @BakoenaId = Id FROM MasterData.TraditionalCouncil
WHERE Name = N'Bakoena Traditional Council' AND TenantId = @TenantId;

IF NOT EXISTS (SELECT 1 FROM MasterData.TraditionalCouncil WHERE Name = N'Mokoena Traditional Council' AND TenantId = @TenantId)
BEGIN
    INSERT INTO MasterData.TraditionalCouncil (Id, Name, Province, MunicipalityId, EstablishedDate, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES (NEWID(), N'Mokoena Traditional Council', 0, @MunicipalityId, @Now, @By, @Now, @By, @Now, 1, @TenantId);
END

SELECT @MokoenaId = Id FROM MasterData.TraditionalCouncil
WHERE Name = N'Mokoena Traditional Council' AND TenantId = @TenantId;

-------------------------------------------------------------------------------
-- Villages. Language, Culture and Tribe are int enums, not names: 0 is the
-- first member of each, which is all a demo village needs.
-------------------------------------------------------------------------------
-- Mahlakeng is seeded INACTIVE on purpose. A village a council has marked
-- inactive can no longer be chosen as the area a member answers for, but the
-- people living there are still that council's residents — and the resident
-- picker got that wrong at first, offering two of Bakoena's own residents back
-- to Bakoena labelled as outsiders. Keeping one inactive village in the data is
-- what makes that case reachable by hand as well as by test.
DECLARE @Villages TABLE (
    Id uniqueidentifier, Name nvarchar(100), CouncilId uniqueidentifier, IsActive bit);

INSERT INTO @Villages (Id, Name, CouncilId, IsActive) VALUES
    ('66666666-6666-6666-6666-66666666AAAA', N'Mahlakeng', @BakoenaId, 0),
    ('66666666-6666-6666-6666-66666666BBBB', N'Tshiame',   @BakoenaId, 1),
    ('66666666-6666-6666-6666-66666666CCCC', N'Makeneng',  @MokoenaId, 1);

INSERT INTO MasterData.Villages
    (Id, Name, Description, Code, FoundedDate, Region, Language, Culture, Tribe,
     LandHectares, Population, Latitude, Longitude, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
SELECT v.Id, v.Name, N'Demo village', NULL, @Now, N'Free State', 0, 0, 0,
       120, 2500, -28.25, 28.75, v.CouncilId,
       @By, @Now, @By, @Now, v.IsActive, @TenantId
FROM @Villages v
WHERE NOT EXISTS (SELECT 1 FROM MasterData.Villages e WHERE e.Id = v.Id)
  AND NOT EXISTS (SELECT 1 FROM MasterData.Villages e WHERE e.Name = v.Name AND e.TenantId = @TenantId);

-------------------------------------------------------------------------------
-- One member in each council. The ID numbers are Luhn-valid South African ID
-- numbers, because the application's validator rejects anything else; they are
-- invented, and belong to nobody.
--
-- MembershipReference follows the TCM-00001 shape the service generates, and
-- the numbers start high enough (900xx) that the next one the service hands out
-- cannot collide with these.
-------------------------------------------------------------------------------
DECLARE @Members TABLE (
    Id uniqueidentifier, CouncilId uniqueidentifier, VillageId uniqueidentifier,
    FullName nvarchar(100), LastName nvarchar(100), IDNumber nvarchar(20),
    Position int, Reference nvarchar(50));

INSERT INTO @Members VALUES
    ('77777777-7777-7777-7777-77777777AAAA', @BakoenaId, '66666666-6666-6666-6666-66666666AAAA',
     N'Thabo', N'Mokoena', N'7505065800089', 1, N'TCM-90001'),
    ('77777777-7777-7777-7777-77777777BBBB', @MokoenaId, '66666666-6666-6666-6666-66666666CCCC',
     N'Palesa', N'Radebe', N'8001015009087', 1, N'TCM-90002'),
    -- A second Bakoena member, so that a committee can have both a chairperson and
    -- an ordinary member on it. Position 0 is the ordinary seat, of which there may
    -- be many, so this does not collide with Thabo's chairpersonship.
    ('77777777-7777-7777-7777-77777777CCCC', @BakoenaId, '66666666-6666-6666-6666-66666666AAAA',
     N'Dineo', N'Letsie', N'7506155800005', 0, N'TCM-90003');

INSERT INTO MasterData.CouncilMembers
    (Id, TraditionalCouncilId, VillageId, AppointmentDate, TermStart, TermEnd, Position,
     Name, FullName, LastName, IDNumber, MembershipReference, MembershipStatus,
     AppointmentType, AppointingAuthority, AppointmentReference,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
SELECT m.Id, m.CouncilId, m.VillageId, @Now, @Now, NULL, m.Position,
       m.FullName + N' ' + m.LastName, m.FullName, m.LastName, m.IDNumber, m.Reference, 0,
       0, N'Premier of the Free State', N'DEMO-APPT-' + RIGHT(m.Reference, 5),
       @By, @Now, @By, @Now, 1, @TenantId
FROM @Members m
WHERE NOT EXISTS (SELECT 1 FROM MasterData.CouncilMembers e WHERE e.Id = m.Id)
  AND NOT EXISTS (SELECT 1 FROM MasterData.CouncilMembers e WHERE e.IDNumber = m.IDNumber AND e.TenantId = @TenantId)
  AND NOT EXISTS (SELECT 1 FROM MasterData.CouncilMembers e WHERE e.MembershipReference = m.Reference AND e.TenantId = @TenantId);

-------------------------------------------------------------------------------
-- A second account to confine, so that confinement can be checked on somebody
-- other than the person doing the confining. It copies the administrator's
-- stored password hash: same password, no password text in this file. It is
-- left unconfined on purpose — assigning the council is the thing being
-- checked, and it is done from the Assign Roles screen.
-------------------------------------------------------------------------------
DECLARE @AdminPassword nvarchar(max) =
    (SELECT TOP 1 Password FROM Authentication.UserAccount
     WHERE Username = N'admin@forek.co.za' ORDER BY CreatedOn);

IF @AdminPassword IS NULL
BEGIN
    THROW 60002, 'The bootstrap administrator admin@forek.co.za was not found, so there is no password hash to copy for the clerk account. Start the application against this database once and run this script again.', 1;
END

IF NOT EXISTS (SELECT 1 FROM Authentication.UserAccount WHERE Username = N'clerk@forek.co.za')
BEGIN
    INSERT INTO Authentication.UserAccount
        (Id, Name, LastName, Username, Password, IsEmailVerified, Role,
         CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES ('88888888-8888-8888-8888-88888888AAAA', N'Lerato', N'Clerk', N'clerk@forek.co.za',
            @AdminPassword, 1, 7, @By, @Now, @By, @Now, 1, @TenantId);
END

-------------------------------------------------------------------------------
-- Bakoena's determined size, so that requirement 41's empty ordinary seats have
-- something to be empty against. Twelve seats with one chairperson serving and
-- the other four named offices vacant shows as seven empty ordinary seats.
--
-- Mokoena deliberately has no rule row: a council with no determined size is
-- the other case the register has to handle, and it has to say so rather than
-- show no empty seats and let that read as a full council.
-------------------------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM MasterData.CouncilCompositionRule WHERE TraditionalCouncilId = @BakoenaId)
BEGIN
    INSERT INTO MasterData.CouncilCompositionRule
        (Id, TraditionalCouncilId, MaximumMembers,
         RequireEveryVillageRepresented, RequireSeniorTraditionalLeaderSeat,
         RequireSingleOccupantPositionsFilled, DeterminedBy, DeterminedOn,
         CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES (NEWID(), @BakoenaId, 12, 0, 0, 0,
            N'The Premier''s determination of 12 March 2024', '2024-03-12',
            @By, @Now, @By, @Now, 1, @TenantId);
END

-------------------------------------------------------------------------------
-- The clerk's role. Permissions are table-driven: without a role the clerk
-- signs in and then gets 403 from the authorisation middleware on every screen.
-- SuperAdmin is the only role the bootstrap seeder creates, so it is the one
-- granted here. What is being demonstrated is confinement to a council, which
-- is a different boundary from what a role lets somebody do.
--
-- Phase G note: there is still no narrower council-clerk role, and there is no
-- screen anywhere for creating one — `RoleService` exists and nothing reaches
-- it. Phase G built granting roles to a member, not authoring the roles
-- themselves, so SuperAdmin remains the only role in the system.
--
-- Phase G moves this grant: see the system-access block further down, which
-- revokes it on the account and re-grants it against Palesa's seat, so that
-- requirement 52 has something real to withdraw.
--
-- Name follows the stored convention "<user id lowercased>:<role name>".
-------------------------------------------------------------------------------
DECLARE @ClerkId uniqueidentifier =
    (SELECT TOP 1 Id FROM Authentication.UserAccount WHERE Username = N'clerk@forek.co.za');
DECLARE @SuperAdminRoleId uniqueidentifier =
    (SELECT TOP 1 Id FROM Authentication.Role WHERE Name = N'SuperAdmin');

IF @ClerkId IS NOT NULL AND @SuperAdminRoleId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Authentication.UserRole WHERE UserId = @ClerkId AND RoleId = @SuperAdminRoleId)
BEGIN
    INSERT INTO Authentication.UserRole (Id, UserId, RoleId, Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive)
    VALUES (NEWID(), @ClerkId, @SuperAdminRoleId,
            LOWER(CAST(@ClerkId AS nvarchar(40))) + N':SuperAdmin',
            @By, @Now, @By, @Now, 1);
END

-------------------------------------------------------------------------------
-- Bakoena's committees. Phase F, requirements 22 and 23.
--
-- A finance committee with a subcommittee under it, so the one-level structure
-- the screen renders has something to render; Thabo chairs the finance
-- committee and Dineo sits on it as an ordinary member, which is what makes the
-- occupancy rule visible (try to add a second chairperson and the service
-- refuses).
--
-- The two denormalised columns are written the way the service writes them:
-- TraditionalCouncilId from the committee, IsSingleOccupant from the position's
-- own rule. The filtered unique indexes read both, so a row seeded with either
-- of them wrong would quietly defeat the rule it is meant to demonstrate.
--
-- Mokoena deliberately has no committees: a council with none is the other
-- case the screen has to handle, and it has to say so in words.
-------------------------------------------------------------------------------
DECLARE @FinanceId  uniqueidentifier = '99999999-9999-9999-9999-99999999AAAA';
DECLARE @AuditId    uniqueidentifier = '99999999-9999-9999-9999-99999999BBBB';
DECLARE @ThaboId    uniqueidentifier = '77777777-7777-7777-7777-77777777AAAA';
DECLARE @DineoId    uniqueidentifier = '77777777-7777-7777-7777-77777777CCCC';

IF NOT EXISTS (SELECT 1 FROM MasterData.CouncilCommittee WHERE Id = @FinanceId)
BEGIN
    INSERT INTO MasterData.CouncilCommittee
        (Id, TraditionalCouncilId, ParentCommitteeId, Name, TermsOfReference,
         EstablishedOn, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES
        (@FinanceId, @BakoenaId, NULL, N'Finance Committee',
         N'Oversees the council''s books and reports to the full council each quarter.',
         '2025-03-01', @By, @Now, @By, @Now, 1, @TenantId),
        (@AuditId, @BakoenaId, @FinanceId, N'Audit Subcommittee',
         N'Reviews the annual audit on behalf of the Finance Committee.',
         '2025-06-01', @By, @Now, @By, @Now, 1, @TenantId);
END

IF NOT EXISTS (SELECT 1 FROM MasterData.CouncilCommitteeMember WHERE CouncilCommitteeId = @FinanceId)
   AND EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE Id = @ThaboId)
   AND EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE Id = @DineoId)
BEGIN
    INSERT INTO MasterData.CouncilCommitteeMember
        (Id, CouncilCommitteeId, TraditionalCouncilMemberId, Position,
         TraditionalCouncilId, IsSingleOccupant, ServedFrom, ServedUntil,
         Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES
        -- Position 1 is Chairperson, which is single-occupant.
        (NEWID(), @FinanceId, @ThaboId, 1, @BakoenaId, 1, '2025-03-01', NULL,
         N'Thabo Mokoena', @By, @Now, @By, @Now, 1, @TenantId),
        -- Position 0 is the ordinary committee member, of whom there may be many.
        (NEWID(), @FinanceId, @DineoId, 0, @BakoenaId, 0, '2025-03-01', NULL,
         N'Dineo Letsie', @By, @Now, @By, @Now, 1, @TenantId),
        -- And the same member on the subcommittee, which is allowed: occupancy is
        -- within a committee, not within the council.
        (NEWID(), @AuditId, @DineoId, 3, @BakoenaId, 1, '2025-06-01', NULL,
         N'Dineo Letsie', @By, @Now, @By, @Now, 1, @TenantId);
END

-------------------------------------------------------------------------------
-- A committee that has been disbanded, so the "show disbanded" filter and the
-- profile's disbanded badge have something real to show.
--
-- This one was created through the screens during Phase F's verification and is
-- reproduced here with the identifier it was given, so that a fresh database
-- and the working one agree. Its single seat is closed on the date it was
-- disbanded, with the reason written onto the seat, which is what the service
-- does — not something arranged here for the look of it.
-------------------------------------------------------------------------------
DECLARE @LandId uniqueidentifier = '77782DC2-7BE1-4A1C-8770-B3B2DE729612';

IF NOT EXISTS (SELECT 1 FROM MasterData.CouncilCommittee WHERE Id = @LandId)
   AND NOT EXISTS (SELECT 1 FROM MasterData.CouncilCommittee
                   WHERE TraditionalCouncilId = @BakoenaId AND Name = N'Land Allocation Committee')
BEGIN
    INSERT INTO MasterData.CouncilCommittee
        (Id, TraditionalCouncilId, ParentCommitteeId, Name, TermsOfReference,
         EstablishedOn, DisbandedOn, DisbandReason,
         CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
    VALUES (@LandId, @BakoenaId, NULL, N'Land Allocation Committee',
            N'Advises the council on applications for residential sites.',
            '2025-08-01', '2026-09-30',
            N'The council took land allocation back to the full council.',
            @By, @Now, @By, @Now, 1, @TenantId);

    IF EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE Id = @DineoId)
    BEGIN
        INSERT INTO MasterData.CouncilCommitteeMember
            (Id, CouncilCommitteeId, TraditionalCouncilMemberId, Position,
             TraditionalCouncilId, IsSingleOccupant, ServedFrom, ServedUntil, EndReason,
             Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
        VALUES (NEWID(), @LandId, @DineoId, 1, @BakoenaId, 1,
                '2025-08-01', '2026-09-30',
                N'The council took land allocation back to the full council.',
                N'Dineo Letsie', @By, @Now, @By, @Now, 1, @TenantId);
    END
END

-------------------------------------------------------------------------------
-- System access. Phase G, requirements 29, 30, 31, 32 and 52.
--
-- Three states, because the access panel reads differently in each and a demo
-- database with only one of them teaches the wrong thing:
--
--   Thabo  — no system account at all, which is what most members are.
--   Dineo  — an account of her own, holding SuperAdmin **on the account**
--            rather than through her seat, so the panel shows a role as held
--            and refuses to grant it through the membership as well.
--   Palesa — the clerk's account, holding SuperAdmin **through her seat**, so
--            suspending her membership withdraws it and reinstating her gives
--            it back. That is requirement 52 with something real to take away.
--
-- Dineo's account was created through the screens during Phase G's
-- verification and is reproduced with the identifier it was given, so a fresh
-- database and the working one agree. It copies the administrator's stored
-- password hash: same password, no password text in this file.
--
-- It is left **inactive**, which is not an oversight. This tenant has no
-- product key, so `RegisterAsync` validated the licence, found none and
-- created the account inactive with an advisory saying so — a licensed seat is
-- a licensed seat whether the person is a council member or not. That is what
-- the application actually did, so it is what this records.
-------------------------------------------------------------------------------
DECLARE @DineoAccountId uniqueidentifier = 'F87383C1-CB3C-49E3-8B12-27B071FD722C';
DECLARE @PalesaId       uniqueidentifier = '77777777-7777-7777-7777-77777777BBBB';

IF @SuperAdminRoleId IS NOT NULL AND EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE Id = @DineoId)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM Authentication.UserAccount WHERE Id = @DineoAccountId)
       AND NOT EXISTS (SELECT 1 FROM Authentication.UserAccount WHERE Username = N'dineo.letsie@bakoena.test')
    BEGIN
        INSERT INTO Authentication.UserAccount
            (Id, Name, LastName, Username, Password, IsEmailVerified, ActivationCode,
             ResetPasswordCode, Role, TraditionalCouncilId,
             CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, TenantId)
        VALUES (@DineoAccountId, N'Dineo', N'Letsie', N'dineo.letsie@bakoena.test',
                @AdminPassword, 0, NEWID(), N'', 1, @BakoenaId,
                @By, @Now, @By, @Now, 0, @TenantId);
    END

    -- Requirement 29's link. The filtered unique index allows one account per
    -- current membership, so this is checked rather than assumed.
    UPDATE MasterData.CouncilMembers
       SET UserAccountId = @DineoAccountId, ModifiedBy = @By, ModifiedOn = @Now
     WHERE Id = @DineoId
       AND UserAccountId IS NULL
       AND NOT EXISTS (SELECT 1 FROM MasterData.CouncilMembers o
                       WHERE o.UserAccountId = @DineoAccountId AND o.IsActive = 1);

    -- Held on the account, not through the seat: TraditionalCouncilMemberId
    -- stays null, which is what makes the panel show it as the account's own.
    IF NOT EXISTS (SELECT 1 FROM Authentication.UserRole
                   WHERE UserId = @DineoAccountId AND RoleId = @SuperAdminRoleId)
    BEGIN
        INSERT INTO Authentication.UserRole
            (Id, UserId, RoleId, TraditionalCouncilMemberId, WithdrawnWithMembership,
             Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive)
        VALUES (NEWID(), @DineoAccountId, @SuperAdminRoleId, NULL, 0,
                N'UserRole-' + LOWER(CAST(@DineoAccountId AS nvarchar(40))) + N'-'
                    + LOWER(CAST(@SuperAdminRoleId AS nvarchar(40))),
                @By, @Now, @By, @Now, 1);
    END
END

-- Palesa's seat carries the clerk's access. The account grant made further up
-- is revoked rather than deleted — that is what the screens do, and the revoked
-- row is the record that the access was once held in its own right.
IF @ClerkId IS NOT NULL AND @SuperAdminRoleId IS NOT NULL
   AND EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE Id = @PalesaId)
BEGIN
    UPDATE MasterData.CouncilMembers
       SET UserAccountId = @ClerkId, ModifiedBy = @By, ModifiedOn = @Now
     WHERE Id = @PalesaId
       AND UserAccountId IS NULL
       AND NOT EXISTS (SELECT 1 FROM MasterData.CouncilMembers o
                       WHERE o.UserAccountId = @ClerkId AND o.IsActive = 1);

    IF EXISTS (SELECT 1 FROM MasterData.CouncilMembers
               WHERE Id = @PalesaId AND UserAccountId = @ClerkId)
    BEGIN
        -- One live grant of a role per account: the account's own goes inactive
        -- before the seat's is inserted, or IX_UserRole_User_Role_Active refuses
        -- the second row — correctly.
        UPDATE Authentication.UserRole
           SET IsActive = 0, ModifiedBy = @By, ModifiedOn = @Now
         WHERE UserId = @ClerkId
           AND RoleId = @SuperAdminRoleId
           AND TraditionalCouncilMemberId IS NULL
           AND IsActive = 1;

        IF NOT EXISTS (SELECT 1 FROM Authentication.UserRole
                       WHERE UserId = @ClerkId AND RoleId = @SuperAdminRoleId
                         AND TraditionalCouncilMemberId = @PalesaId)
        BEGIN
            INSERT INTO Authentication.UserRole
                (Id, UserId, RoleId, TraditionalCouncilMemberId, WithdrawnWithMembership,
                 Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive)
            VALUES (NEWID(), @ClerkId, @SuperAdminRoleId, @PalesaId, 0,
                    N'UserRole-' + LOWER(CAST(@ClerkId AS nvarchar(40))) + N'-'
                        + LOWER(CAST(@SuperAdminRoleId AS nvarchar(40))),
                    @By, @Now, @By, @Now, 1);
        END
    END
END

-------------------------------------------------------------------------------
-- A section and a resident in each council. Phase H, second pass.
--
-- Both tables carry a denormalised TraditionalCouncilId that the application never
-- lets a caller set: ApplicationDbContext.StampCouncilFromVillage derives it from the
-- village on every save. Raw SQL goes round that, so the inserts below have to do what
-- the stamp would have done - and they take it from the village by join rather than
-- writing a literal, so there is no second place holding an opinion about it.
--
-- One of each per council is the point. With everything under one council, a clerk
-- confined to the other sees an empty screen, and an empty screen proves nothing: it
-- looks the same whether the filter works or the table is empty.
-------------------------------------------------------------------------------
DECLARE @Sections TABLE (
    Id uniqueidentifier, VillageId uniqueidentifier, SectionName nvarchar(100));

INSERT INTO @Sections (Id, VillageId, SectionName) VALUES
    ('AAAAAAAA-0000-4000-8000-0000000AA001', '66666666-6666-6666-6666-66666666BBBB', N'Tshiame Section A'),
    ('AAAAAAAA-0000-4000-8000-0000000AA002', '66666666-6666-6666-6666-66666666CCCC', N'Makeneng Section A');

INSERT INTO MasterData.VillageSection
    (Id, VillageId, TraditionalCouncilId, SectionType, SectionName, Code, Description,
     Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT s.Id, s.VillageId, v.TraditionalCouncilId, 0, s.SectionName, NULL, N'Demo section',
       s.SectionName, @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Sections s
  JOIN MasterData.Villages v ON v.Id = s.VillageId
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.VillageSection e WHERE e.Id = s.Id)
   AND NOT EXISTS (SELECT 1 FROM MasterData.VillageSection e
                    WHERE e.VillageId = s.VillageId AND e.Name = s.SectionName);

-- A resident needs a ward, contact details, a qualification and an address before they
-- can exist at all: five required relationships, which is why this is longer than it
-- looks like it ought to be.
-- Gender and the date of birth are columns here rather than constants in the insert
-- because module 05 reads both: an initiate's eligibility is decided on his age, and the
-- four men below are the only residents on this database whose age the age rule has
-- anything to say about. Thandi and Lindiwe keep the values they were seeded with.
DECLARE @Residents TABLE (
    Id uniqueidentifier, FirstName nvarchar(100), Surname nvarchar(100),
    IDNumber nvarchar(20), VillageId uniqueidentifier, WardNumber int,
    WardId uniqueidentifier, ContactId uniqueidentifier,
    QualificationId uniqueidentifier, AddressId uniqueidentifier,
    Gender int, DateOfBirth date);

INSERT INTO @Residents (Id, FirstName, Surname, IDNumber, VillageId, WardNumber,
                        WardId, ContactId, QualificationId, AddressId,
                        Gender, DateOfBirth) VALUES
    ('BBBBBBBB-0000-4000-8000-0000000BB001', N'Thandi', N'Mofokeng', N'8203015800085',
     '66666666-6666-6666-6666-66666666BBBB', 701,
     'BBBBBBBB-0000-4000-8000-0000000B7001', 'BBBBBBBB-0000-4000-8000-0000000BC001',
     'BBBBBBBB-0000-4000-8000-0000000BD001', 'BBBBBBBB-0000-4000-8000-0000000BE001',
     1, '1985-06-15'),
    ('BBBBBBBB-0000-4000-8000-0000000BB002', N'Lindiwe', N'Sithole', N'8506155800081',
     '66666666-6666-6666-6666-66666666CCCC', 702,
     'BBBBBBBB-0000-4000-8000-0000000B7002', 'BBBBBBBB-0000-4000-8000-0000000BC002',
     'BBBBBBBB-0000-4000-8000-0000000BD002', 'BBBBBBBB-0000-4000-8000-0000000BE002',
     1, '1985-06-15'),

    -- Teboho is 18 and consents for himself.
    ('BBBBBBBB-0000-4000-8000-0000000BB003', N'Teboho', N'Mofokeng', N'0803145800086',
     '66666666-6666-6666-6666-66666666BBBB', 703,
     'BBBBBBBB-0000-4000-8000-0000000B7003', 'BBBBBBBB-0000-4000-8000-0000000BC003',
     'BBBBBBBB-0000-4000-8000-0000000BD003', 'BBBBBBBB-0000-4000-8000-0000000BE003',
     0, '2008-03-14'),

    -- Katleho is 16, so his registration is the one that needs a parent's consent
    -- recorded against it. He is in Mokoena, so the clerk confined there can see him.
    ('BBBBBBBB-0000-4000-8000-0000000BB004', N'Katleho', N'Sithole', N'1002025800087',
     '66666666-6666-6666-6666-66666666CCCC', 704,
     'BBBBBBBB-0000-4000-8000-0000000B7004', 'BBBBBBBB-0000-4000-8000-0000000BC004',
     'BBBBBBBB-0000-4000-8000-0000000BD004', 'BBBBBBBB-0000-4000-8000-0000000BE004',
     0, '2010-02-02'),

    -- Tumelo is 20 and came home: his is the closed, successful season.
    ('BBBBBBBB-0000-4000-8000-0000000BB005', N'Tumelo', N'Radebe', N'0609095800088',
     '66666666-6666-6666-6666-66666666BBBB', 705,
     'BBBBBBBB-0000-4000-8000-0000000B7005', 'BBBBBBBB-0000-4000-8000-0000000BC005',
     'BBBBBBBB-0000-4000-8000-0000000BD005', 'BBBBBBBB-0000-4000-8000-0000000BE005',
     0, '2006-09-09'),

    -- Thabang is in Tshepiso, and his record is the fatality. It is invented, like
    -- everything else in this file, and it is here because the register exists for it:
    -- the banner, the required description, and the refusal to withdraw the record
    -- cannot be looked at on a screen without a row that has one.
    ('BBBBBBBB-0000-4000-8000-0000000BB006', N'Thabang', N'Mokoena', N'0707075800089',
     'E3532155-E417-447D-A4DA-3F11A6E5E47A', 706,
     'BBBBBBBB-0000-4000-8000-0000000B7006', 'BBBBBBBB-0000-4000-8000-0000000BC006',
     'BBBBBBBB-0000-4000-8000-0000000BD006', 'BBBBBBBB-0000-4000-8000-0000000BE006',
     0, '2007-07-07');

-- Wards are public government geography and deliberately not tenant-scoped, so these
-- carry no TenantId. The numbers are high on purpose: a ward number is unique within
-- its municipality, and 701 to 706 will not collide with a real one.
INSERT INTO Location.Ward (Id, Number, Description, MunicipalityId,
                           CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version)
SELECT r.WardId, r.WardNumber, N'Demo ward for ' + r.FirstName, @MunicipalityId,
       @By, @Now, @By, @Now, 1, N'1.0.0'
  FROM @Residents r
 WHERE NOT EXISTS (SELECT 1 FROM Location.Ward e WHERE e.Id = r.WardId)
   AND NOT EXISTS (SELECT 1 FROM Location.Ward e
                    WHERE e.Number = r.WardNumber AND e.MunicipalityId = @MunicipalityId);

INSERT INTO MasterData.Contacts (Id, PrimaryCellphoneNumber, Email, TenantId)
SELECT r.ContactId, N'0820000701', LOWER(r.FirstName) + N'@residents.test', @TenantId
  FROM @Residents r
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Contacts e WHERE e.Id = r.ContactId);

INSERT INTO MasterData.Qualifications (Id, HighestGradePassed, HasPostMatricQualification, Status,
                                       Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT r.QualificationId, 0, 0, 0,
       N'Qualification for ' + r.FirstName, @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Residents r
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Qualifications e WHERE e.Id = r.QualificationId);

INSERT INTO Location.Addresses (Id, StreetLine, city, Province, PostalCode, AddressType,
                                CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT r.AddressId, N'1 Main Road', N'Phuthaditjhaba', 1, 9866, 0,
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Residents r
 WHERE NOT EXISTS (SELECT 1 FROM Location.Addresses e WHERE e.Id = r.AddressId);

INSERT INTO MasterData.Members
    (Id, FullName, LastName, IDNumber, Title, Gender, Race, IsForeigner, IsDisabled,
     IsEmployed, IsDeceased, DateOfBirth, YearOfDwellership, ContactDetailsId,
     QualificationId, AddressId, WardId, VillageId, TraditionalCouncilId,
     Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT r.Id, r.FirstName, r.Surname, r.IDNumber, 1, r.Gender, 0, 0, 0,
       0, 0, r.DateOfBirth, 2005, r.ContactId,
       r.QualificationId, r.AddressId, r.WardId, r.VillageId, v.TraditionalCouncilId,
       r.FirstName + N' ' + r.Surname, @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Residents r
  JOIN MasterData.Villages v ON v.Id = r.VillageId
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Members e WHERE e.Id = r.Id)
   AND NOT EXISTS (SELECT 1 FROM MasterData.Members e WHERE e.IDNumber = r.IDNumber);

-------------------------------------------------------------------------------
-- A municipal ward only one council has declared, and a councillor holding it.
--
-- Module 04's councillor list is derived from the wards a council has declared, not
-- from a column on the councillor: a ward councillor commonly serves communities under
-- more than one traditional council, so the person is shared and the visibility is
-- each council's own. Phase H made that derivation real - it had been reading every
-- declaration in the tenant.
--
-- Both councils here declare ward 7, which is the arrangement requirement 19 is about
-- and which makes a councillor visible to both. That cannot show the confinement, so
-- Bakoena alone declares ward 12 and Sipho Khumalo holds it: the administrator sees
-- him, a clerk confined to Mokoena does not. The ward is found by number rather than
-- by id, because its id was generated on this database and is not a fact anyone can
-- write down in advance.
-------------------------------------------------------------------------------
DECLARE @Ward12Id uniqueidentifier =
    (SELECT TOP 1 Id FROM Location.Ward WHERE Number = 12 AND MunicipalityId = @MunicipalityId);
DECLARE @SiphoId uniqueidentifier = 'CCCCCCCC-0000-4000-8000-0000000CC001';

IF @Ward12Id IS NOT NULL
BEGIN
    INSERT INTO MasterData.TraditionalCouncilMunicipalWard
        (Id, TraditionalCouncilId, WardId, Notes,
         Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
    SELECT NEWID(), @BakoenaId, @Ward12Id, N'Declared so that one council sees a councillor the other does not',
           N'Ward 12', @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
     WHERE NOT EXISTS (SELECT 1 FROM MasterData.TraditionalCouncilMunicipalWard e
                        WHERE e.TraditionalCouncilId = @BakoenaId AND e.WardId = @Ward12Id);

    -- Councillor is shared across councils on purpose and carries no TenantId column.
    INSERT INTO MasterData.Councillor
        (Id, Title, FullName, LastName, IdNumber, PartyAffiliation, MunicipalityId,
         AppointmentStatus, CouncillorType, Gender, Race, TermStartDate,
         CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version)
    SELECT @SiphoId, 1, N'Sipho', N'Khumalo', N'7506125800085', N'Independent', @MunicipalityId,
           0, 0, 0, 0, '2021-11-01',
           @By, @Now, @By, @Now, 1, N'1.0.0'
     WHERE NOT EXISTS (SELECT 1 FROM MasterData.Councillor e WHERE e.IdNumber = N'7506125800085');

    -- The assignment is what the derivation actually reads. One substantive councillor
    -- per ward is enforced by an index, so this is guarded on the ward and not just on
    -- the person.
    INSERT INTO Location.CouncillorWard
        (Id, CouncillorId, WardId, StartedOn, EndedOn, IsSubstantive, EndReason,
         Name, CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version)
    SELECT NEWID(), @SiphoId, @Ward12Id, '2021-11-01', NULL, 1, NULL,
           N'Sipho Khumalo - Ward 12', @By, @Now, @By, @Now, 1, N'1.0.0'
     WHERE EXISTS (SELECT 1 FROM MasterData.Councillor e WHERE e.Id = @SiphoId)
       AND NOT EXISTS (SELECT 1 FROM Location.CouncillorWard e
                        WHERE e.WardId = @Ward12Id AND e.EndedOn IS NULL AND e.IsSubstantive = 1);
END

-------------------------------------------------------------------------------
-- Service providers: one in each council's village, one shared, one owned by a
-- resident. The ServiceProvider slice.
--
-- The point of these four is the three cases the register has to tell apart. Two are
-- registered in a village, one in each council, so a clerk confined to Mokoena sees
-- Makeneng Spaza and not Tshiame Hardware. One has no village at all and is seen by both,
-- which is how an undertaker serving the district is recorded without inventing a village
-- to put them in. And one points at a resident as its owner rather than repeating her
-- name and number, which is requirement 3's "no second copy of a person".
--
-- TraditionalCouncilId is taken from the village BY JOIN and never typed, the same as the
-- sections and residents above: it is derived from the village by the application on every
-- save, and a seed that hard-codes it is a seed that can disagree with itself.
-------------------------------------------------------------------------------
DECLARE @Providers TABLE (
    Id uniqueidentifier,
    ContactId uniqueidentifier,
    Name nvarchar(200),
    VillageId uniqueidentifier NULL,
    OwnerId uniqueidentifier NULL,
    ProviderType int,
    BusinessType int,
    Phone nvarchar(20),
    Email nvarchar(200),
    Reg nvarchar(50),
    Descr nvarchar(400));

INSERT INTO @Providers VALUES
    -- Bakoena's own, in Tshiame.
    ('DDDDDDDD-0000-4000-8000-0000000DD001', 'DDDDDDDD-0000-4000-8000-0000000DC001',
     N'Tshiame Hardware', '66666666-6666-6666-6666-66666666BBBB', NULL,
     3, 0, N'0821110001', N'info@tshiamehardware.co.za', N'2018/114477/07',
     N'Cement, timber, tools and hardware.'),

    -- Mokoena's own, in Makeneng, owned by Lindiwe Sithole - a resident of that village.
    ('DDDDDDDD-0000-4000-8000-0000000DD002', 'DDDDDDDD-0000-4000-8000-0000000DC002',
     N'Makeneng Spaza', '66666666-6666-6666-6666-66666666CCCC',
     'BBBBBBBB-0000-4000-8000-0000000BB002',
     7, 0, N'0821110002', N'makenengspaza@gmail.com', N'2020/556677/07',
     N'General dealer and airtime.'),

    -- Shared: no village, so every council of the tenant sees it.
    ('DDDDDDDD-0000-4000-8000-0000000DD003', 'DDDDDDDD-0000-4000-8000-0000000DC003',
     N'Maluti Undertakers', NULL, NULL,
     6, 4, N'0821110003', N'maluti@undertakers.co.za', N'2011/223344/07',
     N'Funeral services across the district.'),

    -- Deactivated, in Tshiame. Here so the register has a closed row to show, and so the
    -- "a deactivated provider does not hold its name" rule has something to demonstrate.
    ('DDDDDDDD-0000-4000-8000-0000000DD004', 'DDDDDDDD-0000-4000-8000-0000000DC004',
     N'Tshiame Panelbeaters', '66666666-6666-6666-6666-66666666BBBB', NULL,
     3, 0, N'0821110004', NULL, N'2015/998877/07',
     N'Closed in 2026. Kept because projects still reference it.');

INSERT INTO MasterData.Contacts (Id, PrimaryCellphoneNumber, SecondaryCellphoneNumber, Email, TenantId)
SELECT p.ContactId, p.Phone, NULL, p.Email, @TenantId
  FROM @Providers p
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Contacts e WHERE e.Id = p.ContactId);

INSERT INTO dbo.ServiceProviders
    (Id, Name, Description, ContactPerson, ServiceProviderType, YearsOfExperience,
     ContactDetailsId, BusinessType, RegistrationNumber, AdminRemark, OperatingLicense,
     OperationalStatus, VillageId, CommunityMemberId, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT p.Id, p.Name, p.Descr, N'Thabo Letsie', p.ProviderType, 7,
       p.ContactId, p.BusinessType, p.Reg, NULL, NULL,
       CASE WHEN p.Id = 'DDDDDDDD-0000-4000-8000-0000000DD004' THEN 3 ELSE 2 END,
       p.VillageId, p.OwnerId,
       v.TraditionalCouncilId,
       @By, @Now, @By, @Now,
       CASE WHEN p.Id = 'DDDDDDDD-0000-4000-8000-0000000DD004' THEN 0 ELSE 1 END,
       N'1.0.0', @TenantId
  FROM @Providers p
  LEFT JOIN MasterData.Villages v ON v.Id = p.VillageId
 WHERE NOT EXISTS (SELECT 1 FROM dbo.ServiceProviders e WHERE e.Id = p.Id);

-------------------------------------------------------------------------------
-- Module 05: cultural life - events, initiation schools and initiates
--
-- All three registers derive their council from a row that already has one, and the
-- derivation is the point of the rows below: an event's council and a school's come from
-- their village, an initiate's from the resident being initiated. Nothing here states a
-- council directly - every TraditionalCouncilId is read off the owning row by a join, the
-- same way the migration backfilled the three columns and the same way
-- ApplicationDbContext stamps them on every save. A row whose council disagreed with its
-- owner would show up in the last line of the summary at the bottom of this script.
--
-- An event is organised by a headsman, and a headsman serves under a chief, so two of each
-- come first. They are seeded with fixed identifiers rather than looked up, because a
-- register of events cannot be driven at all without a headsman to pick from the list.
-------------------------------------------------------------------------------
DECLARE @BakoenaChiefId  uniqueidentifier = 'AAAAAAAA-0000-4000-8000-0000000AC001';
DECLARE @MokoenaChiefId  uniqueidentifier = 'AAAAAAAA-0000-4000-8000-0000000AC002';
DECLARE @LetsieId        uniqueidentifier = 'AAAAAAAA-0000-4000-8000-0000000AD001';
DECLARE @RadebeId        uniqueidentifier = 'AAAAAAAA-0000-4000-8000-0000000AD002';

DECLARE @Chiefs TABLE (
    Id uniqueidentifier, FullName nvarchar(100), Surname nvarchar(100),
    IDNumber nvarchar(20), Tribe int);

INSERT INTO @Chiefs (Id, FullName, Surname, IDNumber, Tribe) VALUES
    (@BakoenaChiefId, N'Mopeli',     N'Mopeli',     N'6001015800081', 3),
    (@MokoenaChiefId, N'Tshabalala', N'Tshabalala', N'6203015800082', 3);

-- Title 7 is Chief; tribe 3 is Sotho; appointment status 0 is Active.
INSERT INTO MasterData.Chief
    (Id, Title, FullName, LastName, IDNumber, Gender, InstalledDate, IsGovernmentRecognized,
     RecognitionDate, ClanName, AppointmentStatus, Tribe, Name,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT c.Id, 7, c.FullName, c.Surname, c.IDNumber, 0, '2005-03-01', 1,
       '2005-06-01', c.Surname, 0, c.Tribe, N'Kgosi ' + c.FullName,
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Chiefs c
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Chief e WHERE e.Id = c.Id)
   AND NOT EXISTS (SELECT 1 FROM MasterData.Chief e WHERE e.IDNumber = c.IDNumber);

DECLARE @Headsmen TABLE (
    Id uniqueidentifier, FullName nvarchar(100), Surname nvarchar(100),
    IDNumber nvarchar(20), ChiefId uniqueidentifier);

INSERT INTO @Headsmen (Id, FullName, Surname, IDNumber, ChiefId) VALUES
    (@LetsieId, N'Letsie', N'Letsie', N'7004015800083', @BakoenaChiefId),
    (@RadebeId, N'Radebe', N'Radebe', N'7206015800084', @MokoenaChiefId);

-- A headsman carries no council of his own: he is placed by his jurisdictions, and an
-- event's council comes from the village it is held in, not from who organises it.
INSERT INTO MasterData.Headsman
    (Id, Title, FullName, LastName, IDNumber, AppointedDate, AppointmentStatus, ChiefId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT h.Id, 0, h.FullName, h.Surname, h.IDNumber, '2019-04-01', 0, h.ChiefId,
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Headsmen h
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.Headsman e WHERE e.Id = h.Id)
   AND NOT EXISTS (SELECT 1 FROM MasterData.Headsman e WHERE e.IDNumber = h.IDNumber);

-- A headsman's jurisdictions, which are what the registration form's village list is built
-- from: picking the organiser calls Village/GetVillagesByHeadsman, and that reads the
-- villages he holds jurisdiction over - through the council filter, so a clerk is offered
-- only their own council's. Without these rows the event form has an empty village list
-- and, now that a village is required, no event can be registered through it at all.
DECLARE @Jurisdictions TABLE (
    Id uniqueidentifier, HeadsmanId uniqueidentifier, VillageId uniqueidentifier);

INSERT INTO @Jurisdictions (Id, HeadsmanId, VillageId) VALUES
    ('AAAAAAAA-0000-4000-8000-0000000AE001', @LetsieId, '66666666-6666-6666-6666-66666666BBBB'),
    ('AAAAAAAA-0000-4000-8000-0000000AE002', @LetsieId, 'E3532155-E417-447D-A4DA-3F11A6E5E47A'),
    ('AAAAAAAA-0000-4000-8000-0000000AE003', @RadebeId, '66666666-6666-6666-6666-66666666CCCC');

INSERT INTO MasterData.HeadmanJurisdiction
    (Id, HeadsmanId, VillageId, VillageSectionId, AssignedOn, Notes, Name,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT j.Id, j.HeadsmanId, j.VillageId, NULL, '2019-04-01',
       N'Whole village', v.Name, @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Jurisdictions j
  JOIN MasterData.Villages v ON v.Id = j.VillageId
 WHERE NOT EXISTS (SELECT 1 FROM MasterData.HeadmanJurisdiction e WHERE e.Id = j.Id)
   AND NOT EXISTS (SELECT 1 FROM MasterData.HeadmanJurisdiction e
                    WHERE e.HeadsmanId = j.HeadsmanId AND e.VillageId = j.VillageId
                      AND e.VillageSectionId IS NULL);

-------------------------------------------------------------------------------
-- Cultural events
--
-- Statuses: 0 Scheduled, 1 Postponed, 2 Cancelled, 3 Rescheduled, 4 Moved, 5 Completed.
-- Ceremony types: 0 Initiation, 3 Umhlanga, 10 HarvestCelebration, 12 ClanMeeting.
-- Audiences: 0 WholeCommunity, 1 Elders, 2 Women, 6 ChiefsAndLeaders.
-- Significance: 0 High, 1 Medium, 2 Low. Tribes: 1 Zulu, 3 Sotho.
--
-- Mkhehlo below is in the past and Completed, which is what a register mostly holds and
-- which the registration screen itself would refuse today - an event being scheduled
-- cannot already have finished. It is here because the screen has to be able to show a
-- season that is over.
-------------------------------------------------------------------------------
-- The ceremony is named, not numbered. It used to be an enum ordinal written straight into
-- the row; it is a row in Events.CulturalCeremonyType now, and this script looks it up by
-- name so that it fails loudly if the standard list and this file ever disagree, instead of
-- quietly filing a reed dance under something else. The lookup is per tenant, because the
-- seeded list is seeded once per tenant.
--
-- A council of its own is added too - Mokoena's "Ukubuyisa ha Mokoena" - so the ceremonies
-- screen has a row that is one council's rather than everybody's, and so the Bakoena clerk
-- can be shown not seeing it.
-------------------------------------------------------------------------------
DECLARE @MokoenaCeremonyId uniqueidentifier = 'EEEEEEEE-0000-4000-8000-0000000EC001';

INSERT INTO Events.CulturalCeremonyType
    (Id, Name, Description, DisplayOrder, IsSystem, LegacyOrdinal, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT @MokoenaCeremonyId, N'Ukubuyisa ha Mokoena',
       N'Mokoena''s own form of the bringing-home ceremony. Added by the council, so no other council lists it.',
       95, 0, NULL, 'E63AE26A-EA64-4E5B-89F5-FE15C4BA34A9',
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
 WHERE NOT EXISTS (SELECT 1 FROM Events.CulturalCeremonyType x WHERE x.Id = @MokoenaCeremonyId);

DECLARE @Events TABLE (
    Id uniqueidentifier, Name nvarchar(200), VillageId uniqueidentifier,
    HeadsmanId uniqueidentifier, StartDate date, EndDate date, Status int,
    Ceremony nvarchar(150), Tribe int, Audience int, Significance int, IsActive bit,
    Descr nvarchar(500), Notes nvarchar(500));

INSERT INTO @Events (Id, Name, VillageId, HeadsmanId, StartDate, EndDate, Status,
                     Ceremony, Tribe, Audience, Significance, IsActive, Descr, Notes) VALUES
    ('EEEEEEEE-0000-4000-8000-0000000EE001', N'Memelo 2027',
     '66666666-6666-6666-6666-66666666BBBB', @LetsieId, '2027-06-18', '2027-06-20', 0,
     N'Initiation (Ulwaluko / Lebollo)', 3, 0, 0, 1,
     N'The coming-of-age ceremony that closes the winter initiation season.',
     N'The great place is to be prepared the week before.'),

    ('EEEEEEEE-0000-4000-8000-0000000EE002', N'Mkhehlo 2026',
     'E3532155-E417-447D-A4DA-3F11A6E5E47A', @LetsieId, '2026-09-05', '2026-09-07', 5,
     N'Initiation (Ulwaluko / Lebollo)', 3, 0, 1, 1,
     N'Held in Tshepiso and completed.',
     N'The season is over; the register has to be able to show one that is.'),

    -- No end date: a one-day ceremony is the ordinary case, and registering one used to
    -- throw straight out of the service.
    ('EEEEEEEE-0000-4000-8000-0000000EE003', N'Harvest Celebration 2027',
     '66666666-6666-6666-6666-66666666BBBB', @LetsieId, '2027-04-10', NULL, 1,
     N'Harvest Celebration', 3, 1, 1, 1,
     N'Postponed until the maize is in.',
     N'Postponed on the chief''s instruction; a new date has not been set.'),

    ('EEEEEEEE-0000-4000-8000-0000000EE004', N'Umhlanga 2027',
     '66666666-6666-6666-6666-66666666CCCC', @RadebeId, '2027-09-01', '2027-09-03', 0,
     N'Umhlanga (Reed Dance)', 1, 2, 0, 1,
     N'The reed dance, held at Makeneng.',
     N'Mokoena''s event: a clerk confined to Bakoena must not see this row.'),

    -- Withdrawn, so the register has a closed row and the name is released.
    ('EEEEEEEE-0000-4000-8000-0000000EE005', N'Clan Meeting (February)',
     '66666666-6666-6666-6666-66666666CCCC', @RadebeId, '2027-02-14', NULL, 2,
     N'Clan Meeting (Imbizo / Pitso)', 1, 6, 2, 0,
     N'Cancelled and withdrawn.',
     N'Withdrawn because the meeting was folded into the February council sitting.'),

    -- A Letsema. It is here because it is the event that found the gap: under the enum the
    -- only type that fitted the communal work party was "Other".
    ('EEEEEEEE-0000-4000-8000-0000000EE006', N'Letsema 2027',
     '66666666-6666-6666-6666-66666666BBBB', @LetsieId, '2027-03-07', NULL, 0,
     N'Letsema (Communal Work Party)', 3, 0, 1, 1,
     N'The village works Mme Dlamini''s field after her husband''s death.',
     N'Registered under a ceremony the enum did not have.'),

    -- Under Mokoena's own ceremony, which no other council lists.
    ('EEEEEEEE-0000-4000-8000-0000000EE007', N'Ukubuyisa ha Radebe',
     '66666666-6666-6666-6666-66666666CCCC', @RadebeId, '2027-05-22', NULL, 0,
     N'Ukubuyisa ha Mokoena', 1, 0, 0, 1,
     N'The bringing home of the late headman''s spirit.',
     N'Registered under a ceremony Mokoena added itself.');

-- An inner join on the ceremony name, deliberately: an event whose ceremony this script
-- cannot find is left out and the count below reports the shortfall, rather than being
-- written against whatever ordinal happened to be first.
INSERT INTO Events.CulturalEvents
    (Id, Name, Description, StartDate, EndDate, TribeName, CeremonyTypeId, Audience,
     Status, ResourceLink, HeadsmanId,
     Notes, Significance, WardId, VillageId, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT e.Id, e.Name, e.Descr, e.StartDate, e.EndDate, e.Tribe, c.Id, e.Audience,
       e.Status, NULL, e.HeadsmanId,
       e.Notes, e.Significance, NULL, e.VillageId,
       v.TraditionalCouncilId,
       @By, @Now, @By, @Now, e.IsActive, N'1.0.0', @TenantId
  FROM @Events e
  JOIN MasterData.Villages v ON v.Id = e.VillageId
  JOIN Events.CulturalCeremonyType c
       ON c.Name = e.Ceremony
      AND c.TenantId = @TenantId
 WHERE NOT EXISTS (SELECT 1 FROM Events.CulturalEvents x WHERE x.Id = e.Id);

-------------------------------------------------------------------------------
-- Initiation schools
--
-- Statuses: 0 Pending, 1 Approved, 2 Rejected, 3 Suspended.
--
-- Each school needs a contact row before it can exist, so those come first. The two
-- approved schools hold a permit document, because an approval is given against a permit
-- and a school with none is not approvable - that is the rule the status action enforces,
-- and a seeded Approved school with no permit would be a state the application itself
-- cannot produce.
--
-- The permit file names below name files that are NOT in this repository: a stored name
-- points into Uploads/InitiationPermits under the content root, and no permit document of
-- anybody's belongs in version control. The links on the register will therefore not
-- resolve until a real permit is uploaded through the screen. Everything else about the
-- rows is complete.
-------------------------------------------------------------------------------
DECLARE @Schools TABLE (
    Id uniqueidentifier, ContactId uniqueidentifier, Name nvarchar(200),
    VillageId uniqueidentifier, Instructor nvarchar(100), OperatingFrom date,
    OperatingTo date, Status int, DateRegistered date, DateApproved date,
    PracticeNumber nvarchar(50), Fee decimal(18,2), IsActive bit,
    Remarks nvarchar(500), PermitId uniqueidentifier, PermitFile nvarchar(260));

INSERT INTO @Schools (Id, ContactId, Name, VillageId, Instructor, OperatingFrom, OperatingTo,
                      Status, DateRegistered, DateApproved, PracticeNumber, Fee, IsActive,
                      Remarks, PermitId, PermitFile) VALUES
    ('FFFFFFFF-0000-4000-8000-0000000FF001', 'FFFFFFFF-0000-4000-8000-0000000FC001',
     N'Tshiame Initiation School', '66666666-6666-6666-6666-66666666BBBB',
     N'Ntate Letsie Mokoena', '2027-06-15', '2027-07-15',
     1, '2026-10-15', '2026-11-01', N'FS-INIT-0041', 350.00, 1,
     N'Permit confirmed with the municipality.',
     'FFFFFFFF-0000-4000-8000-0000000FB001', N'seed-permit-tshiame.pdf'),

    -- Pending and holding no permit: the school that cannot be approved yet, and the one
    -- the placement picker must not offer.
    ('FFFFFFFF-0000-4000-8000-0000000FF002', 'FFFFFFFF-0000-4000-8000-0000000FC002',
     N'Tshepiso Initiation School', 'E3532155-E417-447D-A4DA-3F11A6E5E47A',
     N'Ntate Thabo Radebe', '2027-06-15', '2027-07-10',
     0, '2026-12-01', NULL, NULL, 300.00, 1,
     NULL, NULL, NULL),

    ('FFFFFFFF-0000-4000-8000-0000000FF003', 'FFFFFFFF-0000-4000-8000-0000000FC003',
     N'Makeneng Initiation School', '66666666-6666-6666-6666-66666666CCCC',
     N'Ntate Sipho Khumalo', '2027-06-20', '2027-07-20',
     1, '2026-10-20', '2026-11-05', N'FS-INIT-0042', 400.00, 1,
     N'Mokoena''s school: a clerk confined to Bakoena must not see this row.',
     'FFFFFFFF-0000-4000-8000-0000000FB002', N'seed-permit-makeneng.pdf'),

    -- Withdrawn, which this register writes as Suspended with the record closed.
    ('FFFFFFFF-0000-4000-8000-0000000FF004', 'FFFFFFFF-0000-4000-8000-0000000FC004',
     N'Qholaqhoe Initiation School', '66666666-6666-6666-6666-66666666BBBB',
     N'Ntate Jan Motaung', '2025-06-10', '2025-07-10',
     3, '2025-05-01', NULL, N'FS-INIT-0019', 250.00, 0,
     N'Withdrawn after the 2025 season. Kept because its initiates are on record.',
     'FFFFFFFF-0000-4000-8000-0000000FB003', N'seed-permit-qholaqhoe.pdf');

-- Correspondence.Contacts, not MasterData.Contacts. They are two different entities with
-- the same word for a name: a resident's contact details are MasterData.ContactDetails,
-- and what a school, an office or a project is reached on is Correspondence.Contact. The
-- school's foreign key points at this one.
INSERT INTO Correspondence.Contacts
    (Id, PhoneNumber, Email, SocialMediaHandle, Website, Name,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT s.ContactId, N'0822220001',
       LOWER(LEFT(s.Name, CHARINDEX(' ', s.Name) - 1)) + N'@initiation.test', NULL, NULL,
       s.Name + N'.ContactDetails',
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Schools s
 WHERE NOT EXISTS (SELECT 1 FROM Correspondence.Contacts e WHERE e.Id = s.ContactId);

INSERT INTO Tribal.InitiationSchool
    (Id, Name, VillageId, LeadInstructorName, OperatingFrom, OperatingTo, ContactId,
     AdminRemarks, DateApproved, DateRegistered, Status, MunicipalityId, PracticeNumber,
     RegistrationFee, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT s.Id, s.Name, s.VillageId, s.Instructor, s.OperatingFrom, s.OperatingTo, s.ContactId,
       s.Remarks, s.DateApproved, s.DateRegistered, s.Status, @MunicipalityId, s.PracticeNumber,
       s.Fee,
       v.TraditionalCouncilId,
       @By, @Now, @By, @Now, s.IsActive, N'1.0.0', @TenantId
  FROM @Schools s
  JOIN MasterData.Villages v ON v.Id = s.VillageId
 WHERE NOT EXISTS (SELECT 1 FROM Tribal.InitiationSchool x WHERE x.Id = s.Id);

-- A permit document carries no council column: it is reached through its school, which has
-- one, so the join the navigation produces is what keeps another council's permit out of
-- reach. That is also how the download action answers for it.
INSERT INTO Tribal.InitiationSchoolPermitDocument
    (Id, InitiationSchoolId, FilePath, UploadedOn, Description,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT s.PermitId, s.Id, s.PermitFile, s.DateRegistered, N'Initial permit',
       @By, @Now, @By, @Now, 1, N'1.0.0', @TenantId
  FROM @Schools s
 WHERE s.PermitId IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM Tribal.InitiationSchoolPermitDocument x WHERE x.Id = s.PermitId);

-------------------------------------------------------------------------------
-- Initiates
--
-- Outcomes: 0 Pending, 1 Successful, 2 Fatality.
--
-- The council comes off the resident and not off the school, which is what the two rows at
-- Tshiame make visible: Thabang lives in Tshepiso and Teboho in Tshiame, both Bakoena, and
-- Katleho lives in Makeneng, so his registration is Mokoena's however the placement reads.
-- A young man may be initiated across a boundary; if he does not come home it is his own
-- council that has to answer for it.
--
-- The medical examination certificates are left empty for the same reason the permit files
-- are not here: a health record of a named young man does not belong in a repository. The
-- column holds a stored name under Uploads/MedicalExaminations, and the screen reads it
-- through an authenticated, council-filtered action rather than from wwwroot.
-------------------------------------------------------------------------------
DECLARE @Initiates TABLE (
    Id uniqueidentifier, MemberId uniqueidentifier, SchoolId uniqueidentifier,
    DateRegistered date, StartDate date, EndDate date, Status int,
    Consent bit, Paid bit, IsActive bit, FatalityDetail nvarchar(1000));

INSERT INTO @Initiates (Id, MemberId, SchoolId, DateRegistered, StartDate, EndDate, Status,
                        Consent, Paid, IsActive, FatalityDetail) VALUES
    -- 18, so he consents for himself.
    ('FFFFFFFF-0000-4000-8000-0000000F1001', 'BBBBBBBB-0000-4000-8000-0000000BB003',
     'FFFFFFFF-0000-4000-8000-0000000FF001', '2026-11-10', '2027-06-18', '2027-07-10',
     0, 0, 1, 1, NULL),

    -- 16, so the consent has to be recorded before he can be registered at all.
    ('FFFFFFFF-0000-4000-8000-0000000F1002', 'BBBBBBBB-0000-4000-8000-0000000BB004',
     'FFFFFFFF-0000-4000-8000-0000000FF003', '2026-11-12', '2027-06-20', '2027-07-12',
     0, 1, 0, 1, NULL),

    -- A season that is over and ended well.
    ('FFFFFFFF-0000-4000-8000-0000000F1003', 'BBBBBBBB-0000-4000-8000-0000000BB005',
     'FFFFFFFF-0000-4000-8000-0000000FF001', '2026-05-02', '2026-06-15', '2026-07-08',
     1, 0, 1, 1, NULL),

    -- The record the register exists for. Invented, like everything else in this file.
    ('FFFFFFFF-0000-4000-8000-0000000F1004', 'BBBBBBBB-0000-4000-8000-0000000BB006',
     'FFFFFFFF-0000-4000-8000-0000000FF001', '2026-05-02', '2026-06-15', '2026-06-22',
     2, 0, 1, 1,
     N'Taken to Elizabeth Ross hospital on the seventh day with septicaemia and died the following morning. Reported to the municipality and to the provincial house on the same day.');

INSERT INTO Tribal.CircumcisionInitiate
    (Id, CommunityMemberId, DateRegistered, InitiationStartDate, InitiationEndDate, Status,
     InitiationSchoolId, IsParentalConsentGranted, FatalityDetail, HasPaidInitiationFee,
     MedicalExaminationFilePath, TraditionalCouncilId,
     CreatedBy, CreatedOn, ModifiedBy, ModifiedOn, IsActive, Version, TenantId)
SELECT i.Id, i.MemberId, i.DateRegistered, i.StartDate, i.EndDate, i.Status,
       i.SchoolId, i.Consent, i.FatalityDetail, i.Paid,
       NULL,
       m.TraditionalCouncilId,
       @By, @Now, @By, @Now, i.IsActive, N'1.0.0', @TenantId
  FROM @Initiates i
  JOIN MasterData.Members m ON m.Id = i.MemberId
 WHERE NOT EXISTS (SELECT 1 FROM Tribal.CircumcisionInitiate x WHERE x.Id = i.Id);

-------------------------------------------------------------------------------
-- What is there now
-------------------------------------------------------------------------------
SELECT Thing = 'councils',       Total = COUNT(*) FROM MasterData.TraditionalCouncil WHERE TenantId = @TenantId
UNION ALL SELECT 'villages',     COUNT(*) FROM MasterData.Villages WHERE TenantId = @TenantId
UNION ALL SELECT 'members',      COUNT(*) FROM MasterData.CouncilMembers WHERE TenantId = @TenantId
UNION ALL SELECT 'accounts',     COUNT(*) FROM Authentication.UserAccount WHERE TenantId = @TenantId
UNION ALL SELECT 'committees',   COUNT(*) FROM MasterData.CouncilCommittee WHERE TenantId = @TenantId
UNION ALL SELECT 'committee seats', COUNT(*) FROM MasterData.CouncilCommitteeMember WHERE TenantId = @TenantId
UNION ALL SELECT 'members with a login', COUNT(*) FROM MasterData.CouncilMembers
    WHERE TenantId = @TenantId AND UserAccountId IS NOT NULL
UNION ALL SELECT 'grants earned by a seat', COUNT(*) FROM Authentication.UserRole
    WHERE TraditionalCouncilMemberId IS NOT NULL AND IsActive = 1
UNION ALL SELECT 'municipalities', COUNT(*) FROM Location.Municipality
UNION ALL SELECT 'village sections', COUNT(*) FROM MasterData.VillageSection WHERE TenantId = @TenantId
UNION ALL SELECT 'residents',      COUNT(*) FROM MasterData.Members WHERE TenantId = @TenantId
UNION ALL SELECT 'residents on an empty council', COUNT(*) FROM MasterData.Members
    WHERE TenantId = @TenantId AND TraditionalCouncilId = '00000000-0000-0000-0000-000000000000'
UNION ALL SELECT 'ward declarations', COUNT(*) FROM MasterData.TraditionalCouncilMunicipalWard WHERE TenantId = @TenantId
UNION ALL SELECT 'councillors (shared, not tenant-scoped)', COUNT(*) FROM MasterData.Councillor
UNION ALL SELECT 'service providers', COUNT(*) FROM dbo.ServiceProviders WHERE TenantId = @TenantId
UNION ALL SELECT 'service providers shared with every council', COUNT(*) FROM dbo.ServiceProviders
    WHERE TenantId = @TenantId AND TraditionalCouncilId IS NULL
UNION ALL SELECT 'service providers owned by a resident', COUNT(*) FROM dbo.ServiceProviders
    WHERE TenantId = @TenantId AND CommunityMemberId IS NOT NULL
UNION ALL SELECT 'chiefs',           COUNT(*) FROM MasterData.Chief WHERE TenantId = @TenantId
UNION ALL SELECT 'headsmen',         COUNT(*) FROM MasterData.Headsman WHERE TenantId = @TenantId
UNION ALL SELECT 'ceremonies listed', COUNT(*) FROM Events.CulturalCeremonyType
    WHERE TenantId = @TenantId
UNION ALL SELECT 'ceremonies shared with every council', COUNT(*) FROM Events.CulturalCeremonyType
    WHERE TenantId = @TenantId AND TraditionalCouncilId IS NULL
UNION ALL SELECT 'ceremonies a council added itself', COUNT(*) FROM Events.CulturalCeremonyType
    WHERE TenantId = @TenantId AND TraditionalCouncilId IS NOT NULL
UNION ALL SELECT 'cultural events',  COUNT(*) FROM Events.CulturalEvents WHERE TenantId = @TenantId
UNION ALL SELECT 'cultural events of Bakoena', COUNT(*) FROM Events.CulturalEvents
    WHERE TenantId = @TenantId AND TraditionalCouncilId = @BakoenaId
UNION ALL SELECT 'initiation schools', COUNT(*) FROM Tribal.InitiationSchool WHERE TenantId = @TenantId
UNION ALL SELECT 'initiation schools approved', COUNT(*) FROM Tribal.InitiationSchool
    WHERE TenantId = @TenantId AND Status = 1 AND IsActive = 1
UNION ALL SELECT 'permit documents', COUNT(*) FROM Tribal.InitiationSchoolPermitDocument
    WHERE TenantId = @TenantId
UNION ALL SELECT 'initiates',        COUNT(*) FROM Tribal.CircumcisionInitiate WHERE TenantId = @TenantId
UNION ALL SELECT 'initiates recording a fatality', COUNT(*) FROM Tribal.CircumcisionInitiate
    WHERE TenantId = @TenantId AND Status = 2
UNION ALL SELECT 'initiates needing recorded consent', COUNT(*) FROM Tribal.CircumcisionInitiate
    WHERE TenantId = @TenantId AND IsParentalConsentGranted = 1
-- Every count below this line has to be nil. Each is a row whose council does not agree
-- with the row it is derived from, which is the one thing the stamp and the backfill exist
-- to prevent, and the one thing neither can be trusted to have got right without looking.
UNION ALL SELECT 'rows whose council disagrees with their village',
    (SELECT COUNT(*) FROM MasterData.Members m JOIN MasterData.Villages v ON v.Id = m.VillageId
      WHERE m.TraditionalCouncilId <> v.TraditionalCouncilId)
  + (SELECT COUNT(*) FROM MasterData.VillageSection s JOIN MasterData.Villages v ON v.Id = s.VillageId
      WHERE s.TraditionalCouncilId <> v.TraditionalCouncilId)
  + (SELECT COUNT(*) FROM dbo.ServiceProviders p JOIN MasterData.Villages v ON v.Id = p.VillageId
      WHERE p.TraditionalCouncilId <> v.TraditionalCouncilId)
  + (SELECT COUNT(*) FROM Events.CulturalEvents e JOIN MasterData.Villages v ON v.Id = e.VillageId
      WHERE e.TraditionalCouncilId <> v.TraditionalCouncilId)
  + (SELECT COUNT(*) FROM Tribal.InitiationSchool s JOIN MasterData.Villages v ON v.Id = s.VillageId
      WHERE s.TraditionalCouncilId <> v.TraditionalCouncilId)
UNION ALL SELECT 'initiates whose council disagrees with their resident',
    (SELECT COUNT(*) FROM Tribal.CircumcisionInitiate i JOIN MasterData.Members m ON m.Id = i.CommunityMemberId
      WHERE i.TraditionalCouncilId <> m.TraditionalCouncilId)
-- An event under a ceremony belonging to a council that is not the event's own. A shared
-- ceremony (null council) is everybody's and is not a disagreement; a ceremony carrying
-- another council's identifier is one, and would mean the picker had offered across the
-- boundary.
UNION ALL SELECT 'events under another councils ceremony',
    (SELECT COUNT(*) FROM Events.CulturalEvents e
       JOIN Events.CulturalCeremonyType c ON c.Id = e.CeremonyTypeId
      WHERE c.TraditionalCouncilId IS NOT NULL
        AND c.TraditionalCouncilId <> e.TraditionalCouncilId)
-- An event this script could not place, because the ceremony it names is not in the list.
UNION ALL SELECT 'seeded events that found no ceremony',
    (SELECT COUNT(*) FROM @Events e
      WHERE NOT EXISTS (SELECT 1 FROM Events.CulturalCeremonyType c
                         WHERE c.Name = e.Ceremony AND c.TenantId = @TenantId));

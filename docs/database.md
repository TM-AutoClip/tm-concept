# The database and its upgrade steps

For contributors. TM Concept keeps its data in one encrypted SQLite file (SQLite3 Multiple Ciphers) through EF Core. No SQL is written by
hand anywhere (the architecture test `NoHandWrittenSqlTests` fails on it): EF Core writes every statement, including the schema.

## How the schema changes between versions

Since 0.1.17 the database records its schema version: the upgrade steps it went through, in EF Core's `__EFMigrationsHistory` table.

- **One step per app version that changes the database.** A step is an EF Core migration named after the version (`Version0117`,
  `Version0118`, …) in `src/TMConcept.Storage/Database/Concrete/Migrations/`. It is written by EF Core's tooling, never by hand, and it
  knows only the schema of the step before it.
- **A chain, not a jump.** A database from several versions ago goes through every step it lacks, oldest first. Nobody writes "from 0.1.17
  straight to 0.1.20".
- **`Version0117` is the baseline**: the whole schema of 0.1.17. Databases made by 0.1.16 or earlier recorded nothing and are not opened
  (the unlock window offers to set them aside); 0.1.16 also had a `queue_items.SettingsJson` column that 0.1.17 removed.
- **A released step is never edited.** A mistake in a released step is fixed by the next step.

What happens at the start (`SchemaUpgrader`, called by `Vault.OpenAsync`, `Vault.CreateAsync` and the restore check):

1. A new, empty file gets every step at once.
2. An existing file with steps to go: a copy of it is kept in `<data>/backups/before-upgrade/` (encrypted with the same key; the newest 5
   stay), the steps run on a working copy next to it (`concept.db.upgrading`), each in its own transaction, and only when all of them went
   through does the working copy replace the file. A failed step leaves the file exactly as it was (`DatabaseVersionException`,
   `UpgradeFailed`, with the step's name); the next start tries again.
3. A file with tables but no record (`Unrecorded`) or with a step this version does not know (`Newer`, made by a newer version) is not
   changed.
4. A restored backup goes through the same chain (on its temporary copy, before anything is installed).

## Adding the step of a new version

1. Change the mapping in `src/TMConcept.Storage/Database/Concrete/ConceptDbContext.cs` (and the entity classes in Core).
2. Run once for the version, with its number:

   ```
   tools/database-step.ps1 -Name Version0118      # Windows
   tools/database-step.sh Version0118             # Linux
   ```

   The script installs EF Core's `dotnet-ef` tool and the design package into a temporary folder (nothing of them stays in the repository),
   runs `dotnet ef migrations add`, renames the files to `Version0118.cs` / `Version0118.Designer.cs` (file name = type name), moves the
   model snapshot next to the steps, and writes the compiled model again (`tools/compiled-model.ps1`). When the change removes an entity,
   the old compiled model still names its class and the storage does not build: move the `.cs` files of `Database/Concrete/CompiledModel/`
   aside first (the script writes all of them again).
3. Read the generated `Up` method. EF Core rebuilds SQLite tables where SQLite cannot alter them; check that data is kept. When the change
   needs data moved (for example a column split in two), add it inside the step with EF Core's migration operations, still no SQL text.
   When the rows already there need another value than the new column's default (and the generated step must stay as the tool wrote it),
   add a data step: one sealed class `Database/Concrete/DataSteps/VersionNNNNDataStep.cs` derived from `MigrationDataStepBase`
   (`IMigrationDataStep`, keyed by the step's name, at most one per name) and one line in `StorageModule.AddDataSteps` (0.1.83; before, an
   if/else chain on the name in `EfSchemaSteps`). EF Core LINQ (`ExecuteUpdateAsync`), run right after its step on the same working
   copy. `Version0118` has one: the topic suggestions of 0.1.17 become `Picked` (0.1.17 blocked them all and never recorded which ones got
   a concept), the column's default `Shown` is only for new rows. `Version0119` (the templates table `video_styles`, one JSON document per
   template, and the profile's `ChannelPhoto` column) needs none: no row gets a template, and an empty photo is the right value.
   `Version0120` (the documents: `documents`, `document_chunks`, `document_chunk_vectors`, and the concepts' `Sources` column) needs none
   either: no document exists before it, and an older concept has no sources (empty).
   `Version0125Costs` (the runs' `ConceptId` column, indexed: an AI edit names its concept) needs none: an older edit names no concept
   (empty), and its cost is never guessed. Steps of one version from parallel work are named after their subject (`Version0125Costs`,
   `Version0125Documents`); each is generated on its own, the second one after merging the first.
   `Version0125Documents` (0.1.25: the kept page texts `document_pages`, keyed by profile, file SHA-256 and page, and the documents'
   `FileSha256` and `FirstPage` columns) needs none either: a document added before has no kept pages, and the empty file key and page 0
   mark it as such (its pages are simply read again when it is added again). A step name may carry a word after the version number when two
   branches of one version add a step each.
   `Version0129` (0.1.29: the profiles' sample images were removed) drops the `profile_images` table and needs no data step: nothing
   reads those rows any more.
   `Version0132` (0.1.32: the concepts' `DrawStyle` column, the drawing style a concept was written for) needs none: an older concept
   was written for no particular style (null).
   `Version0158` (0.1.58: concepts are written for no drawing style; the look is the profile's choice on the video page) drops the
   concepts' `DrawStyle` column and needs no data step: nothing reads it any more, and the concepts themselves are kept.
   `Version0163` (S1: a profile's video page choices — template, look, music and reference — in their own table `profile_choices`, one
   JSON document per profile and kind) has a data step: the look and music kept until then as fake rows among the step model choices
   (`video-look`, `video-media`) are removed, not carried over (the choices start again; the template choice was the computer's before).
   The saved templates (`video_styles`) are removed too: a template is now its identity and production parts, and the old flat documents
   are made again by the user. A made video's frozen copy (`videos.SettingsJson`, `style` until 0.1.62) is carried into the new
   `settings` shape, so a new version or a fix of an old video is made as before; a document that cannot be read is counted in the log.
   `Version0165` (S3: the accepted licences become one set) changes no table; its data step rewrites the settings document: the models'
   list `AcceptedModelLicenses` and the flags `RemotionLicenseAccepted` and `SupertonicLicenseAccepted` become `AcceptedLicenses`
   (model keys and `terms/remotion`, `terms/supertonic`), so no licence the user accepted is asked again; a document that cannot be read
   is left as it is and logged.
   `Version0172` (0.1.72: the profile's content kind `profiles.ContentKind` and the concept's prompt version `concepts.PromptVersion`) adds
   two text columns with an empty default and needs no data step: an existing profile keeps "taken from the channel content" (no kind is
   chosen for the user) and an older concept simply has no prompt version.
   `Version0173` (release 3: the concept's topic `concepts.Topic` and concept type `concepts.ConceptType`) adds two text columns with an
   empty default and needs no data step: an older concept has no known topic or type (its title still counts for the topic memory) and
   every concept is kept. No step can know an old concept's topic, so `TopicClassifier` keeps an old picked suggestion that no concept
   carries as its topic blocked by its text while a made concept without a topic exists (it may be that video).
   `Version0189` (music 1, 2 Dec 2026: the music models' own settings, `music_model_settings`, one row per model key with its values as
   one JSON object of invariant texts) adds the table and needs no data step: no model has saved values before it, and a model without a
   row uses its recommended values. The table belongs to the settings part of a backup.
   `Version0192` (music 3, 3 Dec 2026: the video page's music section) changes no table; its data step carries every profile's music
   choice (`profile_choices`, kind Media) and every made video's frozen music (`videos.SettingsJson`) into the new shape: the online
   generated source (3) becomes the one generated source (2) with its model, the ducking in dB (`duckDb`) becomes its share of the level
   (`duckPercent` = (1 − 10^(dB/20)) × 100, −12 dB → 75) and the old `instrumental` flag goes (the prompt form's default is instrumental).
   Nothing is chosen again; a document that cannot be read is left as it is.
   `Version0190` (plan 0.1.90, 5 Dec 2026: the direction is the job's; written after `Version0192` and named after its plan version) renames
   `profiles.TargetSeconds` to `TargetSecondsVertical` (EF Core's own rename), adds `profiles.TargetSecondsHorizontal`, `concepts.Format`
   and `concepts.TargetSeconds`. Its data step moves every profile's old length into the field of its own direction, gives the other
   direction that shape's standard length (`IFrameShape.SecondsStandard`: 75 s tall, 480 s wide; a number, never a model) and gives every
   concept its profile's direction and old length, so an older concept is made as before. Nothing is deleted (`DirectionUpgradeTests`).
   `Version0192Direction` (plan 0.1.92, 5 Dec 2026: step models and video choices per direction; `Version0192` was taken by the music
   group) puts the direction (`Format`) into the key of `profile_step_models` (profile, direction, step) and of `profile_choices` (profile,
   direction, kind). The step gives every existing row the first direction (the column's default); its data step moves every profile's rows
   to the direction the profile has chosen (the job shape of a job without a concept), so every choice stays where it was made and the other
   direction starts empty: no default model, nothing copied (the model bars' "Öbür yöndekileri kopyala" is the user's). Nothing is deleted
   (`DirectionChoicesTests`). Both tables were already in the profiles part of a backup. An older data step that reads one of these tables
   reads and writes only the columns it knows (`Version0192DataStep`), since it runs before the direction column exists.
   `Version0193` (plan 0.1.93, 5 Dec 2026: the cover step) adds `videos.CoverPath` (the cover file relative to the library folder,
   `…/vN/cover.jpg`; empty = none) and `videos.CoverState` (0 none asked for, 1 made, 2 failed: the video is coverless). No data step:
   every earlier video has no cover asked for, which is the columns' default. The cover's files (`cover.jpg`, `cover.json`) live in the
   version folder and go with it when the version is deleted; a new cover replaces the old file for good.
   `Version0195` (plan 0.1.95, 5 Dec 2026: the providers' common base) adds the table `model_access`: a model a saved key cannot reach
   (the provider answered 404 "not found for account" to a chat call; key id, provider, model id, when; image, speech, music and
   embedding calls show the provider's error but do not mark yet, see `AccessMarkingChatClientFactory`). Its key is the key id, provider and model id; a
   row goes with its key (a foreign key with cascade, and the key store deletes the rows itself when a key is deleted or gets another
   value, `IModelAccessStore.ForgetKeyAsync`). No data step: nothing was marked before. It is in the keys part of a backup (a backup
   without the keys has none of them).
4. Build and run the tests: `SchemaUpgradeTests.TheAppsStepsMatchItsMappingAndANewFileRecordsThem` fails while the mapping and the steps
   differ (EF Core would also refuse to upgrade with pending model changes), and `CompiledModelTests` fails while the compiled model is old.
5. Add a test that upgrades a file of the previous step with real data (see `SchemaUpgradeTests` for the pattern) when the step moves data.
6. Say it in the release notes: "the database is upgraded at the first start; a copy is kept in backups/before-upgrade".

Two versions that change the database in a row need two steps; a version that does not change it adds none.

## Rules that stay

- No hand-written SQL, also not in steps or tests.
- Every database file that comes in goes through the chain (first start, unlock, restore).
- The chain is tested with fake steps (`FakeSchemaSteps`): several versions at once, a failed step leaves the file unchanged, a copy is kept
  before an upgrade, a newer or an unrecorded file is refused.
- Every connection waits up to 10 s for another connection's lock (`ConceptDatabase.WaitForLocks`, SQLite's busy timeout set through
  its API) instead of failing at once with "database is locked". `ConceptDatabase.OpenAsync` does it; code that opens its own
  `SqliteConnection` (the backup copy) calls it right after opening. `DatabaseLockTests` checks a write while another connection holds the write lock (it fails without the wait), and concurrent writes
  and reads.
- Stores run their work through `ConceptDatabase.ReadAsync` / `WriteAsync` (0.1.39): on the thread pool, never on the window's thread
  (Microsoft.Data.Sqlite's async methods work on the calling thread); writes to one file go one at a time (`DatabaseWork.Writer`), reads
  side by side. A write must not start another write inside itself. No in-memory cache with delayed writes.
- Connections are pooled (0.1.39; the pool is keyed by the whole connection string, key included). Before a database file is replaced,
  moved, locked, set aside or upgraded the pool lets it go (`DatabaseWork.ReleaseFiles`, which also checks that the file is no longer held).
  `DatabaseWorkTests` checks the thread, the one-writer rule with 20 writes at once, a restore followed by a move of the file, and that
  another key or an old master password opens nothing while the pool is on.
- A new table goes into `BackupTables` (Storage/Backup, 0.1.66) with its backup part (keys, profiles, concepts, settings): the backup's
  clean-up and the restore check read that one list, and `BackupTablesTests` fails while a mapped table is missing. A new row of the
  `settings` table (a JSON document; stores derive from `SettingDocumentStoreBase`) goes into `SettingKeys` with its part: a secret is a
  key and leaves a backup without the keys, the backup's own bookkeeping never goes into one.

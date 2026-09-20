# Demo data for a MediFlow test installation

`MediFlow.DemoSeeder` adds **synthetic training data** to an empty database or
one containing test records only. It is not part of routine installation and
must never run against a pharmacy that has entered real records. Existing test
records are left untouched. All sample catalogue, supplier,
prescription, invoice, and patient names are marked `DEMO`.

The seeder creates four categories, ten medicines and batches (including
near-expiry examples), three suppliers and purchases, four synthetic patients,
three prescriptions, four paid sales, one submitted sale for the cashier queue,
and one draft sale. It does not create employee accounts or real patient details.
The sample sales will appear in stock and revenue reports until the demo database
is replaced or restored from a pre-seed backup.

Build a Windows executable:

```powershell
dotnet publish .\tools\MediFlow.DemoSeeder\MediFlow.DemoSeeder.csproj -c Release -r win-x64 --self-contained true -o .\artifacts\demo-seeder-win-x64
```

Run these commands in an **Administrator PowerShell** window on the Windows
server. The first checks the target and prints the current record counts;
it makes no changes. Review the database name and counts before running the
second command. If the database already contains records, use the additional
flag **only after confirming they are all test data**.

```powershell
& 'C:\Users\hp\Documents\New project\mediflow-pharmacy\artifacts\demo-seeder-win-x64\MediFlow.DemoSeeder.exe' --config 'C:\Program Files\MediFlow Server\appsettings.Local.json' --check
& 'C:\Users\hp\Documents\New project\mediflow-pharmacy\artifacts\demo-seeder-win-x64\MediFlow.DemoSeeder.exe' --config 'C:\Program Files\MediFlow Server\appsettings.Local.json' --seed
```

For an existing **test-only** database, use this second command instead:

```powershell
& 'C:\Users\hp\Documents\New project\mediflow-pharmacy\artifacts\demo-seeder-win-x64\MediFlow.DemoSeeder.exe' --config 'C:\Program Files\MediFlow Server\appsettings.Local.json' --seed --allow-existing-test-data
```

The seeder reads the existing protected server configuration; it does not print
or require typing the database password. Before adding records it creates and
verifies a PostgreSQL dump under the configured backup directory in
`DemoSeedBackups`. It refuses to run if its `DEMO` records already exist, so
running it a second time will not duplicate the data. If a run is interrupted
after records have started to be inserted, **do not rerun it automatically**:
some sample records may already be present. Inspect the database and preserve
the printed backup path for recovery.

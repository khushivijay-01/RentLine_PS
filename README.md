# RentLine

Console application for one building: occupancy, rent ledger, complaints, and the gate.

## Run

Open `RentLine.slnx` in Visual Studio, or run:

```powershell
dotnet build RentLine.slnx
dotnet test RentLine.slnx
dotnet run --project RentLine
```

The program creates `rentline.db` on first run. Login is not built yet, so a run with no command prints usage and exits with code 2.

After a schema change in `RentLine/Repositories/DatabaseSchema.cs`, delete `rentline.db` and run the program again. Startup does not upgrade an existing database file.

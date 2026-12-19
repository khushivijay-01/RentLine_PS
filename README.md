# RentLine

Console application for one building: occupancy, rent ledger, complaints, and the gate.

## Run

```powershell
dotnet build
dotnet run --project src\RentLine
```

The program creates `rentline.db` on first run. Login is not built yet, so a run with no command prints usage and exits with code 2.

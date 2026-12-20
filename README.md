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

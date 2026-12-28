# RentLine backend

.NET solution for RentLine. Open `RentLine.slnx` in Visual Studio. This folder is its own Git repository, so Git Changes lists backend files only. The React app is in the sibling `FE` folder and has its own Git repository.

```powershell
dotnet build RentLine.slnx
dotnet test RentLine.slnx
dotnet run --project RentLine
dotnet run --project RentLine -- swagger
```

The program creates `rentline.db` on first run. Startup upgrades an existing database when the schema is older. To launch the API documentation, run `dotnet run --project RentLine -- swagger`.

using RentLine.Cli;
using RentLine.Infrastructure;

var databasePath = Path.Combine(AppContext.BaseDirectory, "rentline.db");
var connections = new SqliteConnectionFactory(databasePath);
new DatabaseInitializer(connections).CreateTables();

return RentLineApp.Run(args);

using RentLine.Controllers;
using RentLine.Repositories;

var databasePath = Path.Combine(AppContext.BaseDirectory, "rentline.db");
var connections = new SqliteConnectionFactory(databasePath);
new DatabaseInitializer(connections).CreateTables();

return RentLineController.Run(args);

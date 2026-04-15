using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.Data.Sqlite;
using Firebase.Database;
using Firebase.Database.Query;
using System.Threading.Tasks;

namespace FitnessAppServer
{
    class Program
    {
        private const int Port = 8080;
        private const string DbConnectionString = "Data Source=fitness_app.db";

        static async Task Main(string[] args)
        {
            Console.WriteLine("Starting Fitness App Server...");
            await UpdateServerIpInFirebase(); 
            InitializeDatabase();
            StartServer();
        }

        static void InitializeDatabase()
        {
            using (var connection = new SqliteConnection(DbConnectionString))
            {
                connection.Open();
                
                var createTableCmd = connection.CreateCommand();
                createTableCmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS Foods (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL,
                        CaloriesPer100g INTEGER NOT NULL,
                        Protein INTEGER,
                        Carbs INTEGER,
                        Fats INTEGER
                    )";
                createTableCmd.ExecuteNonQuery();

                var createMealTableCmd = connection.CreateCommand();
                createMealTableCmd.CommandText = @"
                    CREATE TABLE IF NOT EXISTS MealLogs (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        UserId TEXT NOT NULL,
                        FoodName TEXT NOT NULL,
                        Calories INTEGER NOT NULL,
                        Date TEXT NOT NULL,
                        Protein INTEGER NOT NULL,
                        Carbs INTEGER NOT NULL,
                        Fats INTEGER NOT NULL
                    )";
                createMealTableCmd.ExecuteNonQuery();

                var checkCmd = connection.CreateCommand();
                checkCmd.CommandText = "SELECT COUNT(*) FROM Foods";
                long count = (long)checkCmd.ExecuteScalar();

                if (count == 0)
                {
                    var insertCmd = connection.CreateCommand();
                    insertCmd.CommandText = @"
                        INSERT INTO Foods (Name, CaloriesPer100g, Protein, Carbs, Fats) VALUES 
                        ('Chicken Breast', 165, 31, 0, 4),
                        ('Brown Rice', 111, 3, 23, 1),
                        ('Apple', 52, 0, 14, 0),
                        ('Salmon', 208, 20, 0, 13),
                        ('Eggs', 155, 13, 1, 11)";
                    insertCmd.ExecuteNonQuery();
                    Console.WriteLine("Database initialized with sample food data.");
                }
            }
        }

        static void StartServer()
        {
            TcpListener listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            Console.WriteLine($"Server is listening on port {Port}...");

            while (true)
            {
                TcpClient client = listener.AcceptTcpClient();
                Console.WriteLine("New client connected!");
                Thread clientThread = new Thread(() => HandleClient(client));
                clientThread.Start();
            }
        }

        static void HandleClient(TcpClient client)
        {
            Console.WriteLine("Client connected. Waiting for requests...");
            try
            {
                using NetworkStream stream = client.GetStream();
                using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
                using StreamWriter writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

                while (true) 
                {
                    string request = reader.ReadLine(); 
                    if (request == null) break; 

                    request = request.Trim();
                    if (string.IsNullOrEmpty(request)) continue;

                    Console.WriteLine($"Received request: {request}");
                    string[] requestParts = request.Split('|');
                    string responseData = "ERROR|Unknown Command";

                    if (requestParts[0] == "ADD_MEAL" && requestParts.Length >= 8)
                    {
                        string userId = requestParts[1];
                        string foodName = requestParts[2];
                        string calories = requestParts[3];
                        string date = requestParts[4]; 
                        string protein = requestParts[5];
                        string carbs = requestParts[6];
                        string fats = requestParts[7];

                        SaveMealToDb(userId, foodName, calories, date, protein, carbs, fats);
                        responseData = "SUCCESS|Meal Added";
                    }
                    else if (requestParts[0] == "SEARCH_FOOD")
                    {
                        string searchQuery = requestParts.Length > 1 ? requestParts[1] : "";
                        responseData = QueryDatabaseForFood(searchQuery);
                    }
                    else if (requestParts[0] == "GET_MEALS" && requestParts.Length >= 3)
                    {
                        string userId = requestParts[1];
                        string date = requestParts[2]; 
                        responseData = GetMealsForUser(userId, date);
                    }
                    else if (requestParts[0] == "DELETE_MEAL" && requestParts.Length >= 2)
                    {
                        string mealId = requestParts[1];
                        DeleteMealFromDb(mealId);
                        responseData = "SUCCESS|Meal Deleted";
                    }

                    writer.WriteLine(responseData);
                    Console.WriteLine($"Sent response: {responseData}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Client Error: {ex.Message}");
            }
            finally
            {
                client.Close();
                Console.WriteLine("Client disconnected.");
            }
        }

        static void SaveMealToDb(string userId, string foodName, string calories, string date, string protein, string carbs, string fats)
        {
            using (var connection = new SqliteConnection(DbConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "INSERT INTO MealLogs (UserId, FoodName, Calories, Date, Protein, Carbs, Fats) VALUES (@uid, @name, @cal, @date, @prot, @carb, @fat)";
                command.Parameters.AddWithValue("@uid", userId);
                command.Parameters.AddWithValue("@name", foodName);
                command.Parameters.AddWithValue("@cal", int.Parse(calories));
                command.Parameters.AddWithValue("@date", date.Trim());
                command.Parameters.AddWithValue("@prot", int.Parse(protein));
                command.Parameters.AddWithValue("@carb", int.Parse(carbs));
                command.Parameters.AddWithValue("@fat", int.Parse(fats));
                command.ExecuteNonQuery();
            }
            Console.WriteLine($"Saved meal for {userId} on {date.Trim()}: {foodName}");
        }

        static string GetMealsForUser(string userId, string date)
        {
            StringBuilder results = new StringBuilder("MEALS_LIST|");
            using (var connection = new SqliteConnection(DbConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                
                command.CommandText = "SELECT Id, FoodName, Calories, Protein, Carbs, Fats FROM MealLogs WHERE UserId = @uid AND Date = @date";
                command.Parameters.AddWithValue("@uid", userId);
                command.Parameters.AddWithValue("@date", date.Trim());

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        results.Append($"{reader.GetInt32(0)}:{reader.GetString(1)}:{reader.GetInt32(2)}:{reader.GetInt32(3)}:{reader.GetInt32(4)}:{reader.GetInt32(5)},");
                    }
                }
            }
            return results.ToString().TrimEnd(',');
        }

        static void DeleteMealFromDb(string mealId)
        {
            using (var connection = new SqliteConnection(DbConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM MealLogs WHERE Id = @id";
                command.Parameters.AddWithValue("@id", int.Parse(mealId));
                command.ExecuteNonQuery();
            }
            Console.WriteLine($"Deleted meal with ID: {mealId}");
        }

        static string QueryDatabaseForFood(string query)
        {
            StringBuilder results = new StringBuilder("RESPONSE|");
            int matchCount = 0;

            using (var connection = new SqliteConnection(DbConnectionString))
            {
                connection.Open();
                var command = connection.CreateCommand();
                command.CommandText = "SELECT Id, Name, CaloriesPer100g, Protein, Carbs, Fats FROM Foods WHERE UPPER(Name) LIKE UPPER($query)";
                command.Parameters.AddWithValue("$query", $"%{query}%");

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string id = reader.GetInt32(0).ToString();
                        string name = reader.GetString(1);
                        int cals = reader.GetInt32(2);
                        int prot = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                        int carb = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
                        int fat = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
                        
                        results.Append($"{id}|{name}|{cals}|{prot}|{carb}|{fat}|100g#");
                        matchCount++;
                    }
                }
            }

            if (matchCount == 0) return "RESPONSE|NO_RESULTS";

            return results.ToString().TrimEnd('#'); 
        }

        static async Task UpdateServerIpInFirebase()
        {
            string databaseUrl = "https://proiect-balanfelixadrian-default-rtdb.europe-west1.firebasedatabase.app/";
            string databaseSecret = "4227pAAxuYaPctEqAcOzHjhgjwZW2DefRZ1mJXZP";

            string localIP = "";
            using (Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, 0))
            {
                socket.Connect("8.8.8.8", 65530);
                IPEndPoint endPoint = socket.LocalEndPoint as IPEndPoint;
                localIP = endPoint.Address.ToString();
            }

            var client = new FirebaseClient(databaseUrl, new FirebaseOptions { AuthTokenAsyncFactory = () => Task.FromResult(databaseSecret) });
            await client.Child("server").Child("currentIp").PutAsync($"\"{localIP}\"");

            Console.WriteLine($"[Firebase] IP updated to: {localIP}");
        }
    }
}
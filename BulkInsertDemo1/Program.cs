using BulkInsertDemo1;
using Dapper;
using EFCore.BulkExtensions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Diagnostics;

class Program
{
    private static readonly string ConnectionString = "Server=.;Database=BulkInsertDemo;Trusted_Connection=True;TrustServerCertificate=True";

    static async Task Main(string[] args)
    {
        Console.WriteLine("🚀 Fast SQL Bulk Inserts Demo with C# and EF Core");
        Console.WriteLine("==================================================");

        await SetupDatabase();

        var testSizes = new[] { 1000, 10000, 50000 };

        foreach (var size in testSizes)
        {
            Console.WriteLine($"📊 Testing with {size:N0} records:");
            var users = GenerateUsers(size);

            await CleanDatabase();
            await EFCoreSimpleApproach(users.ToList());
            await CleanDatabase();

            await DapperSimpleInsert(users.ToList());
            await CleanDatabase();

            await EFCoreAddandSave(users.ToList());
            await CleanDatabase();

            await EFCoreAddRangeandSave(users.ToList());
            await CleanDatabase();

            await EFCoreBulkExtensions(users.ToList());
            await CleanDatabase();

            await SqlBulkCopy(users.ToList());
            await CleanDatabase();

            Console.WriteLine(new string('=', 70));
        }

        Console.WriteLine("✅ Demo completed! Press any key to exit...");
        Console.ReadKey();
    }

    static async Task EFCoreSimpleApproach(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var context = new ApplicationDbContext();

        foreach (var user in users)
        {
            context.Users.Add(user);
            await context.SaveChangesAsync();
        }

        sw.Stop();
        Console.WriteLine($"❌ EFCoreSimpleApproach (One by One) - {users.Count} records: {sw.ElapsedMilliseconds:N0} ms");
    }

    static async Task EFCoreAddandSave(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var context = new ApplicationDbContext();

        foreach (var user in users)
        {
            context.Users.Add(user);
        }

        await context.SaveChangesAsync();

        sw.Stop();
        Console.WriteLine($"✅ EFCoreAddandSave - {users.Count:N0} records: {sw.ElapsedMilliseconds:N0} ms");
    }

    static async Task DapperSimpleInsert(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();

        const string sql = @"INSERT INTO Users (Email, FirstName, LastName, PhoneNumber) VALUES (@Email, @FirstName, @LastName, @PhoneNumber)";

        await connection.ExecuteAsync(sql, users);

        sw.Stop();
        Console.WriteLine($"⚡ DapperSimpleInsert - {users.Count:N0} records: {sw.ElapsedMilliseconds:N0} ms");
    }



    static async Task EFCoreAddRangeandSave(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var context = new ApplicationDbContext();

        context.Users.AddRange(users);
        await context.SaveChangesAsync();

        sw.Stop();
        Console.WriteLine($"✅ EFCoreAddRangeandSave - {users.Count:N0} records: {sw.ElapsedMilliseconds:N0} ms");
    }

    static async Task EFCoreBulkExtensions(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var context = new ApplicationDbContext();

        await context.BulkInsertAsync(users);

        sw.Stop();
        Console.WriteLine($"🚀 EFCoreBulkExtensions - {users.Count:N0} records: {sw.ElapsedMilliseconds:N0} ms");
    }

    static async Task SqlBulkCopy(List<User> users)
    {
        var sw = Stopwatch.StartNew();
        using var bulkCopy = new SqlBulkCopy(ConnectionString);

        bulkCopy.DestinationTableName = "Users";
        bulkCopy.ColumnMappings.Add(nameof(User.Email), "Email");
        bulkCopy.ColumnMappings.Add(nameof(User.FirstName), "FirstName");
        bulkCopy.ColumnMappings.Add(nameof(User.LastName), "LastName");
        bulkCopy.ColumnMappings.Add(nameof(User.PhoneNumber), "PhoneNumber");

        await bulkCopy.WriteToServerAsync(GetUsersDataTable(users));

        sw.Stop();
        Console.WriteLine($"⚡ SqlBulkCopy - {users.Count:N0} records: {sw.ElapsedMilliseconds:N0} ms");
    }

    static DataTable GetUsersDataTable(List<User> users)
    {
        var dataTable = new DataTable();

        dataTable.Columns.Add(nameof(User.Email), typeof(string));
        dataTable.Columns.Add(nameof(User.FirstName), typeof(string));
        dataTable.Columns.Add(nameof(User.LastName), typeof(string));
        dataTable.Columns.Add(nameof(User.PhoneNumber), typeof(string));

        foreach (var user in users)
        {
            dataTable.Rows.Add(user.Email, user.FirstName, user.LastName, user.PhoneNumber);
        }

        return dataTable;
    }

    static IEnumerable<User> GenerateUsers(int count)
    {
        var random = new Random(42);
        var firstNames = new[] { "John", "Jane", "Mike", "Sarah", "David", "Lisa", "Chris", "Emma", "Alex", "Maria" };
        var lastNames = new[] { "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis", "Rodriguez", "Martinez" };

        for (int i = 0; i < count; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];

            yield return new User
            {
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}{i}@example.com",
                FirstName = firstName,
                LastName = lastName,
                PhoneNumber = $"+1{random.Next(100, 999)}{random.Next(100, 999)}{random.Next(1000, 9999)}"
            };
        }
    }

    static async Task SetupDatabase()
    {
        using var context = new ApplicationDbContext();
        await context.Database.EnsureCreatedAsync();
        Console.WriteLine("✅ Database setup completed");
    }

    static async Task CleanDatabase()
    {
        using var context = new ApplicationDbContext();
        await context.Database.ExecuteSqlRawAsync("DELETE FROM Users");
    }
}
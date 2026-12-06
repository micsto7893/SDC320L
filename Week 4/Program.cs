/****************************************************************************
Name: Michael Stoller
Date: 12/6/2026
Assignment: SDC320L - Week 4: SQLite Database Interactions (CRUD)
Purpose: Deer Run Property Manager. Stores equipment and maintenance records
         in SQLite, while retaining inheritance, abstraction, interfaces,
         polymorphism, constructors, composition, and access specifiers.
****************************************************************************/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;

internal static class Program
{
    private static void Main()
    {
        // Store the database in the project working directory so it persists
        // between runs (including Release builds from this project folder).
        string dbPath = Path.Combine(Directory.GetCurrentDirectory(), "deer_run.db");
        var repository = new EquipmentRepository(dbPath);
        repository.Initialize();

        WriteCentered("============================================");
        WriteCentered("DEER RUN PROPERTY MANAGER");
        WriteCentered("Week 4 - Database Interactions");
        WriteCentered("Created By: Michael Stoller");
        WriteCentered("============================================");
        Console.WriteLine();
        WriteCentered("Manage property equipment and maintenance notes.");
        WriteCentered("Enter a menu number and press Enter to select.");
        Console.WriteLine($"\nDatabase: {dbPath}");

        bool running = true;
        while (running)
        {
            ShowMenu();
            string? choice = Console.ReadLine()?.Trim();
            try
            {
                switch (choice)
                {
                    case "1": ListEquipment(repository); break;
                    case "2": ViewEquipment(repository); break;
                    case "3": ShowMaintenanceSummary(repository); break;
                    case "4": AddEquipment(repository); break;
                    case "5": UpdateEquipment(repository); break;
                    case "6": DeleteEquipment(repository); break;
                    case "7": AddMaintenance(repository); break;
                    case "8": UpdateMaintenance(repository); break;
                    case "9": DeleteMaintenance(repository); break;
                    case "0":
                        Console.WriteLine("All done for today? Ok...goodbye!");
                        running = false;
                        break;
                    default: Console.WriteLine("Invalid selection. Choose a number shown in the menu."); break;
                }
            }
            catch (SqliteException exception)
            {
                Console.WriteLine($"Database error: {exception.Message}");
            }
        }
    }

    // Private methods are only needed by the menu class (access specifiers).
    private static void ShowMenu()
    {
        Console.WriteLine("\nMAIN MENU");
        Console.WriteLine("1. View equipment list");
        Console.WriteLine("2. View equipment details and notes");
        Console.WriteLine("3. View maintenance summary");
        Console.WriteLine("4. Add equipment");
        Console.WriteLine("5. Update equipment");
        Console.WriteLine("6. Delete equipment");
        Console.WriteLine("7. Add maintenance record");
        Console.WriteLine("8. Update maintenance record");
        Console.WriteLine("9. Delete maintenance record");
        Console.WriteLine("0. Exit");
        Console.Write("Selection: ");
    }

    private static void ListEquipment(EquipmentRepository repository)
    {
        Console.WriteLine("\nID       Equipment                         Status          Type");
        Console.WriteLine("-----------------------------------------------------------------------");
        List<Equipment> items = repository.GetAllEquipment();
        foreach (Equipment item in items)
            Console.WriteLine($"{item.Id,-8} {item.Name,-33} {item.Status,-15} {item.EquipmentType}");
        if (items.Count == 0) Console.WriteLine("No equipment records found.");
    }

    private static void ViewEquipment(EquipmentRepository repository)
    {
        string id = PromptRequired("Enter equipment ID (for example, EQ-001): ");
        Equipment? selected = repository.GetEquipment(id);
        if (selected is null) { Console.WriteLine("No equipment found with that ID."); return; }
        // Polymorphism: the shared Equipment method invokes the derived type's
        // abstract DisplaySpecificDetails implementation.
        selected.DisplayDetails();
    }

    private static void ShowMaintenanceSummary(EquipmentRepository repository)
    {
        Console.WriteLine("\nMAINTENANCE SUMMARY");
        // Interface polymorphism from Week 2 works with objects loaded from SQLite.
        foreach (IMaintenanceTrackable item in repository.GetAllEquipment())
            Console.WriteLine(item.GetMaintenanceSummary());
    }

    private static void AddEquipment(EquipmentRepository repository)
    {
        Console.WriteLine("\nADD EQUIPMENT");
        string id = PromptRequired("Equipment ID: ");
        if (repository.GetEquipment(id) is not null)
        {
            Console.WriteLine("That equipment ID already exists."); return;
        }
        string name = PromptRequired("Equipment name: ");
        string status = PromptRequired("Status (In Service, Planned, etc.): ");
        string type = PromptType();
        Equipment item = type == "WellPump"
            ? new WellPump(id, name, status, PromptPositiveDouble("Well flow rate (GPM): "))
            : new Generator(id, name, status, PromptRequired("Generator fuel type: "));
        // CREATE: insert the new equipment into SQLite, not just a List<T>.
        repository.AddEquipment(item);
        Console.WriteLine("Equipment saved to SQLite.");
    }

    private static void UpdateEquipment(EquipmentRepository repository)
    {
        Console.WriteLine("\nUPDATE EQUIPMENT");
        string id = PromptRequired("Equipment ID to update: ");
        Equipment? existing = repository.GetEquipment(id);
        if (existing is null) { Console.WriteLine("No equipment found with that ID."); return; }
        existing.DisplayDetails();
        Console.WriteLine("Press Enter to keep an existing value.");
        string name = PromptOptional($"Name [{existing.Name}]: ", existing.Name);
        string status = PromptOptional($"Status [{existing.Status}]: ", existing.Status);
        Equipment updated;
        if (existing is WellPump well)
        {
            double flow = PromptOptionalPositiveDouble($"Flow GPM [{well.WellFlowGallonsPerMinute:0.0}]: ", well.WellFlowGallonsPerMinute);
            updated = new WellPump(id, name, status, flow);
        }
        else if (existing is Generator generator)
        {
            string fuel = PromptOptional($"Fuel [{generator.FuelType}]: ", generator.FuelType);
            updated = new Generator(id, name, status, fuel);
        }
        else throw new InvalidOperationException("Unknown equipment type.");
        // UPDATE: parameterized SQL modifies the persisted record.
        repository.UpdateEquipment(updated);
        Console.WriteLine("Equipment updated in SQLite.");
    }

    private static void DeleteEquipment(EquipmentRepository repository)
    {
        Console.WriteLine("\nDELETE EQUIPMENT");
        string id = PromptRequired("Equipment ID to delete: ");
        Equipment? selected = repository.GetEquipment(id);
        if (selected is null) { Console.WriteLine("No equipment found with that ID."); return; }
        Console.Write($"Delete {selected.Id} - {selected.Name} AND its maintenance records? Type YES: ");
        if (Console.ReadLine()?.Trim() != "YES") { Console.WriteLine("Deletion canceled."); return; }
        // DELETE: foreign-key cascade also removes related maintenance records.
        repository.DeleteEquipment(id);
        Console.WriteLine("Equipment and associated maintenance records deleted.");
    }

    private static void AddMaintenance(EquipmentRepository repository)
    {
        Console.WriteLine("\nADD MAINTENANCE RECORD");
        string equipmentId = PromptRequired("Equipment ID: ");
        if (repository.GetEquipment(equipmentId) is null)
        { Console.WriteLine("No equipment found with that ID."); return; }
        string date = PromptRequired("Date (YYYY-MM-DD or Not scheduled): ");
        string task = PromptRequired("Task: ");
        string notes = PromptOptional("Notes (optional): ", "No additional notes");
        repository.AddMaintenance(equipmentId, new MaintenanceRecord(date, task, notes));
        Console.WriteLine("Maintenance record saved to SQLite.");
    }

    private static void UpdateMaintenance(EquipmentRepository repository)
    {
        Console.WriteLine("\nUPDATE MAINTENANCE RECORD");
        string equipmentId = PromptRequired("Equipment ID: ");
        Equipment? selected = repository.GetEquipment(equipmentId);
        if (selected is null) { Console.WriteLine("No equipment found with that ID."); return; }
        selected.DisplayDetails();
        int recordId = PromptPositiveInt("Maintenance record number to update: ");
        MaintenanceRecord? record = repository.GetMaintenance(recordId, equipmentId);
        if (record is null) { Console.WriteLine("No matching maintenance record."); return; }
        Console.WriteLine("Press Enter to keep an existing value.");
        string date = PromptOptional($"Date [{record.Date}]: ", record.Date);
        string task = PromptOptional($"Task [{record.Task}]: ", record.Task);
        string notes = PromptOptional($"Notes [{record.Notes}]: ", record.Notes);
        repository.UpdateMaintenance(recordId, equipmentId, new MaintenanceRecord(date, task, notes));
        Console.WriteLine("Maintenance record updated in SQLite.");
    }

    private static void DeleteMaintenance(EquipmentRepository repository)
    {
        Console.WriteLine("\nDELETE MAINTENANCE RECORD");
        string equipmentId = PromptRequired("Equipment ID: ");
        Equipment? selected = repository.GetEquipment(equipmentId);
        if (selected is null) { Console.WriteLine("No equipment found with that ID."); return; }
        selected.DisplayDetails();
        int recordId = PromptPositiveInt("Maintenance record number to delete: ");
        if (repository.GetMaintenance(recordId, equipmentId) is null)
        { Console.WriteLine("No matching maintenance record."); return; }
        Console.Write("Delete this maintenance record? Type YES: ");
        if (Console.ReadLine()?.Trim() != "YES") { Console.WriteLine("Deletion canceled."); return; }
        repository.DeleteMaintenance(recordId, equipmentId);
        Console.WriteLine("Maintenance record deleted from SQLite.");
    }

    private static string PromptRequired(string label)
    {
        while (true)
        {
            Console.Write(label);
            string? value = Console.ReadLine()?.Trim();
            if (!string.IsNullOrWhiteSpace(value)) return value;
            Console.WriteLine("A value is required.");
        }
    }

    private static string PromptOptional(string label, string existing)
    {
        Console.Write(label);
        string? value = Console.ReadLine()?.Trim();
        return string.IsNullOrEmpty(value) ? existing : value;
    }

    private static string PromptType()
    {
        while (true)
        {
            Console.Write("Type (1 = WellPump, 2 = Generator): ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": return "WellPump";
                case "2": return "Generator";
                default: Console.WriteLine("Choose 1 or 2."); break;
            }
        }
    }

    private static double PromptPositiveDouble(string label)
    {
        while (true)
        {
            Console.Write(label);
            if (double.TryParse(Console.ReadLine(), NumberStyles.Float, CultureInfo.CurrentCulture, out double number)
                && double.IsFinite(number) && number > 0) return number;
            Console.WriteLine("Enter a positive number.");
        }
    }

    private static double PromptOptionalPositiveDouble(string label, double existing)
    {
        while (true)
        {
            Console.Write(label);
            string? value = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(value)) return existing;
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out double number)
                && double.IsFinite(number) && number > 0) return number;
            Console.WriteLine("Enter a positive number or press Enter to keep the current value.");
        }
    }

    private static int PromptPositiveInt(string label)
    {
        while (true)
        {
            Console.Write(label);
            if (int.TryParse(Console.ReadLine(), out int number) && number > 0) return number;
            Console.WriteLine("Enter a positive record number.");
        }
    }

    private static void WriteCentered(string message)
    {
        const int layoutWidth = 60;
        Console.WriteLine(new string(' ', Math.Max((layoutWidth - message.Length) / 2, 0)) + message);
    }
}

// Week 2 interface remains in use; polymorphism works with persisted data.
internal interface IMaintenanceTrackable
{
    void AddMaintenance(MaintenanceRecord record);
    string GetMaintenanceSummary();
}

// ABSTRACTION: no generic Equipment instance can be created directly.
internal abstract class Equipment : IMaintenanceTrackable
{
    public string Id { get; }
    public string Name { get; }
    public string Status { get; }
    public abstract string EquipmentType { get; }

    // PRIVATE: only Equipment can modify its own maintenance collection.
    private readonly List<MaintenanceRecord> maintenanceRecords = new();

    // PROTECTED CONSTRUCTOR: only derived classes initialize Equipment.
    protected Equipment(string id, string name, string status)
    {
        Id = id;
        Name = name;
        Status = status;
    }

    public void AddMaintenance(MaintenanceRecord record) => maintenanceRecords.Add(record);

    public string GetMaintenanceSummary() => $"{Id} - {Name}: {maintenanceRecords.Count} record(s)";

    public void DisplayDetails()
    {
        Console.WriteLine($"\n{Id} - {Name} ({Status})");
        Console.WriteLine("Maintenance / planning notes:");
        if (maintenanceRecords.Count == 0) Console.WriteLine("  No notes recorded.");
        foreach (MaintenanceRecord record in maintenanceRecords)
            Console.WriteLine($"  #{record.RecordId}: {record.Date}: {record.Task} - {record.Notes}");
        DisplaySpecificDetails();
    }

    // PROTECTED ABSTRACT: derived classes must provide their own display.
    protected abstract void DisplaySpecificDetails();
}

internal sealed class WellPump : Equipment
{
    public override string EquipmentType => "WellPump";
    public double WellFlowGallonsPerMinute { get; }

    // CONSTRUCTOR OVERLOADING / CHAINING retained from Week 3.
    public WellPump(string id, string name, double flowRate)
        : this(id, name, "In Service", flowRate) { }

    public WellPump(string id, string name, string status, double flowRate)
        : base(id, name, status)
    {
        WellFlowGallonsPerMinute = flowRate;
    }

    protected override void DisplaySpecificDetails() =>
        Console.WriteLine($"Well flow rate: {WellFlowGallonsPerMinute:0.0} GPM");
}

internal sealed class Generator : Equipment
{
    public override string EquipmentType => "Generator";
    public string FuelType { get; }

    public Generator(string id, string name, string status, string fuelType)
        : base(id, name, status) => FuelType = fuelType;

    protected override void DisplaySpecificDetails() =>
        Console.WriteLine($"Fuel type: {FuelType}");
}

internal sealed class MaintenanceRecord
{
    public int RecordId { get; }
    public string Date { get; }
    public string Task { get; }
    public string Notes { get; }

    // CONSTRUCTOR OVERLOADING retained: records may omit notes.
    public MaintenanceRecord(string date, string task)
        : this(0, date, task, "No additional notes") { }
    public MaintenanceRecord(string date, string task, string notes)
        : this(0, date, task, notes) { }
    public MaintenanceRecord(int recordId, string date, string task, string notes)
    {
        RecordId = recordId;
        Date = date;
        Task = task;
        Notes = notes;
    }
}

// DATABASE CLASS: encapsulates SQLite connections, SQL, and all CRUD operations.
internal sealed class EquipmentRepository
{
    private readonly string dbPath;
    private string ConnectionString => new SqliteConnectionStringBuilder { DataSource = dbPath, ForeignKeys = true }.ToString();

    public EquipmentRepository(string path) => dbPath = path;

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public void Initialize()
    {
        bool databaseIsNew = !File.Exists(dbPath);
        using var connection = OpenConnection();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS Equipment (
                    Id TEXT PRIMARY KEY COLLATE NOCASE,
                    Name TEXT NOT NULL,
                    Status TEXT NOT NULL,
                    Type TEXT NOT NULL CHECK (Type IN ('WellPump', 'Generator')),
                    FlowRate REAL,
                    FuelType TEXT
                );
                CREATE TABLE IF NOT EXISTS MaintenanceRecords (
                    RecordId INTEGER PRIMARY KEY AUTOINCREMENT,
                    EquipmentId TEXT NOT NULL REFERENCES Equipment(Id) ON DELETE CASCADE,
                    Date TEXT NOT NULL,
                    Task TEXT NOT NULL,
                    Notes TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
        }
        // Realistic sample data is seeded ONCE for a new database only.
        // Subsequent launches never overwrite a user's changes or deletions.
        if (!databaseIsNew) return;
        using var transaction = connection.BeginTransaction();
        AddEquipment(new WellPump("EQ-001", "Main House Well Pump", 7.0), connection, transaction);
        AddEquipment(new Generator("EQ-002", "Whole-Home Standby Generator", "Planned", "Propane"), connection, transaction);
        AddMaintenance("EQ-001", new MaintenanceRecord("2026-10-15", "Inspected pressure system", "Routine check"), connection, transaction);
        AddMaintenance("EQ-002", new MaintenanceRecord("Not scheduled", "Obtain installation quotes"), connection, transaction);
        transaction.Commit();
    }

    public List<Equipment> GetAllEquipment()
    {
        var results = new List<Equipment>();
        using var connection = OpenConnection();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, Name, Status, Type, FlowRate, FuelType FROM Equipment ORDER BY Id;";
            using var reader = command.ExecuteReader();
            while (reader.Read()) results.Add(ReadEquipment(reader));
        }
        // Materialize records after closing the first reader.
        foreach (Equipment item in results) LoadMaintenance(item, connection);
        return results;
    }

    public Equipment? GetEquipment(string id)
    {
        using var connection = OpenConnection();
        Equipment? result;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, Name, Status, Type, FlowRate, FuelType FROM Equipment WHERE Id = $id;";
            command.Parameters.AddWithValue("$id", id);
            using var reader = command.ExecuteReader();
            result = reader.Read() ? ReadEquipment(reader) : null;
        }
        if (result is not null) LoadMaintenance(result, connection);
        return result;
    }

    private static Equipment ReadEquipment(SqliteDataReader reader)
    {
        string id = reader.GetString(0), name = reader.GetString(1), status = reader.GetString(2);
        string type = reader.GetString(3);
        return type switch
        {
            "WellPump" => new WellPump(id, name, status, reader.GetDouble(4)),
            "Generator" => new Generator(id, name, status, reader.GetString(5)),
            _ => throw new InvalidDataException($"Unexpected equipment type: {type}")
        };
    }

    private static void LoadMaintenance(Equipment item, SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT RecordId, Date, Task, Notes FROM MaintenanceRecords WHERE EquipmentId = $id ORDER BY RecordId;";
        command.Parameters.AddWithValue("$id", item.Id);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            item.AddMaintenance(new MaintenanceRecord(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
    }

    // CREATE equipment. Parameters prevent user input from becoming SQL syntax.
    public void AddEquipment(Equipment item)
    {
        using var connection = OpenConnection();
        AddEquipment(item, connection, null);
    }

    private static void AddEquipment(Equipment item, SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO Equipment (Id, Name, Status, Type, FlowRate, FuelType) VALUES ($id, $name, $status, $type, $flow, $fuel);";
        BindEquipment(command, item);
        command.ExecuteNonQuery();
    }

    // UPDATE equipment; its ID and type are immutable in this simple project.
    public void UpdateEquipment(Equipment item)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Equipment SET Name = $name, Status = $status, FlowRate = $flow, FuelType = $fuel WHERE Id = $id AND Type = $type;";
        BindEquipment(command, item);
        if (command.ExecuteNonQuery() == 0) throw new InvalidOperationException("Equipment was not found.");
    }

    private static void BindEquipment(SqliteCommand command, Equipment item)
    {
        command.Parameters.AddWithValue("$id", item.Id);
        command.Parameters.AddWithValue("$name", item.Name);
        command.Parameters.AddWithValue("$status", item.Status);
        command.Parameters.AddWithValue("$type", item.EquipmentType);
        command.Parameters.AddWithValue("$flow", item is WellPump well ? (object)well.WellFlowGallonsPerMinute : DBNull.Value);
        command.Parameters.AddWithValue("$fuel", item is Generator generator ? (object)generator.FuelType : DBNull.Value);
    }

    // DELETE equipment; related notes are removed using ON DELETE CASCADE.
    public void DeleteEquipment(string id)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Equipment WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    // CREATE maintenance note.
    public void AddMaintenance(string equipmentId, MaintenanceRecord item)
    {
        using var connection = OpenConnection();
        AddMaintenance(equipmentId, item, connection, null);
    }

    private static void AddMaintenance(string equipmentId, MaintenanceRecord item, SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO MaintenanceRecords (EquipmentId, Date, Task, Notes) VALUES ($id, $date, $task, $notes);";
        command.Parameters.AddWithValue("$id", equipmentId);
        BindMaintenance(command, item);
        command.ExecuteNonQuery();
    }

    public MaintenanceRecord? GetMaintenance(int recordId, string equipmentId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT RecordId, Date, Task, Notes FROM MaintenanceRecords WHERE RecordId = $record AND EquipmentId = $id;";
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$id", equipmentId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? new MaintenanceRecord(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)) : null;
    }

    // UPDATE maintenance note.
    public void UpdateMaintenance(int recordId, string equipmentId, MaintenanceRecord item)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE MaintenanceRecords SET Date = $date, Task = $task, Notes = $notes WHERE RecordId = $record AND EquipmentId = $id;";
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$id", equipmentId);
        BindMaintenance(command, item);
        if (command.ExecuteNonQuery() == 0) throw new InvalidOperationException("Maintenance record was not found.");
    }

    private static void BindMaintenance(SqliteCommand command, MaintenanceRecord item)
    {
        command.Parameters.AddWithValue("$date", item.Date);
        command.Parameters.AddWithValue("$task", item.Task);
        command.Parameters.AddWithValue("$notes", item.Notes);
    }

    // DELETE maintenance note.
    public void DeleteMaintenance(int recordId, string equipmentId)
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM MaintenanceRecords WHERE RecordId = $record AND EquipmentId = $id;";
        command.Parameters.AddWithValue("$record", recordId);
        command.Parameters.AddWithValue("$id", equipmentId);
        command.ExecuteNonQuery();
    }
}

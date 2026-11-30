/****************************************************************************
Name: Michael Stoller
Date: 11/29/2026
Assignment: SDC320L - Week 3: Abstraction, Constructors, and Access Specifiers
Purpose: Deer Run Property Manager console application. 
****************************************************************************/

using System;
using System.Collections.Generic;

internal class Program
{
    private static void Main()
    {
        // This WellPump overload supplies its usual "In Service" status.
        var well = new WellPump("EQ-001", "Main House Well Pump", 7.0);
        // The three-argument MaintenanceRecord constructor includes notes.
        well.AddMaintenance(new MaintenanceRecord("2026-10-15", "Inspected pressure system", "Routine check"));

        // The generator remains planned, not installed equipment.
        var generator = new Generator("EQ-002", "Whole-Home Standby Generator", "Planned", "Propane");
        // This two-argument overload uses a default note.
        generator.AddMaintenance(new MaintenanceRecord("Not scheduled", "Obtain installation quotes"));

        // An Equipment list can hold both kinds of derived equipment.
        List<Equipment> equipment = new List<Equipment> { well, generator };

        WriteCentered("============================================");
        WriteCentered("DEER RUN PROPERTY MANAGER");
        WriteCentered("Project Week 3 - Abstraction and Constructors");
        WriteCentered("Created By: Michael Stoller");
        WriteCentered("============================================");
        Console.WriteLine();
        WriteCentered("Manage property equipment and maintenance notes.");
        WriteCentered("Enter a menu number and press Enter to select.");

        bool running = true;
        while (running)
        {
            ShowMenu();
            string? choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    Console.WriteLine("\nID       Equipment                         Status");
                    Console.WriteLine("-----------------------------------------------------------");
                    foreach (Equipment item in equipment)
                        Console.WriteLine($"{item.Id,-8} {item.Name,-33} {item.Status}");
                    break;

                case "2":
                    Console.Write("Enter equipment ID (for example, EQ-001): ");
                    string? id = Console.ReadLine();
                    Equipment? selected = equipment.Find(item =>
                        item.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
                    if (selected == null)
                    {
                        Console.WriteLine("No equipment found with that ID.");
                        break;
                    }
                    selected.DisplayDetails();
                    break;

                case "3":
                    Console.WriteLine("\nMAINTENANCE SUMMARY");
                    foreach (IMaintenanceTrackable item in equipment)
                        Console.WriteLine(item.GetMaintenanceSummary());
                    break;

                case "0":
                    Console.WriteLine("All done for today? Ok...goodbye!");
                    running = false;
                    break;

                default:
                    Console.WriteLine("Invalid choice. Please enter 1, 2, 3, or 0.");
                    break;
            }
        }
    }

    // These helpers are private because only Program uses them.
    private static void ShowMenu()
    {
        Console.WriteLine("\nMAIN MENU");
        Console.WriteLine("1. View equipment list");
        Console.WriteLine("2. View equipment details and maintenance notes");
        Console.WriteLine("3. View maintenance summary");
        Console.WriteLine("0. Exit");
        Console.Write("Selection: ");
    }

    private static void WriteCentered(string message)
    {
        const int layoutWidth = 60;
        int leftPadding = Math.Max((layoutWidth - message.Length) / 2, 0);
        Console.WriteLine(new string(' ', leftPadding) + message);
    }
}
internal interface IMaintenanceTrackable
{
    void AddMaintenance(MaintenanceRecord record);
    string GetMaintenanceSummary();
}

internal abstract class Equipment : IMaintenanceTrackable
{
    // Read values that cant be changed.
    public string Id { get; }
    public string Name { get; }
    public string Status { get; }

    // Maintenance records are owned by this equipment object; outside classes cannot modify the list directly.
    private readonly List<MaintenanceRecord> maintenanceRecords = new List<MaintenanceRecord>();
    protected Equipment(string id, string name, string status)
    {
        Id = id;
        Name = name;
        Status = status;
    }
    public void AddMaintenance(MaintenanceRecord record) => maintenanceRecords.Add(record);

    public string GetMaintenanceSummary()
    {
        return $"{Id} - {Name}: {maintenanceRecords.Count} record(s)";
    }

    // Shared display logic lives in the abstract base class.
    public void DisplayDetails()
    {
        Console.WriteLine($"\n{Id} - {Name} ({Status})");
        Console.WriteLine("Maintenance / planning notes:");
        if (maintenanceRecords.Count == 0)
            Console.WriteLine("  No notes recorded.");
        foreach (MaintenanceRecord record in maintenanceRecords)
            Console.WriteLine($"  {record.Date}: {record.Task} - {record.Notes}");

        DisplaySpecificDetails();
    }

    protected abstract void DisplaySpecificDetails();
}

// WellPump supplies the abstract equipment-specific behavior.
internal class WellPump : Equipment
{
    public double WellFlowGallonsPerMinute { get; }

    public WellPump(string id, string name, double flowRate)
        : this(id, name, "In Service", flowRate)
    {
    }

    public WellPump(string id, string name, string status, double flowRate)
        : base(id, name, status)
    {
        WellFlowGallonsPerMinute = flowRate;
    }

   protected override void DisplaySpecificDetails()
    {
        Console.WriteLine($"Well flow rate: {WellFlowGallonsPerMinute:0.0} GPM");
    }
}

// Generator supplies its own abstract-method implementation.
internal class Generator : Equipment
{
    public string FuelType { get; }

    public Generator(string id, string name, string status, string fuelType)
        : base(id, name, status)
    {
        FuelType = fuelType;
    }

    protected override void DisplaySpecificDetails()
    {
        Console.WriteLine($"Fuel type: {FuelType}");
    }
}

// Maintenance and planning notes are stored within Equipment objects.
internal class MaintenanceRecord
{
    public string Date { get; }
    public string Task { get; }
    public string Notes { get; }

    public MaintenanceRecord(string date, string task)
        : this(date, task, "No additional notes")
    {
    }

    public MaintenanceRecord(string date, string task, string notes)
    {
        Date = date;
        Task = task;
        Notes = notes;
    }
}

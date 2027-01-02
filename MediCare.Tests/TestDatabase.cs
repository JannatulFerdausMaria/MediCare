using MediCare.DataAccess;
using MediCare.Entities;
using MediCare.Facade;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Tests;

/// <summary>
/// A separate SQL Server database (MediCareDB_Test) for the tests that need real locks and transactions.
/// It is deleted and made again on every run. The real MediCareDB is never opened.
/// Another server: set the environment variable MEDICARE_TEST_SQL (the database name must end with _Test).
/// </summary>
public sealed class TestDatabase : IAsyncLifetime
{
    private const string DefaultConnection =
        @"Server=.\SQLEXPRESS;Database=MediCareDB_Test;Trusted_Connection=True;TrustServerCertificate=True;";

    private ServiceProvider _services = null!;
    private int _number = 100;

    public int BranchId { get; private set; }
    public int BranchDepartmentId { get; private set; }

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("MEDICARE_TEST_SQL") ?? DefaultConnection;

        // Safety: this class deletes the database, so it must be a test database.
        if (!new SqlConnectionStringBuilder(connection).InitialCatalog.EndsWith("_Test", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The test database name must end with _Test.");
        }

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddDbContext<ApplicationDbContext>(o => o.UseSqlServer(connection));
        services.AddFacade();
        services.AddSingleton(new NotificationSettings().Normalize());
        services.AddSingleton<ISmsSender, FakeSms>();
        services.AddSingleton<IEmailSender, FakeEmail>();
        _services = services.BuildServiceProvider();

        using var scope = _services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();

        var branch = new Branch
        {
            BranchCode = "T01", BranchName = "Test Branch", BranchType = "Hospital", Phone = "01700000000",
            AddressLine = "Road 1", City = "Dhaka", District = "Dhaka", IsActive = true, CreatedAt = DateTime.Now
        };
        var department = new Department { DepartmentCode = "CAR", DepartmentName = "Cardiology", IsActive = true, CreatedAt = DateTime.Now };
        db.AddRange(branch, department);
        await db.SaveChangesAsync();

        var link = new BranchDepartment { BranchId = branch.BranchId, DepartmentId = department.DepartmentId, IsActive = true, CreatedAt = DateTime.Now };
        db.Add(link);
        await db.SaveChangesAsync();

        BranchId = branch.BranchId;
        BranchDepartmentId = link.BranchDepartmentId;
    }

    public async Task DisposeAsync()
    {
        using (var scope = _services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureDeletedAsync();
        }

        await _services.DisposeAsync();
    }

    // Every call gets its own scope (its own DbContext), like a separate web request.
    public async Task<T> RunAsync<TService, T>(Func<TService, Task<T>> work) where TService : notnull
    {
        using var scope = _services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public Task<T> DbAsync<T>(Func<ApplicationDbContext, Task<T>> work) => RunAsync(work);

    public Task SetAsync(string key, string value) => DbAsync(async db =>
    {
        await db.Set<SystemSetting>().Where(s => s.SettingKey == key).ExecuteDeleteAsync();
        db.Add(new SystemSetting { SettingKey = key, SettingValue = value, Category = "Test", DataType = "String", IsActive = true, UpdatedAt = DateTime.Now });
        await db.SaveChangesAsync();
        _services.GetRequiredService<MediCare.Facade.Implementation.SystemSettingCache>().Clear();
        return true;
    });

    // A doctor who sits every day 10:00 - (10:00 + slots x 30 min). Returns the assignment id.
    public Task<int> NewDoctorAsync(int slotsPerDay = 1, short capacity = 1, decimal fee = 1000) => DbAsync(async db =>
    {
        var n = Interlocked.Increment(ref _number);
        var doctor = new Doctor
        {
            DoctorCode = $"D{n}", FullName = $"Dr. Test {n}", RegistrationNumber = $"R{n}", Gender = "Male", Phone = $"018{n:00000000}",
            Qualification = "MBBS", ConsultationFee = fee, IsActive = true, CreatedAt = DateTime.Now
        };
        db.Add(doctor);
        await db.SaveChangesAsync();

        var assignment = new DoctorBranchDepartment
        {
            DoctorId = doctor.DoctorId, BranchDepartmentId = BranchDepartmentId, IsActive = true,
            StartDate = DateTime.Today, CreatedAt = DateTime.Now
        };
        db.Add(assignment);
        await db.SaveChangesAsync();

        for (byte day = 0; day < 7; day++)
        {
            db.Add(new DoctorSchedule
            {
                DoctorBranchDepartmentId = assignment.DoctorBranchDepartmentId, DayOfWeek = day,
                StartTime = TimeSpan.FromHours(10), EndTime = TimeSpan.FromHours(10) + TimeSpan.FromMinutes(30 * slotsPerDay),
                SlotDurationMinutes = 30, Capacity = capacity, EffectiveFrom = DateTime.Today.AddDays(-30), IsActive = true, CreatedAt = DateTime.Now
            });
        }

        await db.SaveChangesAsync();
        return assignment.DoctorBranchDepartmentId;
    });

    public Task<int> NewPatientAsync() => DbAsync(async db =>
    {
        var n = Interlocked.Increment(ref _number);
        var patient = new Patient
        {
            PatientNo = $"PAT-{n}", FullName = $"Patient {n}", Gender = "Female", Phone = $"019{n:00000000}",
            IsActive = true, CreatedAt = DateTime.Now
        };
        db.Add(patient);
        await db.SaveChangesAsync();
        return patient.PatientId;
    });

    public Task<List<BookableSlot>> SlotsAsync(int assignmentId, DateTime date, int days = 1)
        => RunAsync<IAppointmentFacade, List<BookableSlot>>(f => f.GetBookableSlotsAsync(assignmentId, date, days));

    public Task<AppointmentResult> HoldAsync(int patientId, long slotId)
        => RunAsync<IAppointmentFacade, AppointmentResult>(f => f.HoldAsync(patientId, slotId, null));

    public async Task<Appointment> BookAsync(int patientId, long slotId)
    {
        var held = await HoldAsync(patientId, slotId);
        Assert.True(held.Success, held.Error);

        var confirmed = await RunAsync<IAppointmentFacade, AppointmentResult>(f => f.ConfirmAsync(held.Appointment!.AppointmentId, null, patientId));
        Assert.True(confirmed.Success, confirmed.Error);
        return confirmed.Appointment!;
    }

    private sealed class FakeSms : ISmsSender
    {
        public string ProviderName => "Fake";
        public Task<NotificationSendResult> SendAsync(string recipient, string body, CancellationToken cancellationToken)
            => Task.FromResult(NotificationSendResult.Ok("ok"));
    }

    private sealed class FakeEmail : IEmailSender
    {
        public string ProviderName => "Fake";
        public Task<NotificationSendResult> SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
            => Task.FromResult(NotificationSendResult.Ok("ok"));
    }
}

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<TestDatabase>;

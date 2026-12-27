using TimesheetCandidateTask.Contracts;

namespace TimesheetCandidateTask.Wpf.Application;

internal static class DemoTimesheet
{
    public static readonly Guid RetailId = Guid.Parse("c4335485-a459-424f-90fc-8e8e4445f121");
    public static readonly Guid PositionId = Guid.Parse("7b442775-f9ee-4cf5-b3c3-75687650a81f");
    public static readonly DateTime PeriodStart = new(2026, 1, 1);

    private static readonly (Guid Id, string Name)[] Employees =
    {
        (Guid.Parse("e8abb9fa-b564-41ae-8d1f-fbbc99c0f54e"), "Иванов И.И."),
        (Guid.Parse("6f1f0d3f-4a63-4b5f-9a53-3f8a2f4c9d21"), "Петров П.П."),
        (Guid.Parse("b1f7a2f0-1f8f-4a3e-9d2f-7a1f3f6f8b33"), "Сидорова А.С.")
    };

    private static readonly (DateTime Date, TimesheetDayType DayType)[] Days =
    {
        (new DateTime(2026, 1, 1), TimesheetDayType.Holiday),
        (new DateTime(2026, 1, 2), TimesheetDayType.Workday)
    };

    public static DateTime FirstDayDate => Days[0].Date;
    public static DateTime SecondDayDate => Days[1].Date;

    public static string EmployeeName(Guid employeeId) =>
        Employees.Where(employee => employee.Id == employeeId).Select(employee => employee.Name).DefaultIfEmpty($"Сотрудник {employeeId}").First();

    public static Guid? FindEmployeeNotIn(ICollection<Guid> presentEmployeeIds)
    {
        var employee = Employees.FirstOrDefault(employee => !presentEmployeeIds.Contains(employee.Id));
        return employee.Id == Guid.Empty ? null : employee.Id;
    }

    public static List<SaveTimesheetDayRequest> EmptyDays() =>
        Days.Select(day => new SaveTimesheetDayRequest(day.Date, 0, day.DayType, null, null)).ToList();
}

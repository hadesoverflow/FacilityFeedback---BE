namespace Facility_Feedback.Service;

public class SlaReport
{
    public int TotalTickets { get; set; }
    public int ResolvedWithinSla { get; set; }
    public int SlaBreachCount { get; set; }
    public double AverageResponseTimeHours { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public List<CategorySlaStats> ByCategory { get; set; } = [];
    public List<DepartmentSlaStats> ByDepartment { get; set; } = [];
}

public class CategorySlaStats
{
    public string CategoryId { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int WithinSla { get; set; }
    public int Breached { get; set; }
    public double ComplianceRate { get; set; }
}

public class DepartmentSlaStats
{
    public string DepartmentId { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int Total { get; set; }
    public int WithinSla { get; set; }
    public int Breached { get; set; }
    public double ComplianceRate { get; set; }
}


namespace Facility_Feedback.Service.Interfaces;

public interface IStatsService
{
    SlaReport GetSlaReport();
    IEnumerable<object> GetDepartmentStats();
}



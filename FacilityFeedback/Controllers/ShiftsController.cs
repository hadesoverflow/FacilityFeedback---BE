using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShiftsController : ControllerBase
    {
        private readonly IShiftService _shiftService;

        public ShiftsController(IShiftService shiftService)
        {
            _shiftService = shiftService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<Shift>> GetAll() => Ok(_shiftService.GetAll());

        [HttpGet("{id}")]
        public ActionResult<Shift> GetById(string id)
        {
            var shift = _shiftService.GetById(id);
            return shift is null ? NotFound() : Ok(shift);
        }

        [HttpGet("date/{date}")]
        public ActionResult<IEnumerable<Shift>> GetByDate(DateTime date)
        {
            return Ok(_shiftService.GetByDate(date));
        }

        [HttpGet("staff/{staffUserId}")]
        public ActionResult<IEnumerable<Shift>> GetByStaffUserId(string staffUserId)
        {
            return Ok(_shiftService.GetByStaffUserId(staffUserId));
        }

        [HttpGet("department/{departmentId}")]
        public ActionResult<IEnumerable<Shift>> GetByDepartmentId(string departmentId)
        {
            return Ok(_shiftService.GetByDepartmentId(departmentId));
        }

        [HttpPost]
        public ActionResult<Shift> Create([FromBody] ShiftCreateDto dto)
        {
            var shift = new Shift
            {
                Date = dto.Date,
                StartTime = TimeSpan.Parse(dto.Start),
                EndTime = TimeSpan.Parse(dto.End),
                DepartmentId = dto.DepartmentId,
                StaffUserId = dto.StaffUserId,
                Location = dto.Location,
                Status = ParseStatus(dto.Status),
                Note = dto.Note
            };

            var created = _shiftService.Create(shift);
            return created is null ? BadRequest() : CreatedAtAction(nameof(GetById), new { id = created.Id }, MapToDto(created));
        }

        [HttpPut("{id}")]
        public ActionResult<Shift> Update(string id, [FromBody] ShiftCreateDto dto)
        {
            var shift = new Shift
            {
                Date = dto.Date,
                StartTime = TimeSpan.Parse(dto.Start),
                EndTime = TimeSpan.Parse(dto.End),
                DepartmentId = dto.DepartmentId,
                StaffUserId = dto.StaffUserId,
                Location = dto.Location,
                Status = ParseStatus(dto.Status),
                Note = dto.Note
            };

            var updated = _shiftService.Update(id, shift);
            return updated is null ? NotFound() : Ok(MapToDto(updated));
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(string id)
        {
            var deleted = _shiftService.Delete(id);
            return deleted ? NoContent() : NotFound();
        }

        private static ShiftStatus ParseStatus(string? status)
        {
            return status?.ToLower() switch
            {
                "on_call" or "oncall" => ShiftStatus.OnCall,
                "leave" => ShiftStatus.Leave,
                _ => ShiftStatus.Scheduled
            };
        }

        private static object MapToDto(Shift s)
        {
            return new
            {
                id = s.Id,
                date = s.Date.ToString("yyyy-MM-dd"),
                start = s.StartTime.ToString(@"hh\:mm"),
                end = s.EndTime.ToString(@"hh\:mm"),
                department_id = s.DepartmentId,
                staff_user_id = s.StaffUserId,
                location = s.Location,
                status = s.Status switch
                {
                    ShiftStatus.OnCall => "on_call",
                    ShiftStatus.Leave => "leave",
                    _ => "scheduled"
                },
                note = s.Note,
                created_at = s.CreatedAt,
                updated_at = s.UpdatedAt
            };
        }
    }

    public class ShiftCreateDto
    {
        public DateTime Date { get; set; }
        public string Start { get; set; } = "08:00";
        public string End { get; set; } = "17:00";
        public string DepartmentId { get; set; } = "";
        public string StaffUserId { get; set; } = "";
        public string? Location { get; set; }
        public string Status { get; set; } = "scheduled";
        public string? Note { get; set; }
    }
}


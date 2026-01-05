using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DepartmentsController : ControllerBase
    {
        private readonly IDepartmentService _departmentService;

        public DepartmentsController(IDepartmentService departmentService)
        {
            _departmentService = departmentService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<Department>> GetAll() => Ok(_departmentService.GetAll());

        [HttpGet("{id}")]
        public ActionResult<Department> GetById(string id)
        {
            var department = _departmentService.GetById(id);
            return department is null ? NotFound() : Ok(department);
        }

        [HttpPost]
        public ActionResult<Department> Create([FromBody] CreateDepartmentRequest request)
        {
            try
            {
                var department = _departmentService.Create(
                    request.Name,
                    request.Code,
                    request.Description,
                    request.ManagerId
                );
                return Ok(department);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the department", error = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public ActionResult<Department> Update(string id, [FromBody] UpdateDepartmentRequest request)
        {
            try
            {
                var department = _departmentService.Update(
                    id,
                    request.Name,
                    request.Code,
                    request.Description,
                    request.ManagerId
                );
                return department is null ? NotFound() : Ok(department);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating the department", error = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(string id)
        {
            var deleted = _departmentService.Delete(id);
            return deleted ? NoContent() : NotFound();
        }
    }

    public class CreateDepartmentRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ManagerId { get; set; }
    }

    public class UpdateDepartmentRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ManagerId { get; set; }
    }
}


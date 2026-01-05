using Facility_Feedback.Repository.Models;
using Facility_Feedback.Service.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FacilityFeedback.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<FeedbackCategory>> GetAll() => Ok(_categoryService.GetAll());

        [HttpGet("{id}")]
        public ActionResult<FeedbackCategory> GetById(string id)
        {
            var category = _categoryService.GetById(id);
            return category is null ? NotFound() : Ok(category);
        }

        [HttpPut("{id}")]
        public ActionResult<FeedbackCategory> Update(string id, [FromBody] UpdateCategoryRequest request)
        {
            var category = _categoryService.Update(id, request.Name, request.Code, request.Description, 
                request.DepartmentId, request.SlaResponseHours, request.SlaResolutionHours, 
                request.DefaultPriority, request.IsActive);
            return category is null ? NotFound() : Ok(category);
        }

        [HttpPost]
        public ActionResult<FeedbackCategory> Create([FromBody] UpdateCategoryRequest request)
        {
            var priority = !string.IsNullOrEmpty(request.PriorityDefault) ? request.PriorityDefault : request.DefaultPriority;
            var category = _categoryService.Create(request.Name, request.Code, request.Description,
                request.DepartmentId, request.SlaResponseHours, request.SlaResolutionHours,
                priority, request.IsActive);
            return Ok(category);
        }

        [HttpDelete("{id}")]
        public ActionResult Delete(string id)
        {
            var deleted = _categoryService.Delete(id);
            return deleted ? NoContent() : NotFound();
        }
    }

    public class UpdateCategoryRequest
    {
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public string? Description { get; set; }
        public string? DepartmentId { get; set; }
        public int SlaResponseHours { get; set; } = 24;
        public int SlaResolutionHours { get; set; } = 72;
        public string DefaultPriority { get; set; } = "medium";
        public string? PriorityDefault { get; set; }
        public bool IsActive { get; set; } = true;
    }
}


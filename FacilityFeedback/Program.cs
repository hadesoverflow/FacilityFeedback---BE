
namespace FacilityFeedback
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
                    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
                });
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            // Repository + Service layer
            builder.Services.AddSingleton<Facility_Feedback.Repository.Data.FacilityFeedbackDbContext>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IUserRepository, Facility_Feedback.Repository.Repositories.UserRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IDepartmentRepository, Facility_Feedback.Repository.Repositories.DepartmentRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.ICategoryRepository, Facility_Feedback.Repository.Repositories.CategoryRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.ITicketRepository, Facility_Feedback.Repository.Repositories.TicketRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.ICommentRepository, Facility_Feedback.Repository.Repositories.CommentRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IHistoryRepository, Facility_Feedback.Repository.Repositories.HistoryRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IRoomRepository, Facility_Feedback.Repository.Repositories.RoomRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.INotificationRepository, Facility_Feedback.Repository.Repositories.NotificationRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IMessageRepository, Facility_Feedback.Repository.Repositories.MessageRepository>();
            builder.Services.AddScoped<Facility_Feedback.Repository.Interfaces.IShiftRepository, Facility_Feedback.Repository.Repositories.ShiftRepository>();

            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IUserService, Facility_Feedback.Service.UserService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IDepartmentService, Facility_Feedback.Service.DepartmentService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.ICategoryService, Facility_Feedback.Service.CategoryService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.ITicketService, Facility_Feedback.Service.TicketService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IRoomService, Facility_Feedback.Service.RoomService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IStatsService, Facility_Feedback.Service.StatsService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.INotificationService, Facility_Feedback.Service.NotificationService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IMessageService, Facility_Feedback.Service.MessageService>();
            builder.Services.AddScoped<Facility_Feedback.Service.Interfaces.IShiftService, Facility_Feedback.Service.ShiftService>();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseCors();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}

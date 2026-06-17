using CodeRoom.Core.Entities;
using CodeRoom.Data;
using CodeRoom.Data.Context;
using CodeRoom.Hubs;
using CodeRoom.Services.Implementations;
using CodeRoom.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddIdentity<AppUser, IdentityRole>(opt =>
{
  opt.User.RequireUniqueEmail = true;
  opt.Password.RequireNonAlphanumeric = true;
  opt.Password.RequiredLength = 8;
  opt.Password.RequireUppercase = true;
  opt.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
  opt.Lockout.MaxFailedAccessAttempts = 5;
  opt.SignIn.RequireConfirmedEmail = true;


}

).AddEntityFrameworkStores<AppDbContext>().AddDefaultTokenProviders();
builder.Services.AddScoped<IProjectAuthorizationService, ProjectAuthorizationService>();
builder.Services.AddScoped<IProjectInviteService, ProjectInviteService>();
builder.Services.AddScoped<IWorkspaceService, WorkspaceService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddSingleton<IFileSyncService, FileSyncService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<ISnapshotService, SnapshotService>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();
builder.Services.AddScoped<IWorkspacePermissionService, WorkspacePermissionService>();
builder.Services.AddTransient<IEmailSender, EmailSender>();
builder.Services.AddSignalR();



var app = builder.Build();
app.UseExceptionHandler("/Home/Error");

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<WorkspaceHub>("/hubs/workspace");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    try
    {
        await DbInitializer.SeedAsync(userManager, roleManager);
    }
    catch (Exception ex)
    {
        Console.WriteLine("===== SEED ERROR START =====");
        Console.WriteLine(ex.Message);
        Console.WriteLine(ex.StackTrace);
        Console.WriteLine("===== SEED ERROR END =====");
    }
}
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}

app.Run();

using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RandomShop.Areas.Admin.Services.Order;
using RandomShop.Areas.Admin.Services.Product;
using RandomShop.Data;
using RandomShop.Infrastructure;
using RandomShop.Services.Address;
using RandomShop.Services.Cart;
using RandomShop.Services.Categories;
using RandomShop.Services.Email;
using RandomShop.Services.Images;
using RandomShop.Services.Order;
using RandomShop.Services.Products;
using RandomShop.Services.Promotions;
using RandomShop.Services.Review;
using RandomShop.Services.User;
using RandomShop.Services.Variation;
using RandomShop.Validators;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ShopContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services
    .AddDefaultIdentity<RandomShop.Data.Models.User>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ShopContext>();
builder.Services.AddControllersWithViews();

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CheckoutFormModelValidator>();

builder.Services.AddAutoMapper(cfg => { }, typeof(Program));
builder.Services.AddTransient<ICategoryService, CategoryService>();
builder.Services.AddTransient<IProductService, ProductService>();
builder.Services.AddTransient<IPromotionService, PromotionService>();
builder.Services.AddTransient<IVariationService, VariationService>();
builder.Services.AddTransient<IImageService, ImageService>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IUserReviewService, UserReviewService>();
builder.Services.AddTransient<IReviewEligibilityService, ReviewEligibilityService>();
builder.Services.AddTransient<IReviewInteractionService, ReviewInteractionService>();
builder.Services.AddTransient<ICartService, CartService>();
builder.Services.AddTransient<IGuestCartCookieService, GuestCartCookieService>();
builder.Services.AddTransient<IGuestFavoritesCookieService, GuestFavoritesCookieService>();
builder.Services.AddTransient<IOrderService, OrderService>();
builder.Services.AddTransient<IAddressService, AddressService>();
builder.Services.AddTransient<IEmailSender, MailSender>();
builder.Services.AddTransient<IEmailTemplateService, EmailTemplateService>();

//Admin Area
builder.Services.AddTransient<IAdminProductService, AdminProductService>();
builder.Services.AddScoped<IAdminOrderService, AdminOrderService>();

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

app.PrepareDatabase();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();

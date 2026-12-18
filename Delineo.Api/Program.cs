using Delineo.Api.Extensions;
using System.Globalization;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.ConfigureSqlContext(builder.Configuration);
builder.Services.ConfigureRepositoryManager();
builder.Services.ConfigureServiceManager();
builder.Services.ConfigureCors();
builder.Services.ConfigureForwardedHeaders(builder.Configuration);
builder.Services.ConfigureRateLimiting(builder.Configuration);

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

var app = builder.Build();

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();






app.UseStaticFiles();

app.UseAuthorization();
app.UseCors(ServiceExtension.CorsPolicyName);
app.UseRateLimiter();
app.MapControllers();

//GenerateValidTestImage();
app.Run();

//static void GenerateValidTestImage()
//{
//    const int width = 2200;
//    const int height = 1400;

//    // Sað taraftaki A4 kaðýt alaný (210x297 mm oraný -> 4 px/mm ölçeðinde)
//    const int paperX = 1200;
//    const int paperY = 100;
//    const int paperW = 840;
//    const int paperH = 1188;

//    const int markerSize = 140;
//    const int margin = 40;

//    using var dict = CvAruco.GetPredefinedDictionary(PredefinedDictionaryType.Dict4X4_50);
//    using var canvas = new Mat(height, width, MatType.CV_8UC3, Scalar.All(255));

//    // Saðdaki A4 kaðýdýnýn 4 köþesine ArUco kareleri
//    (int Id, int X, int Y)[] markers =
//    [
//        (0, paperX + margin, paperY + margin),                                           // A4 Sol Üst
//        (1, paperX + paperW - margin - markerSize, paperY + margin),                     // A4 Sað Üst
//        (2, paperX + paperW - margin - markerSize, paperY + paperH - margin - markerSize), // A4 Sað Alt
//        (3, paperX + margin, paperY + paperH - margin - markerSize)                      // A4 Sol Alt
//    ];

//    foreach (var (id, x, y) in markers)
//    {
//        using var markerGray = new Mat();
//        using var markerBgr = new Mat();
//        dict.GenerateImageMarker(id, markerSize, markerGray, 1);
//        Cv2.CvtColor(markerGray, markerBgr, ColorConversionCodes.GRAY2BGR);

//        using var roi = new Mat(canvas, new Rect(x, y, markerSize, markerSize));
//        markerBgr.CopyTo(roi);
//    }

//    // Sol tarafa seramik silüeti (kaðýttan tamamen ayrý, X: 350..750 arasý)
//    Point[] vesselPoints =
//    [
//        new(430, 350), new(670, 350),  // Aðýz (60 mm)
//        new(620, 500),                 // Sað boyun
//        new(750, 800),                 // Sað karýn (100 mm)
//        new(690, 1050),                // Sað alt gövde
//        new(650, 1180),                // Sað taban (50 mm)
//        new(450, 1180),                // Sol taban
//        new(410, 1050),                // Sol alt gövde
//        new(350, 800),                 // Sol karýn
//        new(480, 500)                  // Sol boyun
//    ];
//    Cv2.FillPoly(canvas, [vesselPoints], new Scalar(40, 40, 40));

//    var desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
//    Cv2.ImWrite(Path.Combine(desktopPath, "test_aruco_side.png"), canvas);
//}

// WebApplicationFactory ile entegrasyon testleri icin
public partial class Program { }

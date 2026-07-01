var builder = WebApplication.CreateBuilder(args);

// ✅ تسجيل YARP وقراءة الإعدادات من appsettings.json
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseHttpsRedirection();

// ✅ تفعيل الـ Reverse Proxy
app.MapReverseProxy();

app.Run();
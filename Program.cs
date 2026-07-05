using NotificationService.Clients;
using NotificationService.Data;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Each provider gets its own typed HttpClient with its own base address.
// Adding a new channel later = one more AddHttpClient<T> call here.
builder.Services.AddHttpClient<SmsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["NotificationProviders:Sms"]!);
});

builder.Services.AddHttpClient<ViberClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["NotificationProviders:Viber"]!);
});

builder.Services.AddHttpClient<PushClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["NotificationProviders:Push"]!);
});

builder.Services.AddScoped<SentNotificationsStore>();
builder.Services.AddScoped<NotificationDispatchService>();

var app = builder.Build();

app.MapControllers();

app.Run();

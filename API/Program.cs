using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.IDBUnits;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddSingleton<IDatabase>(DAO.Instance);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();

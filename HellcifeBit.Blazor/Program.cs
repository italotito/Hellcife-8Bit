using HellcifeBit.Blazor.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Blazored.LocalStorage;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<HellcifeBit.Blazor.App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddBlazoredLocalStorage();
builder.Services.AddScoped<AuthClientService>();
builder.Services.AddScoped<MultiplayerService>();
builder.Services.AddSingleton<DungeonVTT.Core.Services.SaveGameService>();
builder.Services.AddScoped<SaveStorageService>();

// Estado global do jogo (singleton — persiste entre navegações)
builder.Services.AddSingleton<EstadoJogo>();

await builder.Build().RunAsync();

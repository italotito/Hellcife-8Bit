using HellcifeBit.Blazor.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<HellcifeBit.Blazor.App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Estado global do jogo (singleton — persiste entre navegações)
builder.Services.AddSingleton<EstadoJogo>();

await builder.Build().RunAsync();

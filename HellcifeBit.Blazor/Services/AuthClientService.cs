using System.Net.Http.Json;
using Blazored.LocalStorage;
using DungeonVTT.Core.Models;

namespace HellcifeBit.Blazor.Services;

public class AuthClientService
{
    private readonly HttpClient _http;
    private readonly ILocalStorageService _localStorage;

    public AuthClientService(HttpClient http, ILocalStorageService localStorage)
    {
        _http = http;
        _localStorage = localStorage;
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest req)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", req);
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (result != null)
            {
                await _localStorage.SetItemAsync("authToken", result.Token);
                await _localStorage.SetItemAsync("usuarioId", result.UsuarioId);
                await _localStorage.SetItemAsync("apelido", result.Apelido);
                await _localStorage.SetItemAsync("isMestre", result.IsMestre);
                return result;
            }
        }
        return null;
    }

    public async Task<bool> RegistrarAsync(RegisterRequest req)
    {
        var response = await _http.PostAsJsonAsync("api/auth/registrar", req);
        return response.IsSuccessStatusCode;
    }

    public async Task LogoutAsync()
    {
        await _localStorage.RemoveItemAsync("authToken");
        await _localStorage.RemoveItemAsync("usuarioId");
        await _localStorage.RemoveItemAsync("apelido");
        await _localStorage.RemoveItemAsync("isMestre");
    }

    public async Task<string?> GetTokenAsync() => await _localStorage.GetItemAsync<string>("authToken");
    public async Task<int?> GetUsuarioIdAsync() => await _localStorage.GetItemAsync<int?>("usuarioId");
    public async Task<string?> GetApelidoAsync() => await _localStorage.GetItemAsync<string>("apelido");
    public async Task<bool> IsMestreAsync() => await _localStorage.GetItemAsync<bool>("isMestre");
}

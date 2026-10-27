using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Blazored.LocalStorage;
using DungeonVTT.Core.Models;
using DungeonVTT.Core.Services;

namespace HellcifeBit.Blazor.Services;

/// <summary>
/// Serviço de persistência no LocalStorage do navegador para Hellcife 8-Bit.
/// Gerencia Auto-Save e múltiplos slots manuais de salvamento.
/// </summary>
public class SaveStorageService
{
    public const string ChaveAutoSave = "hellcife_autosave";
    public const string ChaveSlotPrefixo = "hellcife_save_slot_";
    
    private readonly ILocalStorageService _localStorage;
    private readonly SaveGameService _saveService;

    public SaveStorageService(ILocalStorageService localStorage, SaveGameService saveService)
    {
        _localStorage = localStorage;
        _saveService = saveService;
    }

    public async Task<SaveGameDto?> ObterAutoSaveAsync()
    {
        try
        {
            string? json = await _localStorage.GetItemAsync<string>(ChaveAutoSave);
            return _saveService.Desserializar(json ?? string.Empty);
        }
        catch
        {
            return null;
        }
    }

    public async Task SalvarAutoSaveAsync(SaveGameDto save)
    {
        try
        {
            string json = _saveService.Serializar(save);
            await _localStorage.SetItemAsync(ChaveAutoSave, json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao salvar autosave: {ex.Message}");
        }
    }

    public async Task<SaveGameDto?> ObterSlotAsync(int slot)
    {
        try
        {
            string? json = await _localStorage.GetItemAsync<string>($"{ChaveSlotPrefixo}{slot}");
            return _saveService.Desserializar(json ?? string.Empty);
        }
        catch
        {
            return null;
        }
    }

    public async Task SalvarSlotAsync(int slot, SaveGameDto save)
    {
        try
        {
            string json = _saveService.Serializar(save);
            await _localStorage.SetItemAsync($"{ChaveSlotPrefixo}{slot}", json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao salvar no slot {slot}: {ex.Message}");
        }
    }

    public async Task<Dictionary<int, SaveGameDto>> ObterTodosSlotsAsync()
    {
        var slots = new Dictionary<int, SaveGameDto>();
        for (int i = 1; i <= 3; i++)
        {
            var save = await ObterSlotAsync(i);
            if (save != null) slots[i] = save;
        }
        return slots;
    }

    public async Task ExcluirSlotAsync(int slot)
    {
        try
        {
            await _localStorage.RemoveItemAsync($"{ChaveSlotPrefixo}{slot}");
        }
        catch { }
    }

    public async Task ExcluirAutoSaveAsync()
    {
        try
        {
            await _localStorage.RemoveItemAsync(ChaveAutoSave);
        }
        catch { }
    }

    public async Task SalvarEstadoJogoAsync(EstadoJogo estado, int? slot = null)
    {
        var save = estado.CriarSaveDto();
        if (slot.HasValue)
        {
            await SalvarSlotAsync(slot.Value, save);
            estado.NotificarSalvo($"PROGRESSO SALVO NO SLOT {slot.Value}!");
        }
        else
        {
            await SalvarAutoSaveAsync(save);
            estado.NotificarSalvo("CHECKPOINT SALVO (AUTO-SAVE)!");
        }
    }

    public void CarregarEstadoNoJogo(EstadoJogo estado, SaveGameDto save)
    {
        if (save == null) return;
        estado.CarregarDeSaveDto(save);
    }

    public string ExportarJson(SaveGameDto save) => _saveService.Serializar(save);

    public SaveGameDto? ImportarJson(string json) => _saveService.Desserializar(json);
}

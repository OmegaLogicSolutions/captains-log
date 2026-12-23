using static CaptainLog.Chronicle.ActionKind;

namespace CaptainLog.Chronicle;

internal sealed partial class ActivityInterpreter
{
    private Dictionary<string, Modification> Slots(long ship)
    {
        Context.Modules.TryAdd(ship, []);
        return Context.Modules[ship];
    }

    private void ChangeModule()
    {
        bool Empty(string key) => string.Equals(Data.Text(key), "Null", StringComparison.OrdinalIgnoreCase) ||
            Data.TryGetProperty(key, out System.Text.Json.JsonElement item) && item.ValueKind == System.Text.Json.JsonValueKind.Null;
        if (record.EventName == "ModuleSwap" && Empty("FromItem") && Empty("ToItem"))
        {
            return;
        }
        long? ship = Id("ShipID") ?? Pilot;
        if (ship is long id)
        {
            Dictionary<string, Modification> slots = Slots(id);
            if (Data.Text("Slot") is string slot)
            {
                slots.Remove(slot);
            }
            else if (Data.Text("FromSlot") is string from && Data.Text("ToSlot") is string to)
            {
                slots.Remove(from);
                slots.Remove(to);
            }
            else
            {
                slots.Clear();
            }
        }
        string? Module(string key)
        {
            string? name = Fields.Display(Data, key);
            if (Data.Text(key + "_Localised") == null && Data.Text(key) is string code &&
                (code.StartsWith('$') || code.Contains('_')))
            {
                // The model is retained by ModuleIdentity, even if its readable name is absent.
                name = "module";
            }
            if (record.EventName != "ModuleSwap" || name == null || Data.Text(key + "_Localised") == null)
            {
                return name;
            }
            // Slot size and module size can differ. Internal class codes are not display ratings.
            string? size = Data.Text(key)?.Split('_').FirstOrDefault(s => s.StartsWith("size", StringComparison.OrdinalIgnoreCase));
            if (size != null && int.TryParse(size.AsSpan(4), out int value) && value > 0)
            {
                return $"{name} (class {value}{Plain(Data.Text(key + "Rating"))})";
            }
            return name;
        }
        string? sold = Module("SellItem");
        string? stored = Module("StoredItem");
        string? action = record.EventName switch
        {
            "ModuleBuy" => Module("BuyItem"),
            "ModuleRetrieve" => $"Retrieved {Module("RetrievedItem")}",
            "ModuleSwap" when Empty("ToItem") && Module("FromItem") is string fromItem => $"Moved {fromItem} to an empty slot",
            "ModuleSwap" when Empty("FromItem") && Module("ToItem") is string toItem => $"Moved {toItem} to an empty slot",
            "ModuleSwap" when !Empty("FromItem") && !Empty("ToItem") && Module("FromItem") is string left && Module("ToItem") is string right =>
                $"Swapped {left} and {right}",
            "ModuleSwap" => "Rearranged modules",
            "MassModuleStore" => "Stored modules",
            _ => null
        };
        if (sold != null && Number(Data, "SellPrice") is decimal proceeds)
        {
            sold += $" for {proceeds:N0} cr";
        }
        Add(record.EventName == "ModuleBuy" ? Outfitting : ModuleChange, ship,
            Join(action, sold == null ? null : $"sold {sold}", stored == null ? null : $"stored {stored}"),
            credits: Number(Data, "BuyPrice"), module: ModuleIdentity());
    }

    // Keep model codes separate from the localized service descriptions and vessel statistics.
    private ModuleEvidence ModuleIdentity()
    {
        List<string> models = [];
        foreach (string field in new[] { "BuyItem", "RetrievedItem", "StoredItem", "SellItem", "FromItem", "ToItem" })
        {
            if (Data.Text(field) is string code && !code.Equals("Null", StringComparison.OrdinalIgnoreCase))
            {
                string? rating = Data.Text(field + "Rating");
                models.Add(rating == null ? code : $"{code} ({rating})");
            }
        }
        if (record.EventName == "MassModuleStore")
        {
            models.AddRange(Rows("Items").Select(row => row.Text("Name") ?? row.Text("Name_Localised")).OfType<string>());
        }
        bool repeatable = models.Count == 1 && record.EventName is "ModuleRetrieve" or "ModuleStore" or "ModuleBuy";
        return new(record.EventName, string.Join(", ", models), repeatable);
    }

    private void Craft()
    {
        long? ship = Id("ShipID") ?? Pilot;
        string? slot = Data.Text("Slot");
        string? module = Data.Text("Module");
        long? blueprintId = Id("BlueprintID");
        string? blueprint = Data.Text("BlueprintName");
        Modification? prior = null;
        Dictionary<string, Modification>? slots = ship is long id ? Slots(id) : null;
        if (slots != null && slot != null && module != null && (blueprintId != null || blueprint != null))
        {
            prior = slots.GetValueOrDefault(slot);
            // BlueprintID can change at each grade of the same named recipe.
            if (prior?.Module != module || prior.Blueprint != blueprint ||
                (blueprint == null && prior.BlueprintId != blueprintId))
            {
                prior = null;
            }
        }
        // Effect applications also repeat the current grade and quality. Neither that
        // observation nor a later roll repeating the effect establishes a second action.
        string? applied = Data.Text("ApplyExperimentalEffect");
        long? completed = applied == null && Number(Data, "Quality") == 1 ? Id("Level") : null;
        string? effect = applied == null ? null :
            Data.Text("ExperimentalEffect_Localised") ?? applied.Replace('_', ' ');
        Modification current = new(slot, module, blueprintId, blueprint, Id("EngineerID"), Data.Text("Engineer"),
            completed ?? prior?.Grade, effect, prior?.Instance ?? record.Source, Context.EngineeringSession ??= record.Source);
        if (slots != null && slot != null)
        {
            slots[slot] = current;
        }
        if (completed is > 0 && completed != prior?.Grade)
        {
            Add(Engineering, ship, modification: current);
        }
        if (effect != null)
        {
            Add(Experimental, ship, modification: current);
        }
    }
}

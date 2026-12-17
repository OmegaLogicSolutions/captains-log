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
        string? Module(string key) => Fields.Display(Data, key)?.TrimStart('$').TrimEnd(';').Replace('_', ' ');
        string? sold = Module("SellItem");
        string? stored = Module("StoredItem");
        string? action = record.EventName switch
        {
            "ModuleBuy" => Module("BuyItem"),
            "ModuleRetrieve" => $"Retrieved {Module("RetrievedItem")}",
            "ModuleSwap" => $"Swapped {Module("FromItem")} and {Module("ToItem")}",
            "MassModuleStore" => "Stored modules",
            _ => null
        };
        if (sold != null && Number(Data, "SellPrice") is decimal proceeds)
        {
            sold += $" for {proceeds:N0} cr";
        }
        Add(record.EventName == "ModuleBuy" ? Outfitting : ModuleChange, ship,
            Join(action, sold == null ? null : $"sold {sold}", stored == null ? null : $"stored {stored}"),
            credits: Number(Data, "BuyPrice"));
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

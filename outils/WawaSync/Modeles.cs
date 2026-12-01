using System.Text.Json.Serialization;

namespace WawaSync;

// Same JSON shapes (names, order, omitted nulls) as the Askawawa 2.73 builder's items.json /
// sets.json, so the copied app.js reads them unchanged.

public sealed class EffetSortie
{
    [JsonPropertyName("effectId")] public int EffectId { get; set; }
    [JsonPropertyName("label")] public string Label { get; set; }
    [JsonPropertyName("operator")] public string Operator { get; set; }
    [JsonPropertyName("value")] public int? Value { get; set; }
    [JsonPropertyName("min")] public int? Min { get; set; }
    [JsonPropertyName("max")] public int? Max { get; set; }
    [JsonPropertyName("diceNum")] public int? DiceNum { get; set; }
    [JsonPropertyName("diceSide")] public int? DiceSide { get; set; }
}

public sealed class ConditionSortie
{
    [JsonPropertyName("code")] public string Code { get; set; }
    [JsonPropertyName("label")] public string Label { get; set; }
    [JsonPropertyName("operator")] public string Operator { get; set; }
    [JsonPropertyName("value")] public string Value { get; set; }
}

public sealed class IngredientSortie
{
    [JsonPropertyName("itemId")] public int ItemId { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("iconId")] public int IconId { get; set; }
    [JsonPropertyName("quantity")] public int Quantity { get; set; }
}

public sealed class DropSortie
{
    [JsonPropertyName("monsterId")] public int MonsterId { get; set; }
    [JsonPropertyName("monsterName")] public string MonsterName { get; set; }
    /// <summary>percentDropForGrade1 of the client/Jondo drop row, in % (0.5 = 0.5 %).</summary>
    [JsonPropertyName("rate")] public double Rate { get; set; }
    /// <summary>Askawawa 2.73 notion (Stasis-only drop); always false on Jondo.</summary>
    [JsonPropertyName("stasis")] public bool Stasis { get; set; }
}

public sealed class ObjetSortie
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("level")] public int Level { get; set; }
    [JsonPropertyName("typeId")] public int TypeId { get; set; }
    [JsonPropertyName("typeName")] public string TypeName { get; set; }
    [JsonPropertyName("slot")] public string Slot { get; set; }
    [JsonPropertyName("iconId")] public int IconId { get; set; }
    [JsonPropertyName("twoHanded")] public bool TwoHanded { get; set; }
    [JsonPropertyName("itemSetId")] public int ItemSetId { get; set; }
    [JsonPropertyName("effects")] public List<EffetSortie> Effects { get; set; } = new();
    [JsonPropertyName("conditions")] public List<ConditionSortie> Conditions { get; set; } = new();
    [JsonPropertyName("rawCriteria")] public string RawCriteria { get; set; }
    [JsonPropertyName("recipe")] public List<IngredientSortie> Recipe { get; set; } = new();
    [JsonPropertyName("drop")] public DropSortie Drop { get; set; }
    [JsonPropertyName("specialSpellName")] public string SpecialSpellName { get; set; }
    [JsonPropertyName("specialSpellDescription")] public string SpecialSpellDescription { get; set; }
    [JsonPropertyName("apCost")] public int? ApCost { get; set; }
    [JsonPropertyName("minRange")] public int? MinRange { get; set; }
    [JsonPropertyName("weaponRange")] public int? WeaponRange { get; set; }
    [JsonPropertyName("criticalHitProbability")] public int? CriticalHitProbability { get; set; }
    [JsonPropertyName("criticalHitBonus")] public int? CriticalHitBonus { get; set; }
    [JsonPropertyName("maxCastPerTurn")] public int? MaxCastPerTurn { get; set; }
}

public sealed class PanoplieSortie
{
    [JsonPropertyName("id")] public int Id { get; set; }
    [JsonPropertyName("name")] public string Name { get; set; }
    [JsonPropertyName("itemIds")] public List<int> ItemIds { get; set; } = new();
    /// <summary>bonuses[n - 1] = bonus with n pieces equipped (bonuses[0] is always empty).</summary>
    [JsonPropertyName("bonuses")] public List<List<EffetSortie>> Bonuses { get; set; } = new();
}

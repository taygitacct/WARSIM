using WarSimBettor.Core.Models;

namespace WarSimBettor.Core.Economy;

public sealed class ArsenalShop
{
    public const int IntelPassPrice = 150;
    public const int WarRoomCosmeticPrice = 500;
    private static readonly HashSet<string> WarRoomCosmeticIds =
        new(["standard", "arctic", "amber"], StringComparer.OrdinalIgnoreCase);

    public static int GetInterventionUnlockPrice(Intervention intervention) =>
        Math.Max(200, intervention.Cost * 2);

    public static int GetInterventionTokenPrice(Intervention intervention) =>
        Math.Max(100, intervention.Cost * 2 / 3);

    public bool TryUnlockIntervention(PlayerProfile player, Intervention intervention)
    {
        if (string.IsNullOrWhiteSpace(intervention.Id) ||
            intervention.Cost <= 0 ||
            player.UnlockedInterventions.Contains(intervention.Id))
        {
            return false;
        }

        var price = GetInterventionUnlockPrice(intervention);
        if (player.Credits < price)
        {
            return false;
        }

        player.Credits -= price;
        player.UnlockedInterventions.Add(intervention.Id);
        return true;
    }

    public bool TryBuyInterventionToken(PlayerProfile player, Intervention intervention)
    {
        if (string.IsNullOrWhiteSpace(intervention.Id) ||
            intervention.Cost <= 0 ||
            !player.UnlockedInterventions.Contains(intervention.Id))
        {
            return false;
        }

        var price = GetInterventionTokenPrice(intervention);
        if (player.Credits < price)
        {
            return false;
        }

        player.Credits -= price;
        player.OwnedInterventionTokens.Add(intervention.Id);
        return true;
    }

    public bool TryBuyIntelPass(PlayerProfile player)
    {
        if (player.Credits < IntelPassPrice)
        {
            return false;
        }

        player.Credits -= IntelPassPrice;
        player.IntelPasses++;
        return true;
    }

    public bool TryUnlockWarRoomCosmetic(PlayerProfile player, string cosmeticId)
    {
        if (!WarRoomCosmeticIds.Contains(cosmeticId) ||
            player.UnlockedWarRoomCosmetics.Contains(cosmeticId, StringComparer.OrdinalIgnoreCase) ||
            player.Credits < WarRoomCosmeticPrice)
        {
            return false;
        }

        player.Credits -= WarRoomCosmeticPrice;
        player.UnlockedWarRoomCosmetics.Add(cosmeticId);
        return true;
    }

    public bool TrySelectWarRoomCosmetic(PlayerProfile player, string cosmeticId)
    {
        if (!WarRoomCosmeticIds.Contains(cosmeticId) ||
            !player.UnlockedWarRoomCosmetics.Contains(cosmeticId, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        player.ActiveWarRoomCosmetic = cosmeticId;
        return true;
    }
}

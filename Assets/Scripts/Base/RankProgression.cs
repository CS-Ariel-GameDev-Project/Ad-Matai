// XP costs are per rank: 100 + 200 + 300 + 400 = 1,000 XP until discharge.
public static class RankProgression
{
    public static int RequiredExperience(SoldierRank rank)
    {
        switch (rank)
        {
            case SoldierRank.RavTurai: return 200;
            case SoldierRank.Samal: return 300;
            case SoldierRank.SamalRishon: return 400;
            default: return 100;
        }
    }
}

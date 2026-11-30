namespace Cenvo.Modules.Reports.Domain.Calculations;

/// <summary>
/// Splits one employee's monthly labour cost across branches: by the minutes they worked at each branch that month;
/// with no worked minutes, evenly over the branches they are assigned to. Whole VND; the largest share takes the rounding
/// so the parts add up exactly. No branch at all → nothing is returned (the cost stays unallocated).
/// </summary>
public static class PayrollSplit
{
    public static Dictionary<Guid, decimal> Split(decimal cost, IReadOnlyDictionary<Guid, int> minutesByBranch,
        IReadOnlyCollection<Guid> assignedBranches)
    {
        var weights = minutesByBranch.Values.Sum() > 0
            ? minutesByBranch.Where(x => x.Value > 0).ToDictionary(x => x.Key, x => (decimal)x.Value)
            : assignedBranches.Distinct().ToDictionary(b => b, _ => 1m);
        if (weights.Count == 0 || cost == 0) return [];

        var total = weights.Values.Sum();
        var shares = weights.ToDictionary(x => x.Key, x => Math.Round(cost * x.Value / total, 0, MidpointRounding.AwayFromZero));
        var largest = weights.MaxBy(x => x.Value).Key;
        shares[largest] += cost - shares.Values.Sum();
        return shares;
    }
}

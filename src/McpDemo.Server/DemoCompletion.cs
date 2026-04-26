using ModelContextProtocol.Protocol;

namespace McpDemo.Server;

internal static class DemoCompletion
{
    public static CompleteResult FromValues(IEnumerable<string> values, string prefix)
    {
        List<string> filtered = values
            .Where(value => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value)
            .ToList();

        return new CompleteResult
        {
            Completion = new Completion
            {
                Values = filtered,
                Total = filtered.Count,
                HasMore = false
            }
        };
    }
}

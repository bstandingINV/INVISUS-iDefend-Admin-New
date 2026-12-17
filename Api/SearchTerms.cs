using System.Text.RegularExpressions;

namespace Invisus.Admin.Web.Api;

/// <summary>One field the API search understands, with the label shown to the agent.</summary>
public sealed record SearchTerm(string Param, string Label, string Value);

/// <summary>
/// Turns the single search box into the field-based search the API supports today.
/// Interim: the design wants the API to classify terms itself (DATA_REQUIREMENTS 2.3).
/// </summary>
public static partial class SearchTerms
{
    [GeneratedRegex(@"^[A-Za-z]{4}-?\d{6}-?[A-Za-z0-9]{2}$")]
    private static partial Regex KeyCodePattern();

    public static List<SearchTerm> Classify(string? raw)
    {
        var terms = new List<SearchTerm>();
        var q = (raw ?? "").Trim().TrimStart('#').Trim();
        if (q.Length == 0) return terms;

        if (q.Contains('@'))
        {
            terms.Add(new("email", "Email", q));
            return terms;
        }

        if (KeyCodePattern().IsMatch(q))
        {
            terms.Add(new("keyCode", "Key code", q.ToUpperInvariant()));
            return terms;
        }

        var digits = new string(q.Where(char.IsDigit).ToArray());
        var numberLike = q.All(c => char.IsDigit(c) || c is '(' or ')' or '-' or ' ' or '.' or '+');
        if (numberLike && digits.Length > 0)
        {
            terms.Add(digits.Length >= 10
                ? new SearchTerm("phone", "Phone", digits)
                : new SearchTerm("accountNumber", "Account number", digits));
            return terms;
        }

        var words = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 1)
        {
            terms.Add(new("lastName", "Last name", words[0]));
        }
        else
        {
            terms.Add(new("firstName", "First name", words[0]));
            terms.Add(new("lastName", "Last name", string.Join(' ', words.Skip(1))));
        }
        return terms;
    }
}

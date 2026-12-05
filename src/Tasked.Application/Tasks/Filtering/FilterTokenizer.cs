using System.Text;

namespace Tasked.Application.Tasks.Filtering;

/// <summary>Splits a filter into words, quoted strings ('' escapes a quote) and parentheses.</summary>
internal static class FilterTokenizer
{
    public static bool TryTokenize(string input, out List<FilterToken> tokens, out string? error)
    {
        tokens = [];
        error = null;
        var i = 0;
        while (i < input.Length)
        {
            var c = input[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (c is '(' or ')')
            {
                tokens.Add(new FilterToken(c == '(' ? FilterTokenKind.OpenParen : FilterTokenKind.CloseParen, c.ToString(), i + 1));
                i++;
            }
            else if (c == '\'')
            {
                var start = i;
                var text = new StringBuilder();
                i++;
                var closed = false;
                while (i < input.Length)
                {
                    if (input[i] == '\'')
                    {
                        if (i + 1 < input.Length && input[i + 1] == '\'')
                        {
                            text.Append('\'');
                            i += 2;
                            continue;
                        }

                        closed = true;
                        i++;
                        break;
                    }

                    text.Append(input[i]);
                    i++;
                }

                if (!closed)
                {
                    error = $"Unterminated string literal starting at position {start + 1}.";
                    return false;
                }

                tokens.Add(new FilterToken(FilterTokenKind.String, text.ToString(), start + 1));
            }
            else
            {
                var start = i;
                while (i < input.Length && !char.IsWhiteSpace(input[i]) && input[i] is not ('(' or ')' or '\''))
                {
                    i++;
                }

                tokens.Add(new FilterToken(FilterTokenKind.Word, input[start..i], start + 1));
            }
        }

        tokens.Add(new FilterToken(FilterTokenKind.End, string.Empty, input.Length + 1));
        return true;
    }
}

using System.Globalization;
using System.Text;

namespace CtrlLookup.Core;

// Offsets are in the revised text. A deletion substitutes original text for the whitespace at its position.
public readonly record struct PolishEdit(int Start, int Length, string? DeletedText = null);

public static class PolishDiff
{
    /// <summary>Finds additions, replacements and standalone deletions, ignoring whitespace-only edits.</summary>
    public static IReadOnlyList<PolishEdit> FindEdits(string original, string revised)
    {
        // Live requests and replies are already capped. Keep the quadratic alignment bounded here too.
        if (original == revised || original.Length > PreviewText.MaximumLength || revised.Length > PreviewText.MaximumLength)
            return [];

        var before = Tokenize(original);
        var after = Tokenize(revised);
        var width = after.Count + 1;
        var lengths = new ushort[(before.Count + 1) * width];
        for (var i = before.Count - 1; i >= 0; i--)
        {
            for (var j = after.Count - 1; j >= 0; j--)
            {
                var cell = i * width + j;
                lengths[cell] = before[i].Text == after[j].Text
                    ? (ushort)(lengths[cell + width + 1] + 1)
                    : Math.Max(lengths[cell + width], lengths[cell + 1]);
            }
        }

        var edits = new List<PolishEdit>();
        var oldIndex = 0;
        var newIndex = 0;
        var oldStart = 0;
        var newStart = 0;
        while (oldIndex < before.Count || newIndex < after.Count)
        {
            if (oldIndex < before.Count && newIndex < after.Count && before[oldIndex].Text == after[newIndex].Text)
            {
                AddEdits();
                oldStart = ++oldIndex;
                newStart = ++newIndex;
            }
            else if (newIndex == after.Count || (oldIndex < before.Count &&
                lengths[(oldIndex + 1) * width + newIndex] >= lengths[oldIndex * width + newIndex + 1]))
            {
                oldIndex++;
            }
            else
            {
                newIndex++;
            }
        }
        AddEdits();
        return edits;

        void AddEdits()
        {
            if (newStart < newIndex)
            {
                // A gap with new text is an addition or a replacement. Only mark the new text.
                var start = after[newStart].Start;
                var end = after[newStart].End;
                for (var i = newStart + 1; i < newIndex; i++)
                {
                    var token = after[i];
                    // Leave line breaks and indentation unstyled when merging neighboring edits.
                    if (revised.AsSpan(end, token.Start - end).ContainsAny('\r', '\n'))
                    {
                        edits.Add(new(start, end - start));
                        start = token.Start;
                    }
                    end = token.End;
                }
                edits.Add(new(start, end - start));
            }
            else if (oldStart < oldIndex)
            {
                // Replace only the revised gap between matching tokens. Its original spacing
                // puts the deleted text back in context, even when it adjoined punctuation.
                var start = newStart == 0 ? 0 : after[newStart - 1].End;
                var end = newIndex == after.Count ? revised.Length : after[newIndex].Start;
                var originalStart = oldStart == 0 ? 0 : before[oldStart - 1].End;
                var originalEnd = oldIndex == before.Count ? original.Length : before[oldIndex].Start;
                var deleted = original[originalStart..originalEnd];
                // Keep line breaks from the revised text rather than replacing them with original spacing.
                if (revised.AsSpan(start, end - start).ContainsAny('\r', '\n'))
                    edits.Add(new(start, 0, deleted.TrimEnd()));
                else
                    edits.Add(new(start, end - start, deleted));
            }
        }
    }

    private static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        for (var index = 0; index < text.Length;)
        {
            var end = index + StringInfo.GetNextTextElementLength(text.AsSpan(index));
            if (char.IsWhiteSpace(text[index])) { index = end; continue; }
            if (IsWordLetter(text, index))
            {
                // Keep words (including contractions and hyphenation) whole when matching edits.
                while (end < text.Length)
                {
                    if (text[end] is '\'' or '’' or '-' && end + 1 < text.Length && IsWordLetter(text, end + 1)) end++;
                    if (!IsWordLetter(text, end)) break;
                    end += StringInfo.GetNextTextElementLength(text.AsSpan(end));
                }
            }
            tokens.Add(new(text[index..end], index));
            index = end;
        }
        return tokens;
    }

    // In scripts commonly written without spaces, compare graphemes rather than whole clauses.
    private static bool IsWordLetter(string text, int index) => Rune.TryGetRuneAt(text, index, out var rune)
        && Rune.IsLetterOrDigit(rune) && !ChineseHeadword.IsHanRune(rune)
        && rune.Value is not (>= 0x3040 and <= 0x30FF or >= 0x0E00 and <= 0x0EFF or >= 0x1780 and <= 0x17FF);

    private readonly record struct Token(string Text, int Start)
    {
        public int End => Start + Text.Length;
    }
}

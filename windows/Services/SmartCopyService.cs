using System;
using System.Text.RegularExpressions;
using WritingTools.Models;

namespace WritingTools.Services;

public static class SmartCopyService
{
    // Matches CORRECTED:, **CORRECTED:**, **CORRECTED**:, ### CORRECTED:, etc.
    private static readonly Regex CorrectedSectionRegex = new(
        @"(?:^|\n)\s*(?:#{1,4}\s*)?\*{0,2}CORRECTED\*{0,2}\s*:\*{0,2}\s*(.*?)(?=\n\s*(?:#{1,4}\s*)?\*{0,2}(?:CONCISE|CHANGES|NOTES)\*{0,2}\s*:|$)",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    // Matches CONCISE:, **CONCISE:**, ### CONCISE:, etc.
    private static readonly Regex ConciseSectionRegex = new(
        @"(?:^|\n)\s*(?:#{1,4}\s*)?\*{0,2}CONCISE\*{0,2}\s*:\*{0,2}\s*(.*?)(?=\n\s*(?:#{1,4}\s*)?\*{0,2}(?:CHANGES|NOTES|CORRECTED)\*{0,2}\s*:|$)",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex ThinkBlockRegex = new(
        @"<think>.*?</think>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex ThoughtBlockRegex = new(
        @"<thought>.*?</thought>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex ReasoningBlockRegex = new(
        @"<reasoning>.*?</reasoning>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex UnclosedReasoningRegex = new(
        @"<(think|thought|reasoning)>.*?$",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    private static readonly Regex WrapperTagRegex = new(
        @"</?(?:draft|context)>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled
    );

    public static string GetSmartCopyText(string rawResult, AppMode mode, string? originalDraft = null)
    {
        if (string.IsNullOrWhiteSpace(rawResult)) return string.Empty;

        var cleaned = CleanArtifacts(rawResult, originalDraft);

        if (mode == AppMode.DetailedReview)
        {
            var extracted = ExtractCorrectedSection(cleaned, originalDraft);
            if (!string.IsNullOrWhiteSpace(extracted))
            {
                return extracted;
            }
        }

        return cleaned;
    }

    public static string ExtractCorrectedSection(string text, string? originalDraft = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var match = CorrectedSectionRegex.Match(text);
        if (match.Success)
        {
            var extracted = match.Groups[1].Value.Trim();
            return CleanArtifacts(extracted, originalDraft);
        }

        return text.Trim();
    }

    public static bool HasConciseSection(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var match = ConciseSectionRegex.Match(text);
        return match.Success && !string.IsNullOrWhiteSpace(match.Groups[1].Value);
    }

    public static string ExtractConciseSection(string text, string? originalDraft = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var match = ConciseSectionRegex.Match(text);
        if (match.Success)
        {
            var extracted = match.Groups[1].Value.Trim();
            return CleanArtifacts(extracted, originalDraft);
        }

        return string.Empty;
    }

    public static string CleanArtifacts(string text, string? originalDraft = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;

        var result = text;

        // Remove <think>...</think>, <thought>...</thought>, and <reasoning>...</reasoning> blocks
        result = ThinkBlockRegex.Replace(result, "");
        result = ThoughtBlockRegex.Replace(result, "");
        result = ReasoningBlockRegex.Replace(result, "");
        result = UnclosedReasoningRegex.Replace(result, "");

        // Remove <draft>, </draft>, <context>, </context> wrapper tags
        result = WrapperTagRegex.Replace(result, "");

        // Remove markdown code fences if wrapping the entire output
        var trimmed = result.Trim();
        if (trimmed.StartsWith("```", StringComparison.Ordinal) && trimmed.EndsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline >= 0 && lastFence > firstNewline)
            {
                result = trimmed.Substring(firstNewline + 1, lastFence - firstNewline - 1);
            }
        }

        // Safely unwrap outer quotation marks ONLY if:
        // 1. The original draft did not itself start with that quote character, AND
        // 2. The closing quote does not appear mid-string (preventing breakage on '"Refund" status changed to "Paid"')
        trimmed = result.Trim();
        if (trimmed.Length > 2)
        {
            var trimmedDraft = originalDraft?.TrimStart() ?? string.Empty;
            if (TryUnwrapOuterQuotes(trimmed, '"', '"', trimmedDraft, out var unwrapped) ||
                TryUnwrapOuterQuotes(trimmed, '“', '”', trimmedDraft, out unwrapped) ||
                TryUnwrapOuterQuotes(trimmed, '«', '»', trimmedDraft, out unwrapped))
            {
                result = unwrapped;
            }
        }

        return result.Trim();
    }

    private static bool TryUnwrapOuterQuotes(string text, char openQuote, char closeQuote, string trimmedDraft, out string unwrapped)
    {
        unwrapped = text;
        if (text[0] != openQuote || text[^1] != closeQuote)
            return false;

        // If user's original draft intentionally started with this quote, keep it
        if (trimmedDraft.Length > 0 && trimmedDraft[0] == openQuote)
            return false;

        var inner = text.Substring(1, text.Length - 2);

        // If the closing quote (or straight quote) appears inside inner text, these are separate quoted terms, NOT a single wrapper
        if (openQuote == closeQuote)
        {
            if (inner.IndexOf(closeQuote) >= 0)
                return false;
        }
        else
        {
            int depth = 1;
            for (int i = 0; i < inner.Length; i++)
            {
                if (inner[i] == openQuote) depth++;
                else if (inner[i] == closeQuote)
                {
                    depth--;
                    if (depth == 0)
                        return false; // Closed before the end of the string!
                }
            }
        }

        unwrapped = inner;
        return true;
    }
}

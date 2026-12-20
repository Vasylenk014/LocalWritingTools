using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using WritingTools.Models;

namespace WritingTools.Services;

public record DiffToken(string Text, DiffTokenType Type);

public class DiffService
{
    private static readonly Regex TokenRegex = new(@"[\p{L}\p{N}_]+|[^\p{L}\p{N}_\s]+|\s+", RegexOptions.Compiled);

    // Cap LCS matrix cells at 2,500,000 (~10 MB) to prevent Large Object Heap spikes on huge multi-page tickets
    private const long MaxLcsMatrixCells = 2_500_000;

    public static List<string> Tokenize(string text)
    {
        if (string.IsNullOrEmpty(text)) return new List<string>();
        var matches = TokenRegex.Matches(text);
        var tokens = new List<string>(matches.Count);
        foreach (Match m in matches)
        {
            tokens.Add(m.Value);
        }
        return tokens;
    }

    public static List<DiffToken> ComputeDiff(string originalText, string modifiedText)
    {
        if (string.Equals(originalText, modifiedText, StringComparison.Ordinal))
        {
            return string.IsNullOrEmpty(originalText)
                ? new List<DiffToken>()
                : new List<DiffToken> { new(originalText, DiffTokenType.Unchanged) };
        }

        var origTokens = Tokenize(originalText);
        var modTokens = Tokenize(modifiedText);

        int m = origTokens.Count;
        int n = modTokens.Count;

        // 1. Trim identical prefix tokens in O(N)
        int prefixLen = 0;
        while (prefixLen < m && prefixLen < n && origTokens[prefixLen] == modTokens[prefixLen])
        {
            prefixLen++;
        }

        // 2. Trim identical suffix tokens in O(N)
        int origEnd = m;
        int modEnd = n;
        while (origEnd > prefixLen && modEnd > prefixLen && origTokens[origEnd - 1] == modTokens[modEnd - 1])
        {
            origEnd--;
            modEnd--;
        }

        var rawTokens = new List<DiffToken>(Math.Max(m, n));

        for (int i = 0; i < prefixLen; i++)
        {
            rawTokens.Add(new DiffToken(origTokens[i], DiffTokenType.Unchanged));
        }

        int midM = origEnd - prefixLen;
        int midN = modEnd - prefixLen;

        if (midM > 0 || midN > 0)
        {
            if (midM == 0)
            {
                for (int j = prefixLen; j < modEnd; j++)
                    rawTokens.Add(new DiffToken(modTokens[j], DiffTokenType.Added));
            }
            else if (midN == 0)
            {
                for (int i = prefixLen; i < origEnd; i++)
                    rawTokens.Add(new DiffToken(origTokens[i], DiffTokenType.Removed));
            }
            else if ((long)midM * midN > MaxLcsMatrixCells)
            {
                // Fallback for huge multi-page texts to guarantee bounded memory
                for (int i = prefixLen; i < origEnd; i++)
                    rawTokens.Add(new DiffToken(origTokens[i], DiffTokenType.Removed));
                for (int j = prefixLen; j < modEnd; j++)
                    rawTokens.Add(new DiffToken(modTokens[j], DiffTokenType.Added));
            }
            else
            {
                // Longest Common Subsequence (LCS) matrix on the changed middle slice only
                int[,] lcs = new int[midM + 1, midN + 1];

                for (int i = 0; i < midM; i++)
                {
                    var oTok = origTokens[prefixLen + i];
                    for (int j = 0; j < midN; j++)
                    {
                        if (oTok == modTokens[prefixLen + j])
                        {
                            lcs[i + 1, j + 1] = lcs[i, j] + 1;
                        }
                        else
                        {
                            lcs[i + 1, j + 1] = Math.Max(lcs[i + 1, j], lcs[i, j + 1]);
                        }
                    }
                }

                int curOrig = midM;
                int curMod = midN;
                var reversedMid = new List<DiffToken>(midM + midN);

                while (curOrig > 0 || curMod > 0)
                {
                    if (curOrig > 0 && curMod > 0 && origTokens[prefixLen + curOrig - 1] == modTokens[prefixLen + curMod - 1])
                    {
                        reversedMid.Add(new DiffToken(origTokens[prefixLen + curOrig - 1], DiffTokenType.Unchanged));
                        curOrig--;
                        curMod--;
                    }
                    else if (curMod > 0 && (curOrig == 0 || lcs[curOrig, curMod - 1] >= lcs[curOrig - 1, curMod]))
                    {
                        reversedMid.Add(new DiffToken(modTokens[prefixLen + curMod - 1], DiffTokenType.Added));
                        curMod--;
                    }
                    else
                    {
                        reversedMid.Add(new DiffToken(origTokens[prefixLen + curOrig - 1], DiffTokenType.Removed));
                        curOrig--;
                    }
                }

                for (int k = reversedMid.Count - 1; k >= 0; k--)
                {
                    rawTokens.Add(reversedMid[k]);
                }
            }
        }

        for (int i = origEnd; i < m; i++)
        {
            rawTokens.Add(new DiffToken(origTokens[i], DiffTokenType.Unchanged));
        }

        // Merge adjacent tokens of the same type for optimal WPF text rendering performance
        var merged = new List<DiffToken>();
        for (int i = 0; i < rawTokens.Count; i++)
        {
            var token = rawTokens[i];
            if (merged.Count > 0 && merged[^1].Type == token.Type)
            {
                merged[^1] = new DiffToken(merged[^1].Text + token.Text, token.Type);
            }
            else
            {
                merged.Add(token);
            }
        }

        return merged;
    }
}

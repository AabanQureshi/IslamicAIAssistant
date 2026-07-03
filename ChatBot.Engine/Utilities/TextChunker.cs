using System;
using System.Collections.Generic;
using System.Text;

namespace ChatBot.Engine.Utilities
{
    public static class TextChunker
    {
        public static List<string> Chunk(
    string text,
    int maxLength = 3000,
    int overlap = 300,
    int tolerance = 200)
        {
            if (string.IsNullOrWhiteSpace(text))
                return [];

            // Pass through texts that are only slightly over the limit —
            // splitting a 3022-char text into two chunks for the sake of
            // 22 characters adds noise without meaningful benefit.
            if (text.Length <= maxLength + tolerance)
                return [text];

            List<string> chunks = [];
            int start = 0;

            while (start < text.Length)
            {
                int length = Math.Min(maxLength, text.Length - start);
                int end = start + length;

                if (end < text.Length)
                {
                    int period = text.LastIndexOf('.', end, length);
                    int newline = text.LastIndexOf('\n', end, length);
                    int breakAt = Math.Max(period, newline);

                    // Only use the sentence break if it actually advances past start.
                    // If no break is found (breakAt <= start), fall back to hard cut.
                    end = breakAt > start ? breakAt : start + length;
                }
                else
                {
                    end = text.Length;
                }

                chunks.Add(text[start..end].Trim());

                if (end >= text.Length)
                    break;

                // Advance by (chunkSize - overlap), but never go backwards.
                // The old Math.Max(0, end - overlap) could reset start to 0
                // if end < overlap, causing an infinite loop.
                int nextStart = end - overlap;
                if (nextStart <= start)
                    nextStart = end;   // no overlap possible, just advance past end

                start = nextStart;
            }

            return chunks;
        }
    }
}

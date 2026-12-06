using System;
using System.Collections.Generic;
using Claude4Net.Runtime.Telemetry;
using Xunit;

namespace Claude4Net.Tests
{
    public class ThinkingStreamTests
    {
        [Fact]
        public void ProcessChunk_Separates_Thought_From_Content_Correctly()
        {
            var splitter = new ThinkingStreamSplitter();
            var thinkingDeltas = new List<string>();
            var contentDeltas = new List<string>();
            ThinkingBlockSummary? completedSummary = null;

            splitter.OnThinkingDelta += d => thinkingDeltas.Add(d);
            splitter.OnContentDelta += d => contentDeltas.Add(d);
            splitter.OnThinkingCompleted += s => completedSummary = s;

            // Stream simulation
            splitter.ProcessChunk("<thought>Analyzing requirements... ");
            splitter.ProcessChunk("Finding optimal design.</thought>");
            splitter.ProcessChunk("Here is the answer: Hello World!");
            splitter.Flush();

            Assert.Equal("Analyzing requirements... Finding optimal design.", splitter.FullThinkingContent);
            Assert.Equal("Here is the answer: Hello World!", splitter.FullMainContent);
            Assert.NotNull(completedSummary);
            Assert.True(splitter.EstimatedThinkingTokens > 0);
            Assert.True(splitter.EstimatedContentTokens > 0);
        }

        [Fact]
        public void ProcessChunk_Handles_Fragmented_Tags_Gracefully()
        {
            var splitter = new ThinkingStreamSplitter();
            var thinkingDeltas = new List<string>();
            var contentDeltas = new List<string>();

            splitter.OnThinkingDelta += d => thinkingDeltas.Add(d);
            splitter.OnContentDelta += d => contentDeltas.Add(d);

            // Fragmented tags across chunk boundaries
            splitter.ProcessChunk("Prefix text <tho");
            splitter.ProcessChunk("ught>Internal reasoning logic</th");
            splitter.ProcessChunk("inking> Final answer text.");
            splitter.Flush();

            Assert.Contains("Prefix text ", splitter.FullMainContent);
            Assert.Contains(" Final answer text.", splitter.FullMainContent);
            Assert.Equal("Internal reasoning logic", splitter.FullThinkingContent);
        }

        [Fact]
        public void EstimateTokenCount_Calculates_Reasonable_Estimates()
        {
            string latinText = "This is a standard English sentence for token estimation.";
            int latinTokens = ThinkingStreamSplitter.EstimateTokenCount(latinText);
            Assert.InRange(latinTokens, 10, 20);

            string cjkText = "안녕하세요 테르키르도입니다. 반갑습니다.";
            int cjkTokens = ThinkingStreamSplitter.EstimateTokenCount(cjkText);
            Assert.InRange(cjkTokens, 12, 25);
        }
    }
}

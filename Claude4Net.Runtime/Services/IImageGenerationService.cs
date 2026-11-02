using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Claude4Net.Runtime.Services
{
    /// <summary>
    /// Represents input options for generating or editing an image.
    /// </summary>
    public sealed record ImageGenerationOptions
    {
        /// <summary>Text prompt describing the desired image.</summary>
        public string Prompt { get; init; } = string.Empty;

        /// <summary>Model identifier (e.g. 'antigravity/generate_image', 'dall-e-3', 'wan2.7-image').</summary>
        public string? Model { get; init; }

        /// <summary>Number of images to generate (typically 1).</summary>
        public int N { get; init; } = 1;

        /// <summary>Desired image dimensions (e.g. '1024x1024', '512x512').</summary>
        public string Size { get; init; } = "1024x1024";

        /// <summary>Response format: 'url' (default) or 'b64_json'.</summary>
        public string ResponseFormat { get; init; } = "url";

        /// <summary>Local file paths to reference images (up to 3 images).</summary>
        public IReadOnlyList<string> ImagePaths { get; init; } = Array.Empty<string>();

        /// <summary>Raw byte data of uploaded or decoded images with file names.</summary>
        public IReadOnlyList<(string FileName, byte[] Data)> UploadedImages { get; init; } = Array.Empty<(string, byte[])>();
    }

    /// <summary>
    /// An individual generated image item matching OpenAI format.
    /// </summary>
    public sealed record GeneratedImageItem
    {
        [JsonPropertyName("url")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Url { get; init; }

        [JsonPropertyName("b64_json")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? B64Json { get; init; }

        [JsonPropertyName("revised_prompt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RevisedPrompt { get; init; }
    }

    /// <summary>
    /// OpenAI-compatible image generation response envelope.
    /// </summary>
    public sealed record ImageGenerationResult
    {
        [JsonPropertyName("created")]
        public long Created { get; init; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        [JsonPropertyName("data")]
        public IReadOnlyList<GeneratedImageItem> Data { get; init; } = Array.Empty<GeneratedImageItem>();
    }

    /// <summary>
    /// Contract for generating and editing images via Antigravity or compatible providers.
    /// </summary>
    public interface IImageGenerationService
    {
        /// <summary>
        /// Generates or edits images based on the provided options.
        /// </summary>
        /// <param name="options">Generation parameters and attached reference images.</param>
        /// <param name="baseUrl">Base URL of the API server used to construct image download URLs.</param>
        /// <param name="ct">Cancellation token.</param>
        Task<ImageGenerationResult> GenerateAsync(ImageGenerationOptions options, string baseUrl, CancellationToken ct = default);
    }
}

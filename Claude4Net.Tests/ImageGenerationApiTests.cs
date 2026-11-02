using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Claude4Net.Cli.Bootstrap;
using Claude4Net.Runtime;
using Claude4Net.Runtime.ApiServer;
using Claude4Net.Runtime.Services;
using Claude4Net.SDK;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Claude4Net.Tests
{
    [Collection("AppState")]
    public class ImageGenerationApiTests : IAsyncLifetime
    {
        private Claude4NetApiServer _server = null!;
        private ServiceProvider _serviceProvider = null!;
        private HttpClient _client = null!;
        private int _testPort;
        private string _tempWorkspace = null!;
        private const string TestApiKey = "c4n-sk-test-image-key-1234567890abcdef";

        private static int GetAvailablePort()
        {
            using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        public async Task InitializeAsync()
        {
            _tempWorkspace = Path.Combine(Path.GetTempPath(), "c4n_img_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempWorkspace);
            AppState.CurrentCwd = _tempWorkspace;

            var services = new ServiceCollection();
            CliServiceRegistration.ConfigureServices(services);
            services.RemoveAll<IEmbeddingProvider>();
            services.AddSingleton<IImageGenerationService>(new AgyImageGenerationService(_tempWorkspace, enableExternalAgy: false));
            services.AddSingleton<Claude4NetApiServer>();

            _serviceProvider = services.BuildServiceProvider();
            _server = _serviceProvider.GetRequiredService<Claude4NetApiServer>();

            _testPort = GetAvailablePort();
            await _server.StartAsync(_testPort, TestApiKey);

            _client = new HttpClient();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestApiKey);
        }

        public async Task DisposeAsync()
        {
            if (_server != null) await _server.StopAsync();
            _client?.Dispose();
            if (_serviceProvider != null) await _serviceProvider.DisposeAsync();

            try
            {
                if (Directory.Exists(_tempWorkspace))
                {
                    Directory.Delete(_tempWorkspace, true);
                }
            }
            catch { }
        }

        [Fact]
        public async Task AgyImageGenerationService_GeneratesFallbackPng_UrlAndB64()
        {
            var service = new AgyImageGenerationService(_tempWorkspace, enableExternalAgy: false);

            // Test 1: URL format
            var optionsUrl = new ImageGenerationOptions
            {
                Prompt = "Cyberpunk neon cat",
                ResponseFormat = "url"
            };
            var resultUrl = await service.GenerateAsync(optionsUrl, "http://127.0.0.1:7836");
            Assert.NotNull(resultUrl);
            Assert.NotEmpty(resultUrl.Data);
            Assert.StartsWith("http://127.0.0.1:7836/v1/files/images/", resultUrl.Data[0].Url);
            Assert.Null(resultUrl.Data[0].B64Json);

            // Test 2: b64_json format
            var optionsB64 = new ImageGenerationOptions
            {
                Prompt = "Cyberpunk neon cat",
                ResponseFormat = "b64_json"
            };
            var resultB64 = await service.GenerateAsync(optionsB64, "http://127.0.0.1:7836");
            Assert.NotNull(resultB64);
            Assert.NotEmpty(resultB64.Data);
            Assert.NotNull(resultB64.Data[0].B64Json);
            Assert.Null(resultB64.Data[0].Url);

            // Verify valid PNG header bytes
            byte[] decoded = Convert.FromBase64String(resultB64.Data[0].B64Json!);
            Assert.True(decoded.Length > 8);
            Assert.Equal(0x89, decoded[0]);
            Assert.Equal(0x50, decoded[1]); // 'P'
            Assert.Equal(0x4E, decoded[2]); // 'N'
            Assert.Equal(0x47, decoded[3]); // 'G'
        }

        [Fact]
        public async Task AgyImageGenerationService_StagesAttachedImages_Correctly()
        {
            var service = new AgyImageGenerationService(_tempWorkspace, enableExternalAgy: false);
            byte[] dummyRef = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

            var options = new ImageGenerationOptions
            {
                Prompt = "Make this character dark theme",
                UploadedImages = new[] { ("input.png", dummyRef) }
            };

            var result = await service.GenerateAsync(options, "http://127.0.0.1:7836");
            Assert.NotNull(result);
            Assert.NotEmpty(result.Data);

            // Verify staging directory created and populated
            string stagingDir = Path.Combine(_tempWorkspace, ".claude4net", "staging");
            Assert.True(Directory.Exists(stagingDir));
            var stagedFiles = Directory.GetFiles(stagingDir);
            Assert.NotEmpty(stagedFiles);
        }

        [Fact]
        public async Task Claude4NetApiServer_ImageGenerations_Post_ReturnsValidOpenAiFormat()
        {
            var payload = new
            {
                prompt = "A glowing android maid holding a tray",
                model = "antigravity/generate_image",
                n = 1,
                size = "1024x1024",
                response_format = "b64_json"
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _client.PostAsync($"http://127.0.0.1:{_testPort}/v1/images/generations", content);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            Assert.True(root.TryGetProperty("created", out var createdProp));
            Assert.True(createdProp.GetInt64() > 0);
            Assert.True(root.TryGetProperty("data", out var dataProp));
            Assert.Equal(1, dataProp.GetArrayLength());

            var first = dataProp[0];
            Assert.True(first.TryGetProperty("b64_json", out var b64Prop));
            Assert.False(string.IsNullOrEmpty(b64Prop.GetString()));
        }

        [Fact]
        public async Task Claude4NetApiServer_ImageGenerations_WithAttachedImage_Succeeds()
        {
            string fakeBase64 = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";
            var payload = new
            {
                prompt = "Transform this into a cyberpunk theme",
                image = fakeBase64,
                response_format = "url"
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var response = await _client.PostAsync($"http://127.0.0.1:{_testPort}/api/v1/images/generations", content);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var first = doc.RootElement.GetProperty("data")[0];

            string? url = first.GetProperty("url").GetString();
            Assert.NotNull(url);
            Assert.Contains("/v1/files/images/", url);
        }

        [Fact]
        public async Task Claude4NetApiServer_ImageEdits_Multipart_Succeeds()
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent("Refine sketch into 3D render"), "prompt");
            form.Add(new StringContent("b64_json"), "response_format");

            byte[] fakeImageBytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x00 };
            var fileContent = new ByteArrayContent(fakeImageBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(fileContent, "image", "test_sketch.png");

            var response = await _client.PostAsync($"http://127.0.0.1:{_testPort}/v1/images/edits", form);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");
            Assert.Equal(1, data.GetArrayLength());
            Assert.NotNull(data[0].GetProperty("b64_json").GetString());
        }

        [Fact]
        public async Task Claude4NetApiServer_StaticFileServing_ServesImageAndBlocksPathTraversal()
        {
            // 1. Generate an image with URL response format
            var payload = new
            {
                prompt = "A majestic dragon",
                response_format = "url"
            };
            var postResponse = await _client.PostAsync($"http://127.0.0.1:{_testPort}/v1/images/generations",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
            Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);

            string json = await postResponse.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            string url = doc.RootElement.GetProperty("data")[0].GetProperty("url").GetString()!;

            // 2. Fetch the generated image via static file route
            var getResponse = await _client.GetAsync(url);
            Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
            Assert.Equal("image/png", getResponse.Content.Headers.ContentType?.MediaType);
            byte[] bytes = await getResponse.Content.ReadAsByteArrayAsync();
            Assert.NotEmpty(bytes);

            // 3. Security test: Path Traversal attempt must be blocked
            var attackResponse = await _client.GetAsync($"http://127.0.0.1:{_testPort}/v1/files/images/../../secret.txt");
            Assert.True(attackResponse.StatusCode == HttpStatusCode.BadRequest || attackResponse.StatusCode == HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Claude4NetApiServer_ImageGenerations_EmptyPrompt_Returns400BadRequest()
        {
            var payload = new { prompt = "" };
            var response = await _client.PostAsync($"http://127.0.0.1:{_testPort}/v1/images/generations",
                new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            string json = await response.Content.ReadAsStringAsync();
            Assert.Contains("missing_required_parameter", json);
        }

        [Fact]
        public async Task AgyImageGenerationService_RealGeneration_ProducesNonDummyImage()
        {
            var service = new AgyImageGenerationService(_tempWorkspace);
            var options = new ImageGenerationOptions
            {
                Prompt = "A glowing blue crystal cube in dark void",
                ResponseFormat = "b64_json"
            };

            var result = await service.GenerateAsync(options, "http://127.0.0.1:7836");
            Assert.NotNull(result);
            Assert.NotEmpty(result.Data);
            Assert.NotNull(result.Data[0].B64Json);

            byte[] bytes = Convert.FromBase64String(result.Data[0].B64Json!);
            // A real generated image from Antigravity/Imagen is hundreds of kilobytes, not the 67-byte fallback!
            Assert.True(bytes.Length > 1000, $"Expected real image > 1000 bytes, but got {bytes.Length} bytes.");
        }
    }
}

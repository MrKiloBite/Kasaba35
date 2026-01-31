using System;
using System.Drawing;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Oroboros.Core.Services
{
    public static class Cortex
    {
        private static readonly HttpClient _http = new HttpClient();
        private const string MODEL_NAME = "gemini-2.5-flash-lite";

        public static async Task<Point?> Resolve(string base64Image, string target, string apiKey)
        {
            try
            {
                var requestBody = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new object[]
                            {
                                new
                                {
                                    text = $"You are a UI Automation Agent. Look at this screenshot. Return the center X and Y coordinates of the element described as '{target}'. Output ONLY JSON: {{\"x\": 123, \"y\": 456}}."
                                },
                                new
                                {
                                    inline_data = new
                                    {
                                        mime_type = "image/jpeg",
                                        data = base64Image
                                    }
                                }
                            }
                        }
                    }
                };

                string jsonPayload = JsonSerializer.Serialize(requestBody);
                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{MODEL_NAME}:generateContent?key={apiKey}";

                using (var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json"))
                {
                    // Minimize allocation by not buffering full response string if possible,
                    // but for JSON parsing we typically need the string.
                    // However, we are in .NET 7, so we can use stream-based deserialization.

                    using (HttpResponseMessage response = await _http.PostAsync(url, content))
                    {
                        if (!response.IsSuccessStatusCode)
                        {
                            Console.WriteLine($"[CORTEX] API Error: {response.StatusCode}");
                            return null;
                        }

                        using (var stream = await response.Content.ReadAsStreamAsync())
                        using (var doc = await JsonDocument.ParseAsync(stream))
                        {
                            if (doc.RootElement.TryGetProperty("candidates", out JsonElement candidates) && candidates.GetArrayLength() > 0)
                            {
                                JsonElement firstCandidate = candidates[0];
                                if (firstCandidate.TryGetProperty("content", out JsonElement contentElem) &&
                                    contentElem.TryGetProperty("parts", out JsonElement parts) &&
                                    parts.GetArrayLength() > 0)
                                {
                                    string? text = parts[0].GetProperty("text").GetString();
                                    if (!string.IsNullOrEmpty(text))
                                    {
                                        return ParseCoordinates(text);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CORTEX] Exception: {ex.Message}");
            }

            return null;
        }

        private static Point? ParseCoordinates(string rawText)
        {
            try
            {
                // Gemini might wrap JSON in markdown blocks e.g. ```json ... ```
                string cleaned = rawText.Replace("```json", "").Replace("```", "").Trim();

                int firstBrace = cleaned.IndexOf('{');
                int lastBrace = cleaned.LastIndexOf('}');

                if (firstBrace >= 0 && lastBrace > firstBrace)
                {
                    cleaned = cleaned.Substring(firstBrace, lastBrace - firstBrace + 1);

                    using (JsonDocument doc = JsonDocument.Parse(cleaned))
                    {
                        if (doc.RootElement.TryGetProperty("x", out JsonElement xElem) &&
                            doc.RootElement.TryGetProperty("y", out JsonElement yElem))
                        {
                            return new Point(xElem.GetInt32(), yElem.GetInt32());
                        }
                    }
                }
            }
            catch
            {
                // Parsing failed
            }
            return null;
        }
    }
}

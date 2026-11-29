using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using CountryDocumentSubmission.Application.Dtos;

namespace CountryDocumentSubmission.IntegrationTests;

public static class HttpClientExtensions
{
    public static MultipartFormDataContent PdfForm(string content, string fileName = "decision.pdf")
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    public static Task<HttpResponseMessage> CreateSubmissionAsync(
        this HttpClient client, string countryCode = "BG", string content = "%PDF v1", string title = "Annual budget decision")
    {
        var form = PdfForm(content);
        form.Add(new StringContent(title), "title");
        form.Add(new StringContent(countryCode), "countryCode");
        return client.PostAsync("/api/v1/submissions", form);
    }

    public static async Task<SubmissionDto> CreateSubmissionOkAsync(
        this HttpClient client, string countryCode = "BG", string content = "%PDF v1")
    {
        var response = await client.CreateSubmissionAsync(countryCode, content);
        await response.EnsureStatusAsync(System.Net.HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<SubmissionDto>(ApiFactory.Json))!;
    }

    public static Task<HttpResponseMessage> PostActionAsync(this HttpClient client, Guid id, string action, object body) =>
        client.PostAsJsonAsync($"/api/v1/submissions/{id}/{action}", body, ApiFactory.Json);

    public static Task<HttpResponseMessage> PatchTitleAsync(this HttpClient client, Guid id, string title) =>
        client.PatchAsJsonAsync($"/api/v1/submissions/{id}", new { title }, ApiFactory.Json);

    public static Task<HttpResponseMessage> UploadVersionAsync(this HttpClient client, Guid id, string content) =>
        client.PostAsync($"/api/v1/submissions/{id}/documents", PdfForm(content));

    public static async Task<T> GetOkAsync<T>(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        await response.EnsureStatusAsync(System.Net.HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<T>(ApiFactory.Json))!;
    }

    public static async Task EnsureStatusAsync(this HttpResponseMessage response, System.Net.HttpStatusCode expected)
    {
        if (response.StatusCode != expected)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.Fail($"Expected {(int)expected} but got {(int)response.StatusCode}: {body}");
        }
    }
}

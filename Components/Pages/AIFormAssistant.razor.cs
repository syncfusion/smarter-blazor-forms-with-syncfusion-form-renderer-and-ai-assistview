using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Syncfusion.Blazor.FormRenderer;
using Syncfusion.Blazor.InteractiveChat;

namespace FormRendererAISample.Components.Pages;

public partial class AIFormAssistant
{
    private const string ValidationAssistantPrompt = "Please explain the validation results for my form.";
    private const int MaxConversationMessages = 20;

    private readonly List<ChatMessage> conversation = new();
    private SfAIAssistView? assistantView;
    private SfFormRenderer? formRenderer;
    private CandidateApplicationModel formModel = new();
    private bool assistantDialogVisible;
    private bool validationExplanationPending;
    private bool latestValidationPassed;
    private Dictionary<string, string> latestValidationErrors = new(StringComparer.Ordinal);
    private string? submissionJson;
    private string? submissionStatus;

    private bool HasAzureApiKey =>
        !string.IsNullOrWhiteSpace(Configuration["AzureOpenAI:ApiKey"])
        && !string.Equals(Configuration["AzureOpenAI:ApiKey"], "Api Key", StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(Configuration["AzureOpenAI:DeploymentName"])
        && !string.Equals(Configuration["AzureOpenAI:DeploymentName"], "model-name", StringComparison.Ordinal)
        && !string.IsNullOrWhiteSpace(Configuration["AzureOpenAI:Endpoint"])
        && !Configuration["AzureOpenAI:Endpoint"]!.Contains("<", StringComparison.Ordinal);

    private void OpenAssistant() => assistantDialogVisible = true;

    private bool HasAnyNonFileFieldFilled() =>
        new[]
        {
            formModel.FirstName,
            formModel.LastName,
            formModel.Email,
            formModel.Phone,
            formModel.Position,
            formModel.Experience,
            formModel.Skills,
            formModel.PortfolioUrl,
            formModel.CoverLetter
        }.Any(value => !string.IsNullOrWhiteSpace(value));

    private async Task HandleResponseToolbarItemClick(AssistViewToolbarItemClickedEventArgs args)
    {
        if (!string.Equals(args.Item?.CssClass, "validate-application-action", StringComparison.Ordinal))
        {
            return;
        }

        if (formRenderer is null || assistantView is null)
        {
            throw new InvalidOperationException("The form renderer and assistant view must be initialized before validation.");
        }

        if (!HasAnyNonFileFieldFilled())
        {
            await assistantView.ExecutePromptAsync(
                "I need to enter at least one text field before validating the application.");
            return;
        }

        latestValidationPassed = formRenderer.Validate();
        latestValidationErrors = formRenderer.GetValidationErrors();
        validationExplanationPending = true;
        await assistantView.ExecutePromptAsync(ValidationAssistantPrompt);
    }

    private static bool TryGetChatCompletionsUri(string endpoint, out Uri? chatCompletionsUri)
    {
        chatCompletionsUri = null;
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var endpointUri)
            || (endpointUri.Scheme != Uri.UriSchemeHttps && endpointUri.Scheme != Uri.UriSchemeHttp))
        {
            return false;
        }

        var uriBuilder = new UriBuilder(endpointUri);
        var path = uriBuilder.Path.TrimEnd('/');
        if (path.EndsWith("/openai/v1/chat/completions", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            // The configured endpoint already includes the chat completions route.
        }
        else if (path.EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase))
        {
            uriBuilder.Path = path + "/chat/completions";
        }
        else if (string.IsNullOrEmpty(path))
        {
            uriBuilder.Path = "/openai/v1/chat/completions";
        }
        else
        {
            return false;
        }

        chatCompletionsUri = uriBuilder.Uri;
        return true;
    }

    private async Task PromptRequest(AssistViewPromptRequestedEventArgs args)
    {
        var apiKey = Configuration["AzureOpenAI:ApiKey"];
        var endpoint = Configuration["AzureOpenAI:Endpoint"];
        var deploymentName = Configuration["AzureOpenAI:DeploymentName"];
        if (string.IsNullOrWhiteSpace(apiKey)
            || string.Equals(apiKey, "Api Key", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(endpoint)
            || endpoint.Contains("<", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(deploymentName)
            || string.Equals(deploymentName, "model-name", StringComparison.Ordinal))
        {
            args.Response = "I'm not available just yet. You can still complete and submit your application using the form.";
            return;
        }

        if (!TryGetChatCompletionsUri(endpoint, out var chatCompletionsUri))
        {
            Logger.LogError("Azure OpenAI endpoint must be a resource URL, an /openai/v1 URL, or a chat completions URL.");
            args.Response = "The assistant isn't configured correctly. Please check the Azure OpenAI endpoint and try again.";
            return;
        }

        var messages = new List<object>
        {
            new
            {
                role = "system",
                content = BuildSystemPrompt()
            }
        };
        if (validationExplanationPending
            && string.Equals(args.Prompt, ValidationAssistantPrompt, StringComparison.Ordinal))
        {
            var validationResults = JsonSerializer.Serialize(new
            {
                isValid = latestValidationPassed,
                errors = latestValidationErrors
            });
            messages.Add(new
            {
                role = "system",
                content = $$"""
                The user clicked the application's Validate action. Explain only these results from the form renderer, and help the user correct any listed errors. Do not invent additional errors or claim that invalid fields passed.
                If the resume field is listed, tell the user to upload the file manually; the assistant cannot upload it.
                Validation results: {{validationResults}}
                """
            });
        }
        messages.AddRange(conversation.Select(message => (object)new
        {
            role = message.Role,
            content = message.Content
        }));
        messages.Add(new { role = "user", content = args.Prompt });

        using var request = new HttpRequestMessage(HttpMethod.Post, chatCompletionsUri);
        request.Headers.Add("api-key", apiKey);
        request.Content = JsonContent.Create(new
        {
            model = deploymentName,
            messages,
            response_format = new { type = "json_object" }
        });

        HttpResponseMessage response;
        try
        {
            response = await HttpClientFactory.CreateClient().SendAsync(request);
        }
        catch (HttpRequestException exception)
        {
            Logger.LogWarning(exception, "The AI assistant request could not reach Azure OpenAI.");
            args.Response = "I couldn't reach the assistant just now. Please try again in a moment, or continue with the form.";
            return;
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                Logger.LogWarning("Azure OpenAI returned HTTP {StatusCode}.", (int)response.StatusCode);
                args.Response = "I'm having trouble replying right now. Please try again, or continue with your application using the form.";
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(responseBody))
            {
                Logger.LogWarning(
                    "Azure OpenAI returned HTTP {StatusCode} with an empty response body for {RequestUri}.",
                    (int)response.StatusCode,
                    chatCompletionsUri);
                args.Response = "The assistant service returned an empty response. Please check the Azure OpenAI endpoint and try again.";
                return;
            }

            try
            {
                using var completion = JsonDocument.Parse(responseBody);
                if (!completion.RootElement.TryGetProperty("choices", out var choices)
                    || choices.ValueKind != JsonValueKind.Array
                    || choices.GetArrayLength() == 0
                    || !choices[0].TryGetProperty("message", out var assistantMessage)
                    || !assistantMessage.TryGetProperty("content", out var content)
                    || content.ValueKind != JsonValueKind.String
                    || string.IsNullOrWhiteSpace(content.GetString()))
                {
                    throw new JsonException("The Azure OpenAI response did not contain assistant content.");
                }

                using var assistantReply = JsonDocument.Parse(content.GetString()!);
                if (!assistantReply.RootElement.TryGetProperty("message", out var replyMessage)
                    || replyMessage.ValueKind != JsonValueKind.String
                    || !assistantReply.RootElement.TryGetProperty("fields", out var fields)
                    || fields.ValueKind != JsonValueKind.Object)
                {
                    throw new JsonException("The assistant response did not contain a message and fields object.");
                }

                var reply = replyMessage.GetString();
                if (string.IsNullOrWhiteSpace(reply))
                {
                    throw new JsonException("The assistant response message was empty.");
                }

                ApplyFieldUpdates(fields);
                if (validationExplanationPending
                    && string.Equals(args.Prompt, ValidationAssistantPrompt, StringComparison.Ordinal))
                {
                    validationExplanationPending = false;
                }

                conversation.Add(new ChatMessage("user", args.Prompt));
                conversation.Add(new ChatMessage("assistant", reply));
                if (conversation.Count > MaxConversationMessages)
                {
                    conversation.RemoveRange(0, conversation.Count - MaxConversationMessages);
                }

                args.Response = reply;
            }
            catch (JsonException exception)
            {
                Logger.LogWarning(exception, "Azure OpenAI returned an unreadable assistant response.");
                args.Response = "I couldn't understand that response. Please try again in a moment.";
            }
        }
    }

    private string BuildSystemPrompt()
    {
        var currentValues = JsonSerializer.Serialize(new
        {
            firstName = formModel.FirstName,
            lastName = formModel.LastName,
            phone = formModel.Phone,
            email = formModel.Email,
            position = formModel.Position,
            experience = formModel.Experience,
            skills = formModel.Skills,
            portfolioUrl = formModel.PortfolioUrl,
            coverLetter = formModel.CoverLetter
        });

        return $$"""
        You are a helpful job Form Assistant. Help the candidate complete this form with their contact details, desired position, relevant experience, skills, portfolio link, and cover letter.
        Return only a valid JSON object with exactly these properties: "message" (a concise user-facing reply) and "fields" (an object containing only values the user explicitly provided or clearly requested to change).
        Allowed fields are firstName, lastName, email, phone, position, experience, skills, portfolioUrl, and coverLetter. Do not invent personal details or overwrite an existing value unless the user asks you to.
        The resume uploader is separate from this chat. Uploaded files are not included in your context; do not claim to read or evaluate a resume.
        If information is missing or unclear, ask the user in "message" and leave the corresponding field out of "fields". Never claim that the application has been submitted.
        Current form values: {{currentValues}}
        """;
    }

    private void ApplyFieldUpdates(JsonElement fields)
    {
        formModel = new CandidateApplicationModel
        {
            FirstName = ReadString(fields, "firstName") ?? formModel.FirstName,
            LastName = ReadString(fields, "lastName") ?? formModel.LastName,
            Phone = ReadString(fields, "phone") ?? formModel.Phone,
            Email = ReadString(fields, "email") ?? formModel.Email,
            Position = ReadString(fields, "position") ?? formModel.Position,
            Resume = formModel.Resume,
            Experience = ReadString(fields, "experience") ?? formModel.Experience,
            Skills = ReadString(fields, "skills") ?? formModel.Skills,
            PortfolioUrl = ReadString(fields, "portfolioUrl") ?? formModel.PortfolioUrl,
            CoverLetter = ReadString(fields, "coverLetter") ?? formModel.CoverLetter
        };
    }

    private static string? ReadString(JsonElement values, string name) =>
        values.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private void HandleSubmit(SubmitEventArgs args)
    {
        submissionStatus = args.IsValid
            ? "Your application details are valid and ready to submit."
            : "Complete the required fields before submitting.";
        submissionJson = args.IsValid
            ? JsonSerializer.Serialize(new
            {
                firstName = formModel.FirstName,
                lastName = formModel.LastName,
                email = formModel.Email,
                phone = formModel.Phone,
                position = formModel.Position,
                resumeAttached = formModel.Resume is not null,
                experience = formModel.Experience,
                skills = formModel.Skills,
                portfolioUrl = formModel.PortfolioUrl,
                coverLetter = formModel.CoverLetter
            }, new JsonSerializerOptions { WriteIndented = true })
            : null;
    }

    private sealed record ChatMessage(string Role, string Content);

    private sealed class CandidateApplicationModel
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public object? Resume { get; set; }
        public string Experience { get; set; } = string.Empty;
        public string Skills { get; set; } = string.Empty;
        public string PortfolioUrl { get; set; } = string.Empty;
        public string CoverLetter { get; set; } = string.Empty;
    }
}

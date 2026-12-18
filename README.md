# Smarter Blazor Forms with Syncfusion Form Renderer and AI AssistView

This sample demonstrates an AI-powered form application built using Syncfusion Blazor Form Renderer and AI AssistView. It enables users to interact with dynamic forms, receive AI-assisted guidance, and complete form fields efficiently through an intuitive and intelligent experience.

## Prerequisites

Ensure the following requirements are met before running the application:

- .NET SDK compatible with the project's target framework.
- Visual Studio 2022 or later, or Visual Studio Code.
- Required Syncfusion Blazor NuGet packages.
- Valid Syncfusion license.
- AI service API key and endpoint configured for the application.

## Getting Started

### 1. Clone the Repository

Clone the repository and navigate to the project directory.

```bash
git clone <repository-url>
cd <project-folder>
```

### 2. Restore Dependencies

Restore the required NuGet packages.

```bash
dotnet restore
```

### 3. Configure AI Service

Configure the AI service credentials required by the application.

Open the `Program.cs` file and configure the Azure OpenAI credentials by replacing the placeholder values with valid service credentials.

```csharp
// Replace the placeholders with valid Azure OpenAI credentials.
string apiKey = "your-api-key";
string deploymentName = "your-deployment-name";
string endpoint = "https://your-resource-name.openai.azure.com/";
```

Alternatively, configure these values using .NET User Secrets or environment variables.

> **Note:** The sample is configured to use Azure OpenAI by default. Other AI services can also be integrated by customizing the sample's AI service implementation and updating the corresponding configuration.

### 4. Run the Application

Start the Blazor application using the following command:

```bash
dotnet run
```

## Syncfusion Components Used

- **Syncfusion Blazor Form Renderer:** Renders dynamic forms based on JSON schemas.
- **Syncfusion Blazor AI AssistView:** Provides an interactive AI assistance interface.

## How It Works

1. The application initializes the Syncfusion Blazor Form Renderer and AI AssistView components.
2. The Form Renderer dynamically generates form fields based on the configured JSON schema.
3. AI AssistView provides AI-powered Form assistance based on the user prompts and configured AI service.
4. Form validation ensures that the entered values satisfy the defined requirements.
6. Users can review and submit the completed form.


## Licensing

Syncfusion packages are governed by Syncfusion's licensing terms. Review the [Syncfusion licensing documentation](https://www.syncfusion.com/sales/licensing) before redistributing or deploying the application. Publishing this source repository does not grant a license to Syncfusion products.

## Intended audience

This showcase is useful for developers, solution architects, and product teams exploring how AI-powered dynamic forms can be built using Syncfusion Blazor Form Renderer and AI AssistView to deliver intelligent and interactive form experiences.
using System.Collections.Generic;
using System.Text.Json;
using Syncfusion.Blazor.FormRenderer;

namespace FormRendererAISample.Components.Pages;

public partial class AIFormAssistant
{
    private readonly Schema candidateApplicationFormSchema = new()
    {
        Version = "0.1.0",
        Properties = new Dictionary<string, FieldProperties>
        {
            ["html"] = new()
            {
                Id = "staticHtml_candidate_application",
                Name = "candidateApplicationTitle",
                Type = "string",
                Label = "Job Application",
                DefaultValue = """<div class="form-title"><h1>Job Application</h1><p>Tell us about yourself and the role you want</p></div>""",
                Widget = "staticHtml"
            },
            ["firstName"] = new()
            {
                Id = "textbox_candidate_first_name",
                Name = "firstName",
                Type = "string",
                Label = "First Name",
                Required = true,
                TextBoxType = "text",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "Enter your first name",
                AdditionalProperties = CreateSizeProperty()
            },
            ["lastName"] = new()
            {
                Id = "textbox_candidate_last_name",
                Name = "lastName",
                Type = "string",
                Label = "Last Name",
                Required = true,
                TextBoxType = "text",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "Enter your last name",
                AdditionalProperties = CreateSizeProperty()
            },
            ["emailAddress"] = new()
            {
                Id = "textbox_candidate_email",
                Name = "email",
                Type = "string",
                Label = "Email Address",
                Required = true,
                TextBoxType = "email",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "Enter your email",
                AdditionalProperties = CreateSizeProperty()
            },
            ["phoneNumber"] = new()
            {
                Id = "textbox_candidate_phone",
                Name = "phone",
                Type = "string",
                Label = "Phone Number",
                TextBoxType = "text",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "Enter your phone number",
                AdditionalProperties = CreateSizeProperty()
            },
            ["position"] = new()
            {
                Id = "textbox_position_applied_for",
                Name = "position",
                Type = "string",
                Label = "Position Applying For",
                Required = true,
                TextBoxType = "text",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "Enter the role you're applying for",
                AdditionalProperties = CreateSizeProperty()
            },
            ["resume"] = new()
            {
                Id = "fileUpload_candidate_resume",
                Name = "resume",
                Type = "file",
                Label = "Resume / CV",
                Required = true,
                Widget = "fileUpload",
                LabelPosition = "top",
                AllowExtensions = ".pdf,.doc,.docx",
                MaxValue = 30000000,
                AllowMultiple = false,
                SaveUrl = "/api/upload/save",
                Tooltip = "Upload a PDF, DOC, or DOCX file up to 30 MB.",
                AdditionalProperties = CreateSizeProperty()
            },
            ["experience"] = new()
            {
                Id = "textarea_candidate_experience",
                Name = "experience",
                Type = "string",
                Label = "Relevant Experience",
                Widget = "textarea",
                Placeholder = "Briefly describe your relevant experience",
                AdditionalProperties = CreateSizeProperty()
            },
            ["skills"] = new()
            {
                Id = "textarea_candidate_skills",
                Name = "skills",
                Type = "string",
                Label = "Skills",
                Widget = "textarea",
                Placeholder = "List your relevant skills",
                AdditionalProperties = CreateSizeProperty()
            },
            ["portfolioUrl"] = new()
            {
                Id = "textbox_candidate_portfolio",
                Name = "portfolioUrl",
                Type = "string",
                Label = "LinkedIn or Portfolio URL",
                TextBoxType = "text",
                Widget = "textbox",
                LabelPosition = "top",
                Placeholder = "https://",
                AdditionalProperties = CreateSizeProperty()
            },
            ["coverLetter"] = new()
            {
                Id = "textarea_candidate_cover_letter",
                Name = "coverLetter",
                Type = "string",
                Label = "Cover Letter or Message",
                Widget = "textarea",
                Placeholder = "Tell us why you're interested in this role",
                AdditionalProperties = CreateSizeProperty()
            },
            ["submitApplication"] = new()
            {
                Id = "button_submit_candidate_application",
                Name = string.Empty,
                Type = "button",
                Label = "Submit Application",
                ButtonType = "submit",
                Widget = "button",
                Style = "primary",
                Position = "center",
                AdditionalProperties = CreateSizeProperty()
            }
        },
        Layout = new List<LayoutNode>
        {
            new FieldNode { Type = "field", PropertyId = "html" },
            new PanelNode
            {
                Id = "panel_candidate_contact",
                Name = "candidateContact",
                Label = "Contact Information",
                Children = new List<LayoutNode>
                {
                    new TableNode
                    {
                        Id = "table_candidate_names",
                        Name = "candidateNames",
                        Label = "Name",
                        HideBorders = true,
                        Rows = 1,
                        Cols = 2,
                        Cells = new List<IList<TableCell>>
                        {
                            new List<TableCell>
                            {
                                new()
                                {
                                    Row = 0,
                                    Col = 0,
                                    Children = new List<LayoutNode>
                                    {
                                        new FieldNode { Type = "field", PropertyId = "firstName" }
                                    }
                                },
                                new()
                                {
                                    Row = 0,
                                    Col = 1,
                                    Children = new List<LayoutNode>
                                    {
                                        new FieldNode { Type = "field", PropertyId = "lastName" }
                                    }
                                }
                            }
                        }
                    },
                    new TableNode
                    {
                        Id = "table_candidate_contact",
                        Name = "candidateContactFields",
                        Label = "Contact",
                        HideBorders = true,
                        Rows = 1,
                        Cols = 2,
                        Cells = new List<IList<TableCell>>
                        {
                            new List<TableCell>
                            {
                                new()
                                {
                                    Row = 0,
                                    Col = 0,
                                    Children = new List<LayoutNode>
                                    {
                                        new FieldNode { Type = "field", PropertyId = "emailAddress" }
                                    }
                                },
                                new()
                                {
                                    Row = 0,
                                    Col = 1,
                                    Children = new List<LayoutNode>
                                    {
                                        new FieldNode { Type = "field", PropertyId = "phoneNumber" }
                                    }
                                }
                            }
                        }
                    }
                }
            },
            new PanelNode
            {
                Id = "panel_candidate_application",
                Name = "candidateApplication",
                Label = "Application Details",
                Children = new List<LayoutNode>
                {
                    new FieldNode { Type = "field", PropertyId = "position" },
                    new FieldNode { Type = "field", PropertyId = "resume" },
                    new FieldNode { Type = "field", PropertyId = "experience" },
                    new FieldNode { Type = "field", PropertyId = "skills" },
                    new FieldNode { Type = "field", PropertyId = "portfolioUrl" },
                    new FieldNode { Type = "field", PropertyId = "coverLetter" }
                }
            },
            new FieldNode { Type = "field", PropertyId = "submitApplication" }
        },
        Settings = new Dictionary<string, object>
        {
            ["name"] = "Job Application",
            ["width"] = "700px",
            ["size"] = "Bigger"
        }
    };

    private static IDictionary<string, JsonElement> CreateSizeProperty() =>
        new Dictionary<string, JsonElement>
        {
            ["size"] = JsonSerializer.SerializeToElement("Bigger")
        };
}

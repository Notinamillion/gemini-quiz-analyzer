using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;

namespace ImageAnalyzer;

public partial class Form1 : Form
{
    private TextBox apiKeyTextBox = null!;
    private Button selectImageButton = null!;
    private PictureBox pictureBox = null!;
    private Button analyzeButton = null!;
    private TextBox resultTextBox = null!;
    private string? selectedImagePath;

    public Form1()
    {
        InitializeComponent();
        SetupUI();
    }

    private void SetupUI()
    {
        this.Text = "Gemini Image Analyzer";
        this.Size = new Size(800, 700);
        this.StartPosition = FormStartPosition.CenterScreen;

        // API Key Label
        var apiKeyLabel = new Label
        {
            Text = "Gemini API Key:",
            Location = new Point(20, 20),
            Size = new Size(150, 20)
        };
        this.Controls.Add(apiKeyLabel);

        // API Key TextBox
        apiKeyTextBox = new TextBox
        {
            Location = new Point(20, 45),
            Size = new Size(740, 25),
            PlaceholderText = "AIzaSy..."
        };
        this.Controls.Add(apiKeyTextBox);

        // Select Image Button
        selectImageButton = new Button
        {
            Text = "Select Screenshot",
            Location = new Point(20, 85),
            Size = new Size(150, 30)
        };
        selectImageButton.Click += SelectImageButton_Click;
        this.Controls.Add(selectImageButton);

        // PictureBox for preview
        pictureBox = new PictureBox
        {
            Location = new Point(20, 125),
            Size = new Size(740, 300),
            BorderStyle = BorderStyle.FixedSingle,
            SizeMode = PictureBoxSizeMode.Zoom
        };
        this.Controls.Add(pictureBox);

        // Analyze Button
        analyzeButton = new Button
        {
            Text = "Analyze Image",
            Location = new Point(20, 435),
            Size = new Size(740, 40),
            Enabled = false
        };
        analyzeButton.Click += AnalyzeButton_Click;
        this.Controls.Add(analyzeButton);

        // Result TextBox
        resultTextBox = new TextBox
        {
            Location = new Point(20, 485),
            Size = new Size(740, 170),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            ReadOnly = true
        };
        this.Controls.Add(resultTextBox);

        // Enable/disable analyze button based on inputs
        apiKeyTextBox.TextChanged += (s, e) => UpdateAnalyzeButtonState();
    }

    private void UpdateAnalyzeButtonState()
    {
        analyzeButton.Enabled = !string.IsNullOrWhiteSpace(apiKeyTextBox.Text) && !string.IsNullOrEmpty(selectedImagePath);
    }

    private void SelectImageButton_Click(object? sender, EventArgs e)
    {
        using var openFileDialog = new OpenFileDialog
        {
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif",
            Title = "Select Screenshot"
        };

        if (openFileDialog.ShowDialog() == DialogResult.OK)
        {
            selectedImagePath = openFileDialog.FileName;
            pictureBox.Image = Image.FromFile(selectedImagePath);
            UpdateAnalyzeButtonState();
        }
    }

    private async void AnalyzeButton_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(apiKeyTextBox.Text) || string.IsNullOrEmpty(selectedImagePath))
        {
            MessageBox.Show("Please provide both API key and image.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        analyzeButton.Enabled = false;
        resultTextBox.Text = "⏳ Analyzing image...";

        try
        {
            var result = await AnalyzeImageAsync(apiKeyTextBox.Text.Trim(), selectedImagePath);
            resultTextBox.Text = result;
        }
        catch (Exception ex)
        {
            resultTextBox.Text = $"❌ Error: {ex.Message}";
        }
        finally
        {
            analyzeButton.Enabled = true;
        }
    }

    private async Task<string> AnalyzeImageAsync(string apiKey, string imagePath)
    {
        using var httpClient = new HttpClient();
        httpClient.Timeout = TimeSpan.FromMinutes(2);

        try
        {
            // Read image and convert to base64
            byte[] imageBytes = File.ReadAllBytes(imagePath);
            string base64Image = Convert.ToBase64String(imageBytes);

            // Determine MIME type
            string mimeType = Path.GetExtension(imagePath).ToLower() switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                _ => "image/png"
            };

            // Create request body for Gemini API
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
                                text = "This is a quiz question. Give me ONLY the answer using this dot notation system:\n\n" +
                                       "- First answer (A/1) = .\n" +
                                       "- Second answer (B/2) = ..\n" +
                                       "- Third answer (C/3) = ...\n" +
                                       "- Fourth answer (D/4) = ....\n\n" +
                                       "If multiple answers are correct, separate them with | (example: . | .... means answers 1 and 4)\n\n" +
                                       "If it's not a multiple choice question, give a one or two word answer.\n\n" +
                                       "ONLY output the dots or short answer. No explanations."
                            },
                            new
                            {
                                inline_data = new
                                {
                                    mime_type = mimeType,
                                    data = base64Image
                                }
                            }
                        }
                    }
                }
            };

            string jsonRequest = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

            // Gemini API endpoint - using gemini-2.5-flash for image analysis
            string url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key={apiKey}";
            var response = await httpClient.PostAsync(url, content);
            string jsonResponse = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                dynamic? errorData = JsonConvert.DeserializeObject(jsonResponse);
                string errorMessage = errorData?.error?.message?.ToString() ?? jsonResponse;
                throw new Exception($"API Error ({response.StatusCode}): {errorMessage}");
            }

            dynamic? data = JsonConvert.DeserializeObject(jsonResponse);
            if (data?.candidates == null || data.candidates.Count == 0)
            {
                throw new Exception("Invalid response format from API");
            }

            return data.candidates[0].content.parts[0].text;
        }
        catch (HttpRequestException ex)
        {
            throw new Exception($"Network error: {ex.Message}. Check your internet connection.", ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new Exception("Request timed out. The image might be too large or the connection is slow.", ex);
        }
    }
}

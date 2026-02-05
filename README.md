# Gemini Image Analyzer

A C# Windows Forms application that uses Google's Gemini API to analyze quiz questions from screenshots.

## Features

- Upload screenshot of quiz questions
- Get concise answers using dot notation:
  - `.` = Answer 1 (or A)
  - `..` = Answer 2 (or B)
  - `...` = Answer 3 (or C)
  - `....` = Answer 4 (or D)
  - Multiple answers: `. | ....` = Answers 1 and 4
- Image preview
- Real-time analysis using Gemini 2.5 Flash

## Requirements

- .NET 9.0
- Google Gemini API key (get one at https://aistudio.google.com/app/apikey)

## How to Run

```powershell
cd "C:\Users\s.bateman\Programs\test\ImageAnalyzer"
dotnet run --configuration Release
```

## How to Use

1. Enter your Gemini API key
2. Click "Select Screenshot" and choose a quiz image
3. Click "Analyze Image"
4. Get your answer in dot notation format

## Development

This is the base version with simple test functionality. Future versions will integrate with automated quiz systems.

# Image Upload Studio - Full Project Demo

This solution consists of two modern .NET applications working together:
1.  **ImageUploadAPI**: A high-performance ASP.NET Core Web API for image storage and retrieval.
2.  **ImageUploadClient**: A sleek WPF application using MVVM-lite patterns for uploading and previewing images.

---

## 🏃 How to Run the Project

### Phase 1: Start the API
1.  Open a terminal in `ImageUploadSolution/ImageUploadAPI`.
2.  Run the command: `dotnet run`
3.  The API will start listening at:
    - **Swagger UI**: [http://localhost:5000](http://localhost:5000) (This is where you can test endpoints manually)
    - **Base URL**: `http://localhost:5000`

> [!NOTE]
> The API automatically creates an `UploadedImages` folder in its root directory upon first startup.

### Phase 2: Start the WPF Client
1.  Open a second terminal in `ImageUploadSolution/ImageUploadClient`.
2.  Run the command: `dotnet run`
3.  The "Image Upload Studio" window will appear.

---

## 📽️ Demo Video Walkthrough

Follow these steps to demonstrate the full functionality:

1.  **Preparation**:
    - Ensure the API is running (you should see the console window active).
    - Ensure the Client is open.
2.  **Select an Image**:
    - Click the large blue Cloud icon or the **"Browse"** button.
    - Select a JPG or PNG image from your local system (ensure it is under 5MB).
    - Notice the **Local Preview** appears instantly on the right.
3.  **Upload**:
    - Click the **"Upload"** button.
    - Watch the gradient progress bar move as the file is sent to the server.
    - Wait for the success message (e.g., "Image uploaded successfully").
4.  **Verification**:
    - The image shown on the right is now being **streamed from the API**, not from your local disk.
    - Check the `ImageUploadAPI/UploadedImages` folder on your computer to see the newly stored file (renamed to a unique GUID).
5.  **List Persistence**:
    - Click **"Refresh List"** to see the count of images currently on the server.

---

## 🛠️ Key Technical Features

### ASP.NET Core Web API
- **Buffered Streaming**: Images are streamed directly to disk using `FileStream` to minimize memory usage.
- **Security**: Validates file extensions, MIME-types, and prevents path-traversal attacks.
- **DI Implementation**: Uses a decoupled `IImageService` for storage logic.
- **Global Error Handling**: Catch-all middleware ensures errors are always returned as structured JSON.

### WPF Client
- **Modern UI**: Dark-themed XAML with smooth hover effects, progress indicators, and glassmorphism-lite aesthetics.
- **Async/Await**: All network calls are non-blocking; the UI remains interactive during uploads.
- **Drag-and-Drop**: Supports native Windows file dragging directly into the application.
- **Responsive Layout**: Designed to look great at any window size.

---

## 📁 Project Structure
```text
ImageUploadSolution/
├── ImageUploadAPI/           # Backend (ASP.NET Core)
│   ├── Controllers/          # API Endpoints
│   ├── Services/             # Storage Logic
│   └── UploadedImages/       # Physical storage location
└── ImageUploadClient/        # Frontend (WPF)
    ├── Services/             # API Client (HttpClient wrapper)
    └── MainWindow.xaml       # Stunning User Interface
```

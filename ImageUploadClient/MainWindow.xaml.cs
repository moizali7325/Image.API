using ImageUploadClient.Services;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageUploadClient
{
    /// <summary>
    /// Code-behind for the main WPF window.
    /// Handles browse/drag-drop, upload, and image preview.
    /// </summary>
    public partial class MainWindow : Window
    {
        // ─── State ────────────────────────────────────────────────────────────────
        private string? _selectedFilePath;
        private readonly ApiService _api = new();

        // ─── Allowed extensions (mirrors the API) ─────────────────────────────────
        private static readonly HashSet<string> AllowedExt =
            new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png" };

        // ─── Constructor ──────────────────────────────────────────────────────────
        public MainWindow()
        {
            InitializeComponent();
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Browse / Drag-and-Drop
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>Open a file dialog when the user clicks the drop zone.</summary>
        private void DropZone_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
            => BrowseForFile();

        /// <summary>Open file dialog via the Browse button.</summary>
        private void Browse_Click(object sender, RoutedEventArgs e)
            => BrowseForFile();

        private void BrowseForFile()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select an image",
                Filter = "Image files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png",
                Multiselect = false
            };

            if (dlg.ShowDialog() == true)
                SetSelectedFile(dlg.FileName);
        }

        /// <summary>Handle files dragged onto the drop zone.</summary>
        private void DropZone_Drop(object sender, DragEventArgs e)
        {
            ResetDropZoneBorder();
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;

            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0)
                SetSelectedFile(files[0]);
        }

        private void DropZone_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            e.Handled = true;
            DropZone.BorderBrush = new SolidColorBrush(Color.FromRgb(59, 130, 246)); // Blue highlight
        }

        private void DropZone_DragLeave(object sender, DragEventArgs e)
            => ResetDropZoneBorder();

        private void ResetDropZoneBorder()
            => DropZone.BorderBrush = new SolidColorBrush(Color.FromRgb(48, 54, 61));

        // ─────────────────────────────────────────────────────────────────────────
        //  File selection helpers
        // ─────────────────────────────────────────────────────────────────────────

        private void SetSelectedFile(string path)
        {
            var ext = Path.GetExtension(path);
            if (!AllowedExt.Contains(ext))
            {
                ShowStatus($"Unsupported file type: {ext}. Please choose a JPG or PNG.", isError: true);
                return;
            }

            var size = new FileInfo(path).Length;
            if (size > 5 * 1024 * 1024)
            {
                ShowStatus($"File is {size / 1024.0 / 1024.0:F2} MB — exceeds the 5 MB limit.", isError: true);
                return;
            }

            _selectedFilePath = path;

            // Show file info panel.
            FileNameLabel.Text = Path.GetFileName(path);
            FileSizeLabel.Text = $"{size / 1024.0:F1} KB  ·  {ext.ToUpperInvariant().TrimStart('.')}";
            FileInfoPanel.Visibility = Visibility.Visible;

            // Show thumbnail in preview panel.
            ShowLocalPreview(path);

            // Enable upload button.
            UploadButton.IsEnabled = true;
            HideStatus();
            SetFooter($"Selected: {Path.GetFileName(path)}");
        }

        private void ClearFile_Click(object sender, RoutedEventArgs e)
        {
            _selectedFilePath = null;
            FileInfoPanel.Visibility = Visibility.Collapsed;
            UploadButton.IsEnabled = false;
            HideStatus();
            HidePreview();
            SetFooter("Ready  ·  Select an image to get started.");
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Upload
        // ─────────────────────────────────────────────────────────────────────────

        private async void Upload_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedFilePath is null) return;

            SetUiBusy(true);
            HideStatus();
            UploadProgress.Visibility = Visibility.Visible;
            UploadProgress.Value = 0;
            SetFooter("Uploading…");

            try
            {
                var progress = new Progress<int>(v =>
                {
                    UploadProgress.Value = v;
                    SetFooter($"Uploading… {v}%");
                });

                var result = await _api.UploadImageAsync(_selectedFilePath, progress);

                UploadProgress.Value = 100;

                // Show server-side metadata.
                ShowStatus($"✓  {result.Message}  ({result.FileSizeBytes / 1024.0:F1} KB)", isError: false);
                SetFooter($"Uploaded: {result.FileName}");

                // Fetch the stored image from the API and display it.
                await ShowApiPreviewAsync(result.ImageUrl!, result.FileName!, result.UploadedAt);
            }
            catch (Exception ex)
            {
                ShowStatus($"✗  {ex.Message}", isError: true);
                SetFooter("Upload failed.");
            }
            finally
            {
                SetUiBusy(false);
                // Keep the progress bar visible briefly, then hide.
                await Task.Delay(1200);
                UploadProgress.Visibility = Visibility.Collapsed;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Refresh list
        // ─────────────────────────────────────────────────────────────────────────

        private async void RefreshList_Click(object sender, RoutedEventArgs e)
        {
            SetFooter("Fetching image list from API…");
            try
            {
                var list = await _api.GetAllImagesAsync();
                SetFooter($"API contains {list.Count} image(s).");

                // If there are images, show the most recent one.
                if (list.Count > 0)
                {
                    var latest = list[0];
                    await ShowApiPreviewAsync(latest.ImageUrl, latest.FileName, latest.UploadedAt);
                }
            }
            catch (Exception ex)
            {
                ShowStatus($"✗  {ex.Message}", isError: true);
                SetFooter("Could not reach the API.");
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Preview helpers
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>Show a local file as a thumbnail (before upload).</summary>
        private void ShowLocalPreview(string filePath)
        {
            try
            {
                var src = new BitmapImage();
                src.BeginInit();
                src.UriSource = new Uri(filePath);
                src.CacheOption = BitmapCacheOption.OnLoad;
                src.DecodePixelWidth = 800; // limit memory
                src.EndInit();

                PreviewImage.Source = src;
                PreviewImage.Visibility = Visibility.Visible;
                PlaceholderPanel.Visibility = Visibility.Collapsed;
            }
            catch { /* silently ignore preview errors */ }
        }

        /// <summary>Fetch the image bytes from the API and display them.</summary>
        private async Task ShowApiPreviewAsync(string imageUrl, string fileName, DateTime? uploadedAt)
        {
            try
            {
                var bytes = await _api.GetImageBytesAsync(imageUrl);

                var src = new BitmapImage();
                src.BeginInit();
                src.StreamSource = new MemoryStream(bytes);
                src.CacheOption = BitmapCacheOption.OnLoad;
                src.EndInit();

                PreviewImage.Source = src;
                PreviewImage.Visibility = Visibility.Visible;
                PlaceholderPanel.Visibility = Visibility.Collapsed;

                // Show metadata strip.
                MetaFileName.Text = fileName;
                MetaUploadedAt.Text = uploadedAt?.ToLocalTime().ToString("MM/dd/yyyy HH:mm") ?? "—";
                MetaPanel.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                ShowStatus($"Preview failed: {ex.Message}", isError: true);
            }
        }

        private void HidePreview()
        {
            PreviewImage.Source = null;
            PreviewImage.Visibility = Visibility.Collapsed;
            PlaceholderPanel.Visibility = Visibility.Visible;
            MetaPanel.Visibility = Visibility.Collapsed;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  UI helpers
        // ─────────────────────────────────────────────────────────────────────────

        private void SetUiBusy(bool busy)
        {
            UploadButton.IsEnabled  = !busy;
            BrowseButton.IsEnabled  = !busy;
            IsHitTestVisible = !busy || true; // keep window responsive
        }

        private void ShowStatus(string message, bool isError)
        {
            StatusLabel.Text = message;
            StatusBorder.Background = isError
                ? new SolidColorBrush(Color.FromArgb(40, 239, 68, 68))   // red tint
                : new SolidColorBrush(Color.FromArgb(40, 16, 185, 129));  // green tint
            StatusLabel.Foreground = isError
                ? new SolidColorBrush(Color.FromRgb(239, 68, 68))
                : new SolidColorBrush(Color.FromRgb(16, 185, 129));
            StatusBorder.BorderBrush = isError
                ? new SolidColorBrush(Color.FromArgb(80, 239, 68, 68))
                : new SolidColorBrush(Color.FromArgb(80, 16, 185, 129));
            StatusBorder.BorderThickness = new Thickness(1);
            StatusBorder.Visibility = Visibility.Visible;
        }

        private void HideStatus() => StatusBorder.Visibility = Visibility.Collapsed;

        private void SetFooter(string message) => FooterLabel.Text = message;
    }
}